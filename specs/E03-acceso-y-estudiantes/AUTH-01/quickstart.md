# Guía de validación: AUTH-01

**Estado**: Guía para el shell existente; no ejecutada durante la actualización documental.

## Prerrequisitos

- SDK .NET 10, Node.js 24 y dependencias de ambos proyectos.
- Datos sintéticos; no usar secretos reales ni datos personales sin autorización.
- Antes de usar correo real, configurar por ambiente servicio, remitente y credenciales y resolver P-15 para las llaves.
- Consultar `frontend/AGENTS.md` y la documentación instalada de Next.js antes de editar frontend.

## Comandos

Desde `backend/`: `dotnet test Hub.sln`.

Desde `frontend/`: `npm ci`, `npm run test`, `npm run lint` y `npm run build`.

## Escenarios

1. Super admin crea una cuenta y asigna exactamente un perfil; el enlace llega al correo registrado.
2. Un correo repetido con otra capitalización se rechaza; una dirección con dominio diferente se trata como cuenta diferente.
3. Coordinación y solicitudes sin sesión no pueden crear/desactivar usuarios ni leer/modificar parámetros.
4. Un enlace inicial o de recuperación válido cambia la contraseña una vez; vencido, consumido, alterado o sustituido se rechaza. Una segunda solicitud invalida el anterior; probar concurrencia con datos sintéticos.
5. La recuperación responde igual para correos existentes e inexistentes. Ante fallo de envío, el administrador recibe estado operativo sin revelar cuentas públicamente.
6. Verificar 24 horas por defecto y cambio de vigencia por ambiente; valores de pruebas no alteran producción.
7. Probar contraseñas por debajo de 15 y por encima de 128 caracteres, ausencia de cada clase requerida y aceptación de espacios y símbolos. Un cambio o recuperación cierra todas las sesiones.
8. Desactivar una cuenta y comprobar que no inicia ni mantiene acceso, sus enlaces dejan de funcionar y su registro permanece.
9. Verificar que las credenciales almacenadas están cifradas, no se devuelven al consultar parámetros y no aparecen en registros.
10. Con sesión activa, cambiar la contraseña propia usando la actual y una nueva válida; comprobar que todas las sesiones, incluida la actual, dejan de servir y se requiere iniciar sesión de nuevo. Repetir con contraseña actual incorrecta, nueva inválida, sesión ausente y cuenta desactivada: no cambia la credencial y en los dos casos de validación fallida no se revocan sesiones.
11. Simular correo sin configuración y un error de envío. Confirmar que solo Super admin puede consultar el resultado y fecha del estado operativo del ambiente, sin destinatarios ni secretos, y que las respuestas públicas no revelan la existencia de cuentas.
12. Revisar acceso, usuarios, recuperación, cambio de contraseña y parámetros en móvil, tableta y escritorio, incluyendo zoom representativo, navegación por teclado, foco visible, etiquetas, contraste y ausencia de desbordamiento horizontal de la página.
13. Reactivar una cuenta desactivada y confirmar que conserva cuenta e historial, que la contraseña anterior no permite acceso y que solo recupera el acceso después de establecer una nueva mediante enlace válido. Confirmar que enlaces y sesiones previamente revocados siguen inválidos.
14. Para cuentas nuevas y pendientes de reactivación, solicitar otro enlace como Super admin y desde «Olvidó su contraseña»; comprobar destinatario, respuesta pública neutral, vencimiento y sustitución del enlace previo, incluido error de envío. Una cuenta desactivada sin solicitud de reactivación no debe recibir enlace.
15. Intentar desactivar la última cuenta Super admin activa y ejecutar solicitudes simultáneas sobre varias cuentas Super admin con datos sintéticos: debe quedar al menos una activa.
16. Editar el perfil de una cuenta que no sea el último Super admin y comprobar que la identidad e historial se conservan y que la API aplica los permisos actuales. El cambio de correo permanece bloqueado hasta AUTH-01-P06; el cambio de perfil del último Super admin, hasta AUTH-01-P07.

No se selecciona herramienta de integración ni E2E; las pruebas unitarias aíslan dependencias y usan datos sintéticos.
