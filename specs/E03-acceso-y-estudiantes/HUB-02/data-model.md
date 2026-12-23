# Modelo de datos de HUB-02

HUB-02 no agrega persistencia. SQL Server conserva las referencias sincronizadas de estudiante; los datos de perfil y estado se leen de HubSpot por solicitud.

## Modelos de lectura

| Modelo | Campos | Origen / uso |
|---|---|---|
| `StudentReference` | ID local opaco, ID de negocio HubSpot, ID de contacto HubSpot | Referencias persistidas por HUB-01. Los IDs CRM permanecen dentro del servidor. |
| `StudentProfile` | nombre, apellido, cédula, correo, teléfono, especialidad, owner/etiqueta de coordinación | Propiedades confirmadas de contacto y negocio. La lista y la ficha combinan nombre y apellido para mostrar el nombre completo. |
| `StudentDirectoryItem` | ID local, nombre completo, cédula, especialidad, coordinación | DTO visible de cada fila. Cada columna textual visible tiene un filtro libre propio; coordinación usa el selector de encabezado. El estado no es columna de la tabla. |
| `StudentProfileItem` | ID local, nombre completo, cédula, especialidad, coordinación, correo, teléfono | DTO visible exclusivo de la ficha; evita enviar correo y teléfono en la respuesta de la lista. |
| `StudentDirectoryPage` | elementos, página, total de páginas, total, `coordinationOptions`, `selectedCoordination` (etiqueta visible o `null`) | Resultado paginado. Las opciones permiten elegir filtros por etiqueta visible sin exponer IDs de HubSpot; `selectedCoordination` permite representar en el encabezado el filtro inicial de Coordinación. |
| Filtros de lista | estado, mapa de filtros de columna, coordinación seleccionada, página | Estado inicia en `Activo`; coordinación omitida se resuelve según rol; los filtros de columna, estado y coordinación se aplican antes de paginar. Al limpiar, se restauran valores iniciales por rol y página `1`. |

## Reglas de transformación

- El nombre mostrado concatena `contact.firstname` y `contact.lastname`, quitando espacios sobrantes. Si ambos están vacíos, se muestra «No disponible»; si solo uno tiene valor, se muestra el disponible.
- `contact.cedula`, `contact.email` y `contact.telefono_celular` se presentan en la ficha. Para especialidad se usa el valor no vacío de `deal.especialidad_tecnico`; si está vacío, se usa `deal.especialidad`. `deal.coordinador_a_cargo` se resuelve a nombre visible mediante el owner de HubSpot.
- La lectura CRM de la lista solicita solo nombre, apellido y cédula del contacto; correo y teléfono se solicitan al abrir la ficha.
- Los valores vacíos consultados correctamente se muestran como «No disponible». Un error de lectura no se convierte en un dato vacío ni se reemplaza por una copia local.
- Cada filtro de columna busca parcialmente, sin distinguir mayúsculas/minúsculas, el valor visible de esa columna. Los filtros de distintas columnas se combinan con AND y se aplican antes de paginar. Las columnas textuales visibles que se incorporen en el futuro también tendrán su filtro individual. El estado del negocio se usa únicamente por el filtro separado.
- El correo de sesión y los IDs de contacto, negocio y owner son datos internos de servidor. La respuesta pública contiene únicamente el ID local opaco y los campos visibles confirmados.
- No se cachean perfiles o decisiones de acceso ni se escribe en HubSpot.
