# Contratos propuestos: Hub, worker y HubSpot

**Estado: sincronización manual local en Development; validación integral pendiente.** Los endpoints de sincronización y la lectura base de perfil reutilizan la sesión real de Super admin. Los campos, incluido el apellido, y su presentación ya se confirmaron en una etapa anterior. HUB-02 completará la extensión del perfil con apellido, la lista con búsqueda y filtro de coordinación, y la resolución CRM del owner por correo de la cuenta autenticada; su validación real se hará durante la implementación de HUB-02. La edición y sus permisos no están habilitados. Los modelos de esta página son DTOs, no entidades internas; la configuración y el despliegue para ambientes compartidos siguen pendientes.

### Lectura local de desarrollo

`POST /api/v1/development/hubspot-preview` está registrado solo en Development y requiere la sesión real de Super admin. Además restringe cliente y host a loopback, exige un origen permitido y el encabezado `X-Hub-Local-Preview: 1`. El worker usa `--preview-json` y sus User Secrets; el resultado contiene conteos agregados, sin guardar estudiantes ni escribir en HubSpot. El bloqueo de esta lectura de diagnóstico es en memoria; la sincronización de estudiantes usa una exclusión SQL distinta. Falta validar el recorrido con la configuración local real.

## API pública del Hub

### Iniciar la sincronización

`POST /api/v1/student-synchronizations`

- Requiere autenticación y autorización `Super admin` en servidor. Sin parámetros CRM ni credenciales desde el navegador. En la implementación local, la API comprueba la cuenta dentro de la transacción de cada candidato: si está desactivada o pierde el rol, detiene antes del siguiente cambio y conserva lo ya guardado; los no procesados no se cuentan como procesados. Cerrar o vencer la sesión no detiene la ejecución si la cuenta sigue activa y autorizada. La garantía requiere validación contra SQL Server.
- En Development, `202 Accepted` devuelve `Location: /api/v1/student-synchronizations/{executionId}` y `{ "executionId": "...", "status": "running" }`. Antes de aceptarla, la API comprueba que existe el worker compilado y adquiere exclusión SQL; un fallo posterior de arranque se refleja en el estado de la ejecución.
- `401` no autenticado, `403` no autorizado, `409` ya hay ejecución activa, `503` ejecución deshabilitada o infraestructura no disponible. Errores mediante ProblemDetails sin detalles sensibles.
- La implementación local mantiene un bloqueo de aplicación de SQL Server por sesión y verifica su vigencia dentro de cada transacción; al consultar o iniciar otra ejecución recupera como incompletas las ejecuciones abandonadas si puede adquirir el bloqueo. La concurrencia, recuperación y operación en ambientes compartidos siguen pendientes de validación D04/D05.

### Consultar ejecución

`GET /api/v1/student-synchronizations/{executionId}`

`GET /api/v1/student-synchronizations/latest` recupera la ejecución más reciente para volver a mostrarla al abrir la página; responde `204` si todavía no existe ninguna. Ambos endpoints requieren sesión Super admin y solo se registran en Development.

- Super admin autenticado y autorizado; `401`/`403` cuando corresponda; `404` si el identificador no existe o no está disponible según política aprobada.
- En Development devuelve `executionId`, `status` (`pending`, `running`, `completed`, `partial`, `failed`), `startedAt`, `finishedAt` cuando corresponda, y `counts` con `created`, `contactUpdated`, `unchanged` y `failed`. `created` cuenta identidades nuevas; `contactUpdated`, existentes en los que se actualizó únicamente `HubspotContactId`; `unchanged`, existentes sin modificación porque su contacto único no cambió; `failed`, negocios identificados que no pudieron procesarse. Las cuentas son mutuamente excluyentes y por negocio, nunca por contacto ni página.
- `completed` exige lectura completa y cero fallos, incluso si todos los negocios quedaron sin cambios. `partial` indica negocios procesados correctamente y datos incompletos o fallos; `failed` indica que no pudo completarse y no hubo negocios procesados correctamente. Si una página falla antes de identificar todos los negocios, los conteos no representan el total del origen; el estado debe reflejarlo. No exponer identificadores personales ni respuesta CRM cruda en mensajes.
- Persistencia, retención y tratamiento de caída o ejecución abandonada: D04/D05. Estado de proceso en memoria no es garantía suficiente para producción distribuida.

