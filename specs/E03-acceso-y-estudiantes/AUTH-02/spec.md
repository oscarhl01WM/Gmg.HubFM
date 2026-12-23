# Feature Specification: Aplicar permisos de lectura y edición por perfil

**Feature Branch**: `OH_AUTH-02_Permisos-lectura-edición-perfil`

**Created**: 2026-12-22

**Status**: Draft

**Input**: Backlog E03, historia AUTH-02 y criterios AUTH-02-AC01–AC04; decisiones aprobadas ACC-01–ACC-08.

## Clarifications

### Session 2026-12-22

- Q: ¿Qué fuente y regla de correspondencia debe determinar la cartera de cada negocio para autorizar su edición? → A: El feature propietario del mapeo compara el correo completo del propietario CRM con el correo de la cuenta local de Coordinación, sin distinguir mayúsculas ni aplicar otras normalizaciones, conforme a SEC-01. Guarda el `APP_USER.Id` local en `BUSINESS`; AUTH-02 autoriza comparando IDs y, si el propietario local no resuelve a una Coordinación activa, no concede edición basada en cartera. HUB-01 sincroniza las identidades de estudiante y no implementa este mapeo de propietario.
- Q: ¿Qué regla de fechas debe determinar si una cobertura temporal autoriza editar un negocio? → A: Se usan fechas de Costa Rica con inicio y fin inclusivos.
- Q: ¿Puede haber coberturas con fechas coincidentes para la misma cartera y distintas personas delegadas? → A: Sí; ambas personas delegadas pueden editar durante sus respectivas coberturas vigentes.
- Q: Si se cambian las fechas de una cobertura después de creada, ¿cómo debe afectar el permiso de edición? → A: El nuevo rango aplica solo a operaciones posteriores; se conserva el historial de autorizaciones pasadas.
- Q: ¿Qué plazo debe conservarse el registro de permisos, accesos y cambios de cobertura? → A: El plazo queda pendiente de política institucional; no se configura purga automática hasta que Fundación Monge y TI aprueben la retención.
- Q: ¿Cómo resuelve AUTH-02 la cartera de un negocio si la sincronización CRM aún no existe? → A: AUTH-02 recibe el ID local del propietario (`APP_USER.Id`) guardado por el feature de negocio/sincronización. El emparejamiento con HubSpot se implementa en otro feature; la correspondencia aprobada por email se aplica allí. AUTH-02 no necesita el objeto ni la propiedad CRM.
- Q: ¿Qué ocurre con el permiso transversal ante cambios de rol y estado de cuenta? → A: Limpiar el permiso al dejar Coordinación; rechazar cambios para una cuenta inactiva; tras reactivarla, mantenerlo desactivado hasta una concesión nueva de Super admin.
- Q: ¿Qué accesos de lectura se auditan? → A: Registrar solo lecturas denegadas; las lecturas permitidas no generan evento.

## Integración con HUB-01

HUB-01 ya entrega `GET /api/v1/students` y `GET /api/v1/students/{id}/profile`. AUTH-02 aplicará el evaluador del servidor a esas lecturas: Super admin y Coordinación activos pueden consultar cualquier estudiante, y la decisión no concede edición. La solicitud se autoriza antes de consultar el estado o perfil en HubSpot; el actor se obtiene de la sesión del Hub y no del cliente.

HUB-01 conserva en `STUDENT` el ID local del registro y los IDs opacos de negocio/contacto de HubSpot. No almacena el `APP_USER.Id` propietario local que necesita la edición por cartera. AUTH-02 no deduce ese ID desde `coordinador_a_cargo`, el nombre mostrado ni el correo devuelto por HubSpot. Hasta que el feature propietario del mapeo entregue ese dato, la autorización de edición por cartera se prueba con contextos sintéticos; AUTH-02 no añade operaciones de edición de estudiantes o negocios.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Consultar y editar negocios autorizados (Priority: P1)

Como persona de Coordinación, quiero consultar estudiantes de cualquier coordinación y editar los negocios activos de mi cartera o de una cobertura vigente para trabajar con la información que me corresponde sin modificar registros ajenos o históricos.

