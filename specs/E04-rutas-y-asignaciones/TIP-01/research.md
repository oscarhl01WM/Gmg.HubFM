# Investigación: TIP-01

## Metadatos de HubSpot

- **Decisión**: consultar `GET /crm/v3/properties/deals/{propertyName}` desde un adaptador de la API. La respuesta proporciona nombre, etiqueta, `type`, `fieldType` y opciones con `value`, `label` y `hidden`; la propiedad también puede tener su propio `hidden`, distinto del de cada opción. Fuente: [lectura de una propiedad de HubSpot](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/get-property).
- **Motivo**: el cliente existente `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` consulta valores de registros y no sus definiciones. El nuevo adaptador reutiliza el patrón de `HttpClient`, credencial backend y reintentos limitados de `Program.cs`, sin exponer la clave.
- **Alternativa**: usar el worker de estudiantes. Se descarta para esta operación manual porque actualmente procesa negocios y su coordinación es independiente y específica de Development.
- **Permisos**: la documentación enumera varios scopes para la operación, pero no se infiere la combinación necesaria para la cuenta. Confirmar una lectura autorizada por ambiente; permisos de lectura de registros no demuestran acceso a definiciones.

## Tipos de HubSpot y del Hub

La [guía de propiedades](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/guide) distingue el tipo almacenado del tipo de presentación. Por ello se valida la pareja `type`/`fieldType`:

| `type` | `fieldType` | Tipo en el Hub |
|--------|-------------|----------------|
| `enumeration` | `checkbox` | `multiSelect` |
| `enumeration` | `select` o `radio` | `select` |
| `string` | `text` | `text` |
| `string` | `textarea` | `textarea` |
| `string` | `phonenumber` | `phoneNumber` |

`radio` se trata como selección única porque esa es su semántica documentada; la presentación en el Hub no requiere copiar el control visual de HubSpot. Otros pares, incluidos booleanos, cálculos y números, producen error de tipo no soportado en este alcance. Una propiedad de opciones externas o una respuesta incompleta que no permita afirmar que la lista está completa produce error y conserva los datos anteriores; una lista explícitamente completa y vacía se procesa como tal. No se interpreta ausencia de `options` como lista vacía.

**Pendiente OPCIONES-CRM**: documentar con evidencia las señales de la respuesta que permiten detectar opciones externas y establecer si el conjunto recibido está completo. Solo una respuesta cuya integridad pueda establecerse permite desactivar opciones ausentes. Si no puede establecerse, conservar las opciones anteriores e informar un error para esa propiedad. La validación incluye una lista vacía verificablemente completa y una respuesta cuya integridad no pueda determinarse.

## Unicidad y almacenamiento

- **Decisión**: columnas para los tres campos solicitados, JSON para la configuración de propiedades especiales y una tabla índice auxiliar transaccional para los nombres internos remotos de dichas propiedades. Índices únicos en las claves de nombres de tipos y en la reserva auxiliar.
- **Motivo**: comprobar un arreglo JSON mediante una consulta previa no evita que dos solicitudes concurrentes asignen la misma propiedad a tipos distintos.
- **Alternativa**: normalizar todas las propiedades especiales como filas y descartar el JSON. Se rechaza porque el responsable solicitó JSON para esa configuración.
- **Comparación**: se conservan los valores originales y se usan claves normalizadas explícitas y una comparación binaria, con reglas compartidas y pruebas para espacios, mayúsculas, acentos y Unicode. No suponer que la colación predeterminada de SQL Server equivale a la regla de negocio.
- **Pendiente IDENTIDAD-CRM**: confirmar con evidencia la comparación de identificadores de propiedades remotas, incluidas mayúsculas y minúsculas, antes de implementar la unicidad de sus reservas; aplicar la misma regla en la validación y el índice.

## Actualización parcial y concurrencia

- **Decisión**: consultar HubSpot fuera de la transacción, validar la respuesta y aplicar cada propiedad en una transacción corta con control de versión del tipo. Ante conflicto de concurrencia, releer y recomponer con reintentos acotados; al agotarlos informar la propiedad como fallida sin sobrescribir cambios.
- **Motivo**: varias propiedades pueden pertenecer al mismo JSON y una falla no debe revertir otras actualizaciones exitosas.
- **Alternativa**: transacción global durante todas las llamadas externas. Se descarta por bloquear datos durante operaciones de red y hacer que un solo fallo revierta todo.

## Interfaz y ejecución

- **Decisión**: endpoint de sincronización manual independiente y respuesta con resumen; pestañas distintas para tipos y estudiantes. El procesamiento es síncrono en la petición inicial, con llamadas limitadas y sin prometer ejecución duradera tras desconexión o reinicio. Los cambios ya confirmados por propiedad permanecen; se puede volver a ejecutar idempotentemente.
- **Motivo**: no se han aprobado volumen, programación nocturna ni alojamiento de una ejecución duradera para tipos; no hay necesidad de acoplar esta acción al worker de estudiantes.
- **Alternativa**: cola o worker durable con historial. Queda para una tarea futura si el volumen o los requisitos operativos lo justifican.
- **Límite actual**: `frontend/src/app/admin/synchronization/page.tsx` y los endpoints de estudiantes están restringidos a Development. La pestaña de estudiantes fuera de Development debe mostrarse como no disponible sin invocar un endpoint inexistente; la vista previa local también permanece restringida.
