# Modelo conceptual: HUB-01

Este documento expresa contratos de dominio, no DDL ni modelo físico aprobado. TI aprobó el proveedor EF Core para SQL Server; D04 sigue bloqueando `DbContext`, configuración de conexión y migraciones hasta que se aprueben el modelo final y las decisiones restantes. Se requieren decisiones D01/D02/D04/D05 de [plan.md](plan.md).

## Propuesta conceptual para revisión de D04

El responsable confirmó que **todavía no existe un modelo definitivo aprobado**. Las siguientes estructuras son una propuesta de trabajo para TI y responsables de datos; no constituyen aprobación de tablas, columnas, tipos SQL, índices, conexión ni migraciones.

### Registro local de estudiante

| Dato propuesto | Uso | Restricción o decisión para revisión |
|---|---|---|
| Identificador local | Referencia estable para relaciones del Hub y solicitudes autorizadas. | Su tipo, generación y representación quedan por definir. |
| `HubspotDealId` | Vincula la identidad con un negocio de HubSpot. | Obligatorio y único por negocio; formato y longitud físicos pendientes. |
| `HubspotContactId` | Vincula el contacto asociado a ese negocio. | Obligatorio; puede repetirse entre negocios de un contacto. Solo cambia cuando HubSpot informa una asociación única diferente. |

La propuesta no agrega otros campos de perfil provenientes de HubSpot. Rutas, asignaciones y resultados se relacionarían con la identidad local del negocio; sus claves y relaciones definitivas requieren revisión conjunta con esas features. La unicidad por negocio y la creación concurrente deben garantizarse de forma atómica en el diseño aprobado; un estudiante existente con el mismo contacto no debe recibir una actualización.

### Registro de ejecución de sincronización

| Dato propuesto | Uso | Restricción o decisión para revisión |
|---|---|---|
| Identificador de ejecución | Correlaciona la solicitud, el worker y el resultado. | Tipo y mecanismo de generación por definir. |
| Estado | Distingue pendiente, en curso, completada, parcial o fallida. | Las transiciones y la recuperación tras interrupción requieren la decisión operativa D05. |
| Fechas de inicio y fin | Permiten conocer el ciclo de la ejecución. | Disponibilidad antes del inicio o fin, zona horaria y representación física por definir. |
| Conteos | Informan creados, contactos actualizados, existentes sin cambios y fallidos. | Valores no negativos por negocio procesado; no representan el total si la lectura quedó incompleta. |
| Origen y actor autorizado | Permiten diferenciar solicitud manual de una ejecución futura programada. | Identidad, datos mínimos, almacenamiento y retención pendientes de TI y D05. |

La ubicación y persistencia de este registro, junto con la exclusión entre ejecuciones y su recuperación, deben acordarse con TI; el modelo no presupone que una tabla por sí sola resuelva la coordinación. Las reglas de retención y diagnóstico deben evitar secretos y datos personales innecesarios.

### Decisiones necesarias antes del esquema físico

1. Aprobar el modelo, identificadores internos, tipos y longitudes de los IDs de HubSpot, relaciones con rutas/resultados y restricciones de unicidad.
2. Acordar la persistencia y retención de ejecuciones, la coordinación entre instancias y el tratamiento de interrupciones con D05.
3. Aprobar conexión por ambiente y estrategia de migraciones. Solo después se puede configurar el proveedor ya aprobado y crear `DbContext` o migraciones.

## Estudiante por negocio

| Dato | Significado y reglas |
|---|---|
| `HubspotDealId` | Identificador externo de negocio, cadena opaca no vacía; identifica de manera única el registro local. No convertir a número ni deducir significado. |
| `HubspotContactId` | Identificador externo de contacto, cadena opaca no vacía. Puede repetirse entre negocios históricos; no es llave única. |
| Identidad local | Clave interna y restricciones físicas sujetas a D04; mantiene vínculos existentes de rutas, asignaciones y resultados asociados al negocio. |

