# Modelo de datos propuesto: TIP-01

## ActivityType

| Campo | Uso y reglas |
|-------|--------------|
| `Id` | Identificador interno estable generado por el Hub. |
| `Name` | Nombre visible obtenido de HubSpot; obligatorio. |
| `InternalName` | Nombre interno de la propiedad principal de negocio; obligatorio. |
| `PropertyType` | `multiSelect`, `select`, `text`, `textarea` o `phoneNumber`; obtenido de metadatos verificados. |
| `SpecialProperties` | JSON válido con las propiedades especiales y sus opciones; no contiene las opciones de la propiedad principal. |
| Claves normalizadas | Derivadas de `Name` e `InternalName`, con recorte de extremos y comparación sin distinguir mayúsculas; índices únicos separados. |
| Versión de concurrencia | Valor de control actualizado ante cada cambio, para detectar actualizaciones simultáneas del JSON. |

El JSON representa la configuración persistida, no un contrato público que el navegador pueda alterar sin validación. Se mantienen nombres y valores originales para presentación. Las claves normalizadas deben compartir una regla determinista en todos los puntos de escritura, preservar acentos, no introducir equivalencias adicionales y compararse mediante una colación binaria explícita. Se deben probar los casos Unicode contra SQL Server; ajustar o bloquear la implementación si la equivalencia elegida no satisface la regla.

## SpecialProperty en JSON

Cada elemento tiene identificador estable dentro del tipo, `name`, `propertyType`, `isLocal` e `isRequiredForCompletion`. `isRequiredForCompletion` es un booleano obligatorio indicado explícitamente por Super admin para cada propiedad local o vinculada; `true` indica que la propiedad es requerida para completar la actividad y `false` que es opcional. Su ausencia o un valor no booleano invalida la creación. La sincronización de metadatos conserva este valor local. Para `isLocal: false` conserva `internalName` de la propiedad de negocio y, si es de selección, una lista `options`; para `isLocal: true`, `internalName` no se solicita y `propertyType` es exclusivamente `text` o `textarea`. El origen no puede cambiar después de crearla. Los metadatos vinculados son de solo lectura en pantalla y se validan nuevamente al guardar.

Una propiedad opcional puede quedar sin valor y no cuenta como dato faltante al evaluar la completitud de una actividad. La captura y la evaluación pertenecen a funcionalidades posteriores; esta configuración no determina por sí sola la aprobación de la actividad ni define si un campo es requerido para sincronizar con HubSpot.

Los tipos soportados para propiedades vinculadas usan el mapeo de [research.md](research.md); pares desconocidos producen error sin aplicar cambios. La configuración se diseña extensible para otras propiedades futuras sin inventar sus reglas en TIP-01.

## Índice auxiliar de propiedades remotas

Una entidad interna de reserva contiene el nombre interno de la propiedad especial de HubSpot y `ActivityTypeId`, con FK y un índice único global sobre el identificador externo con comparación explícita. La tabla no sustituye el JSON ni incorpora propiedades locales. El repositorio mantiene las reservas y el JSON en una sola transacción; ante conflicto se revierte el guardado y se responde con un error de duplicado. Una misma propiedad no puede estar reservada por más de un tipo; también se rechaza su duplicación dentro del mismo tipo.

Antes de implementar la unicidad de reservas, confirmar y documentar con una fuente verificable la comparación de nombres internos de propiedades de HubSpot, incluidas mayúsculas y minúsculas. Aplicar la misma regla en validación e índice SQL Server y cubrirla con pruebas; no sustituirla por reglas lingüísticas de nombre visible. Si no puede confirmarse, mantener bloqueada la implementación de esa unicidad hasta resolverla. Una migración futura que cambie el formato JSON deberá mantener la consistencia con el índice.

## Opción de propiedad especial

Cada opción tiene `value` interno estable, `label` y `isActive`. Al recibir metadatos completos:

| Estado previo | Estado en HubSpot | Resultado |
|---------------|-------------------|-----------|
| No existe | Presente y visible | Crear activa. |
| No existe | Presente y oculta | Conservar inactiva. |
| Existe | Mismo `value`, nombre cambiado | Actualizar `label` y estado según visibilidad. |
| Existe | Ausente u oculta | Conservar inactiva. |
| Inactiva | Reaparece visible | Reactivar. |

No se eliminan opciones por una respuesta fallida, incompleta o no confiable. Los valores se comparan como identificadores, no por etiqueta. El formato JSON debe versionarse o tener una lectura tolerante que preserve configuraciones futuras.

## Resultado de sincronización

Es un DTO de la respuesta, no una entidad persistente de historial en este alcance. Contiene `status`, `total`, `updated`, `unchanged`, `failed` y lista de errores con identificador de propiedad y código/mensaje seguro. Se cuenta una vez por referencia procesada al tipo o a una propiedad especial: `total = updated + unchanged + failed`; `updated` significa que se persistió al menos un cambio y `unchanged` que la consulta fue válida sin cambios. Si una misma propiedad remota es referencia principal y especial, cada referencia se contabiliza por separado. Estados: `completed` si no hay fallos, `partial` si hay éxitos y fallos, `failed` si todas las referencias fallan y `empty` si no existe ninguna.

El guardado es por referencia exitosa y debe preservar cambios de otras referencias del mismo tipo. Una interrupción conserva las transacciones ya confirmadas, pero no garantiza un resumen final. El reintento aplica la misma reconciliación de manera idempotente.

## Base de datos y despliegue

Agregar configuración a `HubDbContext`, generar nueva migración con designer y snapshot, y script incremental idempotente bajo `base-de-datos/` sin alterar los existentes. Verificar JSON válido, índices, FK y equivalencia entre migración y script. Confirmar nombre consecutivo antes de generar. La aplicación no ejecuta migraciones al iniciar; su aplicación requiere el proceso y ambiente autorizado descritos en [base-de-datos/README.md](../../../base-de-datos/README.md).
