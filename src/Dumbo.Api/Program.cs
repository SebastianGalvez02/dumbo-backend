using System.Text;
using Dumbo.Api.Interfaces;
using Dumbo.Api.Repositories;
using Dumbo.Api.Services;
using Dumbo.Api.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Dumbo.Api.Integrations.Email;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);

var conexionMySql = builder.Configuration.GetConnectionString("MySql");
if (!string.IsNullOrWhiteSpace(conexionMySql))
{
    builder.Services.AddSingleton(_ => new MySqlDataSourceBuilder(conexionMySql).Build());
}

// Repositorios (Singleton: los datos de prueba viven mientras la API esté corriendo)
builder.Services.AddSingleton<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddSingleton<IProductoRepository, ProductoRepository>();

// Servicios
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITrabajadorService, TrabajadorService>();
builder.Services.AddScoped<IRegistroService, RegistroService>();
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<ImportacionProductosService>();
builder.Services.AddScoped<ITokenService, TokenService>();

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

var app = builder.Build();

if (!string.IsNullOrWhiteSpace(conexionMySql))
{
    var origen = app.Services.GetRequiredService<MySqlDataSource>();
    await using var conexion = await origen.OpenConnectionAsync();
    app.Logger.LogInformation("Conexión con MySQL verificada.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
