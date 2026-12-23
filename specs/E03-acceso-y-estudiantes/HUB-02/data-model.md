# Modelo de datos de HUB-02

HUB-02 no agrega persistencia. SQL Server conserva las referencias sincronizadas de estudiante; los datos de perfil y estado se leen de HubSpot por solicitud.

## Modelos de lectura

| Modelo | Campos | Origen / uso |
|---|---|---|
| `StudentReference` | ID local opaco, ID de negocio HubSpot, ID de contacto HubSpot | Referencias persistidas por HUB-01. Los IDs CRM permanecen dentro del servidor. |
| `StudentProfile` | nombre, apellido, cédula, especialidad, owner/etiqueta de coordinación | Propiedades de contacto y negocio confirmadas. La lista y el perfil combinan nombre y apellido para mostrar el nombre completo. |
| `StudentDirectoryItem` | ID local, nombre completo, cédula, especialidad, coordinación | Único DTO visible de la fila. Sus valores visibles forman la fuente de la búsqueda libre. El estado no es columna de la tabla. |
| `StudentDirectoryPage` | elementos, página, total de páginas, total, `coordinationOptions`, `selectedCoordination` (etiqueta visible o `null`) | Resultado paginado. Las opciones permiten elegir filtros por etiqueta visible sin exponer IDs de HubSpot; `selectedCoordination` permite representar en el encabezado el filtro inicial de Coordinación. |
| Filtros de lista | estado, texto libre, coordinación seleccionada, página | Estado inicia en `Activo`; coordinación omitida se resuelve según rol; la búsqueda y filtros se aplican antes de paginar. |

## Reglas de transformación

- El nombre mostrado concatena `contact.firstname` y `contact.lastname`, quitando espacios sobrantes. Si ambos están vacíos, se muestra «No disponible»; si solo uno tiene valor, se muestra el disponible.
- `contact.cedula` se presenta como cédula, `deal.especialidad` como especialidad y `deal.coordinador_a_cargo` se resuelve a nombre visible mediante el owner de HubSpot.
- Los valores vacíos consultados correctamente se muestran como «No disponible». Un error de lectura no se convierte en un dato vacío ni se reemplaza por una copia local.
- La búsqueda considera los valores de todas las propiedades visibles del DTO, incluso cuando se incorporen propiedades futuras. El estado del negocio se usa únicamente por el filtro separado.
- El correo de sesión y los IDs de contacto, negocio y owner son datos internos de servidor. La respuesta pública contiene únicamente el ID local opaco y los campos visibles confirmados.
- No se cachean perfiles o decisiones de acceso ni se escribe en HubSpot.
