# Reglas del Proyecto (Workspace Rules)

Este archivo define las reglas de diseño y estructura de código que deben seguir los asistentes de Inteligencia Artificial al interactuar con este repositorio.

## Estructura Arquitectónica

El proyecto está diseñado bajo una arquitectura de **Clean Architecture de un solo proyecto** utilizando **CQRS y Vertical Slices**.

### 1. Estructura de Capas Lógicas
Toda la lógica del negocio se encuentra dentro del proyecto único `Api` bajo tres directorios:
- **`Domain/`:** Reglas puras del negocio. Entidades (`Domain/Entities`), Objetos de valor (`Domain/ValueObjects`), interfaces de repositorio (`Domain/Repositories`). No debe tener referencias a bases de datos ni dependencias de infraestructura.
- **`Features/`:** Casos de uso divididos en slices verticales. Cada feature tiene su propio subdirectorio (ej. `Features/Products/CreateProduct/`). Debe agrupar en el mismo directorio el comando/query, el handler (CQRS), el validador y el endpoint de Minimal API correspondiente.
- **`Infrastructure/`:** Detalles técnicos. Incluye la configuración de EF Core, implementaciones de repositorios y adaptadores de servicios externos.

### 2. Normas de Desarrollo
- **CQRS:** Usar `MediatR` para enrutar los comandos y queries desde los endpoints hacia los handlers.
- **Validación:** Implementar `FluentValidation` en cada comando de escritura y registrar las validaciones mediante el escaneo de ensamblados.
- **Control de dependencias:** Bajo ninguna circunstancia un archivo en la capa de `Domain` debe importar namespaces de `Features` o `Infrastructure`.
- **Endpoints de Minimal API:** Deben definirse directamente dentro de cada feature y registrarse en `Program.cs`. Evitar controladores MVC tradicionales para nuevas características de negocio.
- **Formato:** Preservar la inmutabilidad de los DTOs usando registros C# (`record`).
