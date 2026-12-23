# Contrato HTTP y de interfaz: AUTH-03

Contrato implementado; JSON con nombres camelCase y fechas civiles `YYYY-MM-DD`. Cuenta/rol se obtienen de la sesión autenticada; actor, fecha actual, estado y autorización no se aceptan como fuente del cliente. Cookie/sesión, validación de Origin en mutaciones y obligación de cambio de contraseña usan las reglas de la API existente. Las respuestas se documentan en OpenAPI y no incluyen credenciales ni trazas.

## Permisos de recursos

| Operación | Coordinación activa | Super admin activo |
|-----------|---------------------|--------------------|
| Consultar otorgadas | Solo su propia cartera | Cualquier cartera mediante vista global |
| Consultar recibidas | Solo las que la identifican como delegada; informativo | Vía vista global |
| Crear | Solo para su propia cartera | Para cartera de Coordinación elegible |
| Editar fechas / revocar | Solo su propia cartera, aunque otro actor la haya creado | Cualquier cartera |
| Consultar historial de cambios | Solo cartera propia | Cualquier cartera |
| Consultar candidatas | Delegadas activas con rol Coordinación, solo campos mínimos | Delegadas activas y cubiertas elegibles, solo campos mínimos |

El permiso transversal no cambia estas reglas. Si una persona es solo delegada de un registro, no accede al historial de gestión ni lo cambia. No exponer lista global de cuentas ni permitir que una consulta por ID revele una cobertura fuera de las vistas autorizadas. Roles y estado se comprueban en servidor por solicitud y sobre cada cobertura; ausente o no autorizada puede responder 404 en la consulta puntual para no revelar existencia. Se registran lecturas denegadas y decisiones de mutación de acuerdo con AUTH-02.

## Endpoints

| Método y ruta | Uso |
|---------------|-----|
| `GET /api/v1/coverages?view=owned` | Coberturas cuya cartera pertenece a Coordinación autenticada. |
| `GET /api/v1/coverages?view=received` | Coberturas recibidas por Coordinación, informativas. |
| `GET /api/v1/coverages?view=all` | Lista global solo Super admin. |
| `GET /api/v1/coverages/{id}` | Detalle solo si está en el alcance del actor; acceso recibido no concede gestión. |
| `GET /api/v1/coverages/{id}/history` | Historial para cubierta o Super admin. |
| `GET /api/v1/coverages/candidates?purpose=delegate` | Coordinaciones activas seleccionables como delegadas; excluir la cubierta. |
| `GET /api/v1/coverages/candidates?purpose=owner` | Solo Super admin; cubiertas elegibles según estado y rol. |
| `POST /api/v1/coverages` | Crear. |
| `PATCH /api/v1/coverages/{id}/dates` | Cambiar únicamente fechas con versión esperada. |
| `POST /api/v1/coverages/{id}/revocations` | Revocar con versión esperada; confirmación en UI antes de solicitar. |

En candidatas `purpose=delegate`, la coordinación cubierta se determina desde sesión para Coordinación; Super admin envía `coveredAccountId`, que se valida como cartera elegible. Para listas, `view` obligatorio y enumeración cerrada; `all` solo Super admin, `owned` y `received` solo Coordinación. La paginación usa `page` >= 1 y `pageSize` entre 1 y 100, 50 por defecto; orden `createdAtUtc` descendente y `id` ascendente. Los filtros se aplican antes de paginar; un identificador fuera del alcance nunca amplía lectura. Una persona cubierta puede ver detalles de sus coberturas y una delegada solo los de sus recibidas. La respuesta de lista es un objeto con `items`, `page`, `pageSize` y `totalCount`; el total cuenta únicamente los registros visibles al actor después de aplicar autorización y filtros, antes de paginar. Sin resultados: `200` con `items: []` y `totalCount: 0`. Las mismas reglas de paginación aplican a las listas de candidatas e historial.

Creación:

```json
{ "coveredAccountId": "<uuid>", "delegateAccountId": "<uuid>", "startDate": "2026-12-24", "endDate": "2026-12-30" }
```

Para Coordinación, `coveredAccountId` puede omitirse y el servidor usa el ID de la sesión; si se envía, debe coincidir con la sesión. Para Super admin el ID es obligatorio y se valida la cartera solicitada. La sesión existente no expone el ID al navegador, por lo que la derivación permite crear la primera cobertura sin ampliar el contrato de sesión. Ambos participantes deben ser Coordinación, ser distintos y la delegada `Active`; la cubierta puede estar `Active`, `Deactivated`, `PendingInitialPassword` o `PendingReactivation`. Fechas pasadas permitidas, inicio <= fin. Creación exitosa `201` con `Location` a detalle y representación de la cobertura.