**Why this priority**: Define el acceso cotidiano de Coordinación y protege los datos de cada negocio.

**Independent Test**: Con cuentas y negocios sintéticos de dos coordinaciones, comprobar lectura entre carteras, edición de cartera propia, denegación de edición ajena sin autorización y solo lectura para negocios históricos.

**Acceptance Scenarios**:

1. **Given** una persona activa de Coordinación autenticada, **When** consulta estudiantes, **Then** puede leer fichas de cualquier coordinación y filtrar por la cartera que le interesa.
2. **Given** las rutas de lista y ficha de HUB-01, **When** una persona activa de Coordinación o Super admin las solicita directamente, **Then** la API aplica el evaluador de AUTH-02 antes de leer datos de HubSpot; una lectura permitida no crea evento y una lectura denegada con actor identificable se registra antes de responder.
3. **Given** un negocio Activo asociado a la cartera propia y con propietario local resuelto, **When** la persona realiza una operación de edición que le corresponde, **Then** el cambio se permite.
4. **Given** un negocio Activo de otra cartera sin cobertura vigente ni permiso individual de edición transversal, **When** la persona intenta cambiar datos asociados al negocio, **Then** el cambio se deniega y no altera el registro.
5. **Given** un negocio Activo de otra cartera cubierto por una autorización vigente, **When** la persona delegada realiza una operación permitida sobre ese negocio entre las fechas de inicio y fin de Costa Rica, **Then** el cambio se permite en ambos días, inclusive.
6. **Given** dos coberturas con fechas coincidentes sobre la misma cartera y con distintas personas delegadas, **When** ambas personas editan negocios activos durante sus coberturas, **Then** ambas operaciones se autorizan sin prioridad entre delegaciones.
7. **Given** un negocio histórico, **When** cualquier perfil intenta modificarlo, **Then** el cambio se deniega y se conserva el registro en solo lectura.
8. **Given** un campo originado en HubSpot, **When** cualquier perfil intenta cambiarlo desde el Hub, **Then** el campo permanece de solo lectura y no se envía una escritura a HubSpot.

---

### User Story 2 - Usar el permiso individual de edición transversal (Priority: P1)

Como persona de Coordinación con permiso individual de edición transversal, quiero editar datos del Hub en negocios activos de cualquier coordinación para apoyar la atención de los casos que me asignen.

**Why this priority**: Permite apoyo entre carteras sin convertir una autorización adicional en un tercer rol ni ampliar la administración global.

**Independent Test**: Comparar dos cuentas de Coordinación iguales salvo por el permiso individual y verificar que solo la cuenta autorizada pueda editar negocios activos de otra cartera; confirmar que la autorización no habilite cambios en negocios históricos ni administración global.

**Acceptance Scenarios**:

1. **Given** una persona activa de Coordinación con permiso individual vigente, **When** edita datos locales del Hub en un negocio Activo de cualquier coordinación, **Then** la operación se permite.
2. **Given** un Super admin cambia el permiso transversal de una cuenta de Coordinación, **When** confirma la concesión o el retiro, **Then** el cambio queda aplicado y trazado; si cancela la confirmación, el permiso no cambia.
3. **Given** la misma persona de Coordinación, **When** intenta modificar usuarios, perfiles, parámetros generales o administrar coberturas de otras carteras, **Then** la operación se deniega.
4. **Given** la misma persona, **When** administra una cobertura sobre su propia cartera conforme a las reglas de cobertura, **Then** conserva las facultades de Coordinación sobre esa cartera; el permiso transversal no cambia el alcance ni la titularidad de la cobertura.
5. **Given** una persona de Coordinación sin ese permiso individual, **When** intenta editar otra cartera sin cobertura vigente, **Then** la operación se deniega.
6. **Given** una cuenta de Coordinación que cambia a otro rol o está inactiva, **When** se cambia el rol o se intenta conceder/retirar el permiso, **Then** el permiso se limpia al salir de Coordinación, los cambios dirigidos a cuentas inactivas se rechazan y una reactivación no restaura el permiso sin una concesión nueva.

