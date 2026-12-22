# Instrucciones del repositorio

## Propósito y plan

Este repositorio contiene el Hub de Fundación Monge. Antes de proponer o implementar cambios, consulta `.specify/memory/constitution.md`: es la fuente de verdad para los principios, restricciones y reglas técnicas del proyecto. Consulta `docs/insumos/` para los requisitos funcionales e institucionales aprobados. Este archivo complementa esas fuentes con el mapa del repositorio y sus comandos; evita duplicar aquí las reglas de la constitución. No hay un plan de implementación global aprobado en el repositorio; el responsable confirmó en Codex la creación del cascarón inicial. Cada feature mantiene su especificación, plan y tareas en `specs/<id>-<nombre>/`.

## Mapa

- `frontend/`: aplicación Next.js, páginas y rutas en `src/app`, piezas transversales en `src/shared` y activos web en `public/brand`.
- `backend/Hub.sln`: solución .NET 10.
- `backend/src/Hub.Api`: HTTP, controladores, OpenAPI y composición de la API.
- `backend/src/Hub.Business`: servicios, casos de uso, lógica de negocio, contratos de repositorio y DTOs.
- `backend/src/Hub.Repositories`: repositorios e implementaciones de acceso a datos con Entity Framework Core.
- `backend/src/Hub.Models`: modelos y entidades del Hub.
- `backend/tests/Hub.UnitTests`: pruebas unitarias.
- `specs/`: artefactos de desarrollo por feature.
- `docs/insumos/`: alcance, reglas, arquitectura institucional y sistema visual.

## Comandos

Ejecutar los comandos desde la carpeta de cada solución para que sus archivos locales de configuración se apliquen.

Backend (desde `backend/`): `dotnet restore Hub.sln`, `dotnet build Hub.sln --no-restore -m:1`, `dotnet test Hub.sln` y `dotnet run --project src/Hub.Api`.

Frontend (desde `frontend/`): `npm ci`, `npm run dev`, `npm run lint`, `npm run test` y `npm run build`.

El backend usa `Gmg.Common.Core` 1.1.6 mediante `backend/NuGet.Config`. El feed no debe recibir credenciales versionadas. `backend/Directory.Packages.props` fija actualizaciones transitivas parcheadas; NuGet Audit debe permanecer activo y sus avisos deben coordinarse con TI antes de producción.

## Convenciones

- Mantener frontend y backend como soluciones independientes; no compartir proyectos .NET con el frontend.
- Mantener controladores enfocados en HTTP. Business contiene los casos de uso, servicios, reglas, DTOs y contratos de repositorio; Repositories implementa el acceso a datos con Entity Framework Core; Models contiene los modelos y entidades.
- Mantener la dirección de dependencias `Api → Business/Repositories`, `Repositories → Business/Models` y `Business → Models`. `Program.cs` es el punto de composición y registra directamente las dependencias; no crear un proyecto `Infrastructure` ni extensiones de registro en otros proyectos.
- Acordar OpenAPI, modelos de petición/respuesta, autorización y errores de una feature antes de implementar en paralelo. No exponer entidades internas de .NET como contrato del frontend.
- Organizar el frontend por página o ruta en `src/app`; no crear `src/features`. Promover elementos a `shared/` solo si tienen uso transversal real. Adaptar tokens del sistema visual y evitar importar el CSS histórico completo como estilos globales.
- Toda lógica nueva debe incluir pruebas unitarias para los comportamientos relevantes, incluidos errores y límites. La estrategia de pruebas de integración y extremo a extremo continúa pendiente.
- Entity Framework Core con SQL Server está autorizado para implementar el esquema necesario de cada feature respetando el modelo conceptual y las reglas confirmadas. Mantener scripts y migraciones en `base-de-datos/` en la raíz; las partes aún no definidas de otras funcionalidades no se infieren. Las conexiones reales y el despliegue siguen sujetos a validación institucional. No añadir telemetría, Docker o pasos de despliegue al cascarón.
- Al cambiar el esquema, actualizar el modelo y su configuración, generar la migración EF Core con sus metadatos y snapshot, y versionar en el mismo cambio un script SQL idempotente para esa migración en `base-de-datos/`. Revisar que ambos representen el mismo cambio y ejecutar las verificaciones apropiadas. No modificar migraciones ni scripts ya aplicados en ambientes compartidos; corregir mediante una nueva migración y su script. Seguir el flujo de [base-de-datos/README.md](base-de-datos/README.md).
- La autenticación del Hub por correo/contraseña está confirmada. No agregar endpoints funcionales sin aplicar autenticación/autorización de servidor y reglas por registro.
- No incluir datos personales reales, credenciales, tokens ni secretos en código, archivos de ejemplo o telemetría.
- Antes de editar un contrato compartido, migración, configuración del repositorio o de una solución, o componente de `shared/`, identificar dependencias de otras tareas y coordinarlo en la feature/PR.
- Mantener la documentación y la constitución alineadas. Registrar decisiones nuevas y su impacto en la documentación pertinente.

## Revisiones humanas pendientes

Persistencia y modelo final, reglas de negocio marcadas pendientes, permisos por registro, valores de configuración de correo, custodia de llaves, Application Insights, Docker y despliegue requieren las decisiones descritas en los documentos de proyecto. El acceso propio de la API no tiene un control institucional adicional. Hay ambientes de pruebas y producción con parámetros independientes. No inferir datos desde ejemplos históricos.

