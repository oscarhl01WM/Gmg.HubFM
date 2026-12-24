# Reglas de negocio y decisiones técnicas — Hub FM

**Versión:** 4 — actualización de decisiones técnicas confirmadas
**Organización:** por pantallas del prototipo y reglas transversales.

Esta versión consolida las reglas y decisiones identificadas en los insumos del Hub. Distingue reglas del prototipo, decisiones de proyecto, propuestas y asuntos pendientes; no convierte por sí sola borradores o supuestos en aprobaciones. Las secciones 10–16 amplían y concilian el contenido, la sección 17 registra las fuentes y la sección 18 clasifica los hallazgos de la revisión del código del prototipo.

## 1. Estudiantes

**EST-01. Identidad y fila.** El estudiante se representa mediante un negocio de HubSpot asociado a un contacto. Cada fila de las tablas representa un negocio; las rutas y los resultados se asocian a ese negocio. Por decisión posterior del responsable, el Hub considera únicamente el pipeline SoyCambio configurado por ambiente: un contacto puede tener allí varios negocios históricos, pero como máximo uno Activo a la vez. Los negocios de otros pipelines se ignoran, incluso al comprobar esa regla. Esta decisión acota la formulación anterior de unicidad global; su eventual efecto contractual se gestiona con los responsables.

**EST-02. Filtro de estado.** La tabla empieza con Activo seleccionado. Permite ver un estado a la vez: Activo, Egresado, Excluido o Retiro voluntario. El estado es un filtro, no una columna. La etiqueta visible para el estado interno Excluido es “Excluido”.

**EST-03. Filtros de la tabla.** Especialidad admite selección múltiple. Avance de ruta se puede filtrar por un intervalo inclusivo de porcentajes. Un negocio sin ruta tiene 0 % de avance. Todos los filtros activos se combinan con AND.

**EST-04. Datos de la ficha.** Los campos que provienen de HubSpot son de solo lectura. La ficha muestra el negocio activo primero y los negocios históricos en orden alfabético. Muestra el periodo de permanencia con una etiqueta visible; no muestra el nombre interno de la propiedad, el periodo del negocio ni un filtro “Sin periodo”.

**EST-05. Periodo de permanencia.** En HubSpot, el periodo de permanencia se guarda en la propiedad del negocio cuyo nombre interno es **periodo_de_ingreso**. El nombre interno no se presenta en la interfaz.

## 2. Seguimiento de actividades

**SEG-01. Negocio activo.** La tabla empieza filtrada por negocios Activos y ofrece el mismo filtro excluyente de estado disponible en Estudiantes.

**SEG-02. Resultado y aprobación.** Los criterios admitidos son nota mínima, asistencia, aprobado/reprobado y completitud de módulos. Los criterios configurados se evalúan con AND. Una actividad queda aprobada y completa cuando cumple todos sus criterios efectivos. Los ejemplos actuales incluyen nota mínima de 70, aprobado/reprobado y asistencia.

**SEG-03. Datos faltantes.** Un valor requerido vacío se considera faltante. No se interpreta como aprobado ni como resultado completo. Una actividad sin todos los resultados necesarios sigue pendiente de aprobación.

**SEG-04. Estado de seguimiento.** El porcentaje de fallos se calcula entre las actividades con resultado registrado. Las actividades sin datos requeridos no entran en el numerador ni en el denominador. Si ninguna actividad tiene resultado, se muestra “Sin resultados”. El código del prototipo difiere cuando hay un criterio fallido y otro faltante; ver PRO-16 y no adoptar ese comportamiento sin resolución. Los rangos son:

- Verde: 0–10 % de fallos.
- Amarillo: más de 10 % y hasta 30 %.
- Naranja: más de 30 % y hasta 60 %.
- Rojo: más de 60 % y hasta 100 %.

**SEG-05. Retirar una asignación.** Solo se puede retirar una asignación del negocio activo. Retirarla no borra la asignación ni sus resultados del historial y no modifica el template de ruta. Si la actividad pertenece a la ruta del negocio, sigue contando como pendiente en el avance.

**SEG-06. Curso llevado.** Un curso se considera llevado cuando se registra el dato del criterio de aprobación. Una nota vacía no cuenta como curso llevado. Para asistencia o aprobado/reprobado se necesita un valor explícito; el campo vacío sigue siendo un dato faltante.

**SEG-07. Cursos repetidos.** Por ahora se compara el nombre de la actividad para reconocer el mismo curso entre negocios. La vista filtra negocios Activos por defecto.

## 3. Rutas de estudio

**RUT-01. Ruta como plantilla.** Una ruta reúne actividades concretas y requisitos de tipo de actividad. No tiene periodo y no vence al cerrar un periodo. No hay mantenimiento local de periodos.

**RUT-02. Estado.** Una ruta nueva comienza activa. Solo las rutas activas reciben nuevas asignaciones. La lista permite ocultar las rutas inactivas.

**RUT-03. Creación y edición.** Todas las personas coordinadoras pueden crear rutas y editar las rutas que crearon mientras no estén asignadas. Una ruta asignada no se puede editar.

**RUT-04. Versiones.** Para cambiar una ruta asignada se crea una copia precargada como nueva versión. Las asignaciones existentes permanecen vinculadas a la versión anterior; las nuevas asignaciones usan la nueva versión. Reemplazar la ruta vigente de un negocio requiere confirmación y conserva el historial de la ruta previa. Un negocio puede tener una ruta vigente.

**RUT-05. Requisitos de actividad.** Una ruta puede tener actividades concretas y requisitos que representen actividades que se asignarán después. Los requisitos se muestran separados de las actividades concretas. No hay tipos mínimos obligatorios; pueden agregarse requisitos como Gira a empresa, Pasantía, Práctica o Campamento. Se puede duplicar un requisito para representar una cantidad mayor.

**RUT-06. Cumplimiento de requisitos.** Una actividad concreta cuyo tipo coincide con un requisito satisface una unidad de ese requisito. Una misma actividad cuenta una sola vez y no puede duplicar avance. Un requisito por sí solo no constituye una actividad asignada. La actividad cuenta como completada cuando cumple su criterio de aprobación.

**RUT-07. Avance.** El avance se expresa como actividades completadas sobre el total de la ruta, por ejemplo 5/8, y como porcentaje. Las actividades extra que no pertenecen a la ruta no aumentan su avance.

## 4. Actividades

**ACT-01. Catálogo.** El catálogo parte de las actividades existentes en HubSpot. El prototipo no crea actividades nuevas ni escribe cambios en HubSpot.

**ACT-02. Edición.** Todas las personas coordinadoras pueden editar campos locales de una actividad mientras no esté asignada a ningún estudiante. El nombre de la actividad no se puede editar. Los datos que provienen de HubSpot son de solo lectura.

**ACT-03. Actividad de ejemplo.** El catálogo local incluye “Actividad de ejemplo (sin asignar)” como registro de muestra sin asignaciones y se puede editar mientras siga sin asignar.

**ACT-04. Interfaz.** La pantalla Actividades no muestra el panel de HubSpot simulado ni mensajes o ayudas que expliquen que la interfaz es una simulación. Se conservan las ayudas operativas, validaciones, errores y confirmaciones que necesitaría una persona usuaria.

**ACT-05. Compañía.** Compañía se configura como propiedad especial en el tipo de actividad y en la actividad, con su nombre interno de HubSpot. La configuración de cada actividad puede usar el valor predeterminado del tipo. El catálogo de actividades no presenta Compañía como columna.

**ACT-06. Presentación del catálogo.** El catálogo de actividades aparece centrado en su página.

**ACT-07. Campos propios.** Los campos especiales definidos directamente en una actividad se guardan en el tracking local y no se sincronizan con HubSpot.

## 5. Tipos de actividad