---

### User Story 3 - Administrar operaciones globales con Super admin (Priority: P1)

Como Super admin, quiero administrar los datos permitidos de negocios activos, las cuentas y todas las coberturas para gestionar el Hub con trazabilidad y respetar los límites de acceso de cada registro.

**Why this priority**: Super admin mantiene las funciones de gobierno del Hub y la atención global de datos sin poder alterar negocios históricos.

**Independent Test**: Con una cuenta Super admin y datos sintéticos de varias carteras, comprobar edición de negocios activos, administración de cuentas y coberturas, registro de cambios y denegación sobre negocios históricos.

**Acceptance Scenarios**:

1. **Given** un Super admin activo y autenticado, **When** modifica datos permitidos de un negocio Activo de cualquier cartera, **Then** la operación se permite.
2. **Given** un Super admin activo y autenticado, **When** administra cuentas o coberturas de cualquier coordinación, **Then** la operación se permite conforme a las reglas de AUTH-01 y AUTH-03 y queda trazada.
3. **Given** una cobertura creada por Super admin sobre la cartera de una coordinación, **When** la coordinación cubierta actualiza o revoca esa cobertura, **Then** la operación se permite y conserva su historial.
4. **Given** una cobertura cuyas fechas fueron modificadas, **When** se evalúa una operación de edición posterior, **Then** se usa el rango nuevo y no se reevalúan las operaciones pasadas.
5. **Given** un Super admin activo y autenticado, **When** intenta modificar un negocio histórico, **Then** la operación se deniega.
6. **Given** una operación protegida permitida o denegada que intenta modificar datos, **When** se registra la decisión, **Then** el evento identifica actor cuando esté disponible, fecha, acción, registro afectado y base estructurada de autorización; incluye el motivo disponible, no guarda secretos y no se purga automáticamente mientras el plazo de retención siga pendiente.
7. **Given** una persona que no es Super admin, **When** intenta administrar cuentas o parámetros globales, **Then** el servidor deniega la operación.

---

### User Story 4 - Hacer cumplir los permisos en cada acción (Priority: P1)

Como persona usuaria del Hub, quiero que las acciones y vistas disponibles correspondan a mis permisos para entender lo que puedo hacer y que una ruta directa no permita saltarse las restricciones.

**Why this priority**: La autorización debe proteger los datos aun si alguien intenta una acción desde un enlace, una pantalla o una operación masiva.

**Independent Test**: Para cada perfil, permiso adicional, estado de cuenta, estado del negocio y cartera, intentar las acciones autorizadas y no autorizadas desde la interfaz y mediante una solicitud directa; verificar el resultado y que no haya cambios no autorizados.

**Acceptance Scenarios**:

1. **Given** una persona autenticada con permisos conocidos, **When** abre la navegación del Hub, **Then** solo ve las vistas permitidas para su rol y su permiso individual.
2. **Given** una persona sin autorización para una acción, **When** intenta ejecutarla directamente aunque la interfaz no la ofrezca, **Then** el servidor la deniega sin cambiar datos.
3. **Given** una cuenta desactivada o sin sesión válida, **When** intenta consultar o cambiar datos protegidos, **Then** no obtiene acceso.
4. **Given** una operación grupal con negocios para los que la persona tiene permisos distintos, **When** confirma el lote, **Then** se valida cada negocio por separado, no se amplían permisos a partir de la selección y se informan los registros omitidos con su motivo.

### Edge Cases

