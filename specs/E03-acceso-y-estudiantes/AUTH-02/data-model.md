# Modelo de datos de AUTH-02

## Alcance

Este modelo distingue los datos persistentes de identidad/auditoría del contexto que una operación de negocio debe entregar a la política. AUTH-02 no define el esquema físico de `BUSINESS` ni de contactos; el feature propietario del mapeo guardará en `BUSINESS` el `APP_USER.Id` propietario. HUB-01 conserva IDs CRM de estudiantes y HubSpot continúa como fuente CRM de solo lectura.

## Entidades persistentes

### Cuenta de usuario

Extiende la entidad actual `UserAccount`.

| Campo | Tipo lógico | Reglas |
|---|---|---|
| `Id` | UUID | Identificador existente. |
| `Email` | texto | Correo completo, comparado sin distinción de mayúsculas; no se aplican normalizaciones adicionales. |
| `Role` | enum | Solo `SuperAdmin` o `Coordination`. El permiso transversal no es un rol. |
| `Status` | enum | La autorización exige cuenta activa y sesión válida. |
| `CanEditAcrossPortfolios` | booleano | Nuevo; por defecto `false`. Solo es efectivo mientras la cuenta esté activa y tenga rol Coordinación. |

**Cambios de estado aprobados**: al dejar el rol Coordinación, `CanEditAcrossPortfolios` se limpia y volver al rol no restaura la concesión. El servicio rechaza cambios si la cuenta objetivo está inactiva. Al reactivar una cuenta, el permiso queda desactivado hasta una concesión nueva de Super admin.

**Relaciones**: una cuenta puede ser actor de eventos y el propietario local de una cartera. El ID almacenado en `BUSINESS` corresponde a `APP_USER.Id`; el feature de sincronización asigna esa relación.

### Evento de seguridad

Amplía el modelo lógico del evento existente para que los cambios de permisos y accesos protegidos sean auditables y persistentes.

| Campo | Tipo lógico | Reglas |
|---|---|---|
| `Id` | UUID | Identificador del evento. |
| `ActorAccountId` | UUID opcional | Cuenta que inició la operación; puede ser nulo en eventos donde la identidad no se pudo establecer. |
| `Action` | enum/texto controlado | Inicio de sesión, cambio de cuenta/permiso, decisión de mutación, lectura denegada o cambio protegido según el catálogo de acciones. Las lecturas permitidas no producen evento. |
| `Outcome` | enum | Resultado satisfactorio, denegado o fallido. |
| `OccurredAtUtc` | instante UTC | Hora del evento; una autorización pasada se conserva como se registró. |
| `TargetType` | texto controlado opcional | Tipo lógico de recurso afectado, por ejemplo cuenta, negocio o colección de negocios. Puede faltar en eventos sin recurso objetivo; es obligatorio en cambios de registro y decisiones de autorización de lectura/mutación. |
| `TargetId` | UUID/texto opcional | Identificador de un registro afectado, sin copiar su contenido. Es obligatorio en cambios de registro y decisiones sobre un registro; puede faltar en una decisión denegada de lectura de colección o en eventos sin recurso objetivo. |
| `AuthorizationBasis` | enum opcional | Obligatorio en decisiones de autorización de mutación y lectura denegada. Valores: `OwnPortfolio`, `ActiveCoverage`, `CrossPortfolioPermission`, `SuperAdmin` o `Denied`. En eventos que no son decisiones de autorización puede faltar. |
| `Reason` | texto opcional | Motivo disponible, minimizado y sin credenciales o contenido sensible innecesario. |

Los eventos son de solo inserción desde los flujos de aplicación previstos. En decisiones de mutación y lecturas denegadas se registra el resultado y la base estructurada usada; las lecturas permitidas no producen evento. La premisa inicial de AUTH-02 de no copiar el identificador de cobertura queda sustituida por la decisión aprobada de AUTH-03: las nuevas decisiones permitidas con base en cobertura guardan `CoverageId`, que permite identificar también a su creador; los eventos anteriores permanecen sin esa referencia y no se reescriben. Una decisión permitida no demuestra que se haya confirmado una mutación de negocio. No se implementa borrado/purga automática mientras P-12 siga pendiente. Una decisión de edición posterior a cambiar fechas de cobertura produce su propio evento con la autorización vigente en ese momento.

## Contexto de autorización por operación

No es una tabla nueva. Es la información mínima que cada operación protegida debe resolver y pasar al servicio de autorización.