### Listar, buscar y filtrar estudiantes

`GET /api/v1/students` — lista paginada y de solo lectura. Los parámetros de búsqueda y filtro, sus valores y la forma de resolver la coordinación por defecto se especifican en [el contrato de lista HUB-02](../../HUB-02/contracts/students-list.md).

- El usuario de Coordinación inicia filtrado por su cartera. La API obtiene el correo desde la cuenta autenticada del Hub y consulta el propietario de HubSpot por ese correo; usa el `id` del propietario para compararlo con `deal.coordinador_a_cargo`. Super admin inicia sin filtro de coordinación. El navegador no envía correo de usuario ni recibe IDs internos de HubSpot.
- La identidad y autorización se validan en el servidor conforme a ACC-02/03. El filtro por coordinación no sustituye autorización. Los perfiles se consultan en vivo; no se usa una copia local como respuesta ni se escribe en HubSpot.

### Consultar perfil en vivo

`GET /api/v1/students/{studentId}/profile` — consulta base implementada como lectura de solo lectura; HUB-02 debe incorporar al DTO el apellido confirmado y validar el recorrido CRM real.

- Requiere autorización de servidor por acción y registro. ACC-02/03 permiten que ambos roles consulten cualquier estudiante; el DTO devuelve el ID local y campos de perfil autorizados, no los IDs de HubSpot. Los campos confirmados son `firstname`, `lastname` y `cedula` del contacto, y `especialidad`, `coordinador_a_cargo` y `estado` del negocio. `coordinador_a_cargo` es de tipo Usuario de HubSpot y se interpreta como ID de propietario; su nombre se usa para mostrar coordinación. La validación real del acceso al propietario, su estado y las asociaciones se hará durante la implementación de HUB-02. La correspondencia por correo también resuelve el filtro inicial de coordinación; no habilita edición en HUB-02.
- Si HubSpot responde correctamente con campos de perfil vacíos, retornar los campos disponibles y representar los vacíos como ausentes para que el Hub muestre «No disponible», sin inventar valores ni usar datos persistidos. Si no se puede determinar la coordinación, no conceder edición por cartera propia a partir de esa asignación. Esto no convierte un error de consulta en una respuesta exitosa.
- La asignación tampoco concede edición por cartera propia cuando el coordinador está desactivado en HubSpot o no se puede determinar su estado. Las demás autorizaciones se evalúan según sus propias reglas; el acceso real al estado requiere validación técnica en D02.
- `401`/`403` acceso rechazado; `404` identidad inexistente según política aprobada; `503`/`502` perfil temporalmente indisponible o fallo del origen. Sin datos de perfil guardados como sustituto de la consulta. No exponer credenciales, información no autorizada o trazas internas.
- El caso de uso accede al perfil mediante un puerto que recibe los identificadores vigentes de negocio y contacto, manteniendo la autorización por acción y registro fuera del adaptador. En HUB-01 el adaptador consulta HubSpot en cada solicitud. El puerto deja un punto de extensión para una memoria caché futura prevista para actualización cada dos horas; D06 de `plan.md` debe resolver sus políticas antes de habilitarla.

## Límite interno API ↔ worker

