# Modelo de datos: AUTH-03

**Estado**: diseño propuesto para `spec.md`; no modifica esquemas existentes. Referencias: [investigación](research.md), [contratos](contracts/coberturas.md) y `base-de-datos/README.md`.

## Cobertura temporal (`Coverage`)

| Campo | Tipo lógico | Reglas |
|-------|-------------|--------|
| `Id` | GUID | Clave estable, no vacía; desempata igualdad de creación en orden ascendente de SQL Server. |
| `CoveredAccountId` | GUID | FK restrictiva a cuenta local de Coordinación; fija tras creación. |
| `DelegateAccountId` | GUID | FK restrictiva a otra cuenta local de Coordinación; fija tras creación; distinta de cubierta. |
| `CreatedByAccountId` | GUID | FK restrictiva al actor autenticado que creó el registro; fija. |
| `StartDate`, `EndDate` | fecha civil | Requeridas; inicio <= fin; pasadas y un solo día permitidos. Modificables solo si no está revocada. |
| `CreatedAtUtc` | instante UTC | Creación inmutable; determina recencia junto con `Id`. |
| `RevokedAtUtc`, `RevokedByAccountId` | instante y FK opcionales | Ambos presentes o ambos ausentes; revocación irreversible. |
| `RowVersion` | versión opaca de SQL Server | `rowversion`; se devuelve como cadena opaca y se exige al cambiar fechas o revocar. |

FK con `Restrict` para conservar identidad e historial. Restricciones de no identidad entre participantes, inicio <= fin y consistencia de par de revocación. Índice no único para delegada, cubierta y fechas, y selección estable por creación/ID; se permiten solapamientos para cualquier combinación. El índice exacto se revisará contra consultas y migración. No guardar copia de nombre ni datos CRM; acceso a etiquetas de cuentas solo según autorización de lectura.

Al crear, el servidor relee las cuentas dentro de la transacción: ambas con rol Coordinación, delegada `Active`, cubierta `Active`, `Deactivated`, `PendingInitialPassword` o `PendingReactivation`; Super admin puede seleccionar cualquiera de esos estados si conserva el rol Coordinación. Coordinación solo crea para su propia cartera. `MustChangePassword` de la delegada no invalida su estado `Active` al crear; sí bloquea sus propias acciones protegidas hasta completar el cambio. La elegibilidad de una cubierta pendiente fue confirmada por el responsable el 2026-12-23.

## Estado derivado

Para consulta usar fecha de Costa Rica de servidor. `temporalStatus`: `Revoked` si revocada, en otro caso `Scheduled` si hoy < inicio, `Expired` si hoy > fin, `Active` si inicio <= hoy <= fin. `suspended`: solo para registros no revocados; verdadera si cualquiera de las cuentas ya no es Coordinación o si la delegada no está `Active`. El estado `Deactivated`, `PendingInitialPassword` o `PendingReactivation` de una cubierta que siga siendo Coordinación no suspende. `suspended` es independiente del rango: una cobertura programada o vencida puede estar suspendida; un registro revocado se presenta revocado, sin insinuar que podrá reanudarse. Etiquetas y causas se muestran solo a personas autorizadas.

Crear → programada, vigente o vencida según fechas; editar fechas puede cambiar cualquiera de esos estados para operaciones futuras; revocar desde un registro no revocado pasa a revocada. Cambio de rol/estado de participante suspende o restituye la elegibilidad sin reescribir historia; restaurar elegibilidad solo permite acceso si el rango sigue vigente y no fue revocada. Las fechas pasadas nunca reautorizan ni cambian operaciones ocurridas. La selección de una cobertura exige estado temporal `Active`, `suspended = false`, actor autenticado elegible y demás reglas del negocio.

## Historial de cobertura (`CoverageChange`)

| Campo | Tipo lógico | Reglas |
|-------|-------------|--------|
| `Id` | GUID | Identificador estable. |
| `CoverageId` | GUID | FK restrictiva a la cobertura. |
| `ActorAccountId` | GUID | FK restrictiva a actor autenticado. |
| `OccurredAtUtc` | instante UTC | Instante del evento. |
| `Action` | enum | Creación, cambio de fechas o revocación. |
| `PreviousStartDate`, `PreviousEndDate` | fecha opcional | Valores anteriores en modificación; ausentes en creación. |
| `NewStartDate`, `NewEndDate` | fecha | Valores vigentes tras creación/cambio y al revocar. |
| `SecurityEventId` | GUID | Referencia estable al evento administrativo correspondiente. |

Solo inserción a través del caso de uso, sin operaciones de modificación o borrado. Crear cobertura y su primer historial juntos; cambios de fechas y revocación con evento de seguridad e historial en la misma transacción. Un cambio rechazado no altera cobertura ni historial de cambios; la denegación, si actor es identificable, se registra conforme a AUTH-02 fuera de una transacción revertida. No guardar contraseñas, cookies o datos personales innecesarios. P-12: sin purga automática hasta aprobación institucional.

## Referencia en auditoría de autorización

Extender `SecurityEvent` con `CoverageId` nullable y FK restrictiva, y la decisión de Business con el ID elegido. Reglas para eventos nuevos: una decisión de mutación permitida con `AuthorizationBasis.ActiveCoverage` requiere `CoverageId`; bases diferentes y denegaciones no llevan cobertura. Eventos anteriores permanecen válidos con null, incluso si tienen base de cobertura; no inventar una cobertura histórica. El creador se obtiene por `Coverage.CreatedByAccountId` inmutable. Conservar también tipo/id de negocio, actor, instante, acción, resultado, motivo y base ya existentes.

`AuthorizeAsync` hoy emite una decisión antes de una posible mutación. La decisión no es prueba del cambio; cuando exista una operación real, esta deberá confirmar el cambio y su referencia a decisión/cobertura en la misma unidad transaccional; si falla auditoría o cambio se revierte ambos. Los consumidores deben utilizar el contexto vigente; la decisión no es un permiso reutilizable. AUTH-03 prueba el evaluador y su vínculo con eventos sintéticos, sin afirmar que ya existe edición de negocios reales.

## Concurrencia y fronteras

- Cambios de cobertura usan `RowVersion` y condición `RevokedAtUtc IS NULL` bajo la misma transacción; una edición obsoleta o revocada resulta `409`, sin sobrescribir valores.
- Creación y gestión releen cuentas, rol y estado en la transacción; el control contra cambios concurrentes de cuenta debe coordinarse con los servicios de usuarios bajo aislamiento serializable o mecanismo equivalente probado.
- Una mutación consumidora debe revalidar elegibilidad y registrar cambio/decisión de forma atómica frente a revocación, cambios de roles y permisos; contrato obligatorio para los features que la implementen. Las transacciones de cobertura y de usuarios deben participar en el mismo esquema de consistencia; no confiar en objetos `AsNoTracking` leídos fuera de la unidad de trabajo.
- La caducidad se calcula, no hay tarea programada ni eliminación. Índices no deben imponer exclusividad de rangos.

## Migración

Último estado conocido: `20261222230000_Auth02AuthorizationAudit`, `base-de-datos/005-auth-02-permisos-y-eventos.sql`. Generar migración nueva, diseñador, snapshot y SQL idempotente de intervalo con consecutivo siguiente (`006-auth-03-coberturas.sql` si continúa libre). Revisar FKs, restricciones, fila de versión y compatibilidad de eventos previos. Nunca editar migraciones aplicadas ni ejecutar scripts sobre ambientes compartidos sin validación institucional. La disponibilidad de SQL real y el propietario local del negocio siguen sujetos a P-06.