| Dato | Tipo lógico | Origen/regla |
|---|---|---|
| Actor | id, rol, estado activo | Sesión y cuenta revalidadas por la API. El actor se obtiene del servidor, nunca del cuerpo del cliente. |
| Acción protegida | enum | Lectura o mutación del negocio. Es necesaria para diferenciar las decisiones auditadas. |
| Negocio | id, estado | Recurso del feature que ejecuta la operación. Según EST-02, solo `Activo` puede mutarse; `Egresado`, `Excluido` y `Retiro voluntario` son estados históricos y solo de lectura. |
| Propietario local (`APP_USER.Id`) | UUID opcional | ID persistido en `BUSINESS` por la feature de negocio/sincronización. AUTH-02 lo compara con el ID del actor para edición propia y lo usa como clave de cartera para cobertura. Si falta o no resuelve a una cuenta, no concede edición propia ni por cobertura. El propietario puede estar inactivo: eso impide edición propia de esa cuenta, pero no anula una cobertura vigente para otra persona delegada. No consulta HubSpot ni resuelve correos. |
| Fecha local | `DateOnly` | Fecha actual en `America/Costa_Rica` para evaluar una cobertura; extremos de la cobertura son inclusivos. |
| Cobertura vigente | resultado opcional | Proyección de AUTH-03 con ID, creador y fecha de creación para actor delegado, cartera y fecha del servidor. Considera estado, revocación y rangos; si hay varias elegibles selecciona `CreatedAtUtc` descendente y, en empate, `Id` ascendente según SQL Server. |
| Permiso transversal | booleano | Valor vigente de la cuenta; efectivo solo para cuenta activa de Coordinación. |

Si no hay ID propietario local o no resuelve a una cuenta, las reglas de edición propia y cobertura no conceden acceso. Para edición propia, el actor debe ser la cuenta propietaria activa de Coordinación; para cobertura, el ID identifica la cartera aunque la cuenta propietaria esté inactiva, y se evalúan por separado actor delegado y vigencia de cobertura. El permiso transversal y Super admin se evalúan aparte, conforme a FR-005 y `spec.md`.

## Decisión de autorización

Resultado inmutable del cálculo y del resultado por elemento de lote.

La política interna también identifica una lectura permitida de Coordinación con `CoordinationRead`. Ese valor no se persiste: solo las lecturas denegadas producen eventos.

| Campo | Tipo lógico | Reglas |
|---|---|---|
| `Allowed` | booleano | Resultado `true`/`false` de la política. |
| `AuthorizationBasis` | enum | Obligatorio; `OwnPortfolio`, `ActiveCoverage`, `CrossPortfolioPermission`, `SuperAdmin` o `Denied`. En denegaciones se usa `Denied`; `ReasonCode` conserva la causa controlada. |
| `ReasonCode` | enum/texto controlado | Identifica motivo semántico, por ejemplo cuenta/sesión inválida, negocio histórico, cartera no resuelta o ausencia de permiso. El cliente recibe mensajes que no expongan datos privados de otras cuentas. |

## Relaciones y cardinalidad

- Una cuenta puede producir muchos eventos como actor.
- Un evento apunta a cero o un recurso objetivo; no mantiene una relación en cascada que permita borrar historia al desactivar una cuenta o negocio.
- Un negocio corresponde a una cartera local cuando su propietario `APP_USER.Id` resuelve a una cuenta; el estado del propietario no invalida la clave de cartera para cobertura.
- Una cartera puede tener cero o varias coberturas para personas delegadas; coberturas solapadas distintas pueden autorizar simultáneamente. AUTH-03 es propietario del almacenamiento y su contrato de lectura.

## Validaciones y cambios de estado

- El indicador transversal nace en falso y no cambia por operaciones de sesión.
- Solo Super admin puede concederlo o retirarlo; cada cambio requiere confirmación en UI antes de enviar la solicitud y deja evento con actor, objetivo y fecha.
- Cuenta inactiva o sesión inválida deniega la operación antes de evaluar negocio.
- Negocio histórico deniega edición para todos los perfiles.
- Los eventos usan fecha UTC; la cobertura se evalúa con fecha local de Costa Rica, inicio y fin inclusivos.
- Un lote obtiene una decisión independiente por negocio. Elementos denegados no cambian y se reporta su motivo; los eventos no reescriben decisiones anteriores.