**TIP-01. Configuración del tipo.** Por decisión posterior del responsable, Super admin busca una propiedad existente del objeto negocio de HubSpot por su nombre interno y crea el tipo con el nombre visible y el tipo de dato obtenidos en solo lectura. Los nombres visibles e internos de tipos son únicos sin distinguir mayúsculas y minúsculas ni espacios al inicio y al final. La propiedad principal no guarda sus opciones como opciones del tipo. El catálogo permite consultar los tipos existentes. No se crean propiedades ni se escribe en HubSpot. Esta decisión sustituye la configuración manual de nombre visible descrita por el prototipo. [Fuente: especificación `specs/E04-rutas-y-asignaciones/TIP-01/spec.md`, RF-001–RF-006 y RF-021].

**TIP-02. Criterio predeterminado.** Un tipo puede definir criterios predeterminados. Una actividad hereda el criterio vigente al configurarse. Si cambia el criterio predeterminado del tipo, las actividades existentes conservan el valor anterior.

**TIP-03. Sobrescritura.** Una actividad puede sobrescribir localmente los criterios heredados. Si no tiene ningún criterio efectivo, no se puede asignar.

**TIP-04. Campos especiales.** Un tipo puede incluir propiedades especiales locales o vinculadas a una propiedad existente de negocio en HubSpot. Las locales no requieren nombre interno y las vinculadas se consultan en HubSpot; una propiedad especial vinculada no puede pertenecer a más de un tipo. Su origen no cambia después de crearla. Los valores se capturarán en la funcionalidad de resultados y una posible escritura futura en HubSpot requiere decisiones y autorización adicionales. [Fuente: TIP-01, RF-007–RF-010].

**TIP-05. Tipos de dato.** En TIP-01 las propiedades especiales locales admiten texto o texto de varias líneas; las vinculadas admiten multiselección, selección única, texto, texto de varias líneas y teléfono, según el mapeo de metadatos documentado. Por decisión del responsable, la sincronización conserva el campo `hidden` recibido para cada opción y marca `hidden: true` las opciones ausentes en una respuesta válida, sin eliminarlas. Una respuesta válida pero incompleta puede ocultar opciones existentes. Las clases de datos adicionales y la captura de valores son materia de funcionalidades posteriores. [Fuente: TIP-01, RF-004, RF-008–RF-011 y RF-014–RF-018].

**TIP-06. Campos requeridos para sincronizar.** Cada campo especial puede marcarse como requerido cuando se configura para sincronización con HubSpot. Cuando una actividad finaliza, si el campo requerido está vacío, se excluye de los datos preparados para sincronizar y el registro permanece pendiente; no se bloquea el guardado local del resultado. Esta versión no hace escrituras reales a HubSpot.

**TIP-07. Compañía en el tipo.** El tipo puede definir el nombre interno de HubSpot para Compañía. La actividad puede sobrescribir ese nombre para sí misma.

**TIP-08. Propiedad requerida para completar.** Por decisión del responsable en TIP-01, cada propiedad especial local o vinculada indica al configurarse si es requerida para completar una actividad. Una propiedad opcional puede quedar sin valor y su ausencia no cuenta como dato faltante al evaluar la completitud. TIP-01 conserva la configuración; la evaluación se implementará en la funcionalidad de resultados. Esta decisión no define la obligatoriedad para sincronizar de TIP-06 ni resuelve por sí sola la relación entre completitud y aprobación de P-03.

## 6. Asignar estudiantes

**ASI-01. Lista de negocios.** La selección masiva muestra los negocios en una tabla con un checkbox por fila y una opción “Seleccionar todo” para los resultados filtrados. No se muestra el botón “Seleccionar todos los resultados”.

**ASI-02. Filtros.** Especialidad y coordinación se combinan con AND. Por ejemplo, se puede filtrar por coordinación María Pérez y especialidad Informática. “Seleccionar todo” selecciona el conjunto que coincide con los filtros.

**ASI-03. Selección persistente.** La selección manual se conserva cuando se cambian o se quitan filtros. Cada fila se puede marcar o desmarcar individualmente.

**ASI-04. Búsqueda.** Se puede buscar a estudiantes por nombre, apellido o correo. Las búsquedas para elegir rutas y actividades permiten escribir para encontrar nombres existentes.

**ASI-05. Revisión previa.** Antes de asignar una ruta o un grupo de cursos/actividades se muestra una pantalla o modal con los elementos concretos que se agregarán. Se pueden quitar elementos de ese lote antes de confirmar.

**ASI-06. Efecto de quitar un elemento del lote.** Quitar un elemento del lote no modifica el template de ruta. Si el elemento forma parte de la ruta y no se asigna, sigue pendiente en el avance del negocio. El efecto sobre asignaciones preexistentes es un conflicto del prototipo pendiente de resolver; ver PRO-17.

**ASI-07. Cursos ya llevados.** En la confirmación, se muestra un aviso no bloqueante si un negocio anterior del mismo estudiante tiene un resultado registrado para una actividad de curso con el mismo nombre. El aviso aparece en el mismo modal, se actualiza según los cursos seleccionados y permite continuar. La identificación entre negocios usa el nombre de actividad por ahora.

**ASI-08. Acceso.** Los negocios de otras coordinaciones se pueden consultar. Su edición al asignar rutas/actividades o registrar resultados en grupo se permite únicamente durante una cobertura vigente, con el permiso individual de edición transversal o para Super admin, según ACC-02–ACC-05; los negocios históricos permanecen en solo lectura.

## 7. Consultas

**CON-01. Selector inicial.** En el prototipo, la pantalla comienza con una selección de tipo de consulta y ofrece una opción: la consulta actual de negocios por ruta, actividad y tipo. El alcance productivo comprende tres consultas gerenciales; ver ALC-01 y CON-05–CON-09.

**CON-02. Tabla y filtros.** Los encabezados Ruta, Actividad y Tipo de actividad se alinean con las columnas de datos. No se agrega un filtro de Actividad. Los filtros disponibles se combinan con AND y usan el campo de coordinación disponible en la vista.

**CON-03. Conteos por negocio.** Total cuenta negocios con la ruta. Completadas cuenta negocios donde todas las actividades de la ruta están aprobadas. En curso incluye los negocios con avance parcial y también los de 0/N actividades aprobadas.

**CON-04. Paginación y exportación.** La tabla permite paginar: 25 filas por página inicialmente, con opciones de 10, 25 o 50. El botón de exportación responde localmente en el prototipo; el formato futuro es .xlsx.

## 8. Accesos

**ACC-01. Roles principales.** Solo existen dos roles: **Super admin** y **Coordinación**. “Coordinación con permiso de edición” no es un rol; es una autorización individual adicional para una persona cuyo rol principal es Coordinación.

**ACC-02. Super admin.** Puede consultar todos los registros y editar los negocios activos de cualquier coordinación; los negocios históricos siguen en solo lectura. Puede administrar usuarios y delegaciones o coberturas. En la tabla de usuarios puede otorgar o retirar el permiso individual de edición a personas coordinadoras.

**ACC-03. Coordinación.** Puede consultar estudiantes de cualquier coordinación y editar los negocios activos de su propia cartera o de la cartera delegada que esté vigente. Sin el permiso individual, no puede editar la cartera de otra coordinación fuera de una cobertura vigente. Los negocios históricos siguen en solo lectura.

**ACC-04. Permiso individual de edición.** Un Super admin puede otorgar a cualquier persona con rol Coordinación la capacidad de editar negocios activos de cualquier coordinación y registrar información de Hub FM, incluidas notas CECI. Los negocios históricos siguen en solo lectura. El permiso no concede administración de usuarios, administración global de coberturas ni configuración global. La coordinación conserva la administración de coberturas sobre su propia cartera conforme a ACC-05. Cada otorgamiento o retiro requiere confirmación y queda en el registro de acceso.

