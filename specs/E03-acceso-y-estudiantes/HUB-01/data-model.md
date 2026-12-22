# Modelo conceptual: HUB-01

Este documento expresa contratos de dominio; el esquema físico de estudiantes y ejecución está implementado en el contexto y migraciones de HUB-01. La constitución 4.0.0 autoriza diseñar e implementar el esquema necesario por feature con EF Core y SQL Server. Las migraciones se aplicaron en la base local autorizada y la persistencia básica se validó con datos sintéticos; las conexiones y la aplicación en otros ambientes requieren validación institucional. Véanse D01/D02/D04/D05 en [plan.md](plan.md).

## Estructuras implementadas y validaciones pendientes

El modelo físico de estudiantes se implementó para HUB-01 y tiene validación básica en una base local autorizada. Las siguientes estructuras describen sus responsabilidades sin inferir decisiones de otras funcionalidades. La concurrencia, recuperación y aplicación en otros ambientes requieren validación adicional.

### Registro local de estudiante

| Dato implementado | Uso | Restricción o decisión |
|---|---|---|
| Identificador local | Referencia estable para relaciones del Hub y solicitudes autorizadas. | `uniqueidentifier` generado para cada registro. |
| `HubspotDealId` | Vincula la identidad con un negocio de HubSpot. | Obligatorio y único por negocio; cadena opaca de hasta 450 caracteres con colación binaria. |
| `HubspotContactId` | Vincula el contacto asociado a ese negocio. | Obligatorio; puede repetirse entre negocios de un contacto. Solo cambia cuando HubSpot informa una asociación única diferente. |

El modelo no agrega otros campos de perfil provenientes de HubSpot. Rutas, asignaciones y resultados se relacionarían con la identidad local del negocio; sus claves y relaciones definitivas requieren revisión conjunta con esas features. El índice único y la persistencia básica se probaron en SQL Server local; la concurrencia requiere validación adicional. Un estudiante existente con el mismo contacto no debe recibir una actualización.

### Registro de ejecución de sincronización

| Dato implementado | Uso | Restricción o decisión |
|---|---|---|
| Identificador de ejecución | Correlaciona la solicitud, el worker y el resultado. | `uniqueidentifier` generado para cada ejecución. |
| Estado | Distingue pendiente, en curso, completada, parcial o fallida. | Transiciones implementadas; recuperación tras interrupción pendiente de validación D05. |
| Fechas de inicio y fin | Permiten conocer el ciclo de la ejecución. | `datetimeoffset` en UTC; la fecha de fin es opcional hasta que termina. |
| Conteos | Informan creados, contactos actualizados, existentes sin cambios y fallidos. | Valores no negativos por negocio procesado; no representan el total si la lectura quedó incompleta. |
| Actor autorizado | Identifica la cuenta Super admin que solicitó la ejecución manual. | `ActorId` obligatorio con referencia a `APP_USER`; la identidad programada, el origen y la retención siguen pendientes de TI y D05. |

El registro se persiste en `STUDENT_SYNC_RUN`; la implementación local usa un bloqueo de aplicación de SQL Server para la exclusión entre ejecuciones. Concurrencia, recuperación y operación en ambientes compartidos deben validarse con TI; una tabla por sí sola no resuelve la coordinación. Las reglas de retención y diagnóstico deben evitar secretos y datos personales innecesarios.

### Decisiones necesarias antes del esquema físico

1. Validar en SQL Server autorizado el modelo implementado, su unicidad y atomicidad; coordinar las relaciones futuras con rutas y resultados sin inferirlas.
2. Validar la persistencia de ejecuciones, exclusión entre instancias y recuperación; la retención y la configuración en ambientes compartidos siguen en D05.
3. Revisar las migraciones EF, sus metadatos, snapshot y SQL idempotente en `base-de-datos/` conforme a su README; validar conexiones reales y aplicación según el ambiente.

## Estudiante por negocio

| Dato | Significado y reglas |
|---|---|
| `HubspotDealId` | Identificador externo de negocio, cadena opaca no vacía; identifica de manera única el registro local. No convertir a número ni deducir significado. |
| `HubspotContactId` | Identificador externo de contacto, cadena opaca no vacía. Puede repetirse entre negocios históricos; no es llave única. |
| Identidad local | `Id` de tipo `uniqueidentifier`, estable cuando cambia el contacto. Los vínculos futuros de rutas, asignaciones y resultados requieren diseño en sus respectivas features. |