- Una cuenta de Coordinación puede consultar un negocio de otra cartera, pero la lectura no le concede permiso de edición.
- La selección grupal contiene negocios propios, ajenos, históricos o sin autorización evaluable; cada registro conserva su propio resultado de autorización.
- Una cobertura vence o se revoca mientras hay una sesión abierta; las operaciones posteriores deben usar la autorización vigente, no una copia obsoleta del permiso. Si se modifica el rango, las operaciones posteriores usan el rango nuevo y las decisiones pasadas permanecen en el historial.
- El ID propietario local de `BUSINESS` falta o no resuelve a una cuenta; no se concede edición propia ni por cobertura. Si la cuenta propietaria está inactiva, se deniega su edición propia, pero una cobertura vigente de otra persona se evalúa con ese ID de cartera. El mapeo desde correo CRM pertenece al feature propietario del mapeo; HUB-01 conserva IDs externos de negocio/contacto y no decide propiedad local. El permiso transversal y Super admin se evalúan por separado.
- El permiso individual transversal se otorga o retira mientras la persona mantiene una sesión; la operación siguiente debe usar el estado vigente de ese permiso.
- Un negocio histórico no se vuelve editable por ser administrado por Super admin ni por tener una asignación de cobertura.
- Un usuario intenta editar campos provenientes de HubSpot; estos permanecen de solo lectura.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El servidor solo permite acceso a una cuenta activa con una sesión válida; la desactivación o la falta de sesión impide consultar y cambiar datos protegidos.
- **FR-002**: El Hub mantiene exactamente dos roles principales, Super admin y Coordinación. El permiso individual de edición transversal es una autorización adicional para Coordinación, no un tercer rol.
- **FR-003**: Coordinación puede consultar estudiantes y negocios de cualquier cartera; consultar un registro no concede permiso de modificación. Las rutas actuales de HUB-01 para lista y ficha de estudiantes deben aplicar la autorización de servidor de AUTH-02 antes de leer datos de perfil.
- **FR-004**: Coordinación puede modificar datos locales del Hub asociados a negocios activos de su propia cartera. La pertenencia se determina comparando el ID del propietario local en `BUSINESS` con el `APP_USER.Id` del actor de Coordinación activo. El feature propietario del mapeo asigna ese ID mediante la correspondencia por correo aprobada; HUB-01 no lo establece y AUTH-02 no consulta ni mapea directamente HubSpot. Si el ID local falta o no se resuelve a una cuenta activa de Coordinación, no se concede edición basada en cartera.
- **FR-005**: Coordinación puede modificar un negocio activo de otra cartera solo durante una cobertura vigente, desde la fecha de inicio hasta la fecha de fin de Costa Rica inclusive, o cuando tenga el permiso individual de edición transversal; cada acción se autoriza para el negocio afectado.
- **FR-006**: Super admin puede modificar los datos permitidos del Hub asociados a cualquier negocio activo de cualquier coordinación.
- **FR-007**: Los negocios históricos permanecen en solo lectura para todos los perfiles, incluido Super admin, y no se hacen editables por cobertura ni por permiso individual transversal.
- **FR-008**: El permiso individual transversal permite a una persona de Coordinación modificar datos locales del Hub de cualquier negocio activo, incluidas notas CECI; no concede administración de usuarios, perfiles, coberturas globales ni parámetros generales. La persona conserva sus facultades propias de Coordinación para gestionar coberturas de su cartera.
- **FR-009**: Solo Super admin puede crear, editar, desactivar o reactivar cuentas, administrar perfiles, otorgar o retirar el permiso individual transversal y cambiar parámetros generales. Cada concesión o retiro del permiso transversal requiere confirmación y queda trazado. El permiso se limpia al cambiar desde Coordinación a otro rol; la API rechaza concesiones/retiros para cuentas inactivas y, al reactivar una cuenta, el permiso queda apagado hasta una nueva concesión. La gestión de cuentas sigue las reglas de AUTH-01.
- **FR-010**: La coordinación cubierta puede crear, consultar, editar y revocar coberturas de su propia cartera, incluso si la cobertura fue creada por Super admin. La persona delegada puede consultar sus coberturas recibidas y ver quién las otorgó, fechas y estado, pero no puede editarlas ni revocarlas. Super admin puede crear, consultar, editar y revocar coberturas de cualquier cartera, incluidas las creadas por Coordinación. Las coberturas vencen al terminar su rango; revocar requiere confirmación y conserva registro e historial. Dos coberturas de la misma cartera pueden solaparse para distintas personas delegadas; cada persona puede editar negocios activos durante su propia cobertura vigente, sin prioridad automática. Si se modifican las fechas, el rango nuevo se aplica a autorizaciones posteriores y no reescribe el historial de acciones previas. Los flujos se especifican en AUTH-03.
- **FR-011**: La navegación muestra únicamente las vistas permitidas: Cobertura temporal para Coordinación; Usuarios y coberturas y Tipos de actividad para Super admin. Los permisos individuales no alteran esta separación de vistas.
- **FR-012**: El servidor valida autorización por acción y negocio en cada operación protegida. Las rutas `GET /api/v1/students` y `GET /api/v1/students/{id}/profile` de HUB-01 obtienen el actor de la sesión, consultan el evaluador antes de leer datos CRM y registran solo las lecturas denegadas. Ocultar un control en la interfaz no sustituye esa validación; los intentos no autorizados se rechazan sin producir cambios.
- **FR-013**: Las operaciones grupales verifican cada negocio de forma independiente. No heredan permisos por selección, informan los registros omitidos y el motivo, y no cambian los registros no autorizados.
- **FR-014**: Los cambios de permisos, cuentas, coberturas y datos protegidos, las decisiones permitidas o denegadas de mutación y las decisiones denegadas de lectura conservan como mínimo actor cuando se pueda identificar, fecha, acción y registro afectado; cada decisión de autorización registra además una base estructurada y el motivo cuando esté disponible. Las lecturas permitidas no generan evento. Los eventos no incluyen contraseñas, enlaces, tokens, credenciales ni contenido sensible innecesario. Mientras se aprueba el plazo de retención, no se configura purga automática.
- **FR-015**: Los campos originados en HubSpot permanecen de solo lectura y las autorizaciones de este alcance no cambian el propietario ni escriben datos en HubSpot.

