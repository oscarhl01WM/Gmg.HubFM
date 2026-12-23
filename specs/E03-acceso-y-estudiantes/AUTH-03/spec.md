# Especificación de funcionalidad: Delegar cobertura temporal de cartera

**Rama**: `OH_AUTH-03_Delegar_cobertura_temporal_cartera`  
**Creada**: 2026-12-23  
**Estado**: Implementación y pruebas unitarias realizadas; validaciones con SQL, consumidores reales y evaluación de usabilidad pendientes  
**Entrada**: AUTH-03 y AUTH-03-AC01–AC04 del backlog; ACC-05–ACC-08 y decisiones de AUTH-02.

## Clarifications

### Session 2026-12-23

- Q: ¿Qué fechas se pueden elegir al crear o modificar una cobertura temporal? → A: Se permiten fechas pasadas, incluso si toda la cobertura ya venció; los cambios no modifican autorizaciones ni acciones históricas.
- Q: ¿Qué debe poder hacerse con una cobertura que ya fue revocada? → A: No se puede editar; si se necesita otra autorización se crea una cobertura nueva.
- Q: ¿Qué datos se pueden cambiar en una cobertura que aún no ha sido revocada? → A: Solo las fechas; para cambiar participantes se crea otra cobertura.
- Q: ¿Qué estado deben tener las personas al crear una cobertura? → A: Ambas deben tener el rol de Coordinación; la persona delegada debe estar activa y la coordinación cubierta puede estar inactiva.
- Q: ¿Qué debe ocurrir si dos personas modifican las fechas de la misma cobertura al mismo tiempo? → A: Se rechaza el segundo cambio y se indica a la persona que revise la cobertura actualizada antes de volver a guardar.
- Q: Al crear una cobertura, ¿puede ser la coordinación cubierta una cuenta pendiente de activar o reactivar? → A: Sí; también pueden usarse cuentas de Coordinación pendientes de activación o reactivación como cubierta. La delegada debe estar activa.

## Escenarios de usuario y pruebas *(obligatorio)*

### Historia 1: Delegar y administrar mi cartera (Prioridad: P1)

Como persona de Coordinación, quiero conceder a otra coordinación una cobertura por fechas y poder modificarla o revocarla para atender mi cartera durante una ausencia.

**Prioridad**: Permite la continuidad de atención con una autorización acotada y reversible.

**Prueba independiente**: Con cuentas y negocios sintéticos, crear una cobertura, consultar su estado, modificar fechas y revocarla; comprobar permisos e historial en cada paso.

**Escenarios de aceptación**:

1. **Dado** una coordinación autenticada, **cuando** designa otra coordinación y registra un inicio y fin válidos para su propia cartera, **entonces** se guarda la cobertura con sus participantes, fechas, estado y autor.
2. **Dado** una cobertura vigente, **cuando** la persona delegada edita datos permitidos del Hub para un negocio activo de la cartera cubierta, **entonces** la cobertura puede autorizar la acción desde el inicio hasta el fin, ambos inclusive, según la fecha de Costa Rica.
3. **Dado** el día anterior al inicio o posterior al fin, **cuando** se evalúa la cobertura, **entonces** esta no concede edición; la expiración se aplica automáticamente al terminar el último día.
4. **Dado** una cobertura propia, incluso creada por Super admin, **cuando** la coordinación cubierta cambia sus fechas, **entonces** se conserva el cambio y las decisiones posteriores usan el nuevo rango sin reescribir las acciones anteriores.
5. **Dado** una cobertura propia, **cuando** la coordinación cubierta confirma su revocación, **entonces** deja de conceder edición a partir de ese momento y se conserva su historial; si cancela, no cambia.
6. **Dado** una cobertura de otra cartera, **cuando** una coordinación intenta administrarla sin ser la cubierta, **entonces** se deniega la operación aunque tenga permiso transversal.
7. **Dado** un rango sin inicio o fin o con inicio posterior al fin, **cuando** se intenta guardar, **entonces** se rechaza sin cambios y se explica el error.
8. **Dado** un rango válido con fechas anteriores a hoy, incluso si todo el rango ya venció, **cuando** se crea o modifica una cobertura que no ha sido revocada, **entonces** se acepta el rango, se muestra su estado correspondiente y no se modifican autorizaciones ni acciones históricas.
9. **Dado** una cobertura revocada, **cuando** se intenta editarla, **entonces** se rechaza el cambio; si se requiere otra autorización, se crea una cobertura nueva.
10. **Dado** una cobertura no revocada, **cuando** se cambian sus fechas, **entonces** conserva la misma cartera y persona delegada; si se intenta cambiar cualquiera de esas personas, se rechaza el cambio y se debe crear otra cobertura.
11. **Dado** Super admin y una coordinación cubierta inactiva con rol de Coordinación, **cuando** crea una cobertura para una delegada activa con rol de Coordinación, **entonces** la creación se permite según las demás reglas.
12. **Dado** una persona delegada inactiva o una participante que no tiene rol de Coordinación, **cuando** se intenta crear una cobertura, **entonces** se rechaza sin guardar y se informa que las cuentas no cumplen los requisitos.
13. **Dado** que dos personas abren la misma cobertura para cambiar sus fechas, **cuando** la primera guarda y la segunda intenta guardar sobre la versión anterior, **entonces** se rechaza el segundo cambio, se conservan las fechas ya guardadas y se indica a la segunda persona que revise la cobertura actualizada antes de volver a guardar.
14. **Dado** Super admin y una cuenta cubierta con rol de Coordinación pendiente de activación o reactivación, **cuando** crea una cobertura para una delegada activa de Coordinación, **entonces** la creación se permite conforme a las demás reglas.

### Historia 2: Consultar coberturas recibidas (Prioridad: P1)

Como coordinación delegada, quiero consultar las coberturas que recibí para saber qué cartera puedo atender y durante qué fechas.

**Prioridad**: La persona delegada necesita conocer el alcance y vigencia de la autorización.

**Prueba independiente**: Consultar con una cuenta delegada coberturas futuras, vigentes, vencidas y revocadas y comprobar que no pueda administrarlas por ser delegada.

**Escenarios de aceptación**:

1. **Dado** una coordinación con coberturas recibidas, **cuando** abre Cobertura temporal, **entonces** ve la coordinación cubierta, quién otorgó la cobertura, fechas y estado de cada una.
2. **Dado** una persona delegada que no es la coordinación cubierta, **cuando** intenta editar o revocar una cobertura recibida, **entonces** se rechaza la acción y no se modifica el registro.
3. **Dado** una coordinación sin coberturas recibidas, **cuando** abre la sección, **entonces** se presenta un estado vacío comprensible.

### Historia 3: Administrar coberturas globalmente (Prioridad: P1)

Como Super admin, quiero consultar, crear, corregir y revocar coberturas de cualquier cartera para resolver ausencias y errores con trazabilidad.

**Prioridad**: Asegura continuidad administrativa y corrección de autorizaciones.

**Prueba independiente**: Con Super admin y varias carteras sintéticas, crear y modificar una cobertura de cada cartera, confirmar o cancelar una revocación y revisar el historial.

**Escenarios de aceptación**:

1. **Dado** Super admin autenticado, **cuando** entra en Usuarios y coberturas, **entonces** puede consultar y administrar coberturas de cualquier coordinación, incluidas las creadas por otra persona.
2. **Dado** una cobertura, **cuando** Super admin la modifica o confirma su revocación, **entonces** el cambio se aplica y queda registrado con su autor y fecha; si cancela la revocación, no se modifica.
3. **Dado** una persona sin privilegio administrativo sobre una cartera, **cuando** intenta consultar o administrar sus coberturas directamente, **entonces** se deniega el acceso según su relación con el registro.