**ACC-05. Cobertura temporal por ausencia.** La cobertura por vacaciones o enfermedad es distinta del permiso individual de edición. Una coordinación puede crear, consultar, editar y revocar las coberturas sobre su propia cartera, otorgándolas a otra coordinación por un rango de fechas. La autorización para administrarlas depende de ser la coordinación cubierta, no de quién creó el registro; por eso puede editar o revocar una cobertura creada por Super admin. Cada cobertura vence automáticamente al terminar el rango; revocarla requiere confirmación y conserva el registro y el historial de cambios. No transfiere la propiedad del negocio en HubSpot.

**ACC-06. Consulta de coberturas recibidas.** La persona delegada puede consultar sus coberturas recibidas en una sección informativa de **Cobertura temporal**, con coordinación que la otorgó, fechas y estado. Desde esa sección no puede editar ni revocar la cobertura. La cobertura activa le permite editar negocios activos de la coordinación cubierta durante el rango vigente. No se agrega un indicador adicional de coberturas otorgadas por la persona actual.

**ACC-07. Administración global de coberturas.** Super admin conserva el CRUD de todas las coberturas desde **Usuarios y coberturas**, incluidas las creadas por coordinaciones. Puede crear coberturas para cualquier coordinación, cambiar sus datos o revocarlas; las revocaciones se conservan como historial.

**ACC-08. Navegación por permisos.** El menú lateral muestra solo las vistas permitidas para el rol actual. **Cobertura temporal** se muestra a Coordinación y no a Super admin. **Usuarios y coberturas** y **Tipos de actividad** se muestran a Super admin y se ocultan a Coordinación. La administración global de coberturas permanece dentro de **Usuarios y coberturas**.

**ACC-09. Registro y recuperación.** El acceso usa correo válido, sin restricción de dominio, y contraseña propia del Hub. El alta envía un enlace para establecer la contraseña y la recuperación envía otro al correo registrado; ambos son de un solo uso. Super admin configura remitente, servicio, credenciales y vigencia por ambiente en parámetros generales. Ver SEC-01–SEC-03.

## 9. Otros: reglas transversales y decisiones técnicas

**OTR-01. Antecedente de demostración.** Los comportamientos de la maqueta histórica se documentan únicamente como antecedente y no acreditan integraciones reales ni constituyen requisitos productivos. La maqueta funcional no se distribuye con el repositorio.

**OTR-02. Presentación de la interfaz.** Las pantallas no muestran avisos de “demo”, “simulación”, “prototipo”, conexión ficticia ni instrucciones internas. La ayuda operativa, errores, confirmaciones y avisos de privacidad deben adecuarse al producto. Los controles “Rol demo” y “Restablecer demo” eran exclusivos de la maqueta y no se trasladan como mecanismos de producción.

**OTR-03. Sincronización futura.** La integración futura se implementaría mediante un worker y se ejecutaría al completar una actividad. Los campos, permisos, estados, negocio objetivo, tratamiento de errores y reintentos todavía están pendientes. Los checkboxes de mapeo de propiedades no activan escrituras desde esta aplicación local.

**OTR-04. Notas de colegio.** Se conserva la vista previa local de la imagen, la extracción simulada, la revisión manual, el cálculo y su historial. La fórmula, los pesos, la escala y el redondeo actuales son ejemplos de demostración, no reglas productivas; la imagen no se envía a servicios externos.

**OTR-05. Exportación.** La exportación del prototipo es simulada. La generación real de archivos .xlsx se hará en una fase posterior.

**OTR-06. Datos de muestra.** Los nombres de rutas del catálogo de ejemplo muestran 2025, como “Ruta Ciber 2025”. Las rutas creadas por las personas usuarias pueden tener cualquier nombre. El catálogo contiene también la actividad de ejemplo sin asignar descrita en ACT-03. La primera página de Estudiantes incluye los negocios activos sin ruta de Mariana Quesada y Esteban Arias; ambos muestran 0 % de avance.

**OTR-07. Decisiones para una fase posterior.** Se definirán el nombre interno de la propiedad del periodo del negocio si es distinta de la propiedad conocida del periodo de permanencia, los campos de sincronización y acceso del worker y la correspondencia del campo de coordinación con HubSpot. El remitente, servicio y credenciales de correo serán configurables por ambiente conforme a SEC-02. La equivalencia de cursos entre negocios puede pasar del nombre de actividad a identificadores internos cuando estos se validen.

**OTR-08. Espaciado de texto.** Los textos secundarios quedan visualmente separados de los nombres en negrita en los resultados de búsqueda de rutas, las tablas de selección de negocios y la confirmación previa de actividades.

## 10. Alcance y límites del Hub

**ALC-01. Alcance base.** La entrega funcional del Hub comprende la definición de rutas y asignación de actividades, el seguimiento y registro de resultados, la administración de acceso y tres consultas gerenciales. La inclusión de las tres consultas procede del alcance funcional §1 y §8 y del backlog REP-01–REP-04; la opción única de CON-01 describe el prototipo, no la totalidad del producto. [Fuentes: alcance funcional §1 y §8; backlog REP-01–REP-04; constitución, principio I].

**ALC-02. Exclusiones.** No se incluyen selección o admisión previa de aspirantes, portal público de estudiantes, gestión financiera o logística, emisión de certificados, migración histórica completa, integración directa con plataformas educativas ni una importación genérica Excel/CSV. La carga inicial limitada de ALC-04 no implica crear una funcionalidad general de importación. Los elementos relativos a automatización de buzones que aparezcan en los insumos corresponden a otro proyecto y deben ignorarse; el correo de recuperación de contraseña del Hub sí está incluido. [Fuentes: alcance funcional §4.2 y §6; constitución, principio I].

**ALC-03. Lectura de notas desde imágenes.** El flujo de imagen, extracción y cálculo de promedios es opcional y está fuera del compromiso base. Su inclusión requiere priorización, capacidad y cambio de alcance aprobados, además de imágenes autorizadas, fórmula, ponderaciones, reglas para datos faltantes/repetidos, revisión humana y destino CRM validados. Hasta entonces se mantiene el proceso manual. La demostración de OTR-04 no autoriza construir esta opción ni usar su fórmula en producción. [Fuentes: alcance funcional §5–§7; backlog OPT-01 y D-18; constitución, principios I–II].

**ALC-04. Cohorte y carga inicial.** El alcance de referencia plantea una carga para la generación 2026–2027 de hasta 160 estudiantes y hasta 15 escenarios de aceptación del Hub, sujetos a datos, formato, recursos y aprobaciones acordados. La fuente de datos operativos y la necesidad de carga adicional están pendientes: solo se construye un script de carga si la sincronización y el Hub no cubren los datos iniciales y se aprueba la necesidad; deberá ser idempotente. Estos límites son de alcance y no una validación de capacidad productiva. [Fuentes: alcance funcional §2.1 y §6; backlog DAT-01, DAT-02 y REL-01].

**ALC-05. Registro y trazabilidad.** Los cambios relevantes de asignaciones, retiros, resultados, permisos y coberturas deben conservar actor, fecha, acción y registro afectado, además de motivo cuando esté disponible. Evitar contenido sensible innecesario en bitácoras; registrar y revisar las excepciones externas en vez de ocultarlas. [Fuentes: alcance funcional §2.2, §3.2 y §4.3; backlog HUB-03; constitución, principios II–III].

## 11. Reglas adicionales de estudiantes, rutas y resultados

**EST-06. Búsqueda y cartera.** La consulta de estudiantes debe permitir localizar a una persona por nombre o identificación y consultar la cartera propia o filtrar por coordinación. La búsqueda por nombre, apellido o correo en los selectores de asignación se conserva conforme a ASI-04. La identidad proveniente de CRM se muestra en modo de solo lectura. [Fuentes: alcance funcional §2.1; backlog HUB-02; reglas ASI-04].

