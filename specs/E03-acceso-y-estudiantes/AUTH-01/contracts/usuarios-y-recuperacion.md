# Contrato semántico: usuarios, contraseñas y parámetros

**Estado**: Borrador para OpenAPI v1; rutas propuestas y estructura final sujetas a implementación. El acceso a operaciones protegidas usa autenticación y autorización propias del Hub.

| Operación propuesta | Autorización | Comportamiento |
|---------------------|--------------|----------------|
| POST /api/v1/admin/users | Super admin | Recibe correo válido y un perfil; crea cuenta y envía enlace inicial. Rechaza duplicado sin distinguir mayúsculas. |
| GET /api/v1/admin/users | Super admin | Consulta las cuentas necesarias para administrar sus datos y estado, sin devolver credenciales ni secretos. |
| PATCH /api/v1/admin/users/{id} | Super admin | Propone modificar correo o perfil conservando cuenta e historial; cambio de correo bloqueado por AUTH-01-P06 y cambio del perfil de la última cuenta Super admin activa por AUTH-01-P07. Rechaza correo inválido o duplicado. |
| POST /api/v1/admin/users/{id}/deactivation | Super admin | Desactiva la cuenta, conserva el registro y revoca sesiones y enlaces. No permite desactivar la última cuenta Super admin activa ni aun con solicitudes simultáneas. No existe eliminación. |
| POST /api/v1/admin/users/{id}/reactivation | Super admin | Solicita reactivación de la misma cuenta, conserva historial y envía enlace al correo registrado; la cuenta no accede hasta establecer contraseña nueva. |
| POST /api/v1/admin/users/{id}/password-link-requests | Super admin | Solicita otro enlace para cuenta nueva o pendiente de reactivación; invalida el anterior y envía al correo registrado. |
| POST /api/v1/auth/password-recovery-requests | Pública | Recibe correo y devuelve confirmación neutral para cuenta existente o inexistente; envía enlace a cuentas activas, nuevas pendientes de establecer contraseña o pendientes de reactivación; una cuenta desactivada sin reactivación no recibe enlace. |
| POST /api/v1/auth/password-resets | Enlace válido | Recibe enlace y nueva contraseña; consume enlace y revoca sesiones. Rechaza enlaces vencidos, usados, sustituidos o inválidos. |
| POST /api/v1/auth/password-changes | Sesión válida de cuenta activa | Recibe contraseña actual y nueva, cambia solo la cuenta de la sesión tras verificar la actual y aplicar la política; al aceptar revoca todas sus sesiones, incluida la actual. Sin sesión válida, contraseña actual incorrecta o nueva inválida se rechaza sin cambiar credencial ni revocar sesiones. |
| GET /api/v1/admin/general-settings | Super admin | Devuelve parámetros del ambiente y estado operativo de envío, incluidos resultado y fecha, sin destinatarios ni valor de credenciales u otros secretos. |
| PUT /api/v1/admin/general-settings | Super admin | Actualiza remitente, servicio, credenciales y vigencia positiva en horas para el ambiente; el secreto se cifra antes de persistir. |

La configuración por defecto de vigencia es 24 horas para enlaces iniciales, de reactivación y recuperación. Una nueva solicitud invalida el enlace anterior de la cuenta, aunque el envío posterior falle. Los ambientes de pruebas y producción son independientes. El estado operativo refleja falta de configuración o error de envío para Super admin sin destinatarios ni secretos y sin que la respuesta pública revele la existencia de una cuenta. La contraseña debe tener 15–128 caracteres y al menos una mayúscula, una minúscula y un dígito; se permiten espacios y caracteres especiales. No se aplican límites de solicitudes por el momento.

Los secretos y tokens no se incluyen en respuestas, registros ni URLs de diagnóstico. El enlace se genera con un origen confiable y HTTPS. Las llaves de cifrado se gestionan fuera de la BD que contiene los secretos; la custodia y rotación se cierran con P-15 antes de activar datos reales.
