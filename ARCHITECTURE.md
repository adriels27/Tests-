# Clean Architecture con Proyecto API Único y Vertical Slices (CQRS)
Este documento define las directrices arquitectónicas, la estructura de archivos y los estándares de codificación para el desarrollo del proyecto API de forma limpia, mantenible y eficiente.

---

## 1. Filosofía de la Arquitectura

Para este proyecto adoptamos **Clean Architecture** implementado a través de **Vertical Slices (Rebanadas Verticales)** en un **único proyecto de ASP.NET Core**. 

### ¿Por qué un solo proyecto?
1. **Menor Complejidad de Solución:** Evitamos el exceso de proyectos `.csproj` que incrementan el tiempo de compilación y dificultan la refactorización inicial.
2. **Cohesión:** En lugar de dividir el código por aspectos técnicos (capas físicas), lo dividimos por **características de negocio (features)**.
3. **Facilidad de Despliegue:** Todo el ciclo de compilación y ejecución se centraliza en un único entregable.

### Regla de Dependencia de Clean Architecture (Lógica)
Aunque todo reside en el mismo proyecto físico, las carpetas actúan como fronteras lógicas con la siguiente dirección de dependencia estricta:

```
[ Features (Endpoints / Use Cases) ] ──> [ Domain (Core Logic) ]
                 │                                 ▲
                 ▼                                 │
[ Infrastructure (Database / External Services) ] ─┘
```
- **Domain:** No depende de nada. Contiene lógica pura de negocio.
- **Features (Application/Presentation):** Depende de **Domain**. Contiene los casos de uso (CQRS) y los puntos de entrada HTTP (Endpoints). Se comunica con la infraestructura únicamente a través de interfaces (abstracciones).
- **Infrastructure:** Depende de **Domain** y **Features** (para implementar sus interfaces y contratos). Contiene la base de datos (EF Core) y adaptadores externos.

---

## 2. Estructura de Directorios

El proyecto `Api` se organiza de la siguiente manera:

```text
Api/
│
├── Domain/                       # Núcleo del Negocio (Independiente)
│   ├── Common/                   # Clases base compartidas del dominio (Entity, ValueObject)
│   ├── Entities/                 # Entidades del dominio (ej. User, Product)
│   ├── ValueObjects/             # Objetos de valor inmutables (ej. Email, Price)
│   ├── Events/                   # Eventos de dominio (ej. UserCreatedEvent)
│   ├── Exceptions/               # Excepciones de negocio
│   └── Repositories/             # Interfaces de Repositorios (ej. IUserRepository)
│
├── Features/                     # Vertical Slices (Casos de Uso / CQRS / Controladores)
│   ├── Users/                    # Módulo/Grupo de características
│   │   ├── CreateUser/           # Slice Vertical para crear usuario
│   │   │   └── CreateUserCommand.cs # TODO EN UNO (Controller, Command, Handler, DTO, Validador)
│   │   └── GetUsers/
│   │       └── GetUsersQuery.cs     # TODO EN UNO (Controller, Query, Handler, DTO)
│
├── Infrastructure/               # Implementación técnica y de datos
│   ├── Data/                     # Acceso a base de datos (EF Core)
│   │   ├── AppDbContext.cs       # Contexto de base de datos
│   │   ├── Migrations/           # Migraciones de EF Core
│   │   └── Repositories/         # Implementaciones concretas de interfaces de dominio
│   ├── Services/                 # Adaptadores de servicios externos (Email, Storage, etc.)
│   └── Configuration/            # Configuraciones fluent de EF Core (Mapeo de base de datos)
│
├── Program.cs                    # Configuración e inicio de la aplicación
└── appsettings.json              # Configuración de entorno
```

---

## 3. Paquetes NuGet Recomendados

Para dar soporte a esta arquitectura, instala los siguientes paquetes en el proyecto `Api`:

```bash
# CQRS e Inyección de Dependencias
dotnet add package MediatR

# Validación
dotnet add package FluentValidation.DependencyInjectionExtensions

# Acceso a Datos (EF Core) - SQL Server como ejemplo
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Design

# UI de Documentación Interactiva (Scalar - Moderno para .NET 10)
dotnet add package Scalar.AspNetCore
```

---

## 4. Ejemplos de Implementación de Capas

### A. Capa de Dominio (Domain)
El Dominio no debe tener referencias a bases de datos ni frameworks externos (excepto abstracciones de lenguaje).