**EST-07. Fuente de la coordinación.** Mantener diferenciados el contacto, el negocio, el propietario principal informado por HubSpot y la persona coordinadora local utilizada por los permisos. El responsable confirmó `coordinador_a_cargo` como propiedad de negocio de tipo Usuario de HubSpot. Según la documentación de HubSpot, su valor es el ID de propietario con el que se consulta el correo; este se compara con el nombre de usuario del Hub, sin exigir verificación adicional. Un coordinador desactivado en HubSpot no conserva edición por cartera propia a partir de esa asignación, aunque su cuenta del Hub esté activa. Tampoco se concede por ella si no se puede determinar su estado, obtener su correo o encontrar correspondencia única; las demás autorizaciones se evalúan por sus propias reglas. Falta validar el acceso real al propietario y su estado. No se debe inferir la equivalencia por nombre ni modificar el propietario por efecto de una cobertura. [Fuentes: aclaración posterior del responsable en Codex; [propiedades de HubSpot](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/guide); [API de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/guide); modelo de datos §«Identidad, negocios y datos de HubSpot» y §«Decisiones pendientes»; ACC-05].

**RUT-08. Denominador y duplicados.** El modelo conceptual propone que el total de una versión de ruta sea la suma de actividades concretas y unidades de requisito de esa versión. El prototipo calcula el máximo por tipo y puede usar actividades directas para cubrir cupos; esta discrepancia queda pendiente en PRO-15 y no debe decidirse por inferencia. Una actividad asignada puede satisfacer una sola unidad; las actividades complementarias y las de versiones históricas no incrementan el avance de la ruta vigente. Al confirmar una asignación se agregan únicamente las actividades faltantes, validando cada negocio y evitando duplicados. El comportamiento de una ruta sin unidades queda pendiente de definición. [Fuentes: modelo de datos §«Rutas y asignaciones por negocio» y §«Vistas y cálculos derivados»; backlog RUT-03 y RUT-06].

**RUT-09. Retiro y efecto externo.** Retirar una asignación requiere confirmación y trazabilidad, conserva el historial y no cambia la definición de ruta. Si existe un dato previamente reflejado en CRM, el retiro no lo revierte silenciosamente; su eventual corrección externa se gestiona como excepción conforme al procedimiento aprobado. [Fuentes: alcance funcional §3.2; backlog RUT-05; reglas SEG-05].

**SEG-08. Guardado parcial y edición por grupo.** Se permite guardar resultados parciales localmente sin marcar la actividad como aprobada o completa y sin escribir en HubSpot. En una operación grupal se pueden aplicar datos comunes y conservar valores individuales, incluidas calificaciones distintas; validar permisos por fila y mostrar las filas omitidas y su motivo. El alcance y backlog indican registrar calificaciones individualmente; la opción de copiar una nota común que aparece en el prototipo está en conflicto y no se adopta sin aprobación, conforme a PRO-18. Los campos y rangos permitidos dependen del tipo aprobado. [Fuentes: alcance funcional §4.1–§4.2; backlog SEG-01–SEG-03 y SEG-03-AC01–AC03].

**SEG-09. Versiones de resultados y criterios.** El modelo conceptual propone conservar revisiones de cada resultado o corrección y derivar los indicadores a partir de los valores y criterios efectivos, sin duplicar estados editables que puedan contradecirlos. Los rangos de nota, asistencia, valores admitidos y correcciones deben validarse con Fundación Monge antes del diseño definitivo. [Fuente: modelo de datos §«Catálogo, criterios, resultados y campos especiales» y §«Decisiones pendientes»; estado: propuesta de modelo, pendiente de aprobación].

**SEG-10. Estado y convalidaciones.** No habilitar la sobreescritura manual del estado de seguimiento sin aprobación: el cálculo vigente es SEG-04. La política de convalidación, evidencia y efecto en CRM está pendiente; un resultado previo o una coincidencia de nombre no debe convertirse automáticamente en una aprobación o actividad completada. [Fuentes: backlog D-02 y D-06; alcance funcional §3.4; reglas SEG-04 y ASI-07].

**EST-08. Programa de pertenencia.** Está pendiente decidir si debe distinguirse Soy Cambio de Soy Cambio U, qué dato de CRM lo identifica y si afecta filtros, rutas o permisos. No inferirlo a partir del nombre de la persona o su especialidad. [Fuentes: alcance funcional §3.4 y §7; backlog D-07].

**EST-09. Propiedad de estado del negocio.** El responsable confirmó para HUB-01 que la propiedad del negocio en HubSpot se llama internamente `estado` y un negocio está activo cuando su valor interno es exactamente `Activo`. La captura proporcionada muestra además los valores internos `Egresado`, `Excluido` y `Retiro voluntario`; en esa captura HubSpot etiqueta `Excluido` como «Dado de baja». La etiqueta visible del Hub sigue siendo «Excluido» conforme a EST-02. Si el estado está vacío o tiene un valor desconocido, la sincronización debe contar el negocio como fallido sin crear ni modificar el registro existente. Una decisión posterior excluye los negocios archivados y limita la lectura y la validación de activos al pipeline SoyCambio configurado por ambiente. El responsable confirmó que la service key tiene autorizada lectura de negocios, contactos y usuarios; las validaciones técnicas restantes constan en HUB-01-D02. [Fuente: aclaraciones y captura proporcionadas por el responsable en Codex; EST-01–EST-02; HUB-01-D02].

## 12. Consultas gerenciales y exportación

**CON-05. Situación de estudiantes.** La primera consulta gerencial presenta la situación de cada estudiante o negocio según el modelo vigente, incluyendo identidad, identificación y especialidad de CRM, coordinación, ruta, avance y estado del Hub. No muestra calificaciones, asistencia ni aprobación individual por actividad. Sus filtros deben conciliarse con las reglas actuales y con CON-02, que solo aplica a la consulta por ruta/actividad/tipo. [Fuentes: alcance funcional §8.1; backlog REP-01; reglas EST-01 y CON-02].

**CON-06. Seguimiento agregado.** La segunda consulta compara, por actividad y ruta o asignación directa, cantidades de asignaciones, en curso y completadas; las directas se identifican como «Sin ruta · directa». No expone nombres ni calificaciones individuales y no agrega un total general. Es necesario definir la correspondencia exacta entre esta agregación por actividad del alcance y los conteos por negocio/ruta de CON-03 antes de unificarlas. El prototipo repite los conteos de ruta en cada fila y no representa los conteos por actividad comprometidos; ver PRO-19. [Fuentes: alcance funcional §8.2; backlog REP-02; reglas CON-03].

**CON-07. Resultados por estudiante y actividad.** La tercera consulta presenta una fila por estudiante o negocio y actividad, con resultados y campos acordes con el tipo. La completitud de captura indica si los datos requeridos están presentes; por sí sola no indica aprobación académica. No se calcula una nota global de la ruta. Definir la dimensión temporal conforme a CON-09 antes de implementar los filtros por período descritos en el alcance. [Fuentes: alcance funcional §8.3; backlog REP-03; reglas EST-01 y SEG-02–SEG-03].

**CON-08. Exportación real.** La entrega prevé exportar las consultas del Hub a Excel, con formato acordado, únicamente columnas autorizadas/visibles y respetando permisos. OTR-05 y CON-04 se refieren a la limitación del prototipo: su botón no prueba que la exportación productiva exista. [Fuentes: alcance funcional §8; backlog REP-04; reglas CON-04 y OTR-05].

**CON-09. Períodos en consultas: pendiente.** El documento de alcance anterior describe filtros y resultados por período; RUT-01 y la decisión posterior confirmada indican que las rutas no tienen período ni catálogo local. Falta definir la fuente y significado del período para filtrar o agrupar resultados gerenciales, y cómo se relaciona con el período de permanencia y los negocios históricos. No se debe crear un catálogo local de períodos de ruta ni eliminar las tres consultas por inferencia. [Fuentes: alcance funcional §8.1–§8.3; reglas EST-05 y RUT-01; backlog D-01; constitución, principio I].

## 13. Integración con HubSpot y datos iniciales

