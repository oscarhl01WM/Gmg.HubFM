# HUB-02 — Lista y perfil de estudiantes de solo lectura

**Alcance solicitado:** una página compartida entre Super admin y Coordinación presenta una fila por estudiante sincronizado, con nombre, cédula, especialidad y coordinación. Al seleccionar la fila se abre una ficha con los mismos datos, sin opciones de edición.

- Ambas funciones requieren sesión válida y autorizan la lectura a los dos roles para todos los estudiantes, conforme a ACC-02 y ACC-03. La autorización se verifica en el servidor para cada registro.
- La lista inicia con el estado `Activo` y permite seleccionar `Egresado`, `Excluido` o `Retiro voluntario` (EST-02, EST-09). Cada fila corresponde a un negocio de SoyCambio sincronizado; no se consultan otros pipelines para formar el padrón.
- Los datos y el estado se consultan en HubSpot al solicitarse: `contact.firstname`, `contact.cedula`, `deal.especialidad`, `deal.coordinador_a_cargo` y `deal.estado`. La coordinación se presenta con el nombre de la persona propietaria cuando está disponible. Los campos vacíos se muestran como «No disponible».
- Si HubSpot no responde, se informa indisponibilidad; no se sustituye por una copia local ni se considera vacío un dato que no pudo consultarse. No se escriben datos en HubSpot.
- La lista se pagina y el detalle usa el identificador local opaco; no se exponen las credenciales o identificadores de HubSpot al navegador.
- Se difieren búsqueda, filtros adicionales, edición, historial de cambios y caché. La definición de accesos de edición, permisos de cartera y campos adicionales no bloquea esta lectura.

**Verificación:** probar ambos roles y rechazos, estados y filtros, datos vacíos y errores CRM, navegación por teclado, vista móvil y lectura real con configuración autorizada.
