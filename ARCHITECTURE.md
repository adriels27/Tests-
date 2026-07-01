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
├── Features/                     # Vertical Slices (Casos de Uso / CQRS / Endpoints)
│   ├── Products/                 # Módulo/Grupo de características
│   │   ├── CreateProduct/        # Slice Vertical del caso de uso
│   │   │   ├── CreateProductCommand.cs    # Comando y Handler (CQRS)
│   │   │   ├── CreateProductValidator.cs  # Validaciones (FluentValidation)
│   │   │   ├── CreateProductResponse.cs   # DTO de respuesta
│   │   │   └── CreateProductEndpoint.cs   # Endpoint de Minimal API (Presentación)
│   │   └── GetProductById/
│   │       ├── GetProductByIdQuery.cs
│   │       ├── GetProductByIdHandler.cs
│   │       └── GetProductByIdEndpoint.cs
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

#### 1. Objeto de Valor (Value Object)
Un objeto de valor es inmutable y se define por sus propiedades, no por una identidad.
*Archivo sugerido:* `Domain/Common/ValueObject.cs`

```csharp
namespace Api.Domain.Common;

public abstract class ValueObject
{
    protected abstract IEnumerable<object> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj == null || obj.GetType() != GetType()) return false;
        var other = (ValueObject)obj;
        return GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Select(x => x != null ? x.GetHashCode() : 0)
            .Aggregate((x, y) => x ^ y);
    }

    public static bool operator ==(ValueObject? left, ValueObject? right)
    {
        if (ReferenceEquals(left, null) ^ ReferenceEquals(right, null)) return false;
        return ReferenceEquals(left, null) || left.Equals(right);
    }

    public static bool operator !=(ValueObject? left, ValueObject? right)
    {
        return !(left == right);
    }
}
```

*Ejemplo concreto:* `Domain/ValueObjects/Email.cs`

```csharp
using Api.Domain.Common;

namespace Api.Domain.ValueObjects;

public class Email : ValueObject
{
    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("El email no puede estar vacío.");
        }
        
        var trimmed = email.Trim().ToLower();
        if (!trimmed.Contains("@"))
        {
            throw new ArgumentException("El email no tiene un formato válido.");
        }

        return new Email(trimmed);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
```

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

*Ejemplo:* `Features/Products/CreateProduct`

#### 1. El Comando y Handler (`CreateProductCommand.cs`)
Combinar el comando y el manejador en el mismo archivo físico ayuda a reducir la navegación entre archivos innecesarios.

```csharp
using Api.Domain.Entities;
using Api.Domain.Repositories;
using MediatR;

namespace Api.Features.Products.CreateProduct;

// Comando (Request de CQRS)
public record CreateProductCommand(string Name, decimal Price, string Description) : IRequest<CreateProductResponse>;

// Manejador (Handler)
public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, CreateProductResponse>
{
    private readonly IProductRepository _productRepository;

    public CreateProductCommandHandler(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<CreateProductResponse> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        // 1. Crear la entidad de dominio
        var product = new Product(request.Name, request.Price, request.Description);

        // 2. Persistir en repositorio
        await _productRepository.AddAsync(product, cancellationToken);

        // 3. Retornar DTO de respuesta
        return new CreateProductResponse(product.Id, product.Name, product.Price);
    }
}
```

#### 2. DTO de Respuesta (`CreateProductResponse.cs`)
```csharp
namespace Api.Features.Products.CreateProduct;

public record CreateProductResponse(Guid Id, string Name, decimal Price);
```

#### 3. Validador (`CreateProductValidator.cs`)
```csharp
using FluentValidation;

namespace Api.Features.Products.CreateProduct;

public class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es requerido.")
            .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("El precio debe ser mayor que cero.");
    }
}
```

#### 4. Endpoint de Minimal API (`CreateProductEndpoint.cs`)
Esta clase mapea la ruta HTTP directamente al mediador de CQRS.

```csharp
using FluentValidation;
using MediatR;

namespace Api.Features.Products.CreateProduct;

public static class CreateProductEndpoint
{
    public static void MapCreateProductEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/products", async (
            CreateProductCommand command, 
            IMediator mediator, 
            IValidator<CreateProductCommand> validator) =>
        {
            // Validar
            var validationResult = await validator.ValidateAsync(command);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            // Ejecutar caso de uso mediante CQRS
            var response = await mediator.Send(command);
            return Results.Created($"/api/products/{response.Id}", response);
        })
        .WithName("CreateProduct")
        .WithOpenApi();
    }
}
```

---

### C. Capa de Infraestructura (Infrastructure)
Contiene la base de datos (EF Core) y los adaptadores concretos.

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

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Carga todas las configuraciones Fluent desde el ensamblado de Infraestructura
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
```

#### 2. Configuración de Entidades (`Infrastructure/Configuration/ProductConfiguration.cs`)
```csharp
using Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Infrastructure.Configuration;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        
        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.Price)
            .HasColumnType("decimal(18,2)");
    }
}
```

---

## 5. Cableado Final (`Program.cs`)

En un solo proyecto de API, todo se registra e inicializa en `Program.cs`. 

```csharp
using Api.Features.Products.CreateProduct;
using Api.Infrastructure.Data;
using Api.Infrastructure.Data.Repositories;
using Api.Domain.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. REGISTRO DE SERVICIOS
// ==========================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Base de Datos (EF Core)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositorios e Infraestructura
builder.Services.AddScoped<IProductRepository, ProductRepository>();

// MediatR (Registra Handlers y Behaviours automáticamente en el ensamblado actual)
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// FluentValidation (Registra todos los validadores automáticamente)
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

var app = builder.Build();

// ==========================================
// 2. CONFIGURACIÓN DEL PIPELINE HTTP
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    
    // Configurar Scalar para documentación interactiva (Ruta: /scalar/v1)
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Mapear los Endpoints de los Vertical Slices
app.MapCreateProductEndpoint(); // Mapea el Endpoint del Feature CreateProduct

app.Run();
```

---

## 6. Proceso para Crear un Nuevo Caso de Uso (Feature)

Cuando un desarrollador necesite agregar una nueva funcionalidad al sistema (ej. "Listar productos"), debe seguir estos pasos en orden:

1. **Definir Dominio (Si aplica):** Si hay nuevas entidades, propiedades o reglas de dominio, agrégalas en `Domain/Entities/` o `Domain/ValueObjects/`.
2. **Crear carpeta de Feature:** Crea la subcarpeta en `Features/Products/GetProducts/`.
3. **Escribir Contrato y Lógica:**
   - Escribe el query o comando (`GetProductsQuery.cs`).
   - Implementa el manejador (CQRS) en el mismo archivo.
   - Crea el DTO de respuesta si el modelo de datos de salida difiere del dominio.
4. **Mapear el Endpoint:**
   - Escribe la clase `GetProductsEndpoint.cs` con el mapeo del Minimal API.
   - Registra el endpoint agregando la línea `app.MapGetProductsEndpoint();` en `Program.cs`.
5. **Validar:** Agrega pruebas y valida el caso de uso localmente.