### Casos límite

- El inicio y el fin pueden ser el mismo día: la cobertura comprende ese día completo en Costa Rica. Se admiten rangos totalmente pasados al crear o modificar una cobertura no revocada.
- Coberturas de la misma cartera pueden solaparse tanto para distintas personas delegadas como para una misma persona delegada: cada una puede autorizar durante su propio rango; la prioridad de atribución para auditoría se define en FR-011.
- Si se cambia un rango o revoca durante una sesión, la siguiente operación usa el estado actual; si existe otra base de autorización válida, se evalúa por separado.
- Los negocios históricos siguen en solo lectura para todos los roles y coberturas; la cobertura no modifica el propietario o responsable en HubSpot.
- Si falta la correspondencia válida de cartera de un negocio, no se concede edición por cobertura. Las autorizaciones independientes se evalúan por sus propias reglas.
- Las cuentas sin sesión válida o desactivadas no acceden a funciones protegidas. Conforme a AUTH-02, una cobertura vigente puede evaluarse aunque la cuenta de la coordinación cubierta esté inactiva. Si la delegada se desactiva o deja Coordinación, o la coordinación cubierta deja ese rol, la cobertura se suspende; vuelve a aplicar cuando se recupera la elegibilidad dentro del rango y no se ha revocado.

### Escenarios adicionales de elegibilidad

1. **Dado** dos coberturas de una misma cartera y delegada con fechas coincidentes, **cuando** se registra la segunda, **entonces** se conserva y cada cobertura vigente puede sustentar la autorización; si se utiliza cobertura como base, se atribuye la más recientemente creada.
2. **Dado** una cobertura vigente cuya delegada se desactiva o deja Coordinación, o cuya cubierta deja Coordinación, **cuando** se intenta usar la cobertura, **entonces** queda suspendida; si la persona recupera elegibilidad dentro del rango y la cobertura no fue revocada, vuelve a aplicar.
3. **Dado** una cobertura vigente cuya coordinación cubierta está inactiva, **cuando** se evalúa la autorización de la delegada, **entonces** la inactividad de la cubierta no impide por sí sola evaluar la cobertura conforme a AUTH-02.
4. **Dado** que Coordinación es responsable de la cartera y además tiene permiso transversal o cobertura, **cuando** modifica un negocio activo, **entonces** se registra únicamente cartera propia como base.
5. **Dado** que Coordinación no es responsable, pero tiene permiso transversal y cobertura vigente, **cuando** modifica un negocio activo, **entonces** se registra únicamente el permiso transversal.
6. **Dado** que Coordinación depende de cobertura y tiene varias vigentes para la misma cartera, **cuando** modifica un negocio activo, **entonces** se registra únicamente la cobertura vigente creada más recientemente y se pueden identificar su creador y el cambio; si la cobertura más reciente deja de estar vigente, se usa la más reciente de las restantes vigentes.
7. **Dado** dos coberturas elegibles con el mismo instante de creación, **cuando** se autoriza por cobertura, **entonces** se escoge una con un desempate estable y la auditoría conserva cuál se utilizó.
8. **Dado** un cambio autorizado por cobertura, **cuando** se modifica o revoca posteriormente esa cobertura, **entonces** se conserva la relación histórica entre la cobertura elegida, su creador y el cambio.

## Requisitos *(obligatorio)*

### Requisitos funcionales

