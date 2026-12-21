# Feature Specification: HUB-01 - Sincronizar negocios y contactos de HubSpot

**Feature Branch**: No creada (no hay hook de rama configurado)

**Created**: 2026-12-21

**Status**: Draft — P0 según el backlog

**Input**: Como administrador/a, quiero sincronizar los negocios y sus contactos asociados desde HubSpot para conservar una fila por negocio, el responsable y la identidad de cada estudiante. Para HUB-01, cada estudiante conservará localmente los identificadores de negocio y contacto de HubSpot; el resto de los datos del estudiante se consultará directamente en HubSpot cuando se necesite. La sincronización a demanda debe poder iniciarse por una persona con rol Super admin mediante un worker ejecutable en una solución separada. Su alojamiento y programación diaria nocturna se configurarán en una tarea futura.

## Clarifications

### Session 2026-12-21

- Q: ¿HUB-01 debe incluir el código ejecutable del worker en una solución separada, dejando su alojamiento y programación nocturna para una tarea futura? → A: Sí; incluir el worker separado y ejecutable, y aplazar su alojamiento y programación nocturna.
- Q: ¿Qué debe hacer la sincronización si un negocio de HubSpot tiene varios contactos asociados? → A: Informar como fallido cualquier negocio con más de un contacto asociado, sin escoger uno automáticamente.
- Q: ¿Qué negocios de HubSpot debe incluir la sincronización? → A: Solo los negocios que pertenecen al pipeline `713763098`.
- Q: ¿La sincronización debe incluir los negocios históricos del pipeline `713763098`, además de los activos? → A: Sí; incluir activos e históricos del pipeline, dentro del alcance aprobado.
- Q: ¿Qué debe hacer la sincronización si un negocio ya registrado aparece ahora asociado a un contacto diferente en HubSpot? → A: Actualizar automáticamente el contacto asociado al negocio.
- Q: ¿Qué debe hacer la sincronización con los estudiantes ya existentes en el Hub? → A: Crear estudiantes nuevos y no actualizar los existentes, salvo actualizar `HubspotContactId` cuando cambie el contacto único asociado en HubSpot.
- Q: ¿Debe HUB-01 implementar un caché de los datos consultados en HubSpot? → A: No. Preparar la lectura para una tarea futura que incorpore una memoria caché con actualización prevista cada dos horas.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Iniciar una sincronización a demanda (Priority: P1)

Una persona Super admin inicia desde el Hub la sincronización de negocios y contactos asociados. El proceso crea estudiantes nuevos y, en los existentes, solo actualiza el ID de contacto cuando cambia su asociación única en HubSpot. Al terminar, la persona puede distinguir una ejecución completa, parcial o fallida y consultar los conteos de creados, contactos actualizados, existentes sin cambios y fallidos.

**Why this priority**: El padrón sincronizado permite que las funciones de consulta y acceso a estudiantes usen las identidades de CRM correctas.

**Independent Test**: Con una cuenta de HubSpot de prueba y registros sintéticos autorizados, iniciar el worker a demanda con una persona Super admin y verificar el resultado y sus conteos sin programación nocturna.

**Acceptance Scenarios**:

1. **Given** que el acceso aprobado a HubSpot está disponible y la persona tiene rol Super admin, **When** inicia la sincronización, **Then** el Hub procesa los negocios y contactos asociados del alcance y presenta el resultado con conteos de creados, contactos actualizados, existentes sin cambios y fallidos.
2. **Given** que algunos registros no se pueden procesar, **When** termina la ejecución, **Then** los registros procesables conservan su resultado y el resumen identifica los fallidos sin presentarlos como exitosos.
3. **Given** una persona sin rol Super admin, **When** intenta iniciar la sincronización desde la interfaz o una operación del Hub, **Then** el servidor rechaza la operación y no inicia el proceso.
4. **Given** el worker ejecutable incluido en HUB-01 y los mismos datos, **When** se inicia a demanda desde el Hub, **Then** ejecuta la sincronización y aplica las reglas de identidad, idempotencia y conteos. Su programación nocturna se habilitará en una tarea futura.
5. **Given** que termina una sincronización, **When** se comparan los registros CRM antes y después, **Then** la ejecución de HUB-01 no modificó negocios, contactos ni propiedades de HubSpot.
6. **Given** negocios en el pipeline `713763098` y en otros pipelines, **When** se sincroniza, **Then** solo se consideran los negocios que pertenecen al pipeline `713763098`.
7. **Given** negocios activos e históricos del pipeline `713763098` que están dentro del alcance aprobado, **When** se sincroniza, **Then** se consideran ambos tipos y se conservan como identidades independientes por negocio.

