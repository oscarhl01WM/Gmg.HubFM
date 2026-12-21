# Modelo de datos: AUTH-01

**Estado**: Lógico y provisional; no autoriza DDL, conexión ni migraciones.

## Cuenta

| Campo | Regla |
|-------|-------|
| Identificador | Identidad interna estable. |
| Correo | Válido, cualquier dominio, unicidad comparando el correo completo sin distinguir mayúsculas. No se deducen equivalencias de alias ni dominios. Super admin puede modificarlo conservando cuenta e historial; comportamiento bloqueado hasta resolver AUTH-01-P06. |
| Perfil | Exactamente uno: Super admin o Coordinación. El permiso individual es una autorización separada. Super admin puede modificarlo; el caso de la última cuenta Super admin activa está bloqueado por AUTH-01-P07. |
| Estado | Activa, desactivada, pendiente de establecer contraseña inicial o pendiente de completar reactivación; no se elimina. Desactivación revoca sesiones y enlaces; se impide desactivar la última cuenta Super admin activa incluso ante operaciones simultáneas. Una reactivación conserva cuenta e historial y no permite acceso hasta establecer contraseña nueva. |
| Credencial | Hash adaptativo con sal y parámetros actuales; nunca contraseña en claro. |
| Creación y actor | Fecha UTC y Super admin creador. |

El modelo borrador APP_USER/USER_ROLE era provisional. Su multiplicidad y supuesto tercer rol se sustituyen por estas reglas; el identificador CRM no es requisito de AUTH-01. La comparación de unicidad debe mantenerse ante altas simultáneas sin tratar como iguales dominios distintos.

## Enlace de contraseña

Asociado a una cuenta activa, una cuenta nueva pendiente de establecer su contraseña o una cuenta pendiente de completar su reactivación. Su propósito es establecimiento inicial, reactivación o recuperación; registra emisión, vencimiento y estado lógico vigente, consumido, vencido o sustituido. El secreto del enlace no se registra ni almacena en claro. Una nueva solicitud invalida el enlace anterior de esa cuenta, incluso de otro propósito y aunque falle el envío; solo un consumo concurrente puede tener éxito. Super admin o la persona desde «Olvidó su contraseña» pueden pedir otro enlace para una cuenta nueva o pendiente de reactivación; una cuenta desactivada sin reactivación no recibe enlace. El mecanismo físico se define con el componente de identidad aprobado.

## Transiciones y autorizaciones

- La creación conserva la cuenta pendiente de establecer contraseña hasta que se consume un enlace válido. Una cuenta desactivada pasa a pendiente de reactivación al solicitarla Super admin; solo completa la reactivación y recupera acceso al establecer una contraseña nueva mediante enlace válido.
- El historial y la identidad interna se conservan al desactivar, reactivar o editar una cuenta. Las sesiones y enlaces revocados al desactivar no vuelven a ser válidos al reactivar.
- La desactivación que dejaría cero cuentas Super admin activas se rechaza de forma consistente ante solicitudes simultáneas. No se decide mediante esta regla qué ocurre al cambiar el perfil de la última cuenta: ese caso permanece bloqueado por AUTH-01-P07.
- Los permisos efectivos deben corresponder al perfil vigente en cada operación; el mecanismo de actualización de sesiones lo define el diseño de identidad. Verificación del correo nuevo y tratamiento de enlaces y sesiones al cambiarlo permanecen pendientes en AUTH-01-P06.

## Parámetros generales por ambiente

| Campo | Regla |
|-------|-------|
| Ambiente | Pruebas o producción, parámetros independientes. |
| Remitente y servicio | Configurables por Super admin. |
| Credenciales | Secretos cifrados en BD; no leerlos en respuestas ni registros. La llave se custodia fuera del código y de la BD de secretos, según P-15 aún por definir. |
| Vigencia del enlace | Número de horas positivo, por defecto 24 por ambiente. |

## Sesión y evento de seguridad

Las sesiones se revocan al cambiar o restablecer contraseña y al desactivar la cuenta. Los eventos registran actor cuando exista, acción, resultado y fecha UTC, sin contraseña, token, enlace o credenciales. Retención y limpieza de eventos están pendientes en P-12; las cuentas no se eliminan.

## Estado operativo de correo

El estado por ambiente registra el resultado y la fecha de la operación de envío o de la falta de configuración. Su consulta está reservada a Super admin y no incluye destinatarios, enlaces, tokens ni credenciales. La persistencia y retención se alinean con las decisiones de P-12 y el modelo aprobado.
