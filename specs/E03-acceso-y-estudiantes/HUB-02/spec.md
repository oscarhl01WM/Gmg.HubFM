# HUB-02 — Lista y perfil de estudiantes de solo lectura

**Estado:** implementación terminada por decisión del responsable. La validación con HubSpot autorizado sigue pendiente; se observó un error 503 al volver de una ficha y su causa no ha sido confirmada.

**Alcance solicitado:** una página compartida entre Super admin y Coordinación presenta una fila por estudiante sincronizado, con nombre y apellido, cédula, especialidad y coordinación. Cada columna textual visible tiene un filtro libre propio, incluidas las columnas que se agreguen en el futuro. El filtro de coordinación se presenta en el encabezado de su columna y el filtro por estado en una sección separada de la tabla. Al seleccionar la fila se abre una ficha de solo lectura con nombre y apellido, cédula, especialidad, coordinación, correo y teléfono.

## Clarifications

### Session 2026-12-22

- Q: ¿Debe HUB-02 incluir filtros por columna y filtro por coordinación, como pide el backlog? → A: Sí; cada columna textual visible tiene un filtro libre propio, coordinación conserva su selector y estado se mantiene en una sección separada de la tabla.
- Q: ¿Dónde debe ubicarse el filtro de coordinación? → A: En el encabezado de la columna de coordinación.
- Q: ¿El buscador libre debe buscar solo por nombre y cédula, mientras coordinación se filtra desde el encabezado y estado desde la sección aparte? → A: Se reemplaza el buscador global por filtros de texto independientes para cada columna textual visible, incluidas las que se agreguen en el futuro; coordinación conserva su selector.
- Q: ¿Qué debe ver Coordinación por defecto al abrir la lista de estudiantes? → A: Su propia cartera, con el filtro de coordinación aplicado a la coordinación de la persona autenticada; puede cambiar el filtro para consultar otra coordinación. Super admin abre sin filtro de coordinación.
- Q: ¿La columna del estudiante debe mostrar solo el primer nombre disponible o incluir también el apellido para formar el nombre completo? → A: Incluir también el apellido mediante la propiedad `contact.lastname` de HubSpot.
- Q: ¿Qué queda confirmado del contrato CRM y cómo se resuelve la coordinación asociada a la sesión? → A: Los campos y su visualización ya se confirmaron en una etapa anterior, y el acceso es de solo lectura. Para el filtro inicial de Coordinación, consultar HubSpot con el correo de la cuenta autenticada y usar el ID interno del propietario devuelto. La validación real se hará durante la implementación de HUB-02.
- Q: ¿El pantallazo debe guiar solo el diseño de la ficha, o también debemos agregar las pestañas «Resumen / Notas de colegio» y el selector de ruta activa? → A: Solo adaptar el diseño; conservar el alcance de lectura actual.

## Historias de usuario

La prioridad indica el orden de entrega propuesto dentro de HUB-02.

### US1 — Consultar y buscar en el directorio (P1)

Como persona autenticada con rol Super admin o Coordinación, quiero consultar estudiantes y buscar en la información visible para encontrar rápidamente la fila que necesito.

- Dado que abro la lista, cuando carga correctamente, entonces veo nombre y apellido, cédula, especialidad y coordinación, con estado inicial `Activo` y paginación.
- Dado que consulto la lista, cuando veo la tabla, entonces hay un filtro de texto libre en cada columna textual visible, incluida nombre y apellido, cédula y especialidad; coordinación conserva su selector de encabezado y estado permanece separado de la tabla.
- Dado que escribo en varios filtros de columna, cuando la lista se actualiza, entonces cada coincidencia parcial se busca sin distinguir mayúsculas y minúsculas, todos los filtros se combinan y se aplican antes de paginar. Cada columna textual visible que se agregue después también tendrá su filtro propio.
- Dado que cambio de página, cuando la lista se actualiza, entonces se conservan los filtros de columna, coordinación y estado.
- Dado que limpio los filtros, cuando la lista se actualiza, entonces los filtros de texto quedan vacíos, el estado vuelve a `Activo`, Coordinación vuelve a la cartera de la sesión y Super admin queda sin coordinación seleccionada; la página vuelve a `1`.
- Dado que cambio el estado, entonces el control sigue separado de la tabla y los filtros se aplican antes de paginar.

