# Contrato semántico de autorización AUTH-02

Este documento define el contrato entre API, Business y repositorios, además de la integración de autorización con las rutas de lectura existentes de HUB-01. Los ejemplos de API administrativa extienden rutas ya existentes. AUTH-02 no crea rutas de mutación de estudiantes o negocios.

## Integración con las rutas de lectura de HUB-01

HUB-01 expone `GET /api/v1/students` y `GET /api/v1/students/{id}/profile`. Ambos roles activos, Coordinación y Super admin, pueden leer cualquier registro. AUTH-02 exige que la API tome el ID de actor del principal autenticado y aplique `BusinessAuthorizationService`/`BusinessBatchAuthorizationService` antes de consultar el estado o perfil en HubSpot. En la lista se evalúa cada identidad local de estudiante por separado; una denegación no permite consultar su perfil ni filtrar información CRM. Una lectura permitida no crea evento; una lectura denegada con actor identificado se persiste antes de responder.

HUB-01 guarda el ID local del estudiante y los IDs opacos de negocio/contacto, pero no el `APP_USER.Id` propietario. AUTH-02 no usa el correo, nombre ni `coordinador_a_cargo` devueltos por HubSpot para calcular propiedad. La edición por cartera se mantiene como política reusable probada con contextos sintéticos hasta que un feature propietario del mapeo entregue el ID local. AUTH-02 no modifica el sincronizador ni agrega operaciones de edición.

## Matriz de acceso

Las reglas se evalúan con cuenta y sesión vigentes. Toda autorización de edición requiere negocio Activo y datos locales del Hub.

| Actor/contexto | Lectura de negocios/estudiantes | Edición de negocio activo | Administración global |
|---|---|---|---|
| Sin sesión válida o cuenta inactiva | Denegada | Denegada | Denegada |
| Coordinación activa | Cualquier cartera | Negocios cuya propiedad local en `BUSINESS` sea su `APP_USER.Id`; o negocio cubierto con cobertura vigente | No |
| Coordinación activa con permiso transversal | Cualquier cartera | Cualquier negocio activo | No. Conserva solo la administración de coberturas de su propia cartera prevista para Coordinación |
| Super admin activo | Cualquier cartera | Cualquier negocio activo | Sí, conforme a AUTH-01/AUTH-03 y los permisos globales definidos |
| Cualquier actor sobre negocio histórico | Lectura según permisos de consulta | Denegada | No cambia esta regla |

La coordinación cubierta administra coberturas de su propia cartera aunque las haya creado Super admin. La persona delegada consulta únicamente sus coberturas recibidas y ve coordinación otorgante, fechas y estado; no las edita ni revoca. Super admin administra globalmente todas las coberturas. Cada cobertura vence al terminar su rango; revocar requiere confirmación y conserva registro e historial. Cobertura usa la fecha de Costa Rica derivada en servidor, `inicio <= fecha <= fin`. Las coberturas solapadas pueden autorizar a sus respectivas personas delegadas. Si varias son elegibles para la misma decisión, se selecciona la de creación más reciente y, en empate, el menor ID según SQL Server. Un cambio de fechas afecta decisiones futuras; los eventos pasados permanecen inmutables.

Si el ID de propietario local falta o no resuelve a una cuenta, la regla propia/cobertura no autoriza. Si la cuenta propietaria existe pero está inactiva, no obtiene edición propia; una cobertura vigente de otra persona se sigue evaluando con el ID de esa cartera. AUTH-02 no compara correos ni consulta HubSpot. El feature propietario del mapeo establece la relación local usando la correspondencia aprobada por email; HUB-01 no carga ese dato. Super admin y el permiso transversal se evalúan por separado. HubSpot no recibe escrituras.

## API administrativa del permiso transversal

### Listar usuarios

`GET /api/v1/admin/users` mantiene su contrato y agrega `canEditAcrossPortfolios: boolean` por cuenta.

Respuesta conceptual por elemento:

```json
{
  "id": "<uuid>",
  "email": "<correo>",
  "role": "Coordination",
  "status": "Active",
  "mustChangePassword": false,
  "canEditAcrossPortfolios": false
}
```

El campo es informativo para administrar cuentas. Si el rol no es Coordinación, el valor no concede capacidad transversal.

### Cambiar permiso

`PATCH /api/v1/admin/users/{id}/cross-portfolio-edit`

Solicitud:

```json
{ "enabled": true }
```

El actor debe ser Super admin activo. Solo una cuenta activa de Coordinación puede ser objetivo. La UI muestra una confirmación accesible de concesión/retiro y envía la solicitud solo después de aceptar; cancelar no produce una llamada ni un cambio. El servidor rechaza el cambio si el objetivo está inactivo o su rol no es Coordinación, y escribe el evento durable del cambio. Al dejar Coordinación se limpia el permiso; tras reactivación, la cuenta conserva el permiso desactivado hasta una nueva concesión. No se requiere campo de confirmación en JSON: la confirmación solicitada es una interacción del usuario, mientras que el control de autorización real es server-side.

