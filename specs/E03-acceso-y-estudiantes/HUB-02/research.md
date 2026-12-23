# Investigación de HUB-02

**Fecha:** 2026-12-22  
**Estado:** diseño documental; validación contra HubSpot autorizado pendiente durante la implementación.

## Integración con HubSpot

- El usuario confirmó que los campos y su presentación ya fueron acordados en una etapa anterior, y que HUB-02 solo lee datos.
- El perfil usa `contact.firstname`, `contact.lastname`, `contact.cedula`, `contact.correo` y `contact.telefono_celular`; el negocio aporta `deal.especialidad_tecnico`, `deal.especialidad`, `deal.coordinador_a_cargo` y `deal.estado`. La especialidad técnica tiene prioridad y `deal.especialidad` sirve de fallback si el primer valor está vacío.
- Para resolver la coordinación de la cuenta autenticada, la API consulta el endpoint de propietarios con el correo obtenido de la sesión del Hub. Debe usar `id`, que identifica al owner de CRM, y comparar ese valor en el servidor con `deal.coordinador_a_cargo`. La respuesta también puede incluir `userId`; no se deben confundir ambos identificadores.
- El endpoint documenta un parámetro de correo y requiere el alcance de lectura de propietarios `crm.objects.owners.read`. La implementación debe verificar el resultado único, el permiso concedido y el esquema observado con la configuración autorizada. [Referencia del endpoint de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/get-owners) · [Guía de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/guide).
- Esta validación real se hará al implementar HUB-02. Pruebas con dobles pueden cubrir el contrato, pero no demuestran permisos, propiedades, asociaciones o configuración real.

## Búsqueda y filtros

- Cada columna textual visible tiene un filtro propio. Los filtros parciales se combinan con AND y abarcan el conjunto completo antes de paginar; buscar solo en las veinte filas de la página produciría resultados incompletos. Las futuras columnas textuales visibles también exponen su filtro.
- Al paginar se conservan estado, coordinación y filtros de columna. Limpiar restablece los filtros de texto, estado `Activo`, coordinación inicial según rol y página `1`.
- La columna de coordinación tiene su filtro en el encabezado. Coordinación inicia con el owner resuelto desde su correo de sesión y puede cambiar la selección; Super admin inicia sin selección. El estado permanece como control separado de la tabla e inicia en `Activo`.
- El filtro de estado no es una columna de la tabla; coordinación mantiene un selector de opciones en su encabezado en vez de un campo de texto.
- No hay un objetivo de latencia aprobado ni una caché autorizada para HUB-02. La lectura CRM conserva concurrencia limitada; el coste de leer valores de perfil para buscar en toda la colección debe medirse durante la validación de implementación, sin inventar un límite de estudiantes.

## Decisiones de diseño documentadas

- Identidad y autorización de acceso proceden de la sesión del Hub y se verifican en el servidor. El navegador no envía el correo usado para owner lookup ni recibe identificadores CRM.
- La etiqueta de coordinación es el valor visible intercambiado por la UI para cambiar el filtro. La API resuelve en servidor la etiqueta a uno o más owners y compara sus IDs internos. Si hay etiquetas repetidas, una selección representa todos los owners con esa misma etiqueta visible.
- Si no se puede resolver de manera única el owner de la cuenta autenticada o HubSpot no está disponible, la API informa indisponibilidad sanitizada en vez de abrir una lista sin el filtro inicial esperado.
- La ficha conserva lectura de solo consulta y adopta la composición visual del pantallazo. No se incorporan pestañas de notas de colegio ni selección de ruta activa, porque no forman parte de los comportamientos confirmados para HUB-02.
