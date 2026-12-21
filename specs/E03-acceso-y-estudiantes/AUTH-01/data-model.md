# Modelo de datos: AUTH-01

**Estado**: Lógico y provisional; no autoriza DDL, conexión ni migraciones.

## Cuenta

| Campo | Regla |
|-------|-------|
| Identificador | Identidad interna estable. |
| Correo | Válido, cualquier dominio, unicidad comparando el correo completo sin distinguir mayúsculas. No se deducen equivalencias de alias ni dominios. |
| Perfil | Exactamente uno: Super admin o Coordinación. El permiso individual es una autorización separada. |
| Estado | Activa o desactivada; no se elimina. Desactivación revoca sesiones y enlaces. |
| Credencial | Hash adaptativo con sal y parámetros actuales; nunca contraseña en claro. |
| Creación y actor | Fecha UTC y Super admin creador. |

El modelo borrador APP_USER/USER_ROLE era provisional. Su multiplicidad y supuesto tercer rol se sustituyen por estas reglas; el identificador CRM no es requisito de AUTH-01. La comparación de unicidad debe mantenerse ante altas simultáneas sin tratar como iguales dominios distintos.

## Enlace de contraseña

Asociado a una cuenta activa, con propósito de establecimiento inicial o recuperación, emisión, vencimiento y estado lógico vigente, consumido, vencido o sustituido. El secreto del enlace no se registra ni almacena en claro. Una nueva solicitud invalida el enlace anterior de esa cuenta, incluso de otro propósito; solo un consumo concurrente puede tener éxito. El mecanismo físico se define con el componente de identidad aprobado.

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
