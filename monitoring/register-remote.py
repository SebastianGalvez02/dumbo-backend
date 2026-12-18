"""Registrar las VM remotas en el Prometheus del backend (Python 3)."""

import argparse
import ipaddress
import json
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("server", choices=["frontend", "replica"])
    parser.add_argument("ip", type=ipaddress.IPv4Address)
    args = parser.parse_args()
    if args.ip.is_loopback or args.ip.is_unspecified or args.ip.is_multicast or not args.ip.is_private:
        parser.error("Usa la IP IPv4 privada accesible desde la VM backend.")

    directory = Path(__file__).resolve().parent / "prometheus" / "targets"
    directory.mkdir(exist_ok=True)
    ports = {"node": 9100, "cadvisor": 8085}
    if args.server == "replica":
        ports["mysql"] = 9104

    for job, port in ports.items():
        labels = {"server": args.server}
        if job == "mysql":
            labels["role"] = "replica"
        target = directory / f"{job}-{args.server}.json"
        temporary = target.with_suffix(".tmp")
        temporary.write_text(json.dumps([{"targets": [f"{args.ip}:{port}"], "labels": labels}], indent=2) + "\n")
        temporary.chmod(0o644)
        temporary.replace(target)
        print(f"{job}: {args.ip}:{port}")


if __name__ == "__main__":
    main()
