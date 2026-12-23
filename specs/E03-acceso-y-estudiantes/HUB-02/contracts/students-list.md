# Contrato de lista de estudiantes — HUB-02

**Estado:** contrato propuesto para implementación; la lectura real con HubSpot autorizado se validará durante HUB-02.  
**Base:** [`HUB-01/contracts/api-y-worker.md`](../../HUB-01/contracts/api-y-worker.md), ACC-02/03 y EST-02/09.

## `GET /api/v1/students`

Lista paginada de negocios de SoyCambio sincronizados. Requiere sesión válida y rol Super admin o Coordinación. La autorización se evalúa en el servidor para cada estudiante conforme al contrato ACC-02/03.

### Parámetros

| Parámetro | Tipo | Regla |
|---|---|---|
| `state` | texto | Opcional; `Activo` por omisión. Valores admitidos: `Activo`, `Egresado`, `Excluido`, `Retiro voluntario`. Es el filtro en la sección separada de la tabla. |
| `page` | entero | Opcional; inicia en `1`. Tamaño actual: 20 filas. |
| `filters[{column}]` | mapa de texto | Opcional. Un filtro independiente por columna textual visible, por ejemplo `filters[name]`, `filters[identification]` y `filters[specialty]`. Cada valor se busca parcialmente y sin distinguir mayúsculas/minúsculas. Los filtros informados se combinan con AND antes de paginar. |
| `coordination` | texto | Opcional; etiqueta visible elegida en el encabezado de la columna de coordinación. La API traduce la etiqueta a owner(s) dentro del servidor. No representa una regla de autorización. |

Los filtros de texto incluyen las columnas visibles nombre y apellido (`name`), cédula (`identification`) y especialidad (`specialty`). Al agregar una columna textual visible, se admite la clave camelCase de su propiedad; las claves que no correspondan a columnas visibles se rechazan con `400 Bad Request`. Coordinación conserva el selector por etiqueta y no se agrega un filtro de texto para esa columna. Los valores vacíos se ignoran.

La omisión de `coordination` depende del rol: Coordinación resuelve el correo de su cuenta autenticada mediante el endpoint de owners y filtra por el `id` devuelto, comparándolo con `deal.coordinador_a_cargo`; Super admin no aplica filtro de coordinación inicial. Una selección explícita permite a ambos roles elegir otra coordinación conforme a ACC-02/03. Un valor vacío equivale a parámetro omitido.

La API no acepta un correo de usuario ni IDs de HubSpot desde la UI. Para resolver el filtro inicial, el correo se toma de la identidad autenticada de servidor. Para opciones y filtros elegidos, la etiqueta visible se mapea a los owners de los negocios elegibles en el servidor; owners con la misma etiqueta visible se agrupan bajo esa opción. Ningún ID de contacto, negocio u owner de HubSpot se devuelve al navegador.

### Respuesta `200 OK`

```json
{
  "items": [
    {
      "id": "00000000-0000-0000-0000-000000000000",
      "name": "Nombre Apellido",
      "identification": "valor visible confirmado",
      "specialty": "Especialidad",
      "coordination": "Nombre de coordinación"
    }
  ],
  "page": 1,
  "totalPages": 1,
  "total": 1,
  "coordinationOptions": ["Nombre de coordinación"],
  "selectedCoordination": "Nombre de coordinación"
}
```

El identificador de `items` es local y opaco. Los datos visibles de lista provienen de `contact.firstname`, `contact.lastname`, `contact.cedula`, `deal.especialidad_tecnico` (con fallback a `deal.especialidad`) y `deal.coordinador_a_cargo`; el estado proviene de `deal.estado`. El correo y teléfono se exponen únicamente en el endpoint de ficha, desde `contact.email` y `contact.telefono_celular`. Solo se exponen los campos aprobados. `coordinationOptions` contiene etiquetas visibles distintas disponibles para el filtro, independientemente del estado seleccionado. `selectedCoordination` devuelve la etiqueta del filtro de coordinación efectivamente aplicado; es `null` cuando no hay filtro aplicado, como en la carga inicial de Super admin.

Al consultar la lista, el servidor solicita al contacto únicamente `firstname`, `lastname` y `cedula`. La ficha solicita además `email` y `telefono_celular`. La lista sigue consultando los campos del negocio necesarios para estado, especialidad y coordinación, y los datos del propietario necesarios para presentar y aplicar la coordinación.

La API aplica estado, coordinación y filtros de columna de forma conjunta antes de seleccionar la página. Cada filtro de texto compara solo su columna visible; los valores visibles que se agreguen en el futuro tendrán su propio filtro. Los marcadores visuales «No disponible» no son valores de origen para filtrar.

### Errores

- `401 Unauthorized`: sesión ausente o vencida.
- `403 Forbidden`: rol no permitido o autorización por registro denegada.
- `400 Bad Request`: estado, página o parámetros inválidos; mensaje sin datos personales.
- `503 Service Unavailable`: HubSpot no está disponible, la respuesta no cumple el contrato o Coordinación no puede resolverse a un owner único para aplicar el filtro inicial. No se abre la lista de Coordinación sin ese filtro.

Los errores siguen ProblemDetails/mensajes sanitizados; no incluyen correos, IDs CRM, credenciales ni respuestas crudas. No hay escritura CRM ni caché.

## `GET /api/v1/students/{studentId}/profile`

Consulta de solo lectura de un estudiante existente mediante su ID local opaco. Requiere la misma autenticación y autorización por rol/registro que la lista. Devuelve nombre completo, cédula, especialidad, coordinación, correo y teléfono; no devuelve identificadores CRM ni permite editar. Correo y teléfono se incluyen solo en la ficha, no en la respuesta de lista.

## Validaciones requeridas durante HUB-02

- Confirmar con configuración autorizada que el endpoint de owners permite buscar por el correo de la identidad autenticada y que el `id` resultante coincide con `deal.coordinador_a_cargo`.
- Confirmar permisos, estado, propiedades, asociaciones y valores reales de coordinación sin registrar datos personales.
- Comprobar owner ausente/no único y fallos CRM, filtro inicial por rol, selector de coordinación, filtro de estado separado, filtros por columna antes de paginar, especialidad con fallback, nombre completo, correo y teléfono de la ficha.
