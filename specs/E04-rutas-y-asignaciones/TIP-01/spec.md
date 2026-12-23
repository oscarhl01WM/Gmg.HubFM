# Especificación: TIP-01 — Crear tipos de actividad

**Rama actual**: `main`  
**Fecha**: 2026-12-23  
**Estado**: Borrador  
**Fuente**: decisiones del responsable en las conversaciones de TIP-01, recogidas en esta especificación y sus artefactos de diseño.

## Historias de usuario y pruebas

### Historia 1 — Crear un tipo a partir de HubSpot (P1)

Como Super admin, quiero buscar una propiedad de negocio por su nombre interno y crear con ella un tipo de actividad, para configurar el Hub con los datos de referencia de HubSpot.

**Prueba independiente**: buscar una propiedad admitida, revisar sus datos y crear el tipo; comprobar que permanece disponible al volver a consultarlo.

**Escenarios de aceptación**:

1. **Dado** un nombre interno existente con un tipo admitido, **cuando** Super admin lo busca, **entonces** se muestran el nombre visible y el tipo de dato obtenidos de HubSpot en modo de solo lectura.
2. **Dado** un nombre interno inexistente o un tipo no admitido, **cuando** se realiza la búsqueda, **entonces** se informa el motivo y no se permite crear el tipo con esa propiedad.
3. **Dado** un nombre visible o interno ya utilizado, **cuando** se intenta crear otro tipo con un nombre equivalente al ignorar mayúsculas, minúsculas y espacios iniciales y finales, **entonces** se rechaza la creación y se explica el duplicado.
4. **Dado** que la propiedad principal admite opciones, **cuando** se crea el tipo, **entonces** sus opciones no se guardan como opciones del tipo: corresponden a futuras actividades fuera de este alcance.
5. **Dado** un tipo creado, **cuando** Super admin vuelve al catálogo, **entonces** puede encontrarlo en la lista y abrir su configuración.

### Historia 2 — Configurar propiedades especiales (P1)

Como Super admin, quiero agregar propiedades especiales locales o vinculadas a HubSpot a un tipo, para describir los datos que se necesitarán en futuras actividades.

**Prueba independiente**: crear un tipo con una propiedad local de texto y otra vinculada con opciones; volver a consultarlo y comprobar la configuración guardada.

**Escenarios de aceptación**:

1. **Dado** que se agrega una propiedad local, **cuando** se configura, **entonces** se ingresa su nombre y se elige texto o texto de varias líneas, sin solicitar un nombre interno.
2. **Dado** que se agrega una propiedad vinculada, **cuando** se busca su nombre interno y se encuentra una propiedad admitida de negocio, **entonces** se muestran su nombre, tipo y opciones aplicables en solo lectura.
3. **Dado** que una propiedad especial de HubSpot ya pertenece a otro tipo, **cuando** se intenta volver a utilizar, **entonces** se rechaza y se informa el conflicto.
4. **Dado** que ya se creó una propiedad especial, **cuando** se consulta su configuración, **entonces** no se puede cambiar entre local y vinculada a HubSpot.
5. **Dado** que se agrega una propiedad especial local o vinculada, **cuando** se configura, **entonces** Super admin indica si será requerida para completar la actividad y puede consultar la selección guardada.
6. **Dado** que una propiedad especial es opcional, **cuando** una funcionalidad futura evalúe si la actividad está completa, **entonces** la ausencia de valor en esa propiedad no impedirá completarla ni se considerará un dato faltante para esa evaluación.

### Historia 3 — Sincronizar propiedades y revisar resultados (P2)

Como Super admin, quiero actualizar desde HubSpot la información de las propiedades vinculadas a tipos existentes, para mantener sus nombres y opciones vigentes y reconocer errores.

**Prueba independiente**: sincronizar propiedades con opciones agregadas, renombradas, ocultas y con fallos simulados; comprobar los cambios y el resumen sin ejecutar la sincronización de estudiantes.

**Escenarios de aceptación**:

1. **Dado** que la página de sincronización tiene pestañas de estudiantes y tipos de actividad, **cuando** se activa el botón de tipos, **entonces** solo se inicia la sincronización de tipos.
2. **Dado** un cambio del nombre visible de una propiedad vinculada, **cuando** se sincroniza, **entonces** el nombre se actualiza; si su tipo cambió, se informa un error para esa propiedad y se conserva su configuración anterior.
3. **Dado** un cambio en las opciones de una propiedad especial de selección, **cuando** se sincroniza, **entonces** se agregan las nuevas, se actualizan las etiquetas por valor interno y se desactivan las ausentes u ocultas; si una opción reaparece visible, se reactiva.
4. **Dado** que la consulta de una propiedad falla y otras tienen éxito, **cuando** termina el proceso, **entonces** se conservan sin cambios las opciones de la propiedad fallida, se actualizan las demás y se informa qué falló.
5. **Dado** el fin de la sincronización, **cuando** Super admin revisa el resultado, **entonces** ve el estado, la cantidad de propiedades actualizadas y con error, y el detalle por propiedad fallida.

### Casos límite

- HubSpot no responde o devuelve un error al buscar: informar que no se pudo consultar y no guardar datos no verificados como si se hubiera encontrado la propiedad.
- Una propiedad devuelve un tipo no admitido o cambia de tipo: informar la propiedad afectada; no reemplazar su configuración previa con un tipo distinto.
- Un nombre visible actualizado entra en conflicto con otro tipo: informar el conflicto y conservar el nombre anterior, respetando la unicidad.
- Una sincronización sin propiedades vinculadas informa que no había propiedades que procesar; no la presenta como una falla de consulta.
- Una opción desaparecida u oculta conserva su identidad para interpretar registros anteriores y no se ofrece en nuevas selecciones.
- Una nota mínima fuera del intervalo de 0 a 100 se rechaza cuando dicha configuración esté disponible; la evaluación de resultados queda fuera de esta feature.

## Requisitos

### Requisitos funcionales

- **RF-001**: Solo Super admin autenticado puede buscar propiedades para configuración, crear tipos y ejecutar la sincronización de tipos; la autorización se verifica en el servidor.
- **RF-002**: El sistema debe buscar una propiedad principal por su nombre interno en las propiedades de negocio de HubSpot y mostrar nombre visible y tipo como datos de solo lectura.
- **RF-003**: El sistema debe impedir la creación si la propiedad no existe, no se pudo consultar o tiene un tipo no soportado, mostrando un mensaje que distinga el caso.
- **RF-004**: Los tipos admitidos para la propiedad principal son `multiSelect`, `select`, `text`, `textarea` y `phoneNumber`. Un tipo diferente debe informarse como no soportado.
- **RF-005**: El tipo debe conservar nombre, nombre interno y tipo de dato; los nombres visibles y los nombres internos de tipos son únicos, ignorando mayúsculas, minúsculas y espacios iniciales y finales.
- **RF-006**: La propiedad principal no debe guardar sus opciones como opciones del tipo; la creación de actividades a partir de ellas se abordará en otra tarea.
- **RF-007**: Un tipo puede incluir propiedades especiales locales o vinculadas; después de crear una propiedad especial, su carácter local o vinculado no puede cambiarse.
- **RF-008**: La propiedad local requiere nombre y tipo `text` o `textarea`; no requiere nombre interno ni se sincroniza con HubSpot.
- **RF-009**: La propiedad vinculada se busca por nombre interno entre las propiedades de negocio existentes; se muestran nombre, tipo y, para selección única o múltiple, opciones en solo lectura. La búsqueda inexistente, fallida o de tipo no soportado impide guardarla y explica el motivo.
- **RF-010**: Una propiedad especial de HubSpot no puede pertenecer a más de un tipo de actividad. Debe informarse el conflicto de forma comprensible.
- **RF-011**: Se reconoce el tipo de dato `phoneNumber` en la configuración; su captura y validación posteriores utilizarán ocho dígitos, con código de país `+506` predeterminado modificable y presentación `+506-####-####` cuando corresponda. La captura de valores está fuera de TIP-01.
- **RF-012**: Cuando exista configuración de nota mínima, sus valores permitidos serán de 0 a 100 inclusive; la captura y evaluación de resultados de actividad no forman parte de esta feature.
- **RF-013**: La página de sincronización debe tener pestañas y botones independientes para estudiantes y tipos; iniciar un proceso no inicia el otro.
- **RF-014**: La sincronización de tipos debe consultar los tipos existentes y sus propiedades vinculadas; no crea tipos nuevos ni modifica propiedades locales o datos de HubSpot.
- **RF-015**: La sincronización actualiza nombres visibles provenientes de HubSpot. Si el tipo de dato de una propiedad cambió, informa el error y conserva su configuración previa. Un cambio de nombre que infrinja unicidad también se informa y no se aplica.
- **RF-016**: Para cada propiedad especial vinculada de selección única o múltiple, la sincronización identifica opciones por su valor interno, incorpora opciones nuevas y actualiza etiquetas modificadas.
- **RF-017**: Las opciones ausentes u ocultas se conservan inactivas; las que reaparezcan visibles se reactivan. Las opciones inactivas no se ofrecen para nuevas selecciones y se mantienen para interpretar registros anteriores.
- **RF-018**: Si la consulta de una propiedad falla, sus opciones anteriores permanecen sin cambios; las demás propiedades consultadas correctamente pueden actualizarse y se identifican las fallidas.
- **RF-019**: El resultado debe distinguir completada, completada con errores y fallida cuando no se pudo procesar ninguna propiedad; muestra cantidades de propiedades actualizadas y con error y detalle de cada fallo. Si no hay propiedades que procesar, se indica explícitamente.
- **RF-020**: El diseño debe seguir el sistema visual del Hub, ser usable con teclado, comunicar estados sin depender exclusivamente del color y funcionar en móvil, tableta y escritorio.
- **RF-021**: Solo Super admin autenticado puede listar los tipos creados y consultar su configuración; la autorización se verifica en el servidor. La lista permite abrir el detalle de cada tipo y comunica cuando está vacía.
- **RF-022**: Al crear cada propiedad especial local o vinculada, Super admin debe indicar explícitamente si es requerida para completar la actividad. El sistema guarda y devuelve esa configuración; la sincronización de metadatos no la modifica. Una propiedad requerida sin valor impide considerar completa la actividad. Si es opcional, su valor puede quedar vacío y su ausencia no se considera para determinar si la actividad está completa. La captura y evaluación de resultados se implementarán en la funcionalidad correspondiente.