---

### User Story 2 - Conservar una identidad local por negocio (Priority: P1)

El Hub mantiene una identidad por cada negocio de HubSpot, enlazada con el contacto asociado. Negocios distintos de un mismo contacto se conservan como registros distintos, incluidos los históricos.

**Why this priority**: Rutas, asignaciones y resultados del Hub se relacionan con el negocio; usar solamente el contacto podría fusionar registros históricos diferentes.

**Independent Test**: Sincronizar dos negocios asociados al mismo contacto y repetir la sincronización. Verificar que cada negocio mantiene su propio registro y que la repetición no crea duplicados.

**Acceptance Scenarios**:

1. **Given** dos negocios distintos asociados al mismo contacto, **When** se sincronizan, **Then** se conserva un registro local por negocio y cada uno mantiene el identificador del contacto asociado.
2. **Given** un negocio ya sincronizado cuyo único contacto no cambió, **When** vuelve a aparecer en otra ejecución, **Then** su registro se conserva sin escrituras de actualización ni duplicados y se cuenta como existente sin cambios.
3. **Given** un contacto con varios negocios históricos, **When** se sincronizan esos negocios, **Then** cada identificador de negocio permanece asociado a su propia identidad local y no se fusionan por compartir contacto.
4. **Given** que HubSpot entrega asociaciones o estados incompatibles con la regla vigente de un solo negocio activo por contacto, **When** se procesa el contacto, **Then** el sistema informa la inconsistencia y no escoge ni fusiona negocios silenciosamente.
5. **Given** un negocio con más de un contacto asociado, **When** se sincroniza, **Then** se cuenta como fallido, no se selecciona ningún contacto y se conserva sin cambios cualquier identidad local existente para ese negocio.
6. **Given** un negocio ya registrado que tiene en HubSpot un único contacto asociado diferente del guardado, **When** se sincroniza, **Then** se actualiza únicamente `HubspotContactId` en el mismo registro, conservando el ID de negocio y sus vínculos locales existentes; se cuenta como contacto actualizado.

---

### User Story 3 - Consultar los datos actuales del estudiante (Priority: P1)

Cuando una función del Hub necesita datos de perfil del estudiante, los obtiene directamente de HubSpot usando los identificadores de negocio y contacto conservados localmente. El Hub no mantiene una copia local de los demás datos de perfil provenientes de CRM.

**Why this priority**: HubSpot es la fuente de referencia para identidad y coordinación, y la instrucción de HUB-01 requiere consultar esos datos cuando se necesitan.

**Independent Test**: Consultar un perfil con datos sintéticos y verificar que los campos CRM se obtienen de HubSpot en esa solicitud. Simular indisponibilidad de HubSpot y verificar que el Hub comunica el problema, sin mostrar una copia local antigua como si fuera actual.

**Evolución futura**: Se prevé una memoria caché para datos del negocio y contacto con actualización cada dos horas, a implementar en otra tarea. HUB-01 mantiene la lectura directa en cada solicitud y debe aislarla mediante un puerto que permita añadir esa capacidad después. El alcance, la actualización, la protección y la política de datos vencidos del caché se definirán antes de implementarlo; véase HUB-01-D06 en [plan.md](plan.md).

**Acceptance Scenarios**:

1. **Given** una identidad local con ambos identificadores CRM, **When** una función autorizada solicita datos de perfil, **Then** el Hub consulta HubSpot y presenta los campos permitidos con su valor actual.
2. **Given** que HubSpot no responde o rechaza la consulta, **When** se solicitan datos de perfil, **Then** el Hub comunica que los datos no están disponibles y no sustituye la respuesta con una copia desactualizada.
3. **Given** una respuesta de HubSpot que contiene campos fuera del mapeo autorizado, **When** se presenta el perfil, **Then** esos campos no se exponen ni se conservan localmente.

---

### Edge Cases

- Un negocio no tiene contacto asociado o devuelve un identificador de contacto vacío; se informa como fallido y no se crea una identidad que incumpla el requisito de conservar ambos identificadores.
- Un negocio tiene más de un contacto asociado; se informa como fallido, no se elige un contacto y no se modifica la identidad local existente para ese negocio.
- Un negocio ya registrado conserva el mismo contacto único en HubSpot; se cuenta como existente sin cambios y no se ejecuta una actualización de su registro.
- Un negocio ya registrado tiene un único contacto asociado distinto en HubSpot; se actualiza automáticamente su identificador de contacto en la identidad local existente, conservando el negocio y sus vínculos locales.
- Un negocio pertenece a un pipeline distinto de `713763098`; no se incluye en la sincronización de HUB-01.
- Un contacto aparece asociado a más de un negocio histórico; se conserva cada negocio por separado.
- HubSpot devuelve más de un negocio activo para el mismo contacto; se informa el conflicto, sin aplicar la regla antigua propuesta de elegir el negocio de creación más reciente.
- La API de HubSpot no está disponible, limita solicitudes, vence la credencial o devuelve un error parcial; la ejecución muestra el resultado parcial o fallido y puede repetirse sin duplicar los registros ya procesados.
- Un negocio deja de aparecer en una consulta posterior; no se elimina ni se fusiona su identidad local por ausencia en la respuesta. La política de baja o conservación permanece sujeta a decisión explícita.
- La persona que solicita la operación pierde su autorización durante la solicitud; el servidor vuelve a validar los permisos y no continúa una operación no autorizada.
- La consulta de perfil no puede completar todos los campos aprobados; presenta el estado de indisponibilidad sin inferir datos ni reutilizar valores persistidos.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: El Hub DEBE mantener una identidad local de estudiante por cada negocio de HubSpot incluido en el alcance.
- **FR-002**: Cada identidad local DEBE conservar el identificador único del negocio de HubSpot y el identificador del contacto asociado. En el modelo Estudiante se nombran `HubspotDealId` y `HubspotContactId`; el identificador del negocio determina si la identidad ya existe.
- **FR-003**: La sincronización DEBE conservar negocios distintos como registros distintos, incluso cuando compartan contacto; NO DEBE fusionar negocios históricos por identificador de contacto.
- **FR-004**: La sincronización DEBE crear una identidad para un negocio elegible que aún no existe. Si el negocio ya existe, NO DEBE crear un duplicado ni ejecutar una actualización cuando su contacto único no haya cambiado; solo DEBE actualizar `HubspotContactId` en la excepción de FR-018.
- **FR-005**: La sincronización a demanda DEBE poder ser iniciada por una persona autenticada con rol Super admin. La autorización DEBE verificarse en el servidor.
- **FR-006**: Al finalizar una ejecución a demanda, el Hub DEBE mostrar su resultado y los conteos de registros creados, contactos actualizados, existentes sin cambios y fallidos. Los conteos DEBEN corresponder a los negocios procesados y no ocultar fallos como éxitos.
- **FR-007**: El Hub DEBE conservar localmente solamente los identificadores CRM del perfil de estudiante descritos en FR-002. Los demás datos de perfil provenientes de HubSpot DEBEN consultarse directamente en HubSpot cada vez que una función los requiera.
- **FR-008**: Si la consulta directa a HubSpot no puede completarse, el Hub DEBE informar que los datos no están disponibles y NO DEBE sustituirlos con una copia local obsoleta ni con valores inferidos.
- **FR-009**: HUB-01 DEBE leer de HubSpot los identificadores y campos expresamente autorizados. Esta feature NO DEBE escribir ni modificar negocios, contactos o propiedades en HubSpot.
- **FR-010**: La sincronización DEBE informar inconsistencias de asociación o de estado activo que impidan identificar de forma segura los registros; NO DEBE resolverlas fusionando negocios ni seleccionando silenciosamente uno.
- **FR-011**: HUB-01 DEBE incluir un worker ejecutable en una solución separada. La acción del Hub DEBE iniciar ese worker a demanda; la futura ejecución nocturna DEBE aplicar las mismas reglas y producir los mismos resultados para el mismo conjunto de datos. El alojamiento, la programación nocturna y la configuración operativa del worker quedan para una tarea futura.
- **FR-012**: Las credenciales de HubSpot DEBEN permanecer en el backend, fuera del código, los archivos versionados, el frontend y los registros. Para desarrollo local se utilizará User Secrets; para otros ambientes se requiere un gestor de secretos aprobado.
- **FR-013**: El alcance inicial DEBE respetar la cohorte 2026–2027 de hasta 160 estudiantes definida por el alcance del Hub, conservando los negocios asociados que correspondan a cada estudiante.
- **FR-014**: Los fallos y reintentos DEBEN ser trazables sin registrar credenciales ni datos personales innecesarios. Un reintento DEBE conservar la idempotencia definida en FR-004.
- **FR-015**: Si un negocio tiene más de un contacto asociado, la sincronización DEBE contabilizarlo como fallido, sin escoger contacto ni modificar su identidad local existente.
- **FR-016**: La sincronización DEBE limitar la selección a negocios que pertenezcan al pipeline de HubSpot `713763098`; NO DEBE sincronizar negocios de otros pipelines.
- **FR-017**: La sincronización DEBE incluir los negocios activos e históricos de ese pipeline que estén dentro del alcance aprobado, y conservar una identidad independiente por negocio.
- **FR-018**: Cuando un negocio ya registrado tenga un único contacto asociado diferente en HubSpot, la sincronización DEBE actualizar únicamente `HubspotContactId` en la identidad local existente, conservando `HubspotDealId`, los demás datos y los vínculos locales del negocio.