Cambio de fechas:

```json
{ "startDate": "2026-12-25", "endDate": "2026-12-31", "version": "<versión opaca>" }
```

Revocación:

```json
{ "version": "<versión opaca>" }
```

Los cuerpos de las mutaciones aceptan únicamente los campos documentados: se rechazan campos desconocidos, incluidos intentos de cambiar participantes, actor o estado, con `400` sin modificar datos. La versión proviene de la lectura actual; se valida junto con rol, estado y no revocación dentro de la unidad de trabajo. La UI requiere confirmación explícita antes de revocar; cancelar no envía solicitud. Éxito `200` con representación actualizada. Una versión vencida o cobertura revocada devuelve `409`, sin sobrescribir; UI conserva el texto introducido, informa el conflicto y requiere consultar y revisar el estado actual antes de guardar nuevamente. La API no trata la confirmación visual como control de autorización.

Representación básica:

```json
{
  "id": "<uuid>",
  "covered": { "id": "<uuid>", "label": "<correo sintético>" },
  "delegate": { "id": "<uuid>", "label": "<correo sintético>" },
  "createdBy": { "id": "<uuid>", "label": "<correo sintético>" },
  "startDate": "2026-12-24",
  "endDate": "2026-12-30",
  "createdAtUtc": "2026-12-23T18:00:00Z",
  "temporalStatus": "Scheduled",
  "suspended": false,
  "version": "<versión opaca>"
}
```

`temporalStatus`: `Scheduled`, `Active`, `Expired`, `Revoked`. `suspended` expresa elegibilidad aparte, conforme a `data-model.md`; fecha y estado los calcula el servidor. Una cobertura revocada muestra `suspended: false`, nunca es editable ni puede reactivarse. La vista recibida muestra cubierta, creador real, fechas y estado; un creador Super admin no se confunde con la persona cubierta. `version` puede omitirse en vista recibida porque no habilita gestión. Candidata devuelve solo `{ "id": "<uuid>", "label": "<correo sintético>" }`; ni credenciales ni permisos. Historial devuelve por entrada acción, instante, actor, fechas anteriores/nuevas y referencia de evento, solo para administradores autorizados de la cobertura.

| Estado | Semántica |
|--------|-----------|
| `200` / `201` | Lectura o cambio / creación exitosos y evento administrativo confirmado. |
| `400` | Formato inválido, rango invertido, vista o propósito inválidos; mensaje genérico comprensible. |
| `401` | Sin sesión vigente. |
| `403` | Perfil o acción no autorizados; la denegación no modifica datos. |
| `404` | Recurso inexistente o no visible para consulta puntual. |
| `409` | Versión obsoleta, registro revocado o participante no elegible al crear; estado actual no se sobrescribe. |

Los errores siguen las convenciones existentes (`{ "message": "..." }` cuando corresponda); no divulgar información sobre cuentas ajenas. Crear o cambiar fechas pasadas no altera registros ni decisiones históricas.

## Interfaz

- `frontend/src/app/coverage/`: vista Coordinación, con secciones de coberturas de su cartera y recibidas; la cubierta puede consultar el historial de sus coberturas, incluidas las revocadas. No agregar indicador adicional de conteo de coberturas otorgadas ni ofrecer controles de edición en recibidas.
- `frontend/src/app/admin/users/`: presentar administración global de coberturas dentro de Usuarios y coberturas para Super admin; la vista no se muestra a Coordinación. El menú de Coordinación muestra Cobertura temporal, no la vista de administración global.
- Reutilizar cliente y sesión reales; nunca usar la identidad ficticia de `current-user.ts` para autorizar. Fecha como texto civil, no convertir en hora local del navegador.
- Mostrar los instantes UTC del historial en hora local. Si una mutación se confirma pero falla la recarga posterior, informar ambos resultados para evitar confundirla con una operación fallida.
- Evitar envíos simultáneos de creación desde el mismo formulario; al completarse o fallar la solicitud, permitir una nueva creación. Esto no impide crear deliberadamente coberturas solapadas.
- Después de un conflicto, mantener visibles las fechas de la cobertura consultada y los valores introducidos. Si falla la actualización de la lista tras recuperar la cobertura, informar ese fallo sin ocultar las fechas recuperadas; si falla la recuperación de la cobertura, mantener bloqueado el guardado.
- Controles accesibles, teclado, foco, labels, errores y estado vacío; tabla con desplazamiento localizado y diálogo de confirmación. Permitir creación y corrección de rangos pasados, indicar estado y suspensión sin depender solo del color.
