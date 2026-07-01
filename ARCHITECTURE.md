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
- **Application:** Depende de **Domain** y de **Infrastructure** (para acceder al DbContext). Contiene los casos de uso (CQRS) y los puntos de entrada HTTP (Controladores) organizados en vertical slices.
- **Infrastructure:** Depende de **Domain**. Contiene la base de datos (EF Core) y adaptadores externos.

### Código Autodescriptivo (Sin Comentarios)
- **Prohibición de comentarios en el código de producción:** No se debe incluir ningún comentario explicativo en el código fuente (`//` o `/* */`). Las variables, métodos, clases y estructuras deben nombrarse de manera semántica para que el código sea autodescriptivo. Cualquier aclaración o documentación del diseño del sistema debe residir en este documento (`ARCHITECTURE.md`) y no dispersarse en el código fuente.

---

## 2. Estructura de Directorios

El proyecto `Api` se organiza de la siguiente manera:

```text
Api/
│
├── Domain/                       # Núcleo del Negocio (Independiente)
│   ├── Common/                   # Clases base compartidas del dominio (Entity, ValueObject)
│   ├── Entities/                 # Entidades del dominio (ej. Usuario)
│   ├── ValueObjects/             # Objetos de valor de Vogen (ej. Email)
│   ├── Events/                   # Eventos de dominio
│   ├── Exceptions/               # Excepciones de negocio
│   └── Repositories/             # Interfaces de Repositorios (ej. IUserRepository)
│
├── Application/                  # Casos de Uso / CQRS / Vertical Slices / Controladores
│   ├── Common/                   # Elementos compartidos de la aplicación
│   │   └── Behaviors/            # MediatR Pipeline Behaviors (Logging, Performance)
│   └── Usuarios/                 # Módulo de usuarios
│       ├── RegistrarUsuarios/    # Slice Vertical para registrar usuarios
│       │   └── RegistrarUsuariosCommand.cs # TODO EN UNO (Controller, Command, Handler, DTO, Validador)
│       ├── ObtenerUsuarios/
│       │   └── ObtenerUsuariosQuery.cs     # TODO EN UNO (Controller, Query, Handler, DTO, Validador)
│       ├── ObtenerUsuarioPorId/
│       │   └── ObtenerUsuarioPorIdQuery.cs # TODO EN UNO (Controller, Query, Handler, DTO, Validador)
│       ├── ActualizarUsuario/
│       │   └── ActualizarUsuarioCommand.cs # TODO EN UNO (Controller, Command, Handler, Validador)
│       └── EliminarUsuario/
│           └── EliminarUsuarioCommand.cs   # TODO EN UNO (Controller, Command, Handler, Validador)
│
├── Infrastructure/               # Implementación técnica y de datos
│   ├── Data/                     # Acceso a base de datos (EF Core)
│   │   ├── AppDbContext.cs       # Contexto de base de datos concreto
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

### B. Capa de Aplicación y Presentación (Application - CQRS / Vertical Slice / Controllers)
Cada caso de uso es independiente. Agrupamos el controlador de API, comando/query, validador y handler dentro de la misma carpeta y en un solo archivo físico para maximizar la cohesión.

*Ejemplo 1:* `Application/Usuarios/RegistrarUsuarios` (Registrar un Usuario)

#### 1. El Slice Consolidado (`RegistrarUsuariosCommand.cs`)
```csharp
using Api.Domain.Entities;
using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Application.Usuarios.RegistrarUsuarios;

[ApiController]
[Route("api/usuarios")]
public class RegistrarUsuariosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<RegistrarUsuariosCommand> _validator;

    public RegistrarUsuariosController(IMediator mediator, IValidator<RegistrarUsuariosCommand> validator)
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpPost]
    public async Task<ActionResult<RegistrarUsuariosResponse>> RegistrarUsuario([FromBody] RegistrarUsuariosCommand command, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var response = await _mediator.Send(command, cancellationToken);
        return CreatedAtAction(nameof(RegistrarUsuario), new { id = response.Id }, response);
    }
}

public record RegistrarUsuariosCommand(string Nombre, string Apellido, string Email) : IRequest<RegistrarUsuariosResponse>;

public class RegistrarUsuariosCommandHandler : IRequestHandler<RegistrarUsuariosCommand, RegistrarUsuariosResponse>
{
    private readonly AppDbContext _context;

