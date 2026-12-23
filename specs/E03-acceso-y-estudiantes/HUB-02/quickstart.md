# Validación de HUB-02

La validación integral con HubSpot se realizará durante la implementación usando la configuración y cuentas autorizadas del ambiente. No copiar secretos a archivos versionados ni registrar nombres, cédulas, correos, IDs CRM o respuestas crudas.

1. Configurar el acceso de la API a HubSpot en el almacén de secretos del ambiente autorizado y confirmar que el alcance de lectura de propietarios requerido está habilitado. No usar una credencial de otra persona ni un token pegado en el navegador.
2. Iniciar la API y el frontend según las instrucciones vigentes del repositorio. Iniciar sesión como Coordinación y abrir **Estudiantes**; confirmar que el filtro del encabezado de Coordinación inicia en la cartera resuelta desde el correo de esa cuenta.
3. Cambiar el filtro de coordinación desde el encabezado y confirmar que se muestran las etiquetas visibles disponibles. Probar también Super admin y confirmar que inicia sin filtro de coordinación. Confirmar que el filtro de estado se presenta separado de la tabla e inicia en `Activo`.
4. Buscar por nombre, apellido, cédula, especialidad y coordinación, incluyendo coincidencias que solo estén fuera de la página actual. Verificar que búsqueda, estado y coordinación se combinan antes de paginar. Al agregar columnas visibles futuras, confirmar que también participan en la búsqueda.
5. Abrir una fila y comprobar nombre completo y campos acordados en el perfil de solo lectura. Revisar valores vacíos, owner ausente o ambiguo, error y lentitud de HubSpot, acceso sin sesión o con rol no permitido, teclado y pantallas pequeñas.
6. Registrar únicamente resultado agregado, ambiente, fecha y fallos técnicos sanitizados. Las pruebas automatizadas con dobles no acreditan permisos, propiedades, asociaciones ni comportamiento real de HubSpot.
