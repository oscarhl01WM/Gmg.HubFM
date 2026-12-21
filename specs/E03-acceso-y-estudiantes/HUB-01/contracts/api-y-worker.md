# Contratos propuestos: Hub, worker y HubSpot

**Estado: borrador sujeto a D01/D02/D04/D05 de [plan.md](../plan.md).** No existen endpoints implementados. Deben acordarse OpenAPI, autorización, errores y propiedad de archivos antes del desarrollo paralelo. La aplicación no debe habilitar operaciones funcionales hasta contar con autenticación y autorización de servidor. Los modelos de esta página son DTOs, no entidades internas.

## API pública del Hub

### Iniciar la sincronización

`POST /api/v1/student-synchronizations`

- Requiere autenticación y autorización `Super admin` en servidor. Sin parámetros CRM ni credenciales desde el navegador. Revalidación y efecto de revocación posterior dependen de D05; no basta con ocultar el botón.
- Propuesta: `202 Accepted` con `Location: /api/v1/student-synchronizations/{executionId}` y cuerpo `{ "executionId": "...", "status": "pending" }`. Aceptar requiere capacidad autorizada de iniciar el worker, no solo registrar una solicitud ficticia.
- `401` no autenticado, `403` no autorizado, `409` ya hay ejecución activa, `503` ejecución deshabilitada o infraestructura no disponible. Errores mediante ProblemDetails sin detalles sensibles.
- La exclusión entre instancias, el inicio efectivo, la recuperación tras caídas y la garantía de no duplicar lanzamientos requieren diseño y aprobación D04/D05. Sin esa garantía el adaptador real permanece deshabilitado.

### Consultar ejecución

`GET /api/v1/student-synchronizations/{executionId}`

- Super admin autenticado y autorizado; `401`/`403` cuando corresponda; `404` si el identificador no existe o no está disponible según política aprobada.
- Respuesta propuesta: `executionId`, `status` (`pending`, `running`, `completed`, `partial`, `failed`), `startedAt`, `finishedAt` cuando corresponda, y `counts` con `created`, `contactUpdated`, `unchanged` y `failed`. `created` cuenta identidades nuevas; `contactUpdated`, existentes en los que se actualizó únicamente `HubspotContactId`; `unchanged`, existentes sin modificación porque su contacto único no cambió; `failed`, negocios identificados que no pudieron procesarse. Las cuentas son mutuamente excluyentes y por negocio, nunca por contacto ni página. Los nombres son una propuesta del contrato sujeta a T002.
- `completed` exige lectura completa y cero fallos, incluso si todos los negocios quedaron sin cambios. `partial` indica negocios procesados correctamente y datos incompletos o fallos; `failed` indica que no pudo completarse y no hubo negocios procesados correctamente. Si una página falla antes de identificar todos los negocios, los conteos no representan el total del origen; el estado debe reflejarlo. No exponer identificadores personales ni respuesta CRM cruda en mensajes.
- Persistencia, retención y tratamiento de caída o ejecución abandonada: D04/D05. Estado de proceso en memoria no es garantía suficiente para producción distribuida.

### Consultar perfil en vivo

`GET /api/v1/students/{studentId}/profile` — ruta propuesta sujeta a contrato compartido con HUB-02.

- Requiere autorización de servidor por acción y registro. Respuesta con solo identificadores y campos de perfil expresamente aprobados por D02, consultados en HubSpot para cada solicitud. No se definen nombres ni propiedades externas hasta aprobar el mapeo.
- `401`/`403` acceso rechazado; `404` identidad inexistente según política aprobada; `503`/`502` perfil temporalmente indisponible o fallo del origen. Sin datos de perfil guardados como sustituto de la consulta. No exponer credenciales, información no autorizada o trazas internas.
- El caso de uso accede al perfil mediante un puerto que recibe los identificadores vigentes de negocio y contacto, manteniendo la autorización por acción y registro fuera del adaptador. En HUB-01 el adaptador consulta HubSpot en cada solicitud. El puerto deja un punto de extensión para una memoria caché futura prevista para actualización cada dos horas; D06 de `plan.md` debe resolver sus políticas antes de habilitarla.

## Límite interno API ↔ worker

- La API es el límite de acceso a datos del Hub; el worker no se conecta directamente a su base de datos. Se propone un adaptador de inicio desde la API y una interfaz interna separada para que el worker comunique su ejecución y candidatos de sincronización. La forma exacta de invocación y transporte depende de D05 y no es una autorización para desplegar infraestructura.
- Cada solicitud interna se autentica y autoriza con identidad de servicio aprobada y con ámbito mínimo por ejecución. La clave de HubSpot no sirve para autenticar este contrato. El cliente nunca obtiene secretos ni puede suplantar al worker. Separar endpoints internos de los de usuario; versionar sus contratos y determinar política CSRF según el esquema de sesión elegido.
- El contrato interno debe transmitir `executionId`, estado de completitud de lectura, candidatos mínimos con `HubspotDealId`, IDs de contacto distintos y metadatos aprobados para elegibilidad/estado. La API aplica las reglas por negocio y devuelve resultados sanitizados de creado/contacto actualizado/existente sin cambios/fallido, correlacionados sin información personal innecesaria.
- No aceptar resultados como completos cuando faltan páginas/asociaciones ni aplicar una decisión de unicidad de activo sin universo y mapeo aprobados. El contrato debe definir límites de lote, reintento idempotente, correlación, manejo de cambios simultáneos, revocación y coherencia de la lectura antes de implementación. Estas garantías requieren D02/D04/D05; no se especifican aquí como disponibles.
- Worker ejecutable en solución separada incluido en HUB-01. Alojamiento, programación nocturna, reintento programado y despliegue corresponden a una tarea futura. Las reglas de identidad son las mismas para inicio manual y futuro inicio programado.

## Integración de lectura HubSpot

- Identificadores externos son cadenas opacas. Selección restringida al pipeline `713763098` y a los criterios de cohorte aprobados; incluir negocios activos e históricos elegibles. No asumir que histórico significa archivado.
- Leer todas las páginas de negocios y asociaciones necesarias; si un negocio tiene cero o más de un contacto distinto, contar como fallido y no alterar identidad existente. Crear el estudiante cuando el negocio aún no exista; si ya existe y el contacto único es el mismo, no ejecutar actualización. Si el contacto único es diferente, actualizar exclusivamente `HubspotContactId`, conservando los otros datos y relaciones del negocio.
- HubSpot puede responder con limitación o errores transitorios: reintentos acotados y con demora, considerar `Retry-After` cuando aplique y conservar resultado incompleto si no se recupera. Campos, permisos, valores de estado, tratamiento de archivados y límites específicos requieren D02.
- Fuente de referencia: [CRM Search](https://developers.hubspot.com/docs/api-reference/latest/crm/search-the-crm) y [asociaciones](https://developers.hubspot.com/docs/api-reference/latest/crm/associations/associate-records/guide). HUB-01 no escribe en HubSpot.
