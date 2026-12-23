# Investigación: AUTH-03, cobertura temporal de cartera

**Fecha**: 2026-12-23. Fuentes: `spec.md` de AUTH-03 y AUTH-02, `docs/insumos/reglas-negocio-y-decisiones-tecnicas.md` (ACC-05–ACC-08 y EST-07), constitución 4.0.0 y código del branch. Las elecciones siguientes son diseño técnico, no decisiones institucionales nuevas.

## Autorización y selección de cobertura

**Decisión**: Reutilizar el evaluador de `Hub.Business/Authorization`, cambiar el orden a cartera propia → permiso transversal → cobertura y sustituir `ICoverageAuthorizationReader.HasActiveCoverageAsync` (booleano) por una consulta que devuelva la cobertura elegida o ninguna. Filtrar por IDs locales, rol de ambas coordinaciones, estado de la delegada, fechas de Costa Rica inclusivas y ausencia de revocación. Ordenar por `CreatedAtUtc` descendente y, en empate exacto, `Id` ascendente en el mismo criterio estable usado por la consulta de SQL Server. La edición de fechas nunca cambia `CreatedAtUtc`. Revalidar cuenta, rol, cobertura y recurso al ejecutar cada operación. 

**Fundamento**: `BusinessAuthorizationService.cs` actualmente evalúa cobertura antes del permiso transversal y el lector solo devuelve `bool`; `Program.cs` registra `NoCoverageAuthorizationReader`. El orden de FR-011 y la relación con la cobertura no se cumplen con esos contratos. El desempate permite reproducibilidad y no establece prioridad de negocio entre personas distintas.

**Alternativas**: Usar el booleano existente pierde identidad y creador; seleccionar por fecha de modificación contradice la interpretación aprobada. Almacenar acceso en la sesión omite revocaciones o cambios de rol.

## Fecha, estado y suspensión

**Decisión**: Obtener `IClock.UtcNow` en servidor y convertirlo a fecha civil de `America/Costa_Rica`, con una resolución de zona compatible con los sistemas admitidos por .NET; fallo de zona impide conceder cobertura, nunca usa silenciosamente el huso del servidor. Aceptar fechas `DateOnly` sin conversión de huso desde el navegador. Derivar vigencia por rango y revocación; derivar suspensión por rol actual de ambas cuentas y estado activo de la delegada. La cubierta desactivada sigue siendo válida si conserva Coordinación. Exponer estado temporal y suspensión por separado: no reactivar implícitamente registros revocados ni escribir automáticamente al pasar de fecha.

**Fundamento**: FR-002–FR-007/FR-012 y clarificaciones de AUTH-03. El reloj existente es UTC y no hay conversión a Costa Rica en el evaluador. `UserAccount.Status` distingue `Active`, `Deactivated`, `PendingInitialPassword` y `PendingReactivation`.

**Alternativas**: Calcular con fecha del cliente o zona del servidor permitiría divergencias; un proceso de vencimiento agrega fallos de sincronización. El responsable confirmó que la cubierta también puede tener estado `PendingInitialPassword` o `PendingReactivation` si conserva el rol Coordinación; ello no habilita por sí mismo su acceso al Hub.

## Persistencia, historial y concurrencia

**Decisión**: Entidad de cobertura con IDs inmutables de cubierta/delegada/creador, fechas, creación UTC, revocación y versión `rowversion`, más historial append-only de cambios de fechas y revocación. Restricciones de rango y personas diferentes, FK restrictivas, índices de consulta y sin índice de unicidad que impida solapamientos. SQL Server calcula una versión opaca en cada cambio; `PATCH` y revocación usan versión esperada. La transacción debe comprobar rol/estado actual, versión y estado no revocado, y confirmar cobertura e historial/evento juntos. Dos ediciones con la misma versión no pueden sobrescribirse; `409` obliga a recargar y revisar.