#### 1. Objeto de Valor (Value Object) con Vogen
Para evitar escribir código repetitivo (boiler-plate) de igualdad estructural y constructores privados, utilizamos la librería de generación de código **Vogen**. Los objetos de valor se declaran como estructuras parciales (`partial struct`) con el atributo `[ValueObject]`.

*Ejemplo concreto:* `Domain/ValueObjects/Email.cs`

```csharp
using Vogen;

namespace Api.Domain.ValueObjects;

[ValueObject(typeof(string))]
public partial struct Email
{
    private static Validation Validate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Validation.Invalid("El email no puede estar vacío.");
        }

        var trimmed = value.Trim();
        if (!trimmed.Contains("@"))
        {
            return Validation.Invalid("El email no tiene un formato válido.");
        }

        return Validation.Ok;
    }
}
```

*Nota de uso:* Vogen genera automáticamente el método estático de fábrica `Email.From(string)` que valida el valor e inicializa la estructura de forma segura, arrojando una excepción de validación si el formato no es válido.

#### 2. Entidad Base (Entity)
*Archivo sugerido:* `Domain/Common/Entity.cs`

```csharp
namespace Api.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
}
```

#### 3. Entidad de Dominio Real (`Domain/Entities/Usuario.cs`)
```csharp
using Api.Domain.Common;
using Api.Domain.ValueObjects;

namespace Api.Domain.Entities;

public class Usuario : Entity
{
    public string Nombre { get; private set; }
    public string Apellido { get; private set; }
    public Email Email { get; private set; }

    // Constructor requerido para Entity Framework Core / Deserialización
    #pragma warning disable CS8618
    private Usuario() { }
    #pragma warning restore CS8618

    public Usuario(string nombre, string apellido, Email email)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));
        
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(apellido));

        Nombre = nombre;
        Apellido = apellido;
        Email = email ?? throw new ArgumentNullException(nameof(email));
    }

    public void UpdateProfile(string nombre, string apellido, Email email)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));
        
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido no puede estar vacío.", nameof(apellido));

        Nombre = nombre;
        Apellido = apellido;
        Email = email ?? throw new ArgumentNullException(nameof(email));
    }
}
```

---

### B. Capa de Aplicación y Presentación (Features - CQRS / Vertical Slice)
Cada caso de uso es independiente. Agrupamos el endpoint, comando/query, validador y handler dentro de la misma carpeta del Feature.

*Ejemplo 1:* `Features/Users/CreateUser` (Registrar un Usuario)

#### 1. El Comando y Handler (`CreateUserCommand.cs`)
```csharp
using Api.Domain.Entities;
using Api.Domain.Repositories;
using Api.Domain.ValueObjects;
using MediatR;

namespace Api.Features.Users.CreateUser;

public record CreateUserCommand(string Nombre, string Apellido, string Email) : IRequest<CreateUserResponse>;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResponse>
{
    private readonly IUserRepository _userRepository;

    public CreateUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<CreateUserResponse> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = Email.From(request.Email);
        var usuario = new Usuario(request.Nombre, request.Apellido, email);

        await _userRepository.AddAsync(usuario, cancellationToken);

        return new CreateUserResponse(usuario.Id, usuario.Nombre, usuario.Apellido, usuario.Email.Value);
    }
}
```

#### 2. Validador (`CreateUserValidator.cs`)
```csharp
using FluentValidation;

namespace Api.Features.Users.CreateUser;

public class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es requerido.")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(x => x.Apellido)
            .NotEmpty().WithMessage("El apellido es requerido.")
            .MaximumLength(100).WithMessage("El apellido no puede superar los 100 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es requerido.")
            .Must(email => email.Contains("@")).WithMessage("El email no tiene un formato válido.");
    }
}
```

#### 3. Endpoint de Minimal API (`CreateUserEndpoint.cs`)
```csharp
using FluentValidation;
using MediatR;

namespace Api.Features.Users.CreateUser;

public static class CreateUserEndpoint
{
    public static void MapCreateUserEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/users", async (
            CreateUserCommand command,
            IMediator mediator,
            IValidator<CreateUserCommand> validator,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var response = await mediator.Send(command, cancellationToken);
            return Results.Created($"/api/users/{response.Id}", response);
        })
        .WithName("CreateUser");
    }
}
```

*Ejemplo 2:* `Features/Users/GetUsers` (Listar Usuarios y ver Seeds)