**INT-01. Lectura e identidad.** La integración de lectura debe conservar cada negocio con su identificador y su contacto asociado, y utilizar únicamente campos aprobados. La ejecución manual por Super admin está incluida en HUB-01; la programación nocturna es una tarea futura. Si CRM presenta varios negocios activos para un contacto dentro del pipeline SoyCambio configurado, se debe tratar como inconsistencia a resolver; no seleccionar automáticamente el más reciente. Otros pipelines se ignoran. Las validaciones de acceso, campos y resolución de inconsistencias siguen documentadas en HUB-01. [Fuentes: alcance funcional §3.3; backlog HUB-01 y D-04; decisiones posteriores del responsable; constitución, principio I; EST-01].

**INT-02. Escritura controlada.** La integración prevista se limita a una cuenta de HubSpot y a los campos, objeto, negocio, valores y evento aprobados para cada tipo. No crea propiedades de CRM ni usa propiedades obsoletas por inferencia. El cierre local y el estado de sincronización son conceptos distintos. Las escrituras reales permanecen deshabilitadas hasta aprobar permisos y mapeos; el prototipo no realiza llamadas reales. [Fuentes: alcance funcional §4.3 y §6; backlog SEG-04 y D-03; constitución, principio V].

**INT-03. Errores y reintentos.** Una falla de escritura no debe borrar el resultado local. La propuesta de alcance contempla mostrar Pendiente, Aplicada o Excepción por registro, permitir corrección y reintento a quien tenga autorización y evitar duplicar efectos ya aplicados. Definir con TI los estados definitivos, idempotencia, observabilidad y permisos antes de habilitar el worker. [Fuentes: alcance funcional §4.3; backlog SEG-05; regla OTR-03].

**INT-04. Correspondencia del catálogo: conflicto pendiente.** El alcance anterior exige verificar la correspondencia CRM y mantener en borrador actividades sin correspondencia; ACT-01 y el backlog ajustado parten de actividades ya existentes en HubSpot y diferencian configuración local de sincronización futura. Confirmar con negocio y administración CRM si existe un estado de borrador o bloqueo adicional para configurar/asignar una actividad existente sin mapeo de escritura. No crear propiedades ni habilitar escrituras mientras se resuelve. [Fuentes: alcance funcional §3.1; backlog D-03 y RUT-01; reglas ACT-01 y TIP-03–TIP-06].

**INT-05. Canal externo de solicitudes.** La utilización de SharePoint, Teams u otro canal para solicitar cambios en CRM es una posibilidad pendiente de factibilidad, accesos, capacidad y aprobación; no se duplica automáticamente el canal existente ni se presupone una integración comprometida. [Fuentes: alcance funcional §3.1, §6 y §7; backlog D-05].

## 14. Seguridad y configuración del Hub

**SEC-01. Autenticación y cuentas.** El Hub usa identidad propia con correo válido sin restricción de dominio y contraseña. Super admin crea usuarios; el correo completo se compara sin distinguir mayúsculas de minúsculas y sin otras equivalencias entre direcciones. Cada cuenta tiene exactamente un rol principal, Super admin o Coordinación. Los usuarios se desactivan, no se eliminan; los desactivados no acceden. La API aplica autenticación y autorización propias por acción y registro, sin control institucional adicional. [Fuente: constitución 2.0.0 y decisiones del responsable, 2026-12-21].

**SEC-02. Establecimiento y recuperación de contraseña.** El alta envía un enlace y la recuperación envía otro al correo registrado. Son aleatorios, seguros, de un solo uso, con vencimiento en horas configurable por ambiente y 24 horas por defecto; una nueva solicitud invalida el enlace anterior. La respuesta de recuperación no revela si existe la cuenta. Por ahora no se limitan solicitudes. Super admin configura remitente, servicio y credenciales por ambiente; todo secreto almacenado en BD se cifra y se excluye del código, configuración versionada y registros. No habrá integración con gestor corporativo. La custodia y rotación de llaves se define antes de habilitar secretos reales. [Fuente: constitución 2.0.0 y decisiones del responsable, 2026-12-21; backlog D-08].

**SEC-03. Contraseñas, sesiones y privacidad.** Contraseñas de 8 a 128 caracteres, con mayúscula, minúscula y dígito; se permiten espacios y caracteres especiales. Se almacenan mediante hash adaptativo con sal y parámetros vigentes. Al cambiar o recuperar contraseña se revocan todas las sesiones. Proteger comunicaciones con HTTPS y aplicar CSRF cuando corresponda. Usuarios no se eliminan; quedan pendientes los plazos de retención de eventos y otros datos. No usar datos reales sin autorización. [Fuente: constitución 3.1.0].

## 15. Arquitectura, diseño y calidad

**TEC-01. Stack y arquitectura del Hub.** La aplicación principal utiliza React y Next.js, sin Vite; el backend es una API .NET 10. La arquitectura aprobada por decisión posterior del responsable organiza el backend en `Hub.Api`, `Hub.Business`, `Hub.Repositories` y `Hub.Models`. `Hub.Api` contiene controladores y composición; `Hub.Business`, servicios, casos de uso, reglas, DTOs y contratos de repositorio; `Hub.Repositories`, implementaciones de repositorio y acceso a datos; `Hub.Models`, modelos y entidades. La dirección de dependencias es `Api → Business/Repositories`, `Repositories → Business/Models` y `Business → Models`. No se utiliza `Hub.Infrastructure`. Entity Framework Core está definido para el acceso a datos y TI aprobó su proveedor para SQL Server, según confirmó el responsable en Codex el 21 de diciembre de 2026. El modelo final, la conexión y las migraciones permanecen pendientes de aprobación. El frontend accede a los datos mediante la API, no directamente a SQL Server. Esta decisión específica del Hub reemplaza las propuestas arquitectónicas anteriores. [Fuentes: instrucciones posteriores del responsable; constitución, principio IV].

**TEC-02. Diseño y transferencia.** Aplicar SOLID, separación de responsabilidades e inversión de dependencias dentro de la arquitectura aprobada en TEC-01; mantener código legible y comentarios claros, descriptivos y concisos que expliquen intención y decisiones no evidentes. Registrar en `Program.cs` la composición y el registro de dependencias. Documentar configuración, operación y transferencia al equipo receptor. [Fuente: constitución, principios IV y VII].

**TEC-03. Wiki y operación técnica.** Aplicar los lineamientos institucionales no contradictorios sobre separación de soluciones, contratos asíncronos pertinentes, configuración por ambiente y API documentada/versionada con OpenAPI/Swagger. Para la arquitectura de proyectos y el acceso a datos del Hub prevalece TEC-01 sobre los diagramas y ejemplos históricos de la wiki. Está confirmado `Gmg.Common.Core` 1.1.6 compatible con .NET 10 y se usará desde el feed corporativo sin versionar credenciales. Application Insights se configurará en una etapa posterior con acceso restringido y telemetría mínima. No copiar otras versiones de paquetes ni credenciales del ejemplo histórico. [Fuentes: constitución, principio IV; lineamientos de la wiki §2–§6; confirmación del responsable].

**TEC-04. Infraestructura y entrega.** El código y artefactos se alojan en Azure DevOps; usar revisión por PR y controles de ramas y pipelines acordados. El diagrama de WAF, gateway, VLAN, Windows Server y clúster SQL es propuesto y no aprobado; segmentación, dimensionamiento, despliegue, respaldos, acceso SQL y uso de Docker requieren validación de TI. Docker y despliegue se incorporarán en una etapa posterior. Publicar en ambientes y usar datos reales solo con autorización de los responsables. El backlog antiguo menciona GitHub Actions: debe adaptarse a la decisión posterior de Azure DevOps. [Fuentes: constitución, principio IV y flujo de trabajo; diagrama; backlog ARC-02–ARC-05; confirmación del responsable].