### Key Entities *(include if feature involves data)*

- **Cuenta de usuario**: persona activa o desactivada, con exactamente un rol principal y, para Coordinación, un permiso individual de edición transversal opcional.
- **Estudiante de HUB-01**: identidad local con su ID interno y los identificadores de negocio/contacto de HubSpot; sus rutas de lista y ficha se autorizan por sesión y rol con el evaluador de AUTH-02. El modelo actual no incluye el ID local del propietario.
- **Negocio del Hub**: registro asociado a un contacto, con el identificador `APP_USER.Id` del propietario local persistido por el feature propietario del mapeo y un estado que determina si admite edición o permanece histórico. La relación local se usa para autorizar; AUTH-02 no la deriva de campos de perfil CRM.
- **Cobertura temporal**: autorización con cartera cubierta, persona delegada, rango de vigencia y estado; conserva su historial y no cambia el propietario de HubSpot.
- **Evento de seguridad**: actor, fecha, acción, resultado, registro afectado, base estructurada de autorización y motivo cuando esté disponible, sin secretos ni contenido sensible innecesario.

## Chequeo de constitución *(obligatorio)*

**Versión de la constitución revisada**: 3.1.0.

| Tema | Aplicación a esta feature y referencias |
|------|------------------------------------------|
| Alcance y trazabilidad | AUTH-02 y AUTH-02-AC01–AC04 del backlog; reglas ACC-01–ACC-08, ASI-08, EST-07 y ALC-05. Buzones, historial de correo y cualquier historia ajena al Hub quedan excluidos. AUTH-01 administra cuentas; AUTH-03 detalla coberturas. |
| Datos y reglas de negocio | La fila autorizable representa un negocio, no solo un contacto (EST-01). Solo negocios activos se editan; históricos quedan en solo lectura (ACC-02–ACC-03). HUB-01 ya conserva identidad de estudiante y expone lista/ficha, pero no persiste `APP_USER.Id` propietario. AUTH-02 integra la política en las lecturas existentes y autoriza edición por ID local cuando el feature propietario del mapeo lo entregue; no infiere propiedad desde CRM. |
| Seguridad, permisos y privacidad | Se exigen cuenta activa, autenticación propia del Hub, dos roles principales y permiso transversal individual (SEC-01, ACC-01–ACC-04). La autorización se comprueba por acción y negocio en el servidor. Se registran cambios sin secretos ni información innecesaria (SEC-03, ALC-05). |
| Arquitectura y límites | El frontend consume la API y no accede directamente a datos. La API mantiene la autenticación y autorización propias del Hub. La composición y los límites de proyectos aprobados se detallan en TEC-01; esta especificación no escoge mecanismos de implementación. |
| HubSpot, IA y efectos externos | Los datos CRM son de solo lectura; el permiso no cambia propietarios ni activa escrituras en HubSpot (ACC-04, EST-07, INT-02). No se usa IA ni se incorpora otro efecto externo. |
| Interfaz y accesibilidad | La navegación refleja ACC-08 sin usar controles visuales como sustituto de seguridad. Las vistas deben seguir el sistema visual, ser responsivas y accesibles por teclado, foco, contraste y etiquetas (principio VI). |
| Pruebas unitarias y documentación | Cubrir la matriz de autorización, cuenta desactivada, negocios históricos, permisos individuales, coberturas, operaciones grupales y errores con pruebas unitarias (principio VII). Documentar permisos y decisiones pendientes. La estrategia de integración y extremo a extremo sigue sin definirse. |