### Entidades principales

- **Tipo de actividad**: configuración identificada por nombre visible, nombre interno y tipo de dato de una propiedad principal de HubSpot; puede contener propiedades especiales.
- **Propiedad especial**: dato configurado para un tipo; puede ser local o corresponder a una propiedad de negocio de HubSpot. Su origen no cambia después de crearla.
- **Opción**: valor interno y nombre visible de una propiedad especial de selección, con estado activo o inactivo para conservar su interpretación histórica.
- **Resultado de sincronización**: estado y cantidades de propiedades procesadas, con el detalle de las propiedades fallidas.

## Chequeo de constitución

**Versión revisada**: 4.0.0.

| Tema | Aplicación y referencias |
|------|--------------------------|
| Alcance y trazabilidad | Backlog TIP-01, épica E04 y reglas TIP-01–TIP-07; las decisiones posteriores del responsable acotan el alcance y sustituyen las partes incompatibles del flujo histórico. Actividades, rutas, herencia y registro de resultados quedan fuera. |
| Datos y reglas de negocio | RF-004–RF-012 y RF-015–RF-018 establecen unicidad, origen, tipos, identidad de opciones e historial. El responsable pidió guardar `name`, `internalName` y `propertyType` como columnas y `specialProperties` como JSON; el diseño concreto se desarrolla en el plan. |
| Seguridad, permisos y privacidad | RF-001 exige autenticación y autorización en servidor para Super admin. No se necesitan datos personales reales ni secretos en la especificación o pruebas. |
| Arquitectura y límites | La integración y los datos se acceden desde componentes autorizados; el frontend no accede directamente a HubSpot ni a la base de datos. Los contratos y las migraciones se decidirán en el plan respetando la constitución. |
| HubSpot, IA y efectos externos | RF-002 y RF-009 contemplan lectura de propiedades de negocio y RF-014 prohíbe escrituras en HubSpot. No se utiliza IA. La validación institucional del acceso real por ambiente sigue siendo necesaria. |
| Interfaz y accesibilidad | RF-020 aplica el sistema visual, accesibilidad y comportamiento responsivo. |
| Pruebas unitarias y documentación | Las pruebas cubrirán validaciones, permisos, errores, límites y sincronización parcial; se actualizarán la documentación y los insumos afectados. La estrategia de integración y extremo a extremo continúa pendiente. |

## Decisiones pendientes

