# Reglas del Proyecto (Workspace Rules)

Este archivo define las reglas de diseño y estructura de código que deben seguir los asistentes de Inteligencia Artificial al interactuar con este repositorio.

## Estructura Arquitectónica

El proyecto está diseñado bajo una arquitectura de **Clean Architecture de un solo proyecto** utilizando **CQRS y Vertical Slices**.

### 1. Estructura de Capas Lógicas
Toda la lógica del negocio se encuentra dentro del proyecto único `Api` bajo tres directorios:
- **`Domain/`:** Reglas puras del negocio. Entidades (`Domain/Entities`), Objetos de valor de Vogen (`Domain/ValueObjects`), interfaces de repositorio (`Domain/Repositories`). No debe tener referencias a bases de datos ni dependencias externas.
- **`Application/`:** Contiene la interfaz `IApplicationDbContext` y los casos de uso (CQRS) agrupados por entidad (ej. `Application/Usuarios/RegistrarUsuarios/`). Cada feature de caso de uso se organiza en un solo archivo físico autocontenido que contiene el Controlador, Comando/Query, Handler, DTO de respuesta y Validador.
- **`Infrastructure/`:** Detalles técnicos. Incluye el DbContext (`IApplicationDbContext`), configuraciones Fluent de EF Core, migraciones y adaptadores.

### 2. Normas de Desarrollo
- **Controladores por Feature:** Los endpoints de API se exponen mediante controladores (`[ApiController]`) definidos dentro del mismo archivo de la feature. No usar mapeos de Minimal API en `Program.cs`.
- **CQRS:** Usar `MediatR` para enrutar los comandos y queries desde los controladores hacia los handlers.
- **Validación:** Implementar `FluentValidation` en cada comando de escritura y registrar las validaciones mediante el escaneo de ensamblados.
- **Formato de DTOs:** Preservar la inmutabilidad de los DTOs de entrada y salida usando registros C# (`record`).
- **Código Autodescriptivo (Sin Comentarios):** Prohibido utilizar cualquier tipo de comentarios explicativos (`//` o `/* */`) en el código de producción. El código debe diseñarse y nombrarse de forma semántica para explicarse por sí mismo. Toda aclaración conceptual debe documentarse exclusivamente en `ARCHITECTURE.md`.
- **Control de dependencias:** Bajo ninguna circunstancia un archivo en la capa de `Domain` debe importar namespaces de `Application` o `Infrastructure`.