**TEC-05. Inteligencia artificial.** Toda implementación que utilice IA deberá usar OpenAI como proveedor. La selección de modelo, envío y tratamiento de datos, costos, permisos y credenciales requieren aprobación; los secretos no se exponen al frontend y los resultados requieren revisión humana. Esta decisión no incorpora al alcance base la opción de OCR/promedios de ALC-03. [Fuente: constitución, principio IV].

**TEC-06. Diseño visual y accesibilidad.** Utilizar el [sistema visual del Hub](sistema-visual-hub/README.md), sus tokens y el manual de marca; respetar marca, componentes, navegación y jerarquía visual, adaptados a React y Next.js. La interfaz debe ser responsiva, operable con teclado, legible, con foco visible, contraste adecuado y estados identificables sin depender solo del color. La licencia de Gotham y ajustes respecto a tamaños/contrastes del prototipo requieren validación. [Fuentes: constitución, principio VI; sistema visual del Hub].

**TEC-07. Pruebas unitarias.** Cada método del código fuente debe contar con pruebas unitarias atómicas de comportamiento, casos relevantes y errores, con dependencias externas aisladas. La constitución sugiere xUnit para .NET y Jest para React, sujetos a compatibilidad. La herramienta y estrategia de pruebas de integración y extremo a extremo están pendientes: no seleccionar ni implementar suites en esos apartados hasta que se definan. Las actividades de aceptación acordadas no se interpretan por sí mismas como una autorización para elegir esas herramientas. [Fuentes: constitución, principio VII; backlog REL-01].

## 16. Conflictos y decisiones pendientes consolidadas

| ID | Decisión o conflicto | Responsable propuesto | Antes de | Referencia / criterio provisional |
| --- | --- | --- | --- | --- |
| P-01 | Período de resultados y consultas frente a rutas sin período. | Fundación Monge y Coordinación | Implementar filtros temporales y reportes | CON-09; no crear períodos de ruta por inferencia. |
| P-02 | Correspondencia CRM y estado de borrador de actividades existentes. | Fundación Monge, administración CRM y TI | Definir disponibilidad y asignación de actividades | INT-04; no habilitar escrituras sin mapeo. |
| P-03 | Relación entre «completa» y «aprobada». El alcance anterior las distingue; SEG-02 indica que se cumplen juntas al satisfacer criterios efectivos. | Fundación Monge y Coordinación | Cerrar reglas de estados, reportes y sincronización | Aplicar SEG-02 como regla vigente del prototipo y aclarar si se requiere un estado operativo distinto. |
| P-04 | Estado de seguimiento, sobreescritura manual y caso sin resultados. | Fundación Monge y Coordinación | Habilitar cualquier sobreescritura | SEG-04 y SEG-10; usar el cálculo documentado y no habilitar sobreescritura sin aprobación. |
| P-05 | Fórmula de una ruta sin actividades ni requisitos y tratamiento de inconsistencias con más de un negocio activo. | Fundación Monge, CRM y TI | Cálculos productivos y sincronización | RUT-08 e INT-01; no presumir ruta completa ni seleccionar negocio automáticamente. |
| P-06 | ID/tipo de objeto de HubSpot, campos, coordinación, propiedad de período y mapeo a usuarios, incluyendo usuarios inactivos. | Administración CRM y TI | Esquema definitivo y conexión CRM | EST-07, INT-01 y modelo de datos §«Decisiones pendientes». |
| P-07 | Valores permitidos, campos por tipo, escalas, criterios efectivos y correcciones. | Fundación Monge y Coordinación | Activar cierre y validación por tipo | SEG-08–SEG-09 y TIP-02–TIP-06. |
| P-08 | Destino CRM, propiedad, valores, evento, permisos, errores, reintentos y monitoreo por tipo. | Fundación Monge, administración CRM y TI | Habilitar escritura real | INT-02–INT-03; mantener captura local. |
| P-09 | Frecuencia y campos de lectura, disparo manual y resolución de conflictos. | Fundación Monge, CRM y TI | Habilitar sincronización real | INT-01; ejecución nocturna es propuesta. |
| P-10 | Política de convalidación, identificación de cursos repetidos y clasificación por programa. | Fundación Monge y administración CRM | Automatizar convalidaciones o clasificar por programa | SEG-10, EST-08 y ASI-07; nombre solo como criterio provisional documentado. |
| P-11 | Acceso propio sin control institucional adicional; remitente, proveedor y credenciales configurables por ambiente. | Responsable del proyecto | Decisión funcional resuelta; faltan valores reales y mecanismo de custodia de llaves. | SEC-01–SEC-02; decisiones del responsable, 2026-12-21. |
| P-12 | Los usuarios se desactivan y no se eliminan; siguen pendientes privacidad, plazos de retención de eventos y otros datos, IA y licencia tipográfica. | Fundación Monge, TI y responsables de datos | Definir plazos y tratamiento antes de producción. | SEC-03, TEC-05–TEC-06. |
| P-13 | Alcance de notas por imagen: contratación, propietario del reporte (contacto o negocio), fórmula, período, evidencia y destino. | Fundación Monge, Coordinación y West Monroe | Incorporar el flujo opcional | ALC-03; modelo de datos §«Notas de colegio / CECI». |
| P-14 | Fuente y necesidad del script de carga; formato, datos y responsables. | Fundación Monge, TI y responsable de datos | Preparar carga inicial | ALC-04; backlog DAT-01–DAT-02. |
| P-15 | Existen ambientes de pruebas y producción con parámetros independientes; secretos en BD cifrados y sin gestor corporativo. Pendientes custodia/rotación de llaves, topología, observabilidad, acceso SQL, despliegue y recuperación. | TI y responsable técnico | Definir protección de llaves y aprobar despliegue antes de usar secretos reales. | Constitución 2.0.0; TEC-03–TEC-04; proveedor y esquema siguen pendientes. |
| P-16 | Canal para solicitar cambios de CRM, uso de SharePoint y permisos. | Fundación Monge, administración CRM y TI | Habilitar integración de solicitudes | INT-05. |

## 17. Fuentes consultadas y criterio de conciliación

- Las reglas conservan los identificadores EST, SEG, RUT, ACT, TIP, ASI, CON, ACC y OTR. Los ítems 10–16 incorporan decisiones adicionales; se identifican las propuestas y conflictos pendientes.
- [Alcance funcional final del Hub](alcance-funcional-final-del-hub-fundacion-monge.pdf), especialmente §1–§8; [backlog ajustado](backlog-propuesto-hub-y-buzones-fundacion-monge-ajustado.xlsx), hojas de historias, criterios, decisiones y trazabilidad, solo para el Hub.
- [Modelo de datos borrador](modelo-datos-borrador.md): modelo conceptual no aprobado. La sección 18 conserva los hallazgos de una revisión histórica de la interfaz; las inferencias no prueban funcionalidades productivas y excluyen datos, servicios y acciones simuladas.
- [Constitución](../../.specify/memory/constitution.md), [lineamientos extraídos de la wiki](lineamientos-wiki-grupo-monge.md), [diagrama de arquitectura](diagrama-arquitectura.png), [sistema visual](sistema-visual-hub/README.md) y manual de marca: decisiones y referencias técnicas, con vigencia y aprobaciones identificadas donde corresponde.
- Se aplican las decisiones posteriores expresas del responsable: React + Next.js sin Vite, API .NET 10, arquitectura `Api/Business/Repositories/Models`, Entity Framework Core y su proveedor SQL Server aprobado por TI, organización frontend por páginas/rutas sin `src/features`, `Gmg.Common.Core` 1.1.6 compatible con .NET 10, acceso propio por correo/contraseña, OpenAI para IA, Azure DevOps, rutas sin período y un único negocio activo por contacto dentro del pipeline SoyCambio configurado, sin revisar otros pipelines. Application Insights, Docker y despliegue quedan para una etapa posterior. El esquema necesario puede diseñarse por feature; las conexiones reales y el despliegue requieren validación institucional.