#### 4. Query y Handler (`GetUsersQuery.cs`)
```csharp
using Api.Domain.Repositories;
using MediatR;

namespace Api.Features.Users.GetUsers;

public record GetUsersQuery : IRequest<List<UserResponse>>;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserResponse>>
{
    private readonly IUserRepository _userRepository;

    public GetUsersQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<List<UserResponse>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        
        return users.Select(u => new UserResponse(
            u.Id,
            u.Nombre,
            u.Apellido,
            u.Email.Value,
            u.CreatedAt
        )).ToList();
    }
}
```

---

### C. Capa de Infraestructura (Infrastructure)
Contiene la base de datos (EF Core), los adaptadores y los mecanismos de persistencia.

#### 1. DbContext (`Infrastructure/Data/AppDbContext.cs`)
```csharp
using Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Api.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
```

#### 2. Mapeo de Objeto de Valor (`Infrastructure/Configuration/UsuarioConfiguration.cs`)
```csharp
using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Infrastructure.Configuration;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Apellido).IsRequired().HasMaxLength(100);

        // Convertidor para mapear el Value Object Email de Vogen
        builder.Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => Email.From(value)
            )
            .IsRequired()
            .HasMaxLength(255);

        builder.HasIndex(u => u.Email).IsUnique();
    }
}
```

#### 3. Generación de Seeds con Bogus (`Infrastructure/Data/DbInitializer.cs`)
```csharp
using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Bogus;
using Microsoft.EntityFrameworkCore;

namespace Api.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        await context.Database.MigrateAsync();

        if (await context.Usuarios.AnyAsync()) return;

        var userFaker = new Faker<Usuario>("es")
            .CustomInstantiator(f =>
            {
                var nombre = f.Name.FirstName();
                var apellido = f.Name.LastName();
                var emailVal = f.Internet.Email(nombre, apellido);
                
                Email email;
                try { email = Email.From(emailVal); }
                catch { email = Email.From($"{nombre.ToLower()}.{apellido.ToLower()}@example.com"); }

                return new Usuario(nombre, apellido, email);
            });

        var seededUsers = userFaker.Generate(15);
        await context.Usuarios.AddRangeAsync(seededUsers);
        await context.SaveChangesAsync();
    }
}
```

---

## 5. Cableado Final e Integración con .NET Aspire (`Program.cs`)

La conexión a la base de datos se orquesta con **.NET Aspire 13+**. El host distribuye el contenedor SQL Server `"bd"` y en la API registramos el DbContext apuntando al mismo identificador. Los controladores se descubren automáticamente gracias a `builder.Services.AddControllers()`.

```csharp
using Api.Domain.Repositories;
using Api.Infrastructure.Data;
using Api.Infrastructure.Data.Repositories;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. REGISTRO DE SERVICIOS
// ==========================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Integración nativa de EF Core con el Host de .NET Aspire
builder.AddSqlServerDbContext<AppDbContext>("bd");

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

var app = builder.Build();

// ==========================================
// 2. CONFIGURACIÓN DEL PIPELINE Y SEMILLAS
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers(); // Habilita el ruteo hacia los Controladores dentro de cada feature

// Migración y ejecución de Bogus Seeding en el arranque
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
        logger.LogError(ex, "Error al migrar y sembrar la base de datos.");
    }
}

app.Run();
```

---

## 6. Proceso para Crear un Nuevo Caso de Uso (Feature)

Cuando necesites agregar una nueva funcionalidad al sistema (ej. "Obtener Usuario por Id"), sigue estos pasos:

1. **Definir Dominio (Si aplica):** Agrega nuevas entidades, propiedades o reglas en `Domain/Entities/` o `Domain/ValueObjects/`.
2. **Crear carpeta del Feature:** Crea la subcarpeta en `Features/Users/GetUserById/`.
3. **Escribir todo el Vertical Slice en un único archivo:**
   - Crea un archivo con el nombre de la acción, por ejemplo: `GetUserByIdQuery.cs`.
   - Implementa dentro de este archivo:
     - El **Controlador** (`[ApiController]`) que expone la ruta HTTP.
     - El **Query o Comando** (`IRequest<T>`).
     - El **Manejador** (Handler) que procesa la lógica del caso de uso.
     - Los **DTOs de Entrada/Salida** para las solicitudes y respuestas.
     - Las **Validaciones** utilizando `FluentValidation`.
4. **Validar:** Al utilizar `builder.Services.AddControllers()`, `AddMediatR` y `AddValidatorsFromAssembly` escaneando el ensamblado, el caso de uso se detecta automáticamente al iniciar el proyecto. No necesitas hacer cableados manuales en `Program.cs`.
