# Plan de HUB-02

La API consulta las identidades sincronizadas en SQL Server, verifica el rol y la autorización de lectura por registro y resuelve el estado y perfil a través del adaptador de HubSpot. La consulta es de solo lectura, paginada y no almacena perfiles. Las llamadas al CRM son limitadas en concurrencia; un fallo de lectura no se presenta como un campo vacío.

La API expone DTOs separados de las entidades internas mediante `GET /api/v1/students` y `GET /api/v1/students/{studentId}/profile`. La lista consulta estados de negocios en lotes de hasta 100, conforme a la [API de lectura por lotes de HubSpot](https://developers.hubspot.com/docs/api-reference/legacy/crm/using-object-apis), y obtiene los perfiles de la página con concurrencia limitada. El frontend incorpora rutas compartidas, navegación accesible, estados de carga y error, filtro de estado y detalle de solo lectura. El cliente CRM queda detrás de interfaces para el caché futuro, que no se implementa en esta tarea.

En Development, API y worker utilizan el mismo almacén de User Secrets configurado previamente para `HubSpot:ServiceKey`, sin copiar ni imprimir el valor. Ambas aplicaciones configuran `HubSpot:PipelineId` por ambiente y deben conservar el mismo valor. Los demás ambientes deben configurar el secreto por los mecanismos aprobados para cada host. Las pruebas unitarias usan datos y transporte simulados; la ejecución real requiere una sesión y datos autorizados.

**Constitución:** acceso autenticado y por registro (III); perfil CRM en vivo y solo lectura (II, IV–V); UI accesible y responsiva (VI); pruebas y documentación (VII). Los campos y reglas provienen de HUB-01, EST-02/09 y ACC-02/03.