| ID y fuente | Decisión o conflicto | Responsable | Impacto | Trabajo bloqueado y trabajo que puede avanzar | Estado / resolución |
|-------------|----------------------|-------------|---------|-----------------------------------------------|---------------------|
| TIP-01 / backlog y reglas TIP-01, TIP-04–TIP-05 | El backlog propone dependencia de RUT-01 y configuración manual más amplia; el responsable definió búsqueda en HubSpot, propiedades locales limitadas y que RUT-01 no es dependencia previa. | Responsable del producto | Alcance de esta feature. | Sin bloqueo para esta especificación; alinear insumos durante la feature. | Resuelto en la conversación; decisiones recogidas en RF-002–RF-010 y las suposiciones de esta especificación. |
| TIP-02–TIP-03 y backlog TIP-01 | Herencia y sobrescritura de criterios, asignabilidad y evaluación de actividades exceden el alcance de creación y modelo acordado. | Responsable del producto | Actividades y asignaciones posteriores. | No implementar esos comportamientos aquí; puede avanzar el modelo de tipos. | Diferido a sus tareas correspondientes. |
| TIP-01 / decisión del responsable | Cada propiedad especial indica si es requerida para completar la actividad; una propiedad opcional vacía no afecta esa evaluación. | Responsable del producto | Configuración del tipo y evaluación futura de actividades. | Guardar la configuración en TIP-01; aplicar la evaluación al implementar resultados y completitud. | Confirmado en la conversación; no define requisitos para sincronización con HubSpot. |
| ACCESO-CRM / constitución, integración | Validar para cada ambiente permisos reales de lectura de propiedades de negocio y condiciones institucionales de acceso. | TI y administración de HubSpot | Uso de datos y acceso reales. | Pruebas simuladas y diseño pueden avanzar; validar antes de habilitar acceso real en cada ambiente. | Pendiente de validación por ambiente; no asumir permisos adicionales. |
| IDENTIDAD-CRM / propiedades especiales | Confirmar con fuente verificable cómo se comparan los nombres internos de las propiedades de HubSpot, incluidas mayúsculas y minúsculas. | Administración de HubSpot y equipo técnico | Unicidad de reservas remotas y su índice. | Bloquea implementar esa unicidad; pueden avanzar componentes independientes. | Pendiente de confirmar y documentar la regla y su evidencia. |
| OPCIONES-CRM / metadatos | Confirmar qué señales permiten detectar opciones externas y establecer que una lista está completa. | Administración de HubSpot y equipo técnico | Creación y sincronización seguras de propiedades de selección. | Bloquea aceptar como completa una lista cuya integridad no pueda establecerse; pueden avanzar otros tipos y pruebas con dobles. | Pendiente de confirmar y documentar las señales y su evidencia. |

## Criterios de éxito

- **CS-001**: En el 100 % de los casos de prueba de creación válidos, Super admin puede buscar la propiedad, revisar sus datos y volver a consultar el tipo creado.
- **CS-002**: El 100 % de intentos probados con propiedad inexistente, tipo no admitido o duplicado se rechaza con un mensaje identificable.
- **CS-003**: En el 100 % de los casos probados de opciones nuevas, renombradas, ausentes, ocultas y reactivadas se refleja el estado acordado, conservando la identidad de cada opción.
- **CS-004**: En el 100 % de los casos de falla parcial probados, se identifican las propiedades fallidas, se conservan sus opciones anteriores y se procesan las demás propiedades consultadas correctamente.
- **CS-005**: En una prueba de usabilidad con participantes autorizados, al menos el 90 % completa la búsqueda y creación de un tipo válido sin asistencia; registrar por separado la disponibilidad de HubSpot.

## Suposiciones y dependencias

- Se reutilizan la autenticación del Hub y la página existente de sincronización; cada nueva acción exige los permisos indicados en RF-001.
- La propiedad principal y las propiedades especiales vinculadas se buscan en el objeto negocio de HubSpot del ambiente configurado.
- La verificación y uso real de HubSpot dependen de conectividad y permisos apropiados; una falla no se confunde con una propiedad inexistente.
- La regla de ocho dígitos para teléfono se mantiene por ahora incluso al cambiar el código de país; implementar la captura de teléfonos queda para la tarea correspondiente.
- La comparación de nombres ignora únicamente mayúsculas, minúsculas y espacios al inicio o al final; no se presumen otras equivalencias.
- El comportamiento ante conflictos de nombre al sincronizar conserva el nombre anterior y comunica el error, para respetar la unicidad acordada.