    public RegistrarUsuariosCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<RegistrarUsuariosResponse> Handle(RegistrarUsuariosCommand request, CancellationToken cancellationToken)
    {
        var email = Email.From(request.Email);
        var usuario = new Usuario(request.Nombre, request.Apellido, email);

        await _context.Usuarios.AddAsync(usuario, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new RegistrarUsuariosResponse(usuario.Id, usuario.Nombre, usuario.Apellido, usuario.Email.Value);
    }
}

public record RegistrarUsuariosResponse(Guid Id, string Nombre, string Apellido, string Email);

public class RegistrarUsuariosValidator : AbstractValidator<RegistrarUsuariosCommand>
{
    public RegistrarUsuariosValidator()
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

*Ejemplo 2:* `Application/Usuarios/ObtenerUsuarios` (Listar Usuarios y ver Seeds con Paginación y Validación)

#### 2. El Slice Consolidado (`ObtenerUsuariosQuery.cs`)
```csharp
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ObtenerUsuarios;

[ApiController]
[Route("api/usuarios")]
public class ObtenerUsuariosController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ObtenerUsuariosQuery> _validator;

    public ObtenerUsuariosController(IMediator mediator, IValidator<ObtenerUsuariosQuery> _validator)
    {
        _mediator = mediator;
        this._validator = _validator;
    }

    [HttpGet]
    public async Task<ActionResult<ObtenerUsuariosResponse>> ObtenerUsuarios([FromQuery] ObtenerUsuariosQuery query, CancellationToken cancellationToken)
    {
        var queryToValidate = query ?? new ObtenerUsuariosQuery();
        
        var validationResult = await _validator.ValidateAsync(queryToValidate, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(queryToValidate, cancellationToken);
        return Ok(result);
    }
}

public record ObtenerUsuariosQuery(int PageNumber = 1, int PageSize = 10) : IRequest<ObtenerUsuariosResponse>;

public class ObtenerUsuariosQueryHandler : IRequestHandler<ObtenerUsuariosQuery, ObtenerUsuariosResponse>
{
    private readonly AppDbContext _context;

    public ObtenerUsuariosQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ObtenerUsuariosResponse> Handle(ObtenerUsuariosQuery request, CancellationToken cancellationToken)
    {
        var totalCount = await _context.Usuarios.CountAsync(cancellationToken);

        var items = await _context.Usuarios
            .OrderByDescending(u => u.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UsuarioDto(
                u.Id,
                u.Nombre,
                u.Apellido,
                u.Email.Value,
                u.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        return new ObtenerUsuariosResponse(items, request.PageNumber, request.PageSize, totalCount);
    }
}

public record ObtenerUsuariosResponse(List<UsuarioDto> Items, int PageNumber, int PageSize, int TotalCount);

public record UsuarioDto(Guid Id, string Nombre, string Apellido, string Email, DateTime CreatedAt);

public class ObtenerUsuariosValidator : AbstractValidator<ObtenerUsuariosQuery>
{
    public ObtenerUsuariosValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("El número de página debe ser mayor o igual a 1.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("El tamaño de página debe ser mayor o igual a 1.")
            .LessThanOrEqualTo(100).WithMessage("El tamaño de página no puede exceder 100 registros.");
    }
}
```

*Ejemplo 3:* `Application/Usuarios/ObtenerUsuarioPorId` (Obtener Usuario por ID con Validación y 404)

#### 3. El Slice Consolidado (`ObtenerUsuarioPorIdQuery.cs`)
```csharp
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ObtenerUsuarioPorId;

[ApiController]
[Route("api/usuarios")]
public class ObtenerUsuarioPorIdController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ObtenerUsuarioPorIdQuery> _validator;

    public ObtenerUsuarioPorIdController(IMediator mediator, IValidator<ObtenerUsuarioPorIdQuery> validator)
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ObtenerUsuarioPorIdResponse>> ObtenerUsuarioPorId([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var query = new ObtenerUsuarioPorIdQuery(id);
        var validationResult = await _validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(query, cancellationToken);
        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}

public record ObtenerUsuarioPorIdQuery(Guid Id) : IRequest<ObtenerUsuarioPorIdResponse?>;

public class ObtenerUsuarioPorIdQueryHandler : IRequestHandler<ObtenerUsuarioPorIdQuery, ObtenerUsuarioPorIdResponse?>
{
    private readonly AppDbContext _context;

    public ObtenerUsuarioPorIdQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ObtenerUsuarioPorIdResponse?> Handle(ObtenerUsuarioPorIdQuery request, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

        if (usuario == null)
        {
            return null;
        }

        return new ObtenerUsuarioPorIdResponse(
            usuario.Id,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Email.Value,
            usuario.CreatedAt
        );
    }
}

public record ObtenerUsuarioPorIdResponse(Guid Id, string Nombre, string Apellido, string Email, DateTime CreatedAt);

public class ObtenerUsuarioPorIdValidator : AbstractValidator<ObtenerUsuarioPorIdQuery>
{
    public ObtenerUsuarioPorIdValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador de usuario es requerido.");
    }
}
```

*Ejemplo 4:* `Application/Usuarios/ActualizarUsuario` (Actualizar datos de Usuario con Validación)

#### 4. El Slice Consolidado (`ActualizarUsuarioCommand.cs`)
```csharp
using Api.Domain.ValueObjects;
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.ActualizarUsuario;

[ApiController]
[Route("api/usuarios")]
public class ActualizarUsuarioController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<ActualizarUsuarioCommand> _validator;

    public ActualizarUsuarioController(IMediator mediator, IValidator<ActualizarUsuarioCommand> validator)
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> ActualizarUsuario([FromRoute] Guid id, [FromBody] ActualizarUsuarioCommand command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest(new { Error = "El identificador del cuerpo no coincide con el de la ruta." });
        }

        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(command, cancellationToken);
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}

public record ActualizarUsuarioCommand(Guid Id, string Nombre, string Apellido, string Email) : IRequest<bool>;

public class ActualizarUsuarioCommandHandler : IRequestHandler<ActualizarUsuarioCommand, bool>
{
    private readonly AppDbContext _context;

    public ActualizarUsuarioCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(ActualizarUsuarioCommand request, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

        if (usuario == null)
        {
            return false;
        }

        var email = Email.From(request.Email);
        usuario.UpdateProfile(request.Nombre, request.Apellido, email);

        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public class ActualizarUsuarioValidator : AbstractValidator<ActualizarUsuarioCommand>
{
    public ActualizarUsuarioValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador de usuario es requerido.");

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

*Ejemplo 5:* `Application/Usuarios/EliminarUsuario` (Soft Delete de Usuario con Filtro Global de EF)

#### 5. El Slice Consolidado (`EliminarUsuarioCommand.cs`)
```csharp
using Api.Infrastructure.Data;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Application.Usuarios.EliminarUsuario;

[ApiController]
[Route("api/usuarios")]
public class EliminarUsuarioController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<EliminarUsuarioCommand> _validator;

