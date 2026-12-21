# Modelo conceptual: HUB-01

Este documento expresa contratos de dominio, no DDL ni modelo físico aprobado. D04 bloquea `DbContext`, proveedor, conexión y migraciones. Se requieren decisiones D01/D02/D04/D05 de [plan.md](plan.md).

## Estudiante por negocio

| Dato | Significado y reglas |
|---|---|
| `HubspotDealId` | Identificador externo de negocio, cadena opaca no vacía; identifica de manera única el registro local. No convertir a número ni deducir significado. |
| `HubspotContactId` | Identificador externo de contacto, cadena opaca no vacía. Puede repetirse entre negocios históricos; no es llave única. |
| Identidad local | Clave interna y restricciones físicas sujetas a D04; mantiene vínculos existentes de rutas, asignaciones y resultados asociados al negocio. |

Los demás campos de perfil CRM no se persisten en Estudiante. Para un negocio nuevo se crea la identidad; si ya existe y mantiene el mismo contacto único, se clasifica como existente sin cambios y no se ejecuta una actualización. La única excepción es un cambio de contacto único: se actualiza exclusivamente `HubspotContactId` en el mismo registro sin modificar `HubspotDealId`, otros datos ni vínculos locales. Sin contacto o con varios contactos distintos: fallo, sin crear ni modificar ese negocio. Duplicados de etiqueta para el mismo contacto no son contactos diferentes. Un reintento no duplica el negocio; la unicidad física y atomicidad quedan sujetas al esquema aprobado.

## Candidato de sincronización

Representación transitoria y mínima: ID de negocio, ID(s) distintos de contacto, pipeline, estado y demás campos estrictamente necesarios una vez aprobados. Leer páginas y asociaciones completas; filtrar pipeline `713763098`; criterio de cohorte y valores de estado dependen de D02. Se incluyen activos e históricos dentro del alcance aprobado. Una lectura incompleta no prueba ausencia ni unicidad. Si hay más de un activo por contacto, informar conflicto y no elegir silenciosamente; su detección requiere mapeo de estado y universo aprobados.

## Ejecución de sincronización

Concepto operacional separado del perfil de estudiante: identificador de ejecución, origen autorizado, fechas, estado y conteos de creados, contactos actualizados, existentes sin cambios y fallidos. El soporte físico, retención, identidad del actor y exclusión compartida quedan sujetos a D04/D05.

Estados propuestos: `pendiente` → `en_curso` → `completada`, `parcial` o `fallida`. Una transición terminal es definitiva; un nuevo intento tiene otra ejecución y conserva idempotencia de negocios. `completada` exige lectura completa y cero fallos, incluso si todos los registros quedaron sin cambios; `parcial` indica que hubo negocios procesados correctamente y faltaron datos o hubo fallos; `fallida` indica que no se pudo completar y no hubo negocios procesados correctamente. Una ejecución interrumpida requiere recuperación según D05; jamás se infiere completa. La suma de conteos describe únicamente negocios efectivamente clasificados; no es total conocido si la lectura es incompleta.

## Perfil CRM en vivo

Respuesta transitoria para uso autorizado: identificadores y solo los campos de perfil aprobados, procedentes de HubSpot en la solicitud. `responsable`/coordinación y su correspondencia con usuarios dependen de D02. No persistir nombre, cédula, especialidad ni responsable como copia de perfil. Ante fallo, comunicar indisponibilidad sin devolver un perfil obsoleto. Los detalles de permisos por registro pertenecen a AUTH-02 y D02/D05.

En una tarea futura se prevé una memoria caché temporal para datos de negocio y contacto con actualización cada dos horas. No forma parte de la persistencia de `Estudiante` ni se implementa en HUB-01. La política de frescura, datos permitidos, invalidación cuando cambie `HubspotContactId` y control de acceso esperan D06 de [plan.md](plan.md).