- **FR-001**: Una coordinación autenticada y activa puede crear, consultar, editar y revocar coberturas de su propia cartera, independientemente de quién las creó. Super admin activo puede realizar esas operaciones sobre cualquier cartera.
- **FR-002**: Cada cobertura identifica la coordinación cubierta, la coordinación delegada distinta de la cubierta, fecha de inicio, fecha de fin, autor, estado y cambios. Al crearla, ambas participantes deben tener rol de Coordinación; la persona delegada debe estar activa y la coordinación cubierta puede estar activa, desactivada o pendiente de activación o reactivación. Si no se cumplen estas condiciones, se rechaza la creación sin guardar y se informa el motivo. Ambas fechas son obligatorias y el inicio no puede ser posterior al fin. Al crear o modificar una cobertura no revocada se permiten fechas anteriores al día actual de Costa Rica, incluso cuando todo el rango ya terminó; el rango determina el estado y no cambia autorizaciones ni acciones históricas.
- **FR-003**: La cobertura concede autorización únicamente para datos editables del Hub asociados a negocios activos de la cartera cubierta y solo a la persona delegada, durante el rango inclusivo de fechas de Costa Rica. La autorización de cada acción se comprueba en el servidor.
- **FR-004**: Una cobertura futura aún no concede autorización; una vigente la concede hasta terminar el último día; una vencida o revocada no la concede. La vigencia se consulta de nuevo para cada operación protegida.
- **FR-005**: La revocación requiere confirmación; cancelarla no cambia datos. Revocar conserva el registro e historial y termina la autorización para operaciones posteriores. Una cobertura revocada no se puede editar; para otra autorización se crea una cobertura nueva.
- **FR-006**: Solo se pueden editar las fechas de una cobertura no revocada; la coordinación cubierta y la persona delegada no se pueden cambiar. Para cambiar participantes se crea otra cobertura. Los cambios de fechas se aplican a decisiones posteriores sin alterar acciones o decisiones pasadas. El historial conserva valores anteriores y nuevos, actor y fecha de cada cambio y revocación. Si otra persona guardó cambios desde que se abrió la cobertura para editar, se rechaza el guardado desactualizado sin sobrescribir los datos y se informa que debe revisarse la cobertura actualizada antes de volver a guardar.
- **FR-007**: Se permiten coberturas solapadas de la misma cartera para una misma persona delegada o distintas personas delegadas; basta una cobertura vigente para que se evalúe la autorización por cobertura. La atribución para auditoría sigue FR-011.
- **FR-008**: La persona delegada consulta sus coberturas recibidas con coordinación cubierta, otorgante, fechas y estado, sin facultad de edición o revocación por esa sola condición. No se agrega un indicador adicional de coberturas otorgadas por la persona actual.
- **FR-009**: La navegación presenta Cobertura temporal a Coordinación y la administración global dentro de Usuarios y coberturas a Super admin. La visibilidad no reemplaza la autorización de servidor; el permiso transversal no concede administración global.
- **FR-010**: Los cambios de cobertura y las decisiones de mutación permitidas o denegadas se auditan con actor cuando se conozca, fecha, acción, registro, resultado y base de autorización, y motivo disponible. Las lecturas denegadas se registran; las permitidas no generan evento. La auditoría excluye secretos y datos sensibles innecesarios.
- **FR-011**: Al autorizar una modificación de un negocio activo por Coordinación, registrar exactamente una base válida en este orden: cartera propia, permiso transversal y cobertura temporal. Si se aplica cobertura, elegir la cobertura vigente creada más recientemente entre las que corresponden a la cartera y a la persona delegada; guardar una referencia que permita identificar esa cobertura, su creador y el cambio, aun después de modificarla o revocarla. Si coinciden los instantes de creación, seleccionar de forma estable una de las coberturas empatadas y conservar la selección en el evento; el plan definirá el desempate. Una modificación de fechas no cambia la fecha de creación. Las decisiones denegadas y las operaciones de Super admin conservan su propia base o motivo según AUTH-02; este orden se aplica a las modificaciones autorizadas de Coordinación.
- **FR-012**: La administración de una cobertura exige cuenta y sesión válidas; se rechazan operaciones no autorizadas sin cambiar datos. Si la persona delegada se desactiva o deja de ser Coordinación, o si la coordinación cubierta deja ese rol, la cobertura queda suspendida. Al recuperar la elegibilidad, vuelve a aplicar si está dentro de su rango y no fue revocada. Según AUTH-02 y la aclaración posterior de elegibilidad, el estado desactivado o pendiente de activación o reactivación de la coordinación cubierta no suspende por sí solo la evaluación de una cobertura vigente si conserva ese rol.
- **FR-013**: La cobertura no transfiere la cartera ni cambia propietario o responsable de HubSpot; los campos CRM siguen siendo de solo lectura. La edición de negocios históricos no se permite.
- **FR-014**: Las pantallas de cobertura deben ser utilizables en móvil, tableta y escritorio, con etiquetas, teclado, foco visible y estados que no dependan solo del color, conforme al sistema visual del Hub.