    public EliminarUsuarioController(IMediator mediator, IValidator<EliminarUsuarioCommand> validator)
    {
        _mediator = mediator;
        _validator = validator;
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> EliminarUsuario([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var command = new EliminarUsuarioCommand(id);
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.ToDictionary());
        }

        var result = await _mediator.Send(command, cancellationToken);
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }
}

public record EliminarUsuarioCommand(Guid Id) : IRequest<bool>;

public class EliminarUsuarioCommandHandler : IRequestHandler<EliminarUsuarioCommand, bool>
{
    private readonly AppDbContext _context;

    public EliminarUsuarioCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(EliminarUsuarioCommand request, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

        if (usuario == null)
        {
            return false;
        }

        usuario.Delete();

        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public class EliminarUsuarioValidator : AbstractValidator<EliminarUsuarioCommand>
{
    public EliminarUsuarioValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("El identificador de usuario es requerido.");
    }
}
```

#### 6. Pipeline Behaviors de MediatR (Aspectos Transversales)

Para centralizar e interceptar de forma transversal todos los flujos de comandos y consultas, registramos behaviors en el pipeline de MediatR en **[Program.cs](file:///C:/Users/Marcelo/Desktop/TestingFuncional/Api/Program.cs)**:

##### A. LoggingBehavior (`Application/Common/Behaviors/LoggingBehavior.cs`)
Intercepta todas las peticiones escribiendo logs estructurados al inicio y fin de la ejecución de cada handler.

##### B. PerformanceBehavior (`Application/Common/Behaviors/PerformanceBehavior.cs`)
Inicia un cronómetro (`Stopwatch`) al recibir el comando/query y, si la ejecución supera un umbral de **500 milisegundos**, emite un log de advertencia (`LogWarning`) indicando la lentitud junto con el payload de la solicitud.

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
2. **Crear carpeta del Feature:** Crea la subcarpeta en `Application/Usuarios/GetUserById/`.
3. **Escribir todo el Vertical Slice en un único archivo:**
   - Crea un archivo con el nombre de la acción, por ejemplo: `GetUserByIdQuery.cs`.
   - Implementa dentro de este archivo:
     - El **Controlador** (`[ApiController]`) que expone la ruta HTTP.
     - El **Query o Comando** (`IRequest<T>`).
     - El **Manejador** (Handler) que procesa la lógica del caso de uso.
     - Los **DTOs de Entrada/Salida** para las solicitudes y respuestas.
     - Las **Validaciones** utilizando `FluentValidation`.
4. **Validar:** Al utilizar `builder.Services.AddControllers()`, `AddMediatR` y `AddValidatorsFromAssembly` escaneando el ensamblado, el caso de uso se detecta automáticamente al iniciar el proyecto. No necesitas hacer cableados manuales en `Program.cs`.

---

## 7. Estructura de Pruebas Funcionales

Para validar los vertical slices de extremo a extremo e interactuando con la base de datos real, disponemos del proyecto de pruebas **`Api.FunctionalTests`** estructurado de la siguiente forma:

### Componentes de Pruebas

1. **`Api.Tests.AppHost` (AppHost de Pruebas)**
   - Un proyecto de Aspire separado que levanta el contenedor de base de datos SQL Server (`bdtestserver` con base de datos `bdtest`), aislando las pruebas de la ejecución de desarrollo principal.
2. **`Setup/Testing.cs` (Inicializador Global de Pruebas)**
   - Configura el suite de pruebas en NUnit usando `[SetUpFixture]`.
   - Levanta el AppHost de pruebas en memoria (`DistributedApplicationTestingBuilder`), extrae la cadena de conexión e inyecta dinámicamente el parámetro `ConnectionStrings:bd` a la factoría HTTP.
   - Configura **`Respawn`** con bucles de tolerancia a fallos transitorios para limpiar las tablas (la migración inicial se realiza de manera delegada y automática a través de `DbInitializer` al inicializar el host de la API).
   - Proporciona métodos auxiliares para peticiones HTTP (`HttpClient`) y despacho de MediatR (`SendAsync`).
3. **`Setup/TestBase.cs` (Clase Base de Pruebas)**
   - Realiza la limpieza con `Respawn` antes de cada prueba individual.
4. **`Factories/UsuarioTestDataFactory.cs` (Fábrica de Datos Fake)**
   - Utiliza **`Bogus`** para aislar y encapsular la generación de datos de prueba aleatorios (comandos, consultas) de la lógica del test en sí.
5. **Pruebas de Feature (CQRS Separados)**
   - Localizadas en `Api.FunctionalTests/Usuarios/Commands/` y `Api.FunctionalTests/Usuarios/Queries/` respetando la arquitectura CQRS. Utilizan fluent assertions con **`Shouldly`** para validar los resultados.

### Ejemplo de Prueba Funcional (con Shouldly y Bogus Factories)
```csharp
public class RegistrarUsuariosTests : TestBase
{
    [Test]
    public async Task ShouldRegisterUserThroughMvcHttp()
    {
        var client = Testing.CreateHttpClient();
        var command = UsuarioTestDataFactory.CreateRegistrarCommand();

        var httpResponse = await client.PostAsJsonAsync("/api/usuarios", command);

        httpResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var response = await httpResponse.Content.ReadFromJsonAsync<RegistrarUsuariosResponse>();
        response.ShouldNotBeNull();
        response.Nombre.ShouldBe(command.Nombre);
    }

    [Test]
    public async Task ShouldRegisterUserThroughMediator()
    {
        var command = UsuarioTestDataFactory.CreateRegistrarCommand();
        var response = await Testing.SendAsync(command);

        response.Id.ShouldNotBe(Guid.Empty);
    }
}
```