### Key Entities *(include if feature involves data)*

- **Estudiante**: identidad local que vincula un negocio de HubSpot con su contacto asociado. Conserva las propiedades `HubspotDealId` y `HubspotContactId`; los demás datos del perfil CRM se consultan bajo demanda.
- **Negocio de HubSpot**: registro CRM que determina una identidad local independiente y al que se vinculan las rutas, asignaciones y resultados del Hub.
- **Contacto de HubSpot**: registro CRM asociado a uno o más negocios. Compartir un contacto no fusiona las identidades de sus negocios.
- **Resultado de sincronización**: estado de una ejecución con conteos de creados, contactos actualizados, existentes sin cambios y fallidos, disponible para quien la inició.

## Chequeo de constitución *(obligatorio)*

**Versión de la constitución revisada**: 1.0.0, ratificada el 2026-12-18 y actualizada el 2026-12-21.

| Tema | Aplicación a esta feature y referencias |
|------|------------------------------------------|
| Alcance y trazabilidad | Corresponde a HUB-01 y HUB-01-AC01–AC05 del backlog ajustado. Se excluyen automatización de buzones, escritura de resultados de actividades y el flujo opcional de lectura de imágenes. El PDF, HUB §2.1 y §3.3, propone usar el ID de contacto como llave y almacenar nombre, identificación, especialidad y coordinación. El backlog de HUB-01 usa el ID de negocio como llave y pide conservar responsable e identidad; la instrucción posterior limita el perfil local a los IDs de negocio y contacto y consulta el resto bajo demanda. El impacto contractual queda registrado en Decisiones pendientes. |
| Datos y reglas de negocio | Aplica EST-01: una fila por negocio; un contacto puede tener varios negocios históricos y como máximo uno activo. EST-05 identifica `periodo_de_ingreso` como propiedad del período de permanencia, pero no se persiste ese dato como perfil local en esta feature. El modelo de datos entregado es conceptual y provisional; no se fija aquí el esquema físico. |
| Seguridad, permisos y privacidad | Solo Super admin inicia sincronización a demanda, con autorización validada por el servidor. Minimizar datos: guardar solo los dos identificadores CRM del estudiante. No usar datos reales sin autorización. Credenciales nunca en código, configuración versionada, frontend, mensajes ni logs; User Secrets para desarrollo local y gestor aprobado para otros ambientes. |
| Arquitectura y límites | Se respetan los límites definidos por la constitución y el modelo de datos provisional; no se fija aquí el esquema físico ni la configuración de persistencia. HUB-01 incluye el worker ejecutable en una solución separada y su inicio a demanda; el alojamiento y la configuración operativa y programada quedan para una tarea futura. El plan definirá cómo se inicia el worker desde el Hub respetando los límites de autorización y arquitectura. |
| HubSpot, IA y efectos externos | HubSpot es fuente de referencia. HUB-01 es lectura entrante y no escribe en CRM. No aplica IA. OTR-03 describe otro worker ejecutado al completar actividades y con envío saliente pendiente; no se interpreta como aprobación para mezclar ese flujo con la sincronización entrante de HUB-01. El acceso real requiere cuenta, credenciales, objetos, campos y permisos aprobados. |
| Interfaz y accesibilidad | El control de inicio de sincronización debe estar disponible solo para Super admin, ser comprensible, accesible por teclado y adaptable según el sistema visual del Hub. Los detalles visuales se definirán en diseño. |
| Pruebas unitarias y documentación | Se requieren pruebas unitarias para identidad por negocio, idempotencia, asociaciones, permisos, fallos parciales y consultas bajo demanda. La estrategia de integración y extremo a extremo sigue pendiente y no se elige aquí. Documentar configuración por ambiente, uso de secretos y operación/errores de la sincronización. |

