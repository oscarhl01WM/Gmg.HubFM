# Instrucciones del repositorio

## Propósito y plan

Este repositorio contiene el Hub de Fundación Monge. Antes de proponer o implementar cambios, consulta `.specify/memory/constitution.md`: es la fuente de verdad para los principios, restricciones y reglas técnicas del proyecto. Consulta `docs/insumos/` para los requisitos funcionales e institucionales aprobados. Este archivo complementa esas fuentes con el mapa del repositorio y sus comandos; evita duplicar aquí las reglas de la constitución. No hay un plan de implementación global aprobado en el repositorio; el responsable confirmó en Codex la creación del cascarón inicial. Cada feature mantiene su especificación, plan y tareas en `specs/<id>-<nombre>/`.

## Mapa

- `frontend/`: aplicación Next.js, rutas en `src/app`, módulos por negocio en `src/features`, piezas transversales en `src/shared` y activos web en `public/brand`.
- `backend/Hub.sln`: solución .NET 10.
- `backend/src/Hub.Api`: HTTP, controladores, OpenAPI y composición de la API.
- `backend/src/Hub.Application`: casos de uso y contratos.
- `backend/src/Hub.Domain`: reglas y tipos independientes de infraestructura.
- `backend/src/Hub.Infrastructure`: adaptadores e implementaciones externas.
- `backend/tests/Hub.UnitTests`: pruebas unitarias.
- `specs/`: artefactos de desarrollo por feature.
- `docs/insumos/`: alcance, reglas, arquitectura institucional y sistema visual.

## Comandos

- `dotnet restore backend/Hub.sln`
- `dotnet build backend/Hub.sln --no-restore -m:1`
- `dotnet test backend/Hub.sln`
- `dotnet run --project backend/src/Hub.Api`
- `npm --prefix frontend ci`
- `npm --prefix frontend run dev`
- `npm --prefix frontend run lint`
- `npm --prefix frontend run test`
- `npm --prefix frontend run build`

El backend usa `Gmg.Common.Core` 1.1.6 mediante `NuGet.Config`. El feed no debe recibir credenciales versionadas. `Directory.Packages.props` fija actualizaciones transitivas parcheadas; NuGet Audit debe permanecer activo y sus avisos deben coordinarse con TI antes de producción.

## Convenciones

- Mantener frontend y backend como soluciones independientes; no compartir proyectos .NET con el frontend.
- Mantener controladores enfocados en HTTP y ubicar los casos de uso en Application. Infrastructure implementa contratos; Domain no depende de frameworks de transporte o persistencia.
- Acordar OpenAPI, modelos de petición/respuesta, autorización y errores de una feature antes de implementar en paralelo. No exponer entidades internas de .NET como contrato del frontend.
- Organizar frontend por feature; solo promover elementos a `shared/` si tienen uso transversal real. Adaptar tokens del sistema visual y evitar importar el CSS histórico completo como estilos globales.
- Toda lógica nueva debe incluir pruebas unitarias para los comportamientos relevantes, incluidos errores y límites. La estrategia de pruebas de integración y extremo a extremo continúa pendiente.
- No añadir telemetría, Docker o pasos de despliegue al cascarón. No seleccionar persistencia ni crear migraciones contra el modelo provisional sin la decisión correspondiente.
- La autenticación del Hub por correo/contraseña está confirmada. No agregar endpoints funcionales sin aplicar autenticación/autorización de servidor y reglas por registro.
- No incluir datos personales reales, credenciales, tokens ni secretos en código, archivos de ejemplo o telemetría.
- Antes de editar un contrato compartido, migración, configuración raíz o componente de `shared/`, identificar dependencias de otras tareas y coordinarlo en la feature/PR.
- Mantener la documentación y la constitución alineadas. Registrar decisiones nuevas y su impacto en la documentación pertinente.

## Revisiones humanas pendientes

Persistencia y modelo final, reglas de negocio marcadas pendientes, permisos por registro, configuración de correo de recuperación, controles institucionales que apliquen al acceso de la API, Application Insights, Docker, ambientes y despliegue requieren las decisiones descritas en los documentos de proyecto. No inferir esos datos desde ejemplos históricos.

