using System.Text;
using Dumbo.Api.Data;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Repositories;
using Dumbo.Api.Services;
using Dumbo.Api.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Dumbo.Api.Integrations.Email;
using Dumbo.Api.Integrations.Pagos;
using MySqlConnector;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

var conexionMySql = builder.Configuration.GetConnectionString("MySql");
if (string.IsNullOrWhiteSpace(conexionMySql))
    throw new InvalidOperationException("Configura ConnectionStrings:MySql para iniciar la API.");

var cadena = new MySqlConnectionStringBuilder(conexionMySql) { UseAffectedRows = false };
builder.Services.AddSingleton(_ => new MySqlDataSourceBuilder(cadena.ConnectionString).Build());
builder.Services.AddSingleton<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddSingleton<IProductoRepository, ProductoRepository>();
builder.Services.AddSingleton<ICarritoRepository, CarritoRepository>();
builder.Services.AddScoped<ICarritoService, CarritoService>();

// Servicios
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITrabajadorService, TrabajadorService>();
builder.Services.AddScoped<IRegistroService, RegistroService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
var conexionReportes = builder.Configuration.GetConnectionString("MySqlReportes");
var usarBasePrincipal = builder.Configuration.GetValue<bool>("Reportes:UsarBasePrincipal");

if (!string.IsNullOrWhiteSpace(conexionReportes))
{
    builder.Services.AddKeyedSingleton<MySqlDataSource>("Reportes", (_, _) =>
    {
        var cadenaReportes = new MySqlConnectionStringBuilder(conexionReportes)
        {
            ConnectionTimeout = 5,
            MaximumPoolSize = 10
        };
        return new MySqlDataSourceBuilder(cadenaReportes.ConnectionString).Build();
    });
}

builder.Services.AddScoped<IReporteRepository>(sp => new ReporteRepository(() =>
{
    if (!string.IsNullOrWhiteSpace(conexionReportes))
    {
        try
        {
            return sp.GetRequiredKeyedService<MySqlDataSource>("Reportes");
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException("La conexión de reportes no es válida.", ex);
        }
    }

    if (usarBasePrincipal)
        return sp.GetRequiredService<MySqlDataSource>();

    throw new InvalidOperationException("Configura ConnectionStrings:MySqlReportes.");
}));
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<ImportacionProductosService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddSingleton<PedidoRepository>();
builder.Services.AddScoped<PagoPedidoService>();
builder.Services.Configure<MercadoPagoOptions>(builder.Configuration.GetSection("MercadoPago"));
builder.Services.AddHttpClient<MercadoPagoClient>(http =>
{
    http.BaseAddress = new Uri("https://api.mercadopago.com/");
    http.Timeout = TimeSpan.FromSeconds(8);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// Correo: SMTP
builder.Services.AddScoped<IEmailService, EmailServiceSmtp>();

// Autenticación JWT
var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Política por defecto: usuario autenticado y sin cambio de contraseña pendiente
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireAssertion(context =>
            !context.User.HasClaim(Politicas.ClaimCambioPendiente, "true"))
        .Build();

    // Política para cambiar la contraseña: basta con estar autenticado
    options.AddPolicy(Politicas.PermiteCambioPendiente, policy =>
        policy.RequireAuthenticatedUser());
});


// CORS: permite que el frontend llame a la API
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(builder.Configuration["Frontend:Url"]!)
              .AllowAnyHeader()
              .AllowAnyMethod());
});


builder.Services.AddControllers();
builder.Services.AddOpenApi();

// El servidor de métricas tiene su propio puerto, accesible desde la red de Docker.
var puertoMetricas = builder.Configuration.GetValue<ushort?>("Metrics:Port");
if (puertoMetricas is > 0)
    builder.Services.AddMetricServer(options => options.Port = puertoMetricas.Value);

var app = builder.Build();

var origen = app.Services.GetRequiredService<MySqlDataSource>();
Migraciones.Aplicar(origen);

if (app.Configuration.GetValue<bool>("Seeder:Habilitado"))
{
    if (!app.Environment.IsDevelopment())
        app.Logger.LogWarning("Seeder habilitado fuera de desarrollo. Utilizar solo una base de demostración.");

    if (Seeder.Aplicar(origen))
        app.Logger.LogInformation("Datos de prueba inicializados.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();
if (puertoMetricas is > 0)
{
    app.UseHttpMetrics();
    // Registrar el 500 antes de que el servidor procese una excepción no controlada.
    app.Use(async (context, next) =>
    {
        try
        {
            await next(context);
        }
        catch
        {
            if (!context.Response.HasStarted)
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            throw;
        }
    });
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