## Decisiones pendientes *(obligatorio)*

| ID y fuente | Decisión o conflicto | Responsable | Impacto | Trabajo bloqueado y trabajo que puede avanzar | Estado / resolución |
|-------------|----------------------|-------------|---------|-----------------------------------------------|---------------------|
| HUB-01-D01 — HUB §2.1, §3.3, §3.5; HUB-01 y HUB-01-AC01–AC04 del backlog; instrucción del 2026-12-21 | El PDF propone identificar al estudiante por contacto y almacenar nombre, identificación, especialidad y coordinación. El backlog de HUB-01 establece una fila por negocio y usar su ID como llave; la instrucción actual define que la entidad local conserve `HubspotDealId` y `HubspotContactId` y consulte el resto del perfil bajo demanda, incluido el responsable. | Responsable del Hub y administración de HubSpot | Conserva la llave por negocio solicitada en el backlog, pero reduce los datos CRM persistidos; las consultas de lista y ficha deben obtener perfil en vivo. | Se puede definir y probar la identidad con datos sintéticos; antes de datos reales y contratos dependientes, confirmar el impacto de la persistencia reducida en el alcance aprobado. | La instrucción actual se aplica a esta especificación; impacto de alcance pendiente de confirmación por responsables. |
| HUB-01-D02 — HUB-01; EST-01, EST-05; modelo de datos borrador | Aprobar el tipo de credencial y permisos de lectura, mapeo exacto de negocios/contactos/campos, responsable/coordinación y tratamiento de registros archivados o sin asociación. Se acordó seleccionar negocios activos e históricos dentro del alcance aprobado del pipeline `713763098`, informar como fallido cualquier negocio con más de un contacto asociado y actualizar automáticamente el contacto cuando el negocio tenga una única asociación diferente. | TI y administración de HubSpot; responsable de negocio para campos funcionales | Determina qué puede consultar el backend y cómo representa casos sin datos suficientes. El cambio automático de contacto conserva los vínculos locales del negocio. | Pueden avanzar el flujo manual y pruebas unitarias con datos sintéticos; el acceso real a HubSpot y su mapeo quedan bloqueados hasta aprobación. | Pipeline, históricos y reglas para múltiples contactos y cambio de contacto resueltos; demás aspectos pendientes. |
| HUB-01-D03 — HUB §3.3, §3.5, §7; OTR-03; instrucción de HUB-01 del 2026-12-21 | El worker ejecutable se incluye en HUB-01; la frecuencia nocturna diaria es para su programación futura. Falta fijar hora, zona horaria y política de ejecución/reintento programado. OTR-03 describe una integración saliente al completar actividades, distinta de la lectura entrante de HUB-01. | TI/operación y administración de HubSpot; responsables por confirmar | Afecta la programación y configuración futuras del worker, y evita mezclar los dos sentidos de sincronización. | El worker y su inicio manual pueden avanzar; la programación y el alojamiento productivos esperan la tarea futura y las decisiones operativas. | Worker ejecutable incluido en HUB-01 y cadencia diaria nocturna indicada; hora/zona y relación con OTR-03 pendientes. |

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Para una carga de prueba de hasta 160 estudiantes y sus negocios asociados, cada negocio elegible queda representado por una identidad local con sus identificadores de negocio y contacto; los casos incompletos aparecen como fallidos.
- **SC-002**: Repetir una sincronización sin cambios en HubSpot produce cero identidades duplicadas y cero actualizaciones de estudiantes existentes; cada negocio válido ya registrado se cuenta como existente sin cambios.
- **SC-003**: En cada ejecución a demanda, los conteos de creados, contactos actualizados, existentes sin cambios y fallidos coinciden con los negocios procesados y permiten distinguir ejecución completa, parcial o fallida.
- **SC-004**: En las solicitudes exitosas de perfil, los datos CRM presentados corresponden a la respuesta obtenida de HubSpot en esa solicitud; si HubSpot no está disponible, el sistema lo indica en vez de presentar datos locales obsoletos.
- **SC-005**: En la revisión de aceptación, una persona Super admin puede iniciar la sincronización y determinar su resultado y conteos desde el Hub sin consultar registros técnicos.