## 18. Revisión de la lógica del prototipo v3

Esta sección conserva la revisión estática histórica del flujo y de las validaciones de la interfaz examinada. Los nombres de funciones y números de línea identifican la evidencia de esa revisión; el código examinado no se distribuye con el repositorio y no es una dependencia para aplicar estas reglas. Los valores de ejemplo, inicialización de datos ficticios, persistencia local, identidad y roles de demostración, servicios `HubSpotMock` y `OpenAIMock`, exportaciones simuladas y extracción/cálculo simulado de imágenes **no se interpretaron como reglas productivas**. La revisión describe el código; no certifica que implemente correctamente los requisitos.

**Clasificación:** «Corroborada» significa que el comportamiento coincide con una regla explícita existente; la fuente de aprobación sigue siendo la regla o documento citado, no el código. «Observada, pendiente» significa que se deduce del código y requiere confirmación antes de aplicarse al Hub. «Conflicto o riesgo» identifica diferencias o efectos que no deben copiarse automáticamente. No se han convertido estas observaciones en decisiones aprobadas.

### 18.1 Comportamientos corroborados por reglas explícitas

**PRO-01. Acceso a negocios activos — corroborada.** El código restringe la edición a negocios activos para Super admin, coordinación propia, permiso transversal o cobertura vigente; las fechas de la cobertura se comprueban al decidir. Corrobora ACC-02–ACC-05 y ASI-08, sin demostrar que exista seguridad real en el backend. Fuente: `canEditStudent`, `app.js:321–329`.

**PRO-02. Rutas y criterios para asignar — corroborada.** Solo se ofrece una ruta activa para nuevas asignaciones y, antes de asignarla, se rechazan las actividades concretas sin criterios efectivos. Las actividades sin criterios tampoco se ofrecen en asignación directa. Corrobora RUT-02, TIP-03 y RUT-08, salvo los conflictos de cómputo señalados más abajo. Fuente: `hasApprovalCriteria`, `renderAssignmentControls`, `assignStudents` y `assignActivityToStudents`, `app.js:345–349, 1635–1665, 1762–1805`.

**PRO-03. Historial de rutas y actividad retirada — corroborada.** Al reemplazar una ruta se pide confirmación y se conserva referencia de la anterior; al retirar una actividad se solicita confirmación y el registro queda marcado como retirado. Corrobora RUT-04, SEG-05 y RUT-09; la persistencia y auditoría definitivas corresponden al Hub. Fuente: `removeBusinessActivityAssignment`, `removeProfileActivityAssignment`, `addStudentToRoute` y `assignStudents`, `app.js:417–425, 1606–1621, 1743–1759, 1813–1827`.

**PRO-04. Selección filtrada en asignaciones — corroborada.** La pantalla de asignación combina especialidad, coordinación y búsqueda, limita las opciones a negocios activos editables y conserva la selección al cambiar filtros. La casilla «Seleccionar todo» actúa sobre las coincidencias filtradas y permite desmarcarlas. Corrobora ASI-01–ASI-03 y ASI-08. Fuente: `getMatchingAssignableBusinesses`, `renderSuggestions` y manejador de selección, `app.js:1688–1701, 1893–1928, 2792–2809`.

**PRO-05. Tipos y campos especiales — corroborada.** El nombre visible e interno del tipo son obligatorios; los campos especiales son configurables por tipo y el nombre interno de HubSpot se solicita si se marca sincronización. Los campos propios de una actividad permanecen diferenciados de las propiedades de tipo. Corrobora TIP-01, TIP-04–TIP-05 y ACT-07; no prueba una integración real. Fuente: `addActivityType`, `saveActivityTypeSettings`, `renderRecordProperties`, `app.js:708–729, 739–772, 1457–1467`.

**PRO-06. Aviso de curso previo — corroborada con reserva.** La revisión previa muestra una advertencia no bloqueante por curso con el mismo nombre y dato de criterio registrado en un negocio histórico. Corrobora ASI-07 en su finalidad; PRO-14 precisa una excepción de registros retirados que requiere confirmación. Fuente: `getPreviousBusinessCourseWarning` y `renderAssignmentReviewWarning`, `app.js:1859–1890`.

### 18.2 Conductas observadas; pendientes de decisión

**PRO-07. Evaluación de módulos y umbrales — observada, pendiente.** Para una actividad con módulos, el código evalúa cada módulo con sus propios criterios: un resultado fallido en cualquier módulo marca fallida la actividad; todos deben aprobarse para marcarla aprobada; en los demás casos queda en progreso. El umbral numérico se cumple con una nota igual o superior. Para que una actividad modular sea asignable, cada módulo debe tener al menos un criterio; al guardar su configuración cada módulo debe tener nombre. Confirmar si estas reglas aplican a todos los tipos y cómo se relacionan con SEG-02 y P-07. Fuente: `hasApprovalCriteria`, `evaluateCriteria`, `evaluateAssignedActivity`, `saveActivity`, `app.js:345–349, 441–479, 2138–2172`.

**PRO-08. Validación de notas y nombres técnicos — observada, pendiente.** La interfaz del prototipo limita el campo numérico de nota a 0–100 y la actualización masiva rechaza valores fuera de ese intervalo. La creación de tipos rechaza nombres visibles duplicados sin distinguir mayúsculas/minúsculas y nombres internos con espacios; las propiedades sincronizables requieren nombre visible e interno sin espacios, y la configuración de compañía requiere nombre interno sin espacios. Confirmar escalas, unicidad y validaciones con Fundación y CRM; los ejemplos de nota y nombres internos no son decisiones productivas. Fuente: `renderResultInput`, `applyActivityBulkUpdate`, `addActivityType`, `saveActivityTypeSettings`, `saveActivity`, `app.js:708–724, 739–768, 1433–1444, 1543–1549, 2174–2177`.

**PRO-09. Vigencia y validación de coberturas — observada, pendiente.** El código solo permite seleccionar dos coordinaciones activas diferentes, exige fechas de inicio y fin y acepta que sean iguales; comprueba la cobertura con ambos extremos inclusivos usando la fecha de Costa Rica. Muestra estados programada, activa, vencida o revocada; permite editar o revocar registros no revocados, incluso vencidos. No se encontró una validación de solapamientos en `saveDelegation`. Confirmar extremos, zona horaria, ediciones retroactivas, solapamientos y reglas para coordinaciones inactivas antes de trasladarlos a producción. Fuente: `getCoordinatorNames`, `delegationStatusLabel`, `saveDelegation`, `canEditStudent` y `currentDateISO`, `app.js:321–329, 837–852, 989–1036, 3022–3027`.

**PRO-10. Bloqueo de edición por historial — observada, pendiente.** Para habilitar la edición de una actividad, el prototipo considera tanto asignaciones activas como actividades presentes en una ruta vigente o histórica; para una ruta considera asignación vigente o histórica. La creación de una copia inicia una ruta activa independiente. Confirmar si una referencia histórica debe impedir la edición aunque ya no existan asignaciones activas y si el estado inicial de las copias debe ser siempre activo. Fuente: `hasAssignedActivity`, `canEditRoute`, `beginRouteForm` y `saveRoute`, `app.js:351–371, 1931–1950, 1995–2022`.

**PRO-11. Búsquedas, selecciones y métricas — observada, pendiente.** En Estudiantes y Seguimiento el código inicializa el filtro de coordinación con la coordinación actual; en Estudiantes permite además «Todos los estados» y el selector de cabecera abarca solo las filas editables de la página visible. En Seguimiento, «Seleccionar todo» abarca filas editables de todas las páginas que cumplan filtros. Las métricas superiores se calculan sobre negocios activos editables, independientemente de los filtros visibles de la tabla; agrupan amarillo y naranja en «Requieren seguimiento». Confirmar el alcance deseado de filtros, selección y métricas antes de adoptar estos detalles. Fuente: `renderMetrics`, `renderStudentTable`, `renderActivityTracking` y manejadores de selección, `app.js:648–660, 1072–1115, 1145–1149, 1275–1315, 2851–2864`.

