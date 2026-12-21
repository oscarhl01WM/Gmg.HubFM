# Arquitectura inicial

## Soluciones

El repositorio aloja dos aplicaciones independientes: `frontend/` (Next.js) y `backend/Hub.sln` (.NET 10). Cada lado tiene su gestor de dependencias y comandos. El frontend consume la API por HTTP y no referencia proyectos o modelos internos del backend.

## Backend

```text
Hub.Api → Hub.Application → Hub.Domain
   └────────→ Hub.Infrastructure → Hub.Application / Hub.Domain
```

- **Api**: controladores, OpenAPI, configuración y composición del host.
- **Application**: casos de uso y abstracciones que requieren persistencia o servicios externos.
- **Domain**: reglas y tipos del negocio sin dependencia de infraestructura.
- **Infrastructure**: implementaciones concretas, registradas por inyección de dependencias.

El punto inicial solo contiene el host, una respuesta de salud sin detalles internos y las capas vacías. No hay conexión a SQL ni esquema definitivo. Las decisiones EF/Dapper, acceso, migraciones y correspondencia de datos requieren confirmación de TI y responsables.

La restauración de `Gmg.Common.Core` 1.1.6 reportó dependencias transitivas antiguas con avisos de vulnerabilidad. `Directory.Packages.props` fija versiones de reemplazo con parches de seguridad para esas transitivas y para OpenAPI. NuGet Audit debe seguir activo; si vuelve a informar vulnerabilidades, coordinar actualización o mitigación con TI antes de producción.

La auditoría npm actual reporta 18 hallazgos moderados en dependencias de desarrollo, asociados al árbol de Jest (`glob`/`minimatch`). El arreglo automático requiere forzar una versión de Jest que no coincide con `jest-environment-jsdom`; no se fuerza esa actualización. Mantener el hallazgo visible y revisar versiones compatibles antes de usar datos o recursos sensibles en el entorno de desarrollo.

## Frontend

`src/app` contiene el App Router y layouts. `src/features/<feature>` contendrá casos de uso visuales y código específico de cada módulo. `src/shared` se reserva para UI, configuración y funciones HTTP realmente comunes. `src/styles/tokens.css` es una copia de `docs/insumos/sistema-visual-hub/tokens-hub.css` para que Next.js pueda compilarla dentro de la raíz del frontend; sincronizar ambos archivos cuando cambien los tokens. No importar `prototipo-v3-original.css` como hoja global.

Los tipos del frontend describen el contrato HTTP. No se acoplan a entidades del backend. Las solicitudes futuras deben centralizar la configuración de URL y tratar sesión/errores en el límite HTTP acordado por feature.

## Decisiones confirmadas y diferidas

- Confirmados: React/Next.js, .NET 10, acceso propio por correo institucional y contraseña, `Gmg.Common.Core` 1.1.6 compatible con .NET 10.
- Para una etapa posterior: Application Insights, Docker y despliegue.
- Pendientes: proveedor y esquema de persistencia, decisiones de negocio anotadas en los insumos, configuración de recuperación de contraseña, integración real con HubSpot y tratamiento de datos para cualquier uso de IA.

## Contratos y trabajo paralelo

Cada feature define su contrato HTTP, autorización por acción/registro, errores y cambios de datos en su plan antes de separar tareas frontend/backend. Los contratos compartidos, archivos globales de configuración y cambios de esquema necesitan coordinación y revisión cruzada.