## Decisiones pendientes *(obligatorio)*

| ID y fuente | Decisión o conflicto | Responsable | Impacto | Trabajo bloqueado y trabajo que puede avanzar | Estado / resolución |
|-------------|----------------------|-------------|---------|-----------------------------------------------|---------------------|
| P-06; EST-07; AUTH-02-AC01 | HUB-01 ya sincroniza IDs de negocio/contacto y proporciona lista/ficha, pero no resuelve ni guarda el propietario CRM en `APP_USER.Id`. El feature propietario del mapeo resolverá esa relación y la guardará en `BUSINESS`; AUTH-02 recibe y compara IDs locales, sin consultar HubSpot ni escoger el objeto/propiedad CRM. | Responsables del feature propietario del mapeo, administración CRM y TI | La carga del ID local es necesaria para habilitar edición real por cartera, pero no bloquea las lecturas HUB-01 ni la política AUTH-02. | AUTH-02 integra lectura, implementa el evaluador por ID local y deniega edición propia cuando falte/no se resuelva el propietario. | El feature propietario del mapeo debe poblar el ID local antes de habilitar edición basada en cartera con datos sincronizados. | Dependencia externa parcial; no bloquea la lectura ni el evaluador reusable. |
| AUTH-02-P01; AUTH-03; ACC-05; PRO-09 | Quedó definido usar fechas de Costa Rica con inicio y fin inclusivos, permitir coberturas solapadas para distintas personas delegadas y aplicar las fechas modificadas solo a autorizaciones posteriores sin reescribir el historial (decisiones del responsable, 2026-12-22). La observación PRO-09 del prototipo no es una regla aprobada. | Fundación Monge y TI | Define si un cambio de fechas afecta accesos posteriores o la historia de autorización. | No queda trabajo de autorización bloqueado por esta decisión; AUTH-03 debe reflejar las mismas reglas de cobertura. | Resuelto por las clarificaciones del 2026-12-22. |
| P-12; SEC-03; ALC-05 | Definir el plazo final de retención de eventos de acceso y cambios de permisos. Hasta que Fundación Monge y TI lo aprueben, no se configura purga automática (clarificación del responsable, 2026-12-22). | Fundación Monge, TI y responsables de datos | Afecta cuánto tiempo se conservan eventos de auditoría. | Se pueden registrar actor, fecha, acción, registro y motivo disponible. La configuración del plazo final de retención queda bloqueada hasta la aprobación institucional. | Plazo final pendiente; regla interina de no purga automática aprobada. |
| AUTH-02-P02; FR-002/FR-009 | Quedó aprobado limpiar el permiso transversal al cambiar una cuenta fuera de Coordinación; volver a Coordinación no restituye la concesión. | Responsable del producto y TI | Evita reactivar permisos anteriores al cambiar de rol. | No bloquea otros casos de autorización. | Implementar limpieza transaccional junto con el cambio de rol. | Resuelto por el responsable; 2026-12-22. |
| AUTH-02-P03; FR-009 | Quedó aprobado rechazar concesiones/retiros para cuentas inactivas. Tras reactivar una cuenta, el permiso permanece desactivado hasta una nueva concesión de Super admin. | Responsable del producto y TI | Determina elegibilidad del objetivo y evita reactivar permisos previos. | No bloquea otros casos de autorización. | Restablecer el permiso durante la transición de reactivación y validar el objetivo en el servicio. | Resuelto por el responsable; 2026-12-22. |
| AUTH-02-P04; FR-014; P-12 | Quedó aprobado registrar solo decisiones denegadas de lectura; las permitidas no producen eventos. | Responsable del producto, Fundación Monge y TI | Define los eventos necesarios en las consultas protegidas. | Los cambios y decisiones de mutación se auditan conforme a FR-014. | Los consumidores de la política deben registrar denegaciones de lectura antes de responder. | Resuelto por el responsable; 2026-12-22. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: En el 100 % de los casos sintéticos y de las lecturas de lista/ficha integradas con HUB-01, la decisión de acceso coincide con ACC-01–ACC-08. La cobertura productiva requiere AUTH-03; la edición por cartera sobre registros sincronizados requiere que el feature propietario del mapeo persista el `APP_USER.Id` del propietario.
- **SC-002**: El 100 % de las operaciones sin autorización se rechaza y deja cero cambios en los datos afectados, incluso al intentar la acción por una ruta directa o dentro de un lote.
- **SC-003**: El 100 % de los registros modificados por operaciones administrativas o protegidas, y de las decisiones de autorización de mutación o lectura denegada, cuenta con actor cuando esté disponible, fecha, acción y registro afectado; cada decisión incluye base estructurada de autorización. Ningún evento contiene contraseñas, enlaces, tokens o credenciales.
- **SC-004**: En todos los casos de operación grupal, cada negocio recibe su propia decisión de autorización; el 100 % de los registros omitidos permanece sin cambios y tiene un motivo informado.
- **SC-005**: Al menos 9 de cada 10 tareas representativas de consulta permiten a una persona de Coordinación distinguir un registro legible de uno que puede editar sin asistencia de Super admin; ninguna tarea de aceptación permite modificar un negocio histórico. HUB-01 permite validar el acceso a lista/ficha y la lectura entre carteras. Medir la distinción completa de lectura/edición queda pendiente hasta contar con el propietario local, AUTH-03 y controles de edición en las features que los implementen.

