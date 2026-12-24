# Contrato HTTP propuesto: TIP-01

Todas las rutas usan prefijo `/api/v1`, sesión del Hub, comprobaciones de origen existentes y autorización `SuperAdmin` en servidor. DTOs propios, sin exponer entidades ni credenciales. Los nombres y rutas son parte del contrato propuesto para acordar antes de implementar.

## Consultar propiedad de negocio

`GET /activity-types/hubspot-properties/{internalName}`

Respuesta `200`:

```json
{
  "internalName": "centro_de_formacion",
  "name": "Centro de formación",
  "propertyType": "select",
  "options": [{ "value": "centro_a", "label": "Centro A", "hidden": false }]
}
```

Se codifica el segmento; opciones solo para propiedades de selección. Para uso principal el frontend ignora las opciones. Errores: `400` nombre inválido, `404` propiedad no encontrada, `422` tipo no soportado, `502` respuesta remota inválida, `503` indisponibilidad o permiso de HubSpot insuficiente. No se devuelven respuestas crudas del proveedor.

## Crear tipo

`POST /activity-types`

```json
{
  "internalName": "programa_de_ingles",
  "specialProperties": [
    { "isLocal": false, "internalName": "centro_de_formacion", "isRequiredForCompletion": true },
    { "isLocal": true, "name": "Observaciones", "propertyType": "textarea", "isRequiredForCompletion": false }
  ]
}
```

El servidor exige `isRequiredForCompletion` booleano explícito para cada propiedad especial local o vinculada. Vuelve a consultar HubSpot para la propiedad principal y cada propiedad vinculada, valida tipos, pertenencia y duplicados, y persiste en una transacción. No acepta etiquetas, tipo ni opciones suministrados por cliente como fuente para propiedades remotas; la obligatoriedad para completar es configuración local del Hub. Responde `201` con representación y `Location`; `400` ante datos inválidos o ausencia de `isRequiredForCompletion`, `404` si no existe una propiedad, `409` por duplicados o reserva concurrente, `422` por tipo no soportado y `502`/`503` por fallos del proveedor. No guarda nada si falla la validación de creación.

## Listar y consultar tipos creados

`GET /activity-types` devuelve `200` con un arreglo de objetos que contienen `id`, `name`, `internalName` y `propertyType`. Si no hay tipos devuelve un arreglo vacío. La interfaz permite abrir el detalle de cada elemento mediante su identificador. Requiere sesión válida y rol `SuperAdmin`.

`GET /activity-types/{id}` devuelve `200` con `id`, `name`, `internalName`, `propertyType` y `specialProperties`; cada propiedad especial incluye `isRequiredForCompletion`. Devuelve `404` si no existe. Las propiedades remotas incluyen sus opciones y estado. No forma parte de esta feature editar o borrar tipos.

## Sincronizar tipos

`POST /activity-type-synchronizations` ejecuta la sincronización de tipos de forma independiente y responde `200` con el resultado, incluso si hubo fallos por propiedad:

```json
{
  "status": "partial",
  "total": 3,
  "updated": 1,
  "unchanged": 1,
  "failed": 1,
  "errors": [{ "internalName": "nivel_de_ingles", "code": "hubspot_unavailable", "message": "No se pudo consultar la propiedad." }]
}
```

Estados y conteos se definen en [data-model.md](../data-model.md). `empty` indica cero referencias; `failed` indica que todas fallaron. `409` indica una ejecución de tipos concurrente si se aplica exclusión; `500` se reserva para fallo general no representable como resultado por propiedad. Una desconexión no garantiza entrega del resumen ni continuación del trabajo; lo ya confirmado permanece y el reintento es seguro. El resultado no se almacena como historial en esta fase.

Los errores de consulta por propiedad usan `unsupported_type` para un tipo no admitido, `property_not_found` para una propiedad inexistente, `invalid_response` para una respuesta inválida o sin metadatos, `hubspot_unavailable` para indisponibilidad o fallo de acceso e `invalid_configuration` para un nombre interno inválido. Cada fallo conserva la configuración anterior de esa referencia y no impide procesar las demás.

## Errores y seguridad

Cada error de negocio tiene código estable y mensaje en español; no incluir token, cuerpos remotos, trazas ni datos personales. `401` indica ausencia o sesión inválida y `403` falta de rol. Las respuestas no deben permitir que un usuario sin autorización consulte metadatos o inicie sincronización. Los controles de solo lectura de la interfaz no sustituyen validaciones del servidor.