## Assumptions

- El modelo local Estudiante conserva únicamente los identificadores de negocio y contacto de HubSpot para la identidad CRM. La instrucción explícita de esta feature prevalece sobre la propuesta de persistencia del PDF para HUB-01; cualquier impacto contractual se confirma con los responsables antes de habilitar datos reales.
- HubSpot sigue siendo la fuente de referencia para el perfil CRM. Los campos de perfil que necesite una pantalla se solicitan directamente a HubSpot en cada consulta; la disponibilidad de esa función depende de acceso autorizado y conectividad.
- Se conserva la regla vigente de que un contacto puede tener varios negocios históricos y como máximo uno activo. Si el origen viola esa regla, no se elige el más reciente de forma automática; la ejecución informa el conflicto hasta que se apruebe un tratamiento.
- El lote inicial contempla la generación 2026–2027 de hasta 160 estudiantes. Cada estudiante puede tener más de un negocio que debe conservarse como identidad independiente.
- La selección abarca negocios activos e históricos dentro del alcance aprobado que pertenezcan al pipeline `713763098`.
- HUB-01 incluye el worker ejecutable en solución aparte y su inicio manual desde el Hub. La ejecución nocturna futura reutiliza las mismas reglas; el alojamiento, la configuración operativa, el horario exacto y el despliegue son una tarea futura.
- La credencial local de desarrollo se configurará mediante .NET User Secrets, como se acordó en la conversación; no se incluirán claves reales en repositorio o documentación.
- El acceso a datos reales de HubSpot se activa solo después de que TI y administración de HubSpot aprueben credenciales, campos, permisos y mapeos.

