# Contrato semántico: usuarios, recuperación y parámetros

**Estado**: Borrador para OpenAPI v1; rutas propuestas y estructura final sujetas a implementación. El acceso a operaciones protegidas usa autenticación y autorización propias del Hub.

| Operación propuesta | Autorización | Comportamiento |
|---------------------|--------------|----------------|
| POST /api/v1/admin/users | Super admin | Recibe correo válido y un perfil; crea cuenta y envía enlace inicial. Rechaza duplicado sin distinguir mayúsculas. |
| POST /api/v1/admin/users/{id}/deactivation | Super admin | Desactiva la cuenta, conserva el registro y revoca sesiones y enlaces. No existe eliminación. |
| POST /api/v1/auth/password-recovery-requests | Pública | Recibe correo y devuelve confirmación neutral para cuenta existente o inexistente; solo una cuenta activa recibe enlace. |
| POST /api/v1/auth/password-resets | Enlace válido | Recibe enlace y nueva contraseña; consume enlace y revoca sesiones. Rechaza enlaces vencidos, usados, sustituidos o inválidos. |
| GET /api/v1/admin/general-settings | Super admin | Devuelve parámetros del ambiente y estado de configuración sin valor de credenciales. |
| PUT /api/v1/admin/general-settings | Super admin | Actualiza remitente, servicio, credenciales y vigencia positiva en horas para el ambiente; el secreto se cifra antes de persistir. |

La configuración por defecto de vigencia es 24 horas. Los ambientes de pruebas y producción son independientes. El fallo de envío debe ser visible para Super admin sin que la respuesta pública revele la existencia de una cuenta. La contraseña debe tener 15–128 caracteres y al menos una mayúscula, una minúscula y un dígito; se permiten espacios y caracteres especiales. No se aplican límites de solicitudes por el momento.

Los secretos y tokens no se incluyen en respuestas, registros ni URLs de diagnóstico. El enlace se genera con un origen confiable y HTTPS. Las llaves de cifrado se gestionan fuera de la BD que contiene los secretos; la custodia y rotación se cierran con P-15 antes de activar datos reales.
