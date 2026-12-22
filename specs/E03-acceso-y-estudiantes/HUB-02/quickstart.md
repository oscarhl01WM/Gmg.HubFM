# Validación de HUB-02

1. Aplicar las migraciones de estudiantes solo en la base autorizada, según `base-de-datos/README.md`, y sincronizar negocios elegibles.
2. En Development, configurar `HubSpot:ServiceKey` mediante User Secrets del worker. La API utiliza el mismo almacén local; no copiar el secreto a archivos versionados ni compartirlo. Confirmar que `HubSpot:PipelineId` tenga el mismo valor en API y worker para cada ambiente.
3. Reiniciar la API y ejecutar el frontend por HTTPS según `README.md`. Iniciar sesión como Super admin o Coordinación y entrar a **Estudiantes**. Verificar la lista de activos y el selector de estados, seleccionar una fila y comprobar la ficha de solo lectura.
4. En un entorno autorizado, comprobar también vacío, error de HubSpot, campos sin valor, estudiantes de otra coordinación, acceso sin sesión, paginación y navegación por teclado. No registrar nombres, cédulas o credenciales en los resultados.

Las pruebas automatizadas utilizan dobles y no acreditan la validación real de propiedades, permisos de HubSpot ni presentación del certificado. La consulta de estado se hace en lotes de hasta 100 negocios y los perfiles de la página con concurrencia limitada; no se usa caché ni se almacenan datos de perfil.
