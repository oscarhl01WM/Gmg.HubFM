# Arquitectura del Hub

## Soluciones

El repositorio aloja dos aplicaciones independientes: `frontend/` (Next.js) y `backend/Hub.sln` (.NET 10). Cada lado tiene su gestor de dependencias y comandos. El frontend consume la API por HTTP y no referencia proyectos o modelos internos del backend.

La configuración de herramientas vive junto a la solución que la usa: `backend/global.json`, `backend/NuGet.Config` y `backend/Directory*.props` para .NET; `frontend/.node-version` y `frontend/.editorconfig` para el frontend. Ejecutar comandos dentro de `backend/` o `frontend/` hace que las herramientas detecten la configuración de esa solución. En la raíz se mantienen únicamente reglas aplicables a todo el repositorio, como `.gitignore` y `.gitattributes`.

## Backend

```text
Hub.Api → Hub.Business → Hub.Models
   └────→ Hub.Repositories → Hub.Business / Hub.Models
```

- **Api**: controladores, OpenAPI y composición del host. `Program.cs` registra directamente servicios y repositorios.
- **Business**: servicios, casos de uso, lógica de negocio, DTOs y contratos de repositorio.
- **Repositories**: implementaciones de repositorios y acceso a datos con Entity Framework Core. Este proyecto implementa los contratos definidos en Business.
- **Models**: modelos y entidades utilizados por el Hub, sin dependencias hacia las demás capas.

El cascarón contiene el host y una respuesta de salud sin detalles internos. Entity Framework Core está definido como tecnología de acceso a datos, pero todavía no hay proveedor configurado, conexión, `DbContext` ni esquema definitivo. No crear migraciones contra el modelo provisional; configurar la persistencia cuando se aprueben el proveedor y el modelo.

La restauración de `Gmg.Common.Core` 1.1.6 reportó dependencias transitivas antiguas con avisos de vulnerabilidad. `backend/Directory.Packages.props` fija versiones de reemplazo con parches de seguridad para esas transitivas y para OpenAPI. NuGet Audit debe seguir activo; si vuelve a informar vulnerabilidades, coordinar actualización o mitigación con TI antes de producción.

La auditoría npm actual reporta 18 hallazgos moderados en dependencias de desarrollo, asociados al árbol de Jest (`glob`/`minimatch`). El arreglo automático requiere forzar una versión de Jest que no coincide con `jest-environment-jsdom`; no se fuerza esa actualización. Mantener el hallazgo visible y revisar versiones compatibles antes de usar datos o recursos sensibles en el entorno de desarrollo.

## Frontend

`src/app` contiene el App Router, layouts y páginas organizadas por ruta. El frontend no usa `src/features`; `src/shared` se reserva para UI, configuración y funciones HTTP realmente comunes. `src/styles/tokens.css` es una copia de `docs/insumos/sistema-visual-hub/tokens-hub.css` para que Next.js pueda compilarla dentro de la raíz del frontend; sincronizar ambos archivos cuando cambien los tokens. No importar `prototipo-v3-original.css` como hoja global.

Los tipos del frontend describen el contrato HTTP. No se acoplan a entidades del backend. Las solicitudes futuras deben centralizar la configuración de URL y tratar sesión/errores en el límite HTTP acordado por funcionalidad.

## Decisiones confirmadas y diferidas

- Confirmados: React/Next.js, .NET 10, arquitectura backend Api/Business/Repositories/Models, Entity Framework Core para el acceso a datos, acceso propio por correo institucional y contraseña, `Gmg.Common.Core` 1.1.6 compatible con .NET 10.
- Para una etapa posterior: Application Insights, Docker y despliegue.
- Pendientes: proveedor, conexión y esquema de persistencia, decisiones de negocio anotadas en los insumos, configuración de recuperación de contraseña, integración real con HubSpot y tratamiento de datos para cualquier uso de IA.

## Contratos y trabajo paralelo

Cada funcionalidad define su contrato HTTP, autorización por acción/registro, errores y cambios de datos en su plan antes de separar tareas frontend/backend. Las carpetas de especificación `specs/<id>-<nombre>/` no obligan a organizar el código frontend por features. Los contratos compartidos, archivos globales de configuración y cambios de esquema necesitan coordinación y revisión cruzada.

