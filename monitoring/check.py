"""Verificar los targets, los datos de MySQL y la actividad HTTP desde la VM backend."""

import argparse
import json
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import urlopen


def fetch(url):
    with urlopen(url, timeout=10) as response:
        return json.load(response)


def query(prometheus, expression):
    response = fetch(f"{prometheus}/api/v1/query?{urlencode({'query': expression})}")
    if response["status"] != "success":
        raise RuntimeError(response)
    return response["data"]["result"]


def request_status(url):
    try:
        with urlopen(url, timeout=10) as response:
            return response.status
    except HTTPError as error:
        return error.code


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prometheus", default="http://127.0.0.1:9090")
    parser.add_argument("--api", default="http://127.0.0.1:5033")
    parser.add_argument("--frontend", action="store_true", help="Exigir exporters de la VM frontend")
    parser.add_argument("--replica", action="store_true", help="Exigir exporters de la VM réplica")
    args = parser.parse_args()
    expected = {(job, "backend") for job in ("prometheus", "api", "node", "cadvisor", "mysql")}
    if args.frontend:
        expected |= {(job, "frontend") for job in ("node", "cadvisor")}
    if args.replica:
        expected |= {(job, "replica") for job in ("node", "cadvisor", "mysql")}

    targets = []
    available = set()
    for attempt in range(12):
        try:
            targets = fetch(f"{args.prometheus}/api/v1/targets")["data"]["activeTargets"]
            available = {(t["labels"]["job"], t["labels"].get("server")) for t in targets if t["health"] == "up"}
        except (URLError, TimeoutError):
            targets = []
            available = set()
        if expected <= available and all(t["health"] == "up" for t in targets):
            break
        if attempt < 11:
            time.sleep(5)

    for target in targets:
        labels = target["labels"]
        print(f"{labels['job']} / {labels.get('server')}: {target['health']} {target['lastError']}")
    if not expected <= available or any(t["health"] != "up" for t in targets):
        raise SystemExit(f"Targets pendientes o DOWN: {expected - available}")

    for job, expression in (
        ("node", 'node_cpu_seconds_total{job="node",mode="idle"}'),
        ("cadvisor", 'container_memory_working_set_bytes{job="cadvisor",name!="",image!=""}'),
        ("mysql", 'mysql_global_status_threads_connected{job="mysql"}'),
        ("mysql", 'mysql_info_schema_schema_size_bytes{job="mysql",schema="dumbo"}'),
    ):
        expected_servers = {server for target_job, server in available if target_job == job}
        sampled_servers = {m["metric"].get("server") for m in query(args.prometheus, expression)}
        if expected_servers - sampled_servers:
            raise SystemExit(f"Sin muestras para {expression} en {expected_servers - sampled_servers}")
    databases = query(args.prometheus, 'mysql_up{job="mysql"}')
    if len(databases) != len([t for t in targets if t["labels"]["job"] == "mysql"]) or any(float(m["value"][1]) != 1 for m in databases):
        raise SystemExit("MySQL no responde en todos los exportadores.")

    expression = 'sum(http_requests_received_total{job="api"})'
    previous = query(args.prometheus, expression)
    baseline = float(previous[0]["value"][1]) if previous else 0
    for _ in range(10):
        if request_status(f"{args.api}/api/productos") != 200:
            raise SystemExit("GET /api/productos no respondió 200.")
        if request_status(f"{args.api}/api/auth/yo") != 401:
            raise SystemExit("GET /api/auth/yo sin token no respondió 401.")

    # Esperar a que Prometheus recopile las métricas de las solicitudes anteriores.
    for _ in range(10):
        current = query(args.prometheus, expression)
        if current and float(current[0]["value"][1]) >= baseline + 20:
            if query(args.prometheus, 'http_request_duration_seconds_count{job="api",code="200"}') and query(args.prometheus, 'http_requests_received_total{job="api",code="401"}'):
                print("Verificación exitosa: targets, MySQL, contenedores y actividad HTTP real.")
                return
        time.sleep(5)
    raise SystemExit("No se observó el aumento de 20 peticiones y sus métricas de estado y duración.")


if __name__ == "__main__":
    main()