**Fundamento**: `HubDbContext` no tiene cobertura ni historial de valores. `SecurityEventRepository` llama `SaveChangesAsync`, que participa en una transacción si comparte contexto; una llamada aislada no garantiza atomicidad. `IdentityUnitOfWork` traduce claves duplicadas a `DuplicateEmail`, por lo que no debe reutilizarse sin refactorizar el tratamiento de errores. Proteger contra revocación o cambio de rol concurrentes usando transacción y lecturas/bloqueos o control equivalente, con pruebas de condiciones de carrera cuando se disponga de una base autorizada.

**Alternativas**: Último guardado gana contradice la aclaración; reemplazar historial con estado actual borra evidencia; eliminar revocadas impide auditoría. No se aplican migraciones automáticamente.

## Auditoría y límite de integración

**Decisión**: Extender `AuthorizationDecision` y `SecurityEvent` con referencia estructurada opcional a cobertura seleccionada, validando que esté presente cuando una decisión permitida se basa en cobertura y ausente en otras bases; compatibilidad explícita con eventos anteriores. El creador se resuelve por la cobertura inmutable y la relación conserva IDs. Nuevos eventos de creación, edición y revocación acompañan el historial y la mutación en la misma transacción. El evaluador registra una **decisión**, no una modificación confirmada. Exigir a cada futura operación de negocio enlazar su cambio confirmado con la decisión/cobertura y comprometer ambos en una transacción; cambios fallidos no se presentan como completados.

**Fundamento**: AUTH-03-AC03 y FR-010/FR-011. El evento existente es escrito por `BusinessAuthorizationService.AuthorizeAsync` antes de que se produzca alguna mutación; el proyecto no tiene aún mutaciones de negocio ni el ID local propietario. AUTH-02 propone no guardar ID de cobertura: AUTH-03 coordina ese contrato compartido y deja constancia del cambio. La retención P-12 sigue pendiente, sin purga automática.

**Alternativas**: Inferir más tarde la cobertura desde fechas falla al cambiar o revocar; registrar solo éxito de autorización como éxito de cambio confunde evidencia.

## API y experiencia

**Decisión**: Añadir API autenticada versionada para coberturas, con vistas propia, recibida y global; candidatas acotadas por rol y estado, sin exponer `GET /api/v1/admin/users` a Coordinación. Reutilizar navegación, sesión, cliente y estilos existentes, y crear vista de Coordinación y panel global dentro de Usuarios. El servidor obtiene actor de sesión y valida cada registro; no acepta actor, permisos, estado ni fecha actual desde el cliente. El contrato explícito y sus errores preceden el trabajo en paralelo.

**Fundamento**: `UsersController` solo permite SuperAdmin; `session-navigation.tsx` y `frontend/src/shared/utils/api-client/api-client.ts` ya ofrecen patrones de sesión, navegación y cookies. `current-user.ts` contiene una identidad ficticia de desarrollo y no es fuente autorizable.

**Alternativas**: Mostrar todo el directorio administrativo a Coordinación revela datos innecesarios; solo ocultar botones no autoriza el servidor. IA, escrituras CRM y notificaciones no forman parte del alcance.

## Entrega de base de datos y validación

**Decisión**: Desde `Auth02AuthorizationAudit` generar una nueva migración EF con diseñador y snapshot en `base-de-datos/Migraciones/` y su script idempotente de intervalo `base-de-datos/006-auth-03-coberturas.sql`, sujeto a verificar la secuencia vigente al implementar. Revisar comparación SQL/modelo; jamás alterar scripts ya aplicados. Pruebas unitarias de dominio, servicios, controladores y UI; comprobaciones funcionales con datos sintéticos y base autorizada. No introducir suites de integración ni E2E mientras la constitución mantenga pendiente su estrategia.

**Fundamento**: `base-de-datos/README.md`; última migración en el branch `20261222230000_Auth02AuthorizationAudit`, último script `005-auth-02-permisos-y-eventos.sql`. EF SQL Server 10.0.16, .NET 10, Next 16.5.3 y React 19.3.1 están fijados por el repositorio.

**Alternativas**: Aplicar en arranque o modificar migraciones previas contraviene el flujo del repositorio. Las condiciones reales de carrera en SQL requieren validación funcional con base de pruebas autorizada; no pueden certificarse solo con EF InMemory.