### US2 — Consultar y cambiar la coordinación (P1)

Como persona autenticada, quiero que la lista use la coordinación correcta de inicio y poder elegir otra desde la tabla.

- Dado que ingreso como Coordinación, cuando abro la lista, entonces se aplica inicialmente la coordinación resuelta en HubSpot con el correo de mi cuenta autenticada.
- Dado que ingreso como Super admin, cuando abro la lista, entonces no se aplica filtro inicial por coordinación.
- Dado que elijo una coordinación desde el encabezado de esa columna, cuando la lista se actualiza, entonces se muestran las coincidencias de esa coordinación y se conserva el filtro al paginar.

### US3 — Consultar la ficha del estudiante (P2)

Como persona autenticada con rol Super admin o Coordinación, quiero abrir la ficha de un estudiante para consultar los mismos datos confirmados sin modificarlos.

- Dado que selecciono una fila, cuando se abre la ficha, entonces veo nombre y apellido, cédula, especialidad, coordinación, correo y teléfono, sin acciones de edición.
- Dado que abro la ficha, cuando se presenta, entonces veo la etiqueta verde «Ficha de estudiante», el nombre junto a sus iniciales dentro de la tarjeta y coordinación como un campo junto a cédula, especialidad, correo y teléfono. La ficha incluye un enlace para regresar a estudiantes y no muestra los textos «Consulta de contacto en HubSpot · solo lectura» ni «Datos de HubSpot · solo lectura».
- Dado que HubSpot no responde, cuando falla la consulta, entonces veo un error de indisponibilidad y no datos locales antiguos presentados como vigentes.

- Ambas funciones requieren sesión válida y autorizan la lectura a los dos roles para todos los estudiantes, conforme a ACC-02 y ACC-03. La autorización se verifica en el servidor para cada registro.
- En la lista, Coordinación inicia con el filtro del encabezado de coordinación aplicado a la coordinación asociada a la sesión; para resolverla, se consulta HubSpot por el correo de la cuenta autenticada y se usa el ID interno del propietario devuelto, que corresponde a `deal.coordinador_a_cargo`. Puede cambiar el filtro conforme a ACC-03. Super admin inicia sin filtro de coordinación.
- El filtro por estado se presenta en una sección separada de la tabla. Inicia en `Activo` y permite seleccionar `Egresado`, `Excluido` o `Retiro voluntario` (EST-02, EST-09). Cada fila corresponde a un negocio de SoyCambio sincronizado; no se consultan otros pipelines para formar el padrón.
- Los datos y el estado se consultan en HubSpot al solicitarse: `contact.firstname`, `contact.lastname`, `contact.cedula`, `contact.email`, `contact.telefono_celular`, `deal.especialidad_tecnico`, `deal.especialidad`, `deal.coordinador_a_cargo` y `deal.estado`. Para especialidad se usa primero `deal.especialidad_tecnico`; si está vacío, se usa `deal.especialidad`. La coordinación se presenta con el nombre de la persona propietaria cuando está disponible. Los campos vacíos se muestran como «No disponible».
- La consulta de lista solicita al contacto solo las propiedades que usa: nombre, apellido y cédula. La ficha solicita además correo y teléfono.
- Si HubSpot no responde, se informa indisponibilidad; no se sustituye por una copia local ni se considera vacío un dato que no pudo consultarse. No se escriben datos en HubSpot.
- La lista se pagina y el detalle usa el identificador local opaco; no se exponen las credenciales o identificadores de HubSpot al navegador.
- Se difieren edición, historial de cambios y caché. Una caché de la lista con refresco cada hora se considera para una etapa posterior; su diseño y tratamiento de fallos quedan por definir. La definición de accesos de edición, permisos de cartera y campos adicionales no bloquea esta lectura.

**Verificación:** probar ambos roles y rechazos, filtro inicial de coordinación, filtro de coordinación en el encabezado, filtro de estado separado, búsqueda en todas las columnas antes de paginar, nombre completo, datos vacíos y errores CRM; validar navegación por teclado, vista móvil y lectura real con configuración autorizada durante la implementación de HUB-02.