**PRO-12. Condiciones para actualizar resultados en grupo — observada, pendiente.** La operación solicita confirmación e informa cuántas filas seleccionadas carecen del criterio o módulo elegido; solo modifica las filas que lo contienen y conservan permiso. Los módulos se identifican por ID, por lo que la coincidencia de nombres por sí sola no los agrupa. Confirmar la política por campo, la granularidad por módulo y cómo comunicar todas las filas omitidas. Fuente: `renderTrackingBulkControls` y `applyActivityBulkUpdate`, `app.js:1322–1337, 1536–1585`.

**PRO-13. Estado de una ruta sin unidades — observada, pendiente.** Una ruta con cero unidades se presenta con 0 % y «Sin actividades»; en la consulta del prototipo el negocio se cuenta «En curso», porque solo considera completada una ruta con total mayor que cero. Esta observación no resuelve P-05 ni establece el comportamiento productivo. Fuente: `getStudentSummary` y `renderQueries`, `app.js:521–532, 791–796`.

**PRO-14. Alcance de la advertencia de curso previo — observada, pendiente.** La comparación ignora mayúsculas/minúsculas y espacios en los extremos; considera que existe dato si hay al menos un criterio registrado, incluso sin aprobación completa. La función excluye registros marcados como retirados de negocios anteriores. Confirmar si la advertencia debe incluir también resultados históricos de asignaciones retiradas y si un dato parcial basta para considerar que un curso fue llevado. No borrar ni ignorar el historial por esta observación. Fuente: `hasRecordedCriterionData` y `getPreviousBusinessCourseWarning`, `app.js:482–496, 1859–1875`.

### 18.3 Conflictos o riesgos que requieren resolución

**PRO-15. Denominador de avance y actividades directas — conflicto.** `getRouteProgress` suma, por cada tipo, el **máximo** entre el número de actividades concretas y el de requisitos de ese tipo; no suma ambos. Ejemplo: una actividad concreta y dos requisitos del mismo tipo producen dos unidades en el prototipo, mientras RUT-08/modelo conceptual indican tres. Además, si quedan cupos por tipo, el código puede usar un registro directo sin `routeId` para satisfacer uno, mientras RUT-07 excluye actividades extra del avance. Confirmar si los requisitos se superponen o son adicionales a las actividades concretas y cuándo una actividad directa puede vincularse formalmente a uno. No implementar ninguna fórmula como definitiva hasta resolverlo. Fuente: `getRouteProgress`, `app.js:543–582`; contraste: RUT-05–RUT-08 y modelo de datos §«Rutas y asignaciones por negocio».

**PRO-16. Fallo con criterios faltantes — conflicto.** `evaluateCriteria` da prioridad a un criterio fallido antes de comprobar si falta otro; por ejemplo, una nota inferior al umbral y asistencia vacía producen «Reprobado». `getStudentSummary` cuenta los estados reprobados en la tasa de fallos, por lo que ese resultado parcial puede entrar en el denominador. SEG-03–SEG-04 dicen que los datos requeridos faltantes no son resultado completo y se excluyen del cálculo. Confirmar qué estado se muestra y si cuenta cuando coexisten un criterio fallido y uno faltante; no inferir que una nota vacía o asistencia sin valor sea aprobada. Fuente: `evaluateCriteria`, `evaluateAssignedActivity` y `getStudentSummary`, `app.js:441–479, 521–540`; contraste: SEG-03–SEG-04.

**PRO-17. Desmarcar una actividad ya asignada — riesgo de implementación.** Durante la revisión de una ruta, `addStudentToRoute` llama a retirar toda actividad concreta desmarcada, incluso si ya tenía una asignación activa previa; el resultado queda marcado como retirado. ASI-06 y RUT-08 describen retirar un elemento del lote y agregar solo asignaciones faltantes, sin autorizar retirar silenciosamente una asignación existente. Confirmar el tratamiento de una actividad ya asignada y desmarcada y usar una confirmación explícita para cualquier retiro permitido; no copiar el efecto lateral del prototipo como regla. Fuente: `showAssignmentReview`, `addStudentToRoute` y `removeBusinessActivityAssignment`, `app.js:417–425, 1743–1759, 1830–1856`; contraste: ASI-05–ASI-06 y SEG-05.

**PRO-18. Nota común masiva — conflicto.** La interfaz permite seleccionar «Nota» o nota de módulo y aplicar el mismo valor a todas las filas elegibles. El alcance §4.2 y el criterio SEG-03-AC02 del backlog establecen que las calificaciones individuales se registran por estudiante y no se copia un valor único a todas las filas. Mantener la regla documental vigente hasta que Fundación Monge apruebe explícitamente una excepción; el comportamiento del prototipo no la autoriza. Fuente: `applyActivityBulkUpdate`, `app.js:1536–1580`; contraste: SEG-08 y backlog SEG-03-AC02.

**PRO-19. Conteos por ruta repetidos en filas de actividad — conflicto.** La consulta v3 calcula Total, En curso y Completadas **por ruta** y repite esos conteos en cada fila de actividad de esa ruta. CON-03 describe esos conteos por negocio/ruta, pero el alcance §8.2 y CON-06 piden el seguimiento agregado **por actividad**, incluidas asignaciones directas sin ruta. No interpretar los números repetidos como conteos reales por actividad ni sustituir la consulta gerencial comprometida; definir y validar ambas vistas. Fuente: `renderQueries`, `app.js:774–809`; contraste: CON-03, CON-06 y alcance §8.2.

**PRO-20. Alcance del estado de seguimiento — pendiente.** El código calcula la tasa de fallos a partir de los estados devueltos por `getRouteProgress`, es decir, las unidades consideradas para la ruta vigente y ciertos cupos por tipo; un negocio sin ruta muestra «Sin ruta» aunque tenga actividades directas. SEG-04 habla de actividades con resultado registrado sin precisar si incluye actividades complementarias o negocios sin ruta. Confirmar universo de resultados, tratamiento de actividades directas, unidades de requisito y negocio sin ruta. Fuente: `getStudentSummary` y `getRouteProgress`, `app.js:521–582`; contraste: SEG-04 y RUT-07.

**PRO-21. Reasignación y valores históricos — pendiente.** `getRecord` excluye asignaciones retiradas y `ensureActivityRecord` crea un nuevo registro si no existe uno activo; por ello, al reasignar una actividad retirada el prototipo no restaura automáticamente los valores anteriores en el registro activo. Confirmar si la nueva asignación debe iniciar vacía o recuperar valores y cómo se relaciona con la trazabilidad del historial. Fuente: `getRecord`, `getStoredRecord` y `ensureActivityRecord`, `app.js:407–415, 503–518`; contraste: SEG-05 y ALC-05.

### 18.4 Validación puntual y límites

Se ejecutaron tres comprobaciones aisladas con datos sintéticos sobre las funciones del archivo original: (1) una actividad concreta más dos requisitos del mismo tipo y una actividad directa aprobada; (2) un criterio fallido con otro faltante; y (3) desmarcar una actividad previamente asignada durante una asignación de ruta. Las tres reprodujeron los comportamientos descritos en PRO-15, PRO-16 y PRO-17. Son comprobaciones de la lógica local, no pruebas de integración, extremo a extremo, seguridad real ni aceptación funcional.

La revisión no convierte la autenticación simulada en seguridad real ni los estados del mock en evidencia de escritura a HubSpot. No se extraen reglas productivas de `js/data/mock-data.js`, `js/services/hubspot-mock.js`, `js/services/openai-mock.js`, acciones de simulación o la fórmula de imágenes de demostración. Los detalles históricos y cualquier efecto externo deben definirse conforme a la constitución y a las decisiones aprobadas.