## Assumptions

- La cuenta, el estado activo y el rol principal provienen de la identidad propia del Hub descrita en AUTH-01.
- La cobertura temporal se administra según ACC-05–ACC-07; su vigencia usa fechas de Costa Rica con ambos extremos inclusivos, admite solapamientos para distintas personas delegadas y aplica los cambios de rango solo a autorizaciones posteriores. AUTH-03 define sus operaciones conforme a estas mismas reglas.
- AUTH-02 autoriza por el ID local del propietario guardado en `BUSINESS` y comparado con el `APP_USER.Id` del actor. El feature propietario del mapeo resuelve el correo CRM a la cuenta local según SEC-01; HUB-01 no aporta ese dato. Sin ID local válido, no se concede edición por cartera; Super admin, el permiso transversal y una cobertura vigente se evalúan por separado.
- El plazo final de retención de eventos sigue pendiente de aprobación de Fundación Monge y TI; no se automatiza la purga mientras tanto.
- Las operaciones cubiertas incluyen los datos locales asociados al negocio, como asignaciones y resultados; las reglas específicas de cada función mantienen sus propios requisitos de negocio.
- La administración de tipos de actividad y otros parámetros globales permanece reservada a Super admin; el permiso transversal no la habilita.
- HUB-01 proporciona las rutas de lista/ficha de estudiantes; AUTH-02 integra allí la autorización de lectura, pero no crea rutas de edición ni modifica el modelo/sincronización de estudiantes. La consulta y administración de coberturas dependen de AUTH-03; otros tipos de actividad y ediciones de negocio dependen de sus features propietarias.