Respuestas semánticas:

| Estado HTTP | Significado |
|---|---|
| `204` | Permiso guardado y evento registrado. |
| `400` | Cuerpo inválido. |
| `401` | No hay sesión válida. |
| `403` | El actor no es Super admin. |
| `404` | La cuenta objetivo no existe. |
| `409` | El estado/rol del objetivo no admite el cambio o existe conflicto de actualización concurrente. |

La concesión repetida con el mismo valor puede responder `204` sin duplicar un evento de cambio si no hubo transición del permiso. Una transición efectiva siempre deja evento. Los errores usan el formato de errores existente de la API y no incluyen secretos.

## Contrato interno para una operación de negocio

El consumidor de Business construye el contexto de servidor a partir de identidad vigente y datos del recurso. El cliente no envía rol, cuenta propietaria, estado histórico, cobertura ni decisión.

Entrada semántica:

- Id de actor autenticado obtenido del principal y cuenta revalidada.
- Acción (lectura o mutación) y tipo/id del negocio destino.
- Estado actual del negocio.
- ID local propietario (`APP_USER.Id`) que entrega el recurso `BUSINESS`; AUTH-02 no resuelve el propietario desde CRM.
- Fecha local de Costa Rica para la evaluación.
- Estado actual de permiso transversal y resultado actual de cobertura desde AUTH-03.

Resultado semántico: permitido/denegado y código interno de motivo. Para una mutación de Coordinación se registra una única base en este orden: cartera propia, permiso transversal y cobertura vigente. La base de cobertura incluye el ID seleccionado. La autorización se evalúa en la misma operación que ejecuta el cambio o inmediatamente antes, con control de concurrencia apropiado; las autorizaciones no se guardan en claims ni se reutilizan tras cambios de cuenta, permiso, cobertura o estado del negocio.

### Operaciones masivas

El servidor evalúa cada negocio por separado y devuelve resultado por elemento. Los elementos permitidos pueden completarse; los denegados permanecen sin cambios e incluyen motivo comprensible. Una selección de UI no da permiso al lote ni convierte la selección en una única autorización. No se presupone atomicidad global del lote.

## Auditoría

Las mutaciones protegidas, sus decisiones permitidas/denegadas, las decisiones denegadas de lectura y los cambios administrativos registran actor (si está disponible), instante UTC, acción, resultado y tipo de objetivo. Cada decisión de autorización registra también `AuthorizationBasis` (cartera propia, cobertura vigente, permiso transversal, Super admin o denegada); `Reason` conserva el motivo cuando esté disponible. Las lecturas permitidas no generan evento. `TargetType` es obligatorio para cambios y decisiones; `TargetId` es obligatorio para cambios y decisiones sobre un registro, y puede faltar cuando la lectura denegada apunta a una colección o en eventos sin recurso, como inicio de sesión. El evento de una mutación se confirma dentro de la misma unidad transaccional que el cambio; si no se puede guardar, no se confirma la mutación. No se usa escritura fire-and-forget. No se incluye contraseña, cookie, token, enlace, secreto ni payload sensible. El almacenamiento es durable y no se configura purga automática mientras P-12 siga pendiente. Cambiar la vigencia de cobertura no altera los eventos históricos.

AUTH-03 sustituye la premisa anterior de omitir el identificador: una nueva decisión permitida con base `ActiveCoverage` registra `CoverageId`; las demás bases y los eventos previos pueden tenerlo nulo. Una decisión permitida documenta la autorización evaluada, no prueba por sí sola que se haya confirmado un cambio de negocio. Los futuros consumidores deben integrar decisión, cambio y control de concurrencia en una misma transacción, como describe el [contrato de AUTH-03](../../AUTH-03/contracts/autorizacion-auditoria.md).

## Dependencias y límites

- HUB-01 proporciona identidad y lecturas, pero no resuelve P-06 ni informa el `APP_USER.Id` propietario. El feature propietario del mapeo debe hacerlo antes de conectar edición por cartera; esa dependencia no bloquea la autorización de lectura ni el evaluador reusable de AUTH-02.
- AUTH-03 debe proveer consulta de cobertura por persona delegada, cartera y fecha local.
- Las features que expongan negocios/estudiantes deben acordar sus propios endpoints y campos locales editables y consumir el contrato por cada registro.
- Los cambios de rol y estado deben limpiar/restablecer `CanEditAcrossPortfolios` conforme a AUTH-02-P02/P03.
- Los consumidores de consultas protegidas registran solo las lecturas denegadas; AUTH-02-P04 está resuelto.

