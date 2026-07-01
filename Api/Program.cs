using Api.Application;
using Api.Domain.Repositories;
using Api.Infrastructure.Data;
using Api.Infrastructure.Data.Repositories;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

// ========================================================
// 1. REGISTRO DE SERVICIOS
// ========================================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Registrar DbContext mediante Integración de .NET Aspire
builder.AddSqlServerDbContext<AppDbContext>("bd");
builder.Services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<AppDbContext>());

// Registrar Repositorios e Infraestructura
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Registrar MediatR (cqrs handlers y behaviours)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// Registrar FluentValidation (validadores del ensamblado)
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

var app = builder.Build();

// ========================================================
// 2. CONFIGURACIÓN DEL PIPELINE HTTP Y SEEDS DE BASE DE DATOS
// ========================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Inicialización de Base de Datos y Semillas con Bogus
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        await DbInitializer.InitializeAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocurrió un error inesperado al migrar y sembrar la base de datos.");
    }
}

app.Run();