Los demás campos de perfil CRM no se persisten en Estudiante. Para un negocio nuevo se crea la identidad; si ya existe y mantiene el mismo contacto único, se clasifica como existente sin cambios y no se ejecuta una actualización. La única excepción es un cambio de contacto único: se actualiza exclusivamente `HubspotContactId` en el mismo registro sin modificar `HubspotDealId`, otros datos ni vínculos locales. Sin contacto o con varios contactos distintos: fallo, sin crear ni modificar ese negocio. Duplicados de etiqueta para el mismo contacto no son contactos diferentes. Un reintento no duplica el negocio; la unicidad física y atomicidad quedan sujetas al esquema aprobado.

## Candidato de sincronización

Representación transitoria y mínima: ID de negocio, ID(s) distintos de contacto, pipeline, estado y demás campos estrictamente necesarios una vez aprobados. Leer páginas y asociaciones completas; seleccionar el pipeline configurado para el ambiente sin filtrar por el período de permanencia `periodo_de_ingreso`. La propiedad interna de HubSpot es `estado`; el valor interno `Activo` identifica un negocio activo. La captura también muestra los valores internos `Egresado`, `Excluido` y `Retiro voluntario`. Un estado vacío o desconocido causa fallo del negocio sin crear ni modificar su identidad local. La selección incluye activos e históricos no archivados y excluye los archivados. La disponibilidad y permisos de propiedades y asociaciones se validan en D02; una lectura incompleta no prueba ausencia ni unicidad. Si hay más de un activo por contacto, informar conflicto y no elegir silenciosamente; su detección requiere un universo completo y autorizado.

## Ejecución de sincronización

Concepto operacional separado del perfil de estudiante: identificador de ejecución, origen autorizado, fechas, estado y conteos de creados, contactos actualizados, existentes sin cambios y fallidos. El soporte físico, retención, identidad del actor y exclusión compartida quedan sujetos a D04/D05.

Estados propuestos: `pendiente` → `en_curso` → `completada`, `parcial` o `fallida`. Una transición terminal es definitiva; un nuevo intento tiene otra ejecución y conserva idempotencia de negocios. `completada` exige lectura completa y cero fallos, incluso si todos los registros quedaron sin cambios; `parcial` indica que hubo negocios procesados correctamente y faltaron datos o hubo fallos; `fallida` indica que no se pudo completar y no hubo negocios procesados correctamente. Una ejecución interrumpida requiere recuperación según D05; jamás se infiere completa. La suma de conteos describe únicamente negocios efectivamente clasificados; no es total conocido si la lectura es incompleta.

## Perfil CRM en vivo

Respuesta transitoria para uso autorizado: identificadores y campos de perfil procedentes de HubSpot en la solicitud. El responsable confirmó estos nombres internos:

| Dato | Objeto de HubSpot | Propiedad interna |
|---|---|---|
| Nombre | Contacto | `firstname` |
| Cédula | Contacto | `cedula` |
| Especialidad | Negocio | `especialidad` |
| Coordinación | Negocio | `coordinador_a_cargo` |

`firstname` identifica el campo confirmado para nombre; no se infieren ni agregan propiedades de apellidos. `coordinador_a_cargo` es de tipo Usuario de HubSpot; su valor se interpreta como `id` de propietario para obtener el correo mediante la API de propietarios y compararlo con el nombre de usuario del Hub, sin exigir verificación adicional. No se infiere que sea el propietario principal del negocio ni que `id` y `userId` sean intercambiables. El acceso real al propietario requiere validación técnica en D02. Si no puede obtenerse el correo o no hay correspondencia única, no se concede edición por cartera propia a partir de ella. No persistir nombre, cédula, especialidad ni coordinación como copia de perfil. Ante fallo, comunicar indisponibilidad sin devolver un perfil obsoleto. Los detalles de permisos por registro pertenecen a AUTH-02 y D02/D05.

La asignación tampoco concede edición por cartera propia si el coordinador está desactivado en HubSpot o no se puede determinar su estado. La validación técnica del acceso a ese estado sigue pendiente en D02; las demás autorizaciones se evalúan por sus propias reglas.

En una tarea futura se prevé una memoria caché temporal para datos de negocio y contacto con actualización cada dos horas. No forma parte de la persistencia de `Estudiante` ni se implementa en HUB-01. La política de frescura, datos permitidos, invalidación cuando cambie `HubspotContactId` y control de acceso esperan D06 de [plan.md](plan.md).
