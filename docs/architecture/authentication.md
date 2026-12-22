# Autenticación y primera cuenta administrativa

## Aprovisionamiento inicial

La primera cuenta Super admin será creada mediante un script de base de datos controlado y ejecutado por TI. No se habilitará un endpoint público de registro ni un mecanismo de creación inicial accesible desde la aplicación. Las altas posteriores corresponden a Super admin.

El script todavía no está implementado: requiere la aprobación del modelo físico de SQL Server y del procedimiento operativo. TI deberá definir la ejecución controlada, la auditoría y la entrega segura de la credencial inicial. Ningún script, archivo de configuración ni registro del repositorio debe contener contraseñas reales, hashes de contraseñas reales, tokens o llaves. Las cuentas de aplicación conservan el actor de creación cuando existe; la cuenta inicial puede no tener actor de la aplicación.

Antes de habilitar este procedimiento, se comprobará con una cuenta y una contraseña sintéticas que el hash generado sea compatible con el componente de credenciales aprobado, que la cuenta tenga el perfil Super admin y que no exista un mecanismo público de aprovisionamiento. Se deberá validar también el acceso inicial y la revocación de sesiones una vez implementadas esas funciones. Las pruebas unitarias actuales del adaptador de credenciales usan valores sintéticos; no validan todavía el script ni un inicio de sesión completo.

## Estado de implementación

La API usa cookie segura y una sesión registrada en SQL Server, comprueba estado y perfil en cada solicitud y requiere origen permitido para operaciones mutables. El alta y la reactivación usan temporalmente una contraseña asignada por Super admin; la persona debe cambiarla antes de acceder a otras funciones. El procedimiento inicial y las transacciones todavía deben validarse contra SQL Server real. Los enlaces, recuperación y cambio verificado de correo están diferidos; el envío con Microsoft 365 requiere que TI defina y autorice método y permisos. La llave de cifrado solicitada se proveería ofuscada en configuración local: esa ofuscación no protege frente a quien tenga acceso al programa y el archivo. No se ha habilitado configuración de correo real.