- La API es el límite de acceso a datos del Hub; el worker no se conecta directamente a su base de datos. Por decisión del responsable, en Development la API inicia el ejecutable del worker como proceso hijo en el mismo servidor. Este devuelve una lectura completa y candidatos mínimos por su salida privada; no expone un endpoint interno de red. La ejecución nocturna y la identidad operativa para ambientes compartidos siguen pendientes.
- La clave de HubSpot permanece en User Secrets del worker y no autentica al usuario ni al proceso ante el Hub; no viaja por argumentos ni al navegador. La API aplica la autorización propia y los controles de origen/CSRF de AUTH. La protección del canal y la cuenta del proceso en despliegues compartidos requieren validación D05.
- El canal local transmite el estado de completitud y, por negocio, su identificador, un identificador de contacto solo si es elegible y la decisión de elegibilidad. La API aplica los cambios en SQL Server y conserva conteos sanitizados de creado/contacto actualizado/existente sin cambios/fallido; no registra respuestas crudas ni los identificadores de CRM en el resultado público.
- Completar la lectura de todas las páginas y asociaciones del pipeline SoyCambio configurado antes de procesar estudiantes. Si esa lectura es incompleta, informar el fallo sin crear ni actualizar estudiantes y permitir otro intento; los negocios leídos sin procesar no se cuentan como procesados. La regla admite como máximo un negocio activo por contacto dentro de ese pipeline; no consultar ni considerar negocios de otros pipelines. El contrato debe definir límites de lote, reintento idempotente, correlación, manejo de cambios simultáneos, revocación y coherencia de la lectura antes de implementación. Estas garantías requieren D02/D04/D05; no se especifican aquí como disponibles.
- Worker ejecutable en solución separada incluido en HUB-01. Alojamiento, programación nocturna, reintento programado y despliegue corresponden a una tarea futura. Las reglas de identidad son las mismas para inicio manual y futuro inicio programado.

## Integración de lectura HubSpot

- El worker usa la API `2026-09` con una service key obtenida de User Secrets. `--preview` y `--preview-json` son de solo lectura; `--sync-json` entrega candidatos a la API mediante el canal privado para su persistencia local y tampoco modifica HubSpot. En Development, la API de perfiles utiliza el mismo almacén de User Secrets del worker; el cliente conserva temporalmente rutas `/v3/`. Los secretos de otros ambientes requieren configuración aprobada.
- Identificadores externos son cadenas opacas. Selección restringida al pipeline configurado para el ambiente, sin filtrar por el período de permanencia `periodo_de_ingreso` ni imponer un límite automático de registros; incluir negocios activos e históricos elegibles no archivados y excluir los archivados. Si falta un ID válido no se consulta HubSpot. La propiedad interna `estado` identifica un negocio activo con el valor exacto `Activo`; los otros valores mostrados son `Egresado`, `Excluido` y `Retiro voluntario`. Un estado vacío o desconocido causa fallo sin crear ni modificar el negocio local. Un histórico no es necesariamente un deal archivado.
- Leer todas las páginas de negocios y asociaciones necesarias; si un negocio tiene cero o más de un contacto distinto, contar como fallido y no alterar identidad existente. Crear el estudiante cuando el negocio aún no exista; si ya existe y el contacto único es el mismo, no ejecutar actualización. Si el contacto único es diferente, actualizar exclusivamente `HubspotContactId`, conservando los otros datos y relaciones del negocio.
- La búsqueda de HubSpot excluye objetos archivados y el worker no consulta el listado separado de archivados. Si la lectura de negocios incluidos no permite verificar pertenencia o asociaciones, se reportará fallo o ejecución incompleta. La ausencia de un negocio archivado no autoriza borrar identidades locales.
- La búsqueda limita cada consulta a 10.000 resultados. Ante ese umbral el modo local informa lectura incompleta y no inventa una restricción de negocio; la estrategia de paginación para universos mayores sigue pendiente.
- HubSpot puede responder con limitación o errores transitorios: reintentos acotados y con demora, considerar `Retry-After` cuando aplique y conservar resultado incompleto si no se recupera. Campos restantes, permisos y límites específicos requieren D02.
- Fuente de referencia: [CRM Search](https://developers.hubspot.com/docs/api-reference/latest/crm/search-the-crm) y [asociaciones](https://developers.hubspot.com/docs/api-reference/latest/crm/associations/associate-records/guide). HUB-01 no escribe en HubSpot.