### Entidades principales

- **Cobertura temporal**: relación entre coordinación cubierta y delegada, rango, estado, creador e historial de modificaciones y revocación.
- **Cuenta de Coordinación**: persona con identidad y estado de cuenta del Hub; puede ser titular de una cartera o delegada.
- **Evento de auditoría**: acción o decisión, actor cuando esté disponible, fecha, resultado, registro y base de autorización, sin secretos.
- **Negocio**: registro relacionado con una cartera y estado activo o histórico; su propiedad CRM se mantiene independiente de la cobertura.

## Chequeo de constitución *(obligatorio)*

**Versión de la constitución revisada**: 4.0.0.

| Tema | Aplicación a esta feature y referencias |
|------|------------------------------------------|
| Alcance y trazabilidad | AUTH-03 y AUTH-03-AC01–AC04; ACC-05–ACC-08. Se excluye la automatización de buzones. |
| Datos y reglas de negocio | Fechas de Costa Rica inclusivas y solapamientos para distintas delegadas aprobados en AUTH-02; conservar historial de cambios y acciones. Cada negocio tiene su propia cartera. |
| Seguridad, permisos y privacidad | Cuenta activa, control por acción y registro, revocación, auditoría mínima y sin secretos; FR-001–FR-012. |
| Arquitectura y límites | La autorización de servidor protege cada operación; el plan definirá la integración con la política existente y el proveedor de cobertura sin anticipar implementación. |
| HubSpot, IA y efectos externos | No se cambia propietario ni se escribe en CRM; no se utiliza IA ni se incorporan otros efectos externos. |
| Interfaz y accesibilidad | Navegación por rol, sistema visual institucional, accesibilidad y adaptación a pantallas conforme a FR-009 y FR-014. |
| Pruebas unitarias y documentación | Cubrir reglas de fecha, estado, roles, revocación, auditoría y errores; documentar límites y decisiones. Las estrategias de integración y extremo a extremo siguen pendientes. |

## Decisiones pendientes *(obligatorio)*

