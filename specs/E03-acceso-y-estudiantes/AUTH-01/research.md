# Investigación de AUTH-01

**Fecha**: 2026-12-21.

## Identidad y enlaces

**Decisión**: evaluar ASP.NET Core Identity, usando primitivas mantenidas y sin exponer registro público. Debe validarse unicidad sin distinción de mayúsculas, invalidación de enlaces anteriores, consumo único aun con concurrencia y revocación de todas las sesiones al cambiar contraseña o desactivar cuenta.

**Razón**: Identity proporciona primitivas de gestión de usuarios, contraseñas y tokens; sus valores predeterminados no acreditan por sí solos todos los requisitos. La alternativa de seguridad desarrollada desde cero aumenta mantenimiento y riesgo. [Identity en ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0), [configuración de Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0).

El adaptador aislado de contraseñas utiliza `PasswordHasher<UserAccount>` de ASP.NET Core Identity, con sus parámetros predeterminados y señalización de hashes que requieren actualización. Esta elección no decide la persistencia, la sesión ni los contratos de autenticación pendientes de T007.

### Ciclo de vida y edición tras clarify

**Decisión**: representar la reactivación pendiente como estado lógico sin acceso hasta establecer una contraseña nueva; autorizar reenvío por Super admin o desde recuperación pública con respuesta neutral. Rechazar de manera consistente la desactivación concurrente que dejaría cero Super admin activos; preservar identidad e historial al editar.

**Razón**: son comportamientos acordados en FR-005–FR-008 y FR-018–FR-019. La comparación y la transición deben ser coherentes incluso con solicitudes simultáneas; una comprobación aislada en la interfaz no garantiza el resultado.

**Alternativas consideradas**: restaurar acceso con contraseña previa o depender solo del botón del administrador se descartan por las aclaraciones aceptadas. El mecanismo físico de transacción y estado se decide junto con el proveedor y modelo aprobados. El responsable resolvió AUTH-01-P06 verificando el correo nuevo antes de activarlo y revocando sesiones y enlaces al confirmarlo; AUTH-01-P07 impide cambiar el perfil del último Super admin activo.

## Política de contraseña

**Propuesta**: 15–128 caracteres, al menos una mayúscula, una minúscula y un dígito; permitir espacios y símbolos, sin exigir símbolos. Al cambiar o recuperar se revocan las sesiones abiertas.

**Razón y alternativa**: los 15 caracteres reflejan la guía NIST para autenticación de un factor y 128 permite frases largas. El responsable pidió considerar mayúsculas, minúsculas y números; se incorporan como requisitos propuestos. NIST SP 800-63B-4 recomienda no imponer reglas de composición, por lo que esta propuesta no se presenta como conforme a esa parte de NIST. La alternativa recomendada por NIST es priorizar longitud y bloquear contraseñas comunes o comprometidas sin exigir clases de caracteres. [NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b.html), [OWASP Authentication](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html).

## Correo y secretos

**Decisión actualizada**: el correo queda diferido. Los secretos futuros en BD se cifrarán sin gestor corporativo; el responsable indicó proveer la llave ofuscada en un archivo de configuración de la aplicación. La ofuscación no impide que quien accede a la aplicación y al archivo recupere la llave; este riesgo debe revisarse antes de activar secretos reales.

**Alternativas**: proveedor fijo descartado por la parametrización pedida; gestor corporativo descartado por decisión del responsable. No seleccionar algoritmo ni mecanismo de llaves sin diseño y revisión de seguridad.

El responsable confirmó que el buzón está en Microsoft 365 / Exchange Online. La dirección y contraseña por sí solas no establecen que el Hub pueda enviar: TI debe autorizar el método y las credenciales de aplicación o habilitación que correspondan. Microsoft recomienda autenticación moderna y anunció la desactivación gradual por defecto de SMTP AUTH con autenticación básica a partir de finales de enero de 2027. Permanecen pendientes la elección entre Microsoft Graph y SMTP con OAuth, los permisos y la custodia de llaves. [Microsoft: envío desde aplicaciones](https://learn.microsoft.com/en-us/exchange/mail-flow-best-practices/how-to-set-up-a-multifunction-device-or-application-to-send-email-using-microsoft-365-or-office-365), [calendario de SMTP AUTH](https://techcommunity.microsoft.com/blog/exchange/reminder-smtp-auth-basic-authentication-will-be-disabled-by-default-soon/4583078).

## Solicitudes y sesiones

**Decisión**: por el momento no imponer límites de solicitudes de acceso o recuperación. Registrar eventos sin secretos. El riesgo de intentos repetidos y envío abusivo se conserva explícitamente para revisión previa a producción. [OWASP recuperación de contraseña](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).

## Interfaz y pruebas

La API debe verificar autenticación, roles y datos aunque el frontend valide u oculte controles. [Next.js: seguridad de datos](https://nextjs.org/docs/app/guides/data-security). Utilizar xUnit y Jest existentes; la estrategia de integración/E2E queda pendiente de definición.
