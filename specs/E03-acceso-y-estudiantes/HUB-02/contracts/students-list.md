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
| `search` | texto | Opcional. Búsqueda parcial sin distinguir mayúsculas/minúsculas en todos los valores de las columnas visibles. Se aplica al conjunto completo filtrado antes de paginar. |
| `coordination` | texto | Opcional; etiqueta visible elegida en el encabezado de la columna de coordinación. La API traduce la etiqueta a owner(s) dentro del servidor. No representa una regla de autorización. |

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

El identificador de `items` es local y opaco. Los datos de identidad y perfil provienen de `contact.firstname`, `contact.lastname`, `contact.cedula`, `deal.especialidad` y `deal.coordinador_a_cargo`; el estado proviene de `deal.estado`. Solo se exponen los campos visibles aprobados. `coordinationOptions` contiene etiquetas visibles distintas disponibles para el filtro, independientemente del estado seleccionado. `selectedCoordination` devuelve la etiqueta del filtro de coordinación efectivamente aplicado; es `null` cuando no hay filtro aplicado, como en la carga inicial de Super admin.

La API aplica estado, coordinación y búsqueda de forma conjunta antes de seleccionar la página. La búsqueda incluye el nombre completo, cédula, especialidad, coordinación y cualquier columna visible futura; las propiedades que no se presentan en la tabla no se añaden a la búsqueda. Los marcadores visuales «No disponible» no son valores de origen para búsqueda.

### Errores

- `401 Unauthorized`: sesión ausente o vencida.
- `403 Forbidden`: rol no permitido o autorización por registro denegada.
- `400 Bad Request`: estado, página o parámetros inválidos; mensaje sin datos personales.
- `503 Service Unavailable`: HubSpot no está disponible, la respuesta no cumple el contrato o Coordinación no puede resolverse a un owner único para aplicar el filtro inicial. No se abre la lista de Coordinación sin ese filtro.

Los errores siguen ProblemDetails/mensajes sanitizados; no incluyen correos, IDs CRM, credenciales ni respuestas crudas. No hay escritura CRM ni caché.

## `GET /api/v1/students/{studentId}/profile`

Consulta de solo lectura de un estudiante existente mediante su ID local opaco. Requiere la misma autenticación y autorización por rol/registro que la lista. Devuelve los campos visibles de perfil confirmados, incluido apellido y nombre completo; no devuelve identificadores CRM ni permite editar.

## Validaciones requeridas durante HUB-02

- Confirmar con configuración autorizada que el endpoint de owners permite buscar por el correo de la identidad autenticada y que el `id` resultante coincide con `deal.coordinador_a_cargo`.
- Confirmar permisos, estado, propiedades, asociaciones y valores reales de coordinación sin registrar datos personales.
- Comprobar owner ausente/no único y fallos CRM, filtro inicial por rol, selector de coordinación, filtro de estado separado, búsqueda previa a paginación y nombre completo.