| ID y fuente | Decisión o conflicto | Responsable | Impacto | Trabajo bloqueado y trabajo que puede avanzar | Estado / resolución |
|-------------|----------------------|-------------|---------|-----------------------------------------------|---------------------|
| AUTH-03-P01; FR-007; AUTH-02 FR-010 | Se permiten solapamientos para una misma cartera y persona delegada. | Responsable de producto | Validación y atribución de autorizaciones. | Puede planificarse con el orden de atribución de AUTH-03-P02. | Resuelto por el responsable el 2026-12-23. |
| AUTH-03-P02; AUTH-03-AC03; AUTH-02 data-model | Registrar una sola base: cartera propia, después permiso transversal, y finalmente cobertura temporal vigente más reciente. Se interpreta más reciente como fecha de creación; ante empate, el plan definirá un desempate estable. La referencia a la cobertura aplicada debe conservarse en auditoría. | Responsable de producto | Cambia la premisa de AUTH-02 de no copiar el identificador de cobertura; requiere coordinar el contrato y la auditoría compartidos. | La planificación debe acordar el cambio con AUTH-02 y las funciones que registran mutaciones; la integración real depende de esas funciones y del propietario local. | Orden resuelto por el responsable el 2026-12-23; desempate técnico e integración por planificar. |
| AUTH-03-P03; FR-012; SEC-01 | Se suspenden las coberturas cuando la delegada se desactiva o deja Coordinación, o la cubierta deja Coordinación; recuperan efecto al recuperar elegibilidad dentro del rango, si no se revocaron. La inactividad de la cubierta mantiene la regla de AUTH-02. | Responsable de producto | Vigencia y restitución de permisos. | Puede especificarse la suspensión y restitución sin cambiar la regla aprobada para la cubierta inactiva. | Resuelto por el responsable el 2026-12-23. |
| AUTH-03-P04; FR-002/FR-012 | Una cuenta cubierta con rol Coordinación puede estar pendiente de activación o reactivación; la delegada debe estar activa al crear. | Responsable de producto | Elegibilidad al crear y evaluación de la cobertura. | La gestión y las pruebas pueden avanzar con esta regla. | Resuelto por el responsable el 2026-12-23. |
| P-06; EST-07; AUTH-02 | La correspondencia productiva entre negocio y coordinación requiere el dato local de propietario y validar el acceso al propietario CRM y su estado. | Administración CRM, TI y responsables del mapeo | Impide verificar edición por cartera con datos reales hasta contar con correspondencia válida. | Gestión de coberturas y evaluación con datos sintéticos pueden avanzar; integración real depende del mapeo. | Dependencia pendiente. |
| P-12; SEC-03 | El plazo de retención de eventos permanece pendiente. | Fundación Monge, TI y responsables de datos | Duración del historial. | Registrar eventos; no configurar purga automática hasta aprobación. | Pendiente; regla interina aprobada en AUTH-02. |

## Criterios de éxito *(obligatorio)*

La trazabilidad y los resultados de validación de AUTH-03-AC01–AC04 y FR-001–FR-014 están en [quickstart.md](quickstart.md#trazabilidad-de-requisitos). La autorización para cambios de negocio se ha verificado con contextos sintéticos: no se considera demostrada una mutación real hasta disponer de P-06 y de los consumidores. La evaluación representativa de SC-004 sigue pendiente.

### Resultados medibles

- **SC-001**: En el 100 % de los casos de aceptación, la autorización por cobertura coincide con cartera, delegada, estado y fecha inclusiva; ninguna acción no autorizada modifica datos.
- **SC-002**: El 100 % de las revocaciones confirmadas impide usar esa cobertura en operaciones posteriores; cancelar deja el registro sin cambios y la historia conserva los cambios efectuados.
- **SC-003**: El 100 % de cambios administrativos de cobertura incluye actor, fecha, acción y registro; el 100 % de las modificaciones de Coordinación registra una única base conforme al orden de FR-011, y toda acción atribuida a cobertura permite identificar la cobertura seleccionada y su creador.
- **SC-004**: Al menos 9 de cada 10 participantes de una evaluación representativa completan sin ayuda la creación y consulta de una cobertura válida en menos de 3 minutos.
- **SC-005**: En el 100 % de los escenarios de aceptación, los negocios históricos permanecen sin cambios y la cobertura no modifica la propiedad o responsabilidad CRM.

## Supuestos

- AUTH-01 aporta cuentas, roles y sesiones; AUTH-02 aporta la política de autorización. Las operaciones específicas de edición pertenecen a sus respectivas funcionalidades.
- Se permite un rango de un solo día; se usa el día calendario de Costa Rica y ambas fechas son inclusivas, conforme a AUTH-02.
- Una cobertura es una autorización adicional; no sustituye el permiso transversal ni cambia la cartera titular. «Más reciente» se interpreta como la cobertura creada más recientemente, no la modificada más recientemente.
- El plazo final de retención sigue pendiente; se conserva el historial sin purga automática hasta que se apruebe la política institucional.