Los demás campos de perfil CRM no se persisten en Estudiante. Para un negocio nuevo se crea la identidad; si ya existe y mantiene el mismo contacto único, se clasifica como existente sin cambios y no se ejecuta una actualización. La única excepción es un cambio de contacto único: se actualiza exclusivamente `HubspotContactId` en el mismo registro sin modificar `HubspotDealId` ni el `Id` local. Sin contacto o con varios contactos distintos: fallo, sin crear ni modificar ese negocio. Duplicados de etiqueta para el mismo contacto no son contactos diferentes. La unicidad física se comprobó localmente; la concurrencia y conservación de futuros vínculos siguen pendientes de validación.

## Candidato de sincronización

Representación transitoria y mínima: ID de negocio, ID(s) distintos de contacto, pipeline, estado y demás campos estrictamente necesarios una vez aprobados. Leer páginas y asociaciones completas; seleccionar el pipeline SoyCambio configurado para el ambiente sin filtrar por el período de permanencia `periodo_de_ingreso`. La propiedad interna de HubSpot es `estado`; el valor interno `Activo` identifica un negocio activo. La captura también muestra los valores internos `Egresado`, `Excluido` y `Retiro voluntario`. Un estado vacío o desconocido causa fallo del negocio sin crear ni modificar su identidad local. La selección incluye activos e históricos no archivados y excluye los archivados. La disponibilidad y permisos de propiedades y asociaciones se validan en D02; una lectura incompleta no prueba ausencia ni unicidad. Se admite como máximo un activo por contacto dentro de SoyCambio; ante más de uno, informar el conflicto y contar cada negocio activo involucrado como fallido, sin elegir uno. Los demás pipelines se ignoran y no se exige unicidad global.

## Ejecución de sincronización

Concepto operacional separado del perfil de estudiante: identificador de ejecución, actor manual autorizado, fechas, estado y conteos de creados, contactos actualizados, existentes sin cambios y fallidos. El registro físico y la exclusión local están implementados; retención, validación de concurrencia e identidad para la futura ejecución programada quedan sujetos a D04/D05.

Estados propuestos: `pendiente` → `en_curso` → `completada`, `parcial` o `fallida`. Una transición terminal es definitiva; un nuevo intento tiene otra ejecución y conserva idempotencia de negocios. `completada` exige lectura completa y cero fallos, incluso si todos los registros quedaron sin cambios; `parcial` indica que hubo negocios procesados correctamente y luego hubo fallos o una interrupción; `fallida` indica que no se pudo completar y no hubo negocios procesados correctamente. Una lectura inicial incompleta resulta en fallo sin procesar estudiantes ni ejecutar sus escrituras. Una ejecución interrumpida requiere recuperación según D05; jamás se infiere completa. La suma de conteos describe únicamente negocios efectivamente clasificados; no es total conocido si la lectura es incompleta.

## Perfil CRM en vivo

Respuesta transitoria para uso autorizado: identificadores y campos de perfil procedentes de HubSpot en la solicitud. El responsable confirmó estos nombres internos:

| Dato | Objeto de HubSpot | Propiedad interna |
|---|---|---|
| Nombre | Contacto | `firstname` |
| Cédula | Contacto | `cedula` |
| Especialidad | Negocio | `especialidad` |
| Coordinación | Negocio | `coordinador_a_cargo` |

`firstname` identifica el campo confirmado para nombre; no se infieren ni agregan propiedades de apellidos. `coordinador_a_cargo` es de tipo Usuario de HubSpot; su valor se interpreta como `id` de propietario para obtener el correo mediante la API de propietarios y compararlo con el nombre de usuario del Hub, sin exigir verificación adicional. No se infiere que sea el propietario principal del negocio ni que `id` y `userId` sean intercambiables. El acceso real al propietario requiere validación técnica en D02. Si no puede obtenerse el correo o no hay correspondencia única, no se concede edición por cartera propia a partir de ella. No persistir nombre, cédula, especialidad ni coordinación como copia de perfil. Ante fallo, comunicar indisponibilidad sin devolver un perfil obsoleto. Los detalles de permisos por registro pertenecen a AUTH-02 y D02/D05.

Si la consulta de HubSpot termina correctamente y un campo está vacío, presentar los demás campos disponibles y señalar el campo vacío como «No disponible». Si no puede determinarse la coordinación, no conceder edición por cartera propia a partir de esa asignación. Un error al consultar HubSpot sigue produciendo indisponibilidad, no una respuesta exitosa con datos vacíos.

La asignación tampoco concede edición por cartera propia si el coordinador está desactivado en HubSpot o no se puede determinar su estado. La validación técnica del acceso a ese estado sigue pendiente en D02; las demás autorizaciones se evalúan por sus propias reglas.

En una tarea futura se prevé una memoria caché temporal para datos de negocio y contacto con actualización cada dos horas. No forma parte de la persistencia de `Estudiante` ni se implementa en HUB-01. La política de frescura, datos permitidos, invalidación cuando cambie `HubspotContactId` y control de acceso esperan D06 de [plan.md](plan.md).
