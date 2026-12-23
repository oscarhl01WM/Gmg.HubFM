# Investigación: TIP-01

## Metadatos de HubSpot

- **Decisión**: consultar `GET /crm/v3/properties/deals/{propertyName}` desde un adaptador de la API. La respuesta proporciona nombre, etiqueta, `type`, `fieldType` y opciones con `value`, `label` y `hidden`; la propiedad también puede tener su propio `hidden`, distinto del de cada opción. Fuente: [lectura de una propiedad de HubSpot](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/get-property).
- **Motivo**: el cliente existente `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` consulta valores de registros y no sus definiciones. El nuevo adaptador reutiliza el patrón de `HttpClient`, credencial backend y reintentos limitados de `Program.cs`, sin exponer la clave.
- **Alternativa**: usar el worker de estudiantes. Se descarta para esta operación manual porque actualmente procesa negocios y su coordinación es independiente y específica de Development.
- **Permisos**: la documentación enumera varios scopes para la operación, pero no se infiere la combinación necesaria para la cuenta. Confirmar una lectura autorizada por ambiente; permisos de lectura de registros no demuestran acceso a definiciones.
- **Evidencia aportada por el responsable**: [TIP-01-evidencia-hubspot.md](../../../TIP-01-evidencia-hubspot.md) recoge observaciones puntuales de nombres y opciones sin ambiente ni fecha confirmados. Estas observaciones no autorizan el acceso real por ambiente.
- **Confirmación manual**: Marco Gamboa confirmó que revisó los tipos potenciales y comprobó para TIP-01 que los nombres internos se identifican sin distinguir mayúsculas y minúsculas. También confirmó que las propiedades previstas, tanto principales como especiales vinculadas, tienen `externalOptions: false`. No se extrapolan estas confirmaciones a todas las cuentas ni a propiedades fuera de este alcance.
- **Observación de mayúsculas**: las capturas de `otros_cursos` y `OTROS_CURSOS` muestran HTTP 200 y el mismo nombre canónico. La evidencia ilustra la confirmación para TIP-01; no demuestra otras equivalencias ni la integridad de todas las opciones.

## Tipos de HubSpot y del Hub

La [guía de propiedades](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/guide) distingue el tipo almacenado del tipo de presentación. Por ello se valida la pareja `type`/`fieldType`:

| `type` | `fieldType` | Tipo en el Hub |
|--------|-------------|----------------|
| `enumeration` | `checkbox` | `multiSelect` |
| `enumeration` | `select` o `radio` | `select` |
| `string` | `text` | `text` |
| `string` | `textarea` | `textarea` |
| `string` | `phonenumber` | `phoneNumber` |

`radio` se trata como selección única porque esa es su semántica documentada; la presentación en el Hub no requiere copiar el control visual de HubSpot. Otros pares, incluidos booleanos, cálculos y números, producen error de tipo no soportado en este alcance. Una respuesta de selección requiere `externalOptions: false`, un arreglo explícito `options` y, para cada opción, `value`, `label` y `hidden` booleano; se rechazan valores internos duplicados. Una lista vacía explícita válida se procesa como vacía. No se interpreta la ausencia de `options` como lista vacía. Las opciones externas o de origen no identificado se rechazan por estar fuera del alcance confirmado.

**Decisión OPCIONES-CRM**: el responsable indicó conservar el `hidden` recibido para cada opción y asignar `hidden: true` a las opciones anteriores ausentes de una respuesta válida. No se exige una garantía general de completitud para procesar un arreglo estructuralmente válido. Una respuesta con lista parcial pero estructuralmente válida puede ocultar temporalmente opciones aún existentes; si vuelven a recibirse, se copia de nuevo su `hidden`. Una respuesta fallida, mal formada o con opciones externas o de origen no identificado conserva la configuración anterior y produce error. El tratamiento futuro de opciones externas permanece pendiente.

La [evidencia actualizada](../../../TIP-01-evidencia-hubspot.md) registra una propiedad de selección con nueve opciones activas y una archivada. Tras guardar el cambio, su respuesta incluyó diez opciones, con `hidden: true` para la archivada, `hidden: false` para las demás, `externalOptions: false` y `archived: false` para la propiedad. Antes de guardar, la misma opción aparecía con `hidden: false`. La observación confirma esa representación para el caso concreto; no demuestra que otras listas sean completas ni que una respuesta vacía sea confiable. El ambiente no fue especificado.

Un `options: []` observado en una propiedad de texto no demuestra el comportamiento de una selección vacía. La aceptación de un arreglo vacío en una respuesta de selección estructuralmente válida y el tratamiento de las opciones ausentes son una decisión operativa del responsable, no una garantía inferida del proveedor. Puede usarse el caso de opción archivada con datos sintéticos en las pruebas.

## Unicidad y almacenamiento

- **Decisión**: columnas para los tres campos solicitados, JSON para la configuración de propiedades especiales y una tabla índice auxiliar transaccional para los nombres internos remotos de dichas propiedades. Índices únicos en las claves de nombres de tipos y en la reserva auxiliar.
- **Motivo**: comprobar un arreglo JSON mediante una consulta previa no evita que dos solicitudes concurrentes asignen la misma propiedad a tipos distintos.
- **Alternativa**: normalizar todas las propiedades especiales como filas y descartar el JSON. Se rechaza porque el responsable solicitó JSON para esa configuración.
- **Comparación**: se conservan los valores originales y se usan claves normalizadas explícitas y una comparación binaria, con reglas compartidas y pruebas para espacios, mayúsculas, acentos y Unicode. No suponer que la colación predeterminada de SQL Server equivale a la regla de negocio.
- **IDENTIDAD-CRM confirmado**: Marco Gamboa confirmó la comparación sin distinguir mayúsculas y minúsculas para las propiedades de TIP-01. Aplicar la misma regla en la validación y el índice; verificar con datos sintéticos en SQL Server mayúsculas, acentos, Unicode y diferencias adicionales, sin asumir otras equivalencias.

## Actualización parcial y concurrencia

- **Decisión**: consultar HubSpot fuera de la transacción, validar la respuesta y aplicar cada propiedad en una transacción corta con control de versión del tipo. Ante conflicto de concurrencia, releer y recomponer con reintentos acotados; al agotarlos informar la propiedad como fallida sin sobrescribir cambios.
- **Motivo**: varias propiedades pueden pertenecer al mismo JSON y una falla no debe revertir otras actualizaciones exitosas.
- **Alternativa**: transacción global durante todas las llamadas externas. Se descarta por bloquear datos durante operaciones de red y hacer que un solo fallo revierta todo.

## Interfaz y ejecución

- **Decisión**: endpoint de sincronización manual independiente y respuesta con resumen; pestañas distintas para tipos y estudiantes. El procesamiento es síncrono en la petición inicial, con llamadas limitadas y sin prometer ejecución duradera tras desconexión o reinicio. Los cambios ya confirmados por propiedad permanecen; se puede volver a ejecutar idempotentemente.
- **Motivo**: no se han aprobado volumen, programación nocturna ni alojamiento de una ejecución duradera para tipos; no hay necesidad de acoplar esta acción al worker de estudiantes.
- **Alternativa**: cola o worker durable con historial. Queda para una tarea futura si el volumen o los requisitos operativos lo justifican.
- **Límite actual**: `frontend/src/app/admin/synchronization/page.tsx` y los endpoints de estudiantes están restringidos a Development. La pestaña de estudiantes fuera de Development debe mostrarse como no disponible sin invocar un endpoint inexistente; la vista previa local también permanece restringida.
