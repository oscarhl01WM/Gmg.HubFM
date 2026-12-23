# Investigación de HUB-02

**Fecha:** 2026-12-22  
**Estado:** diseño documental; validación contra HubSpot autorizado pendiente durante la implementación.

## Integración con HubSpot

- El usuario confirmó que los campos y su presentación ya fueron acordados en una etapa anterior, y que HUB-02 solo lee datos.
- El perfil aprobado usa `contact.firstname`, `contact.lastname` y `contact.cedula`; el negocio aporta `deal.especialidad`, `deal.coordinador_a_cargo` y `deal.estado`.
- Para resolver la coordinación de la cuenta autenticada, la API consulta el endpoint de propietarios con el correo obtenido de la sesión del Hub. Debe usar `id`, que identifica al owner de CRM, y comparar ese valor en el servidor con `deal.coordinador_a_cargo`. La respuesta también puede incluir `userId`; no se deben confundir ambos identificadores.
- El endpoint documenta un parámetro de correo y requiere el alcance de lectura de propietarios `crm.objects.owners.read`. La implementación debe verificar el resultado único, el permiso concedido y el esquema observado con la configuración autorizada. [Referencia del endpoint de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/get-owners) · [Guía de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/guide).
- Esta validación real se hará al implementar HUB-02. Pruebas con dobles pueden cubrir el contrato, pero no demuestran permisos, propiedades, asociaciones o configuración real.

## Búsqueda y filtros

- La búsqueda debe abarcar el conjunto completo que cumple filtros antes de paginar; buscar solo en las veinte filas de la página produciría resultados incompletos.
- La columna de coordinación tiene su filtro en el encabezado. Coordinación inicia con el owner resuelto desde su correo de sesión y puede cambiar la selección; Super admin inicia sin selección. El estado permanece como control separado de la tabla e inicia en `Activo`.
- La búsqueda libre incluye los valores de todas las columnas visibles. Al agregar una columna visible, se debe incorporar automáticamente al conjunto buscable, sin mantener una lista reducida solo a nombre y cédula. El selector de estado no es una columna de la tabla.
- No hay un objetivo de latencia aprobado ni una caché autorizada para HUB-02. La lectura CRM conserva concurrencia limitada; el coste de leer valores de perfil para buscar en toda la colección debe medirse durante la validación de implementación, sin inventar un límite de estudiantes.

## Decisiones de diseño documentadas

- Identidad y autorización de acceso proceden de la sesión del Hub y se verifican en el servidor. El navegador no envía el correo usado para owner lookup ni recibe identificadores CRM.
- La etiqueta de coordinación es el valor visible intercambiado por la UI para cambiar el filtro. La API resuelve en servidor la etiqueta a uno o más owners y compara sus IDs internos. Si hay etiquetas repetidas, una selección representa todos los owners con esa misma etiqueta visible.
- Si no se puede resolver de manera única el owner de la cuenta autenticada o HubSpot no está disponible, la API informa indisponibilidad sanitizada en vez de abrir una lista sin el filtro inicial esperado.
