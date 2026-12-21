# Investigación de AUTH-01

**Fecha**: 2026-12-21.

## Identidad y enlaces

**Decisión**: evaluar ASP.NET Core Identity, usando primitivas mantenidas y sin exponer registro público. Debe validarse unicidad sin distinción de mayúsculas, invalidación de enlaces anteriores, consumo único aun con concurrencia y revocación de todas las sesiones al cambiar contraseña o desactivar cuenta.

**Razón**: Identity proporciona primitivas de gestión de usuarios, contraseñas y tokens; sus valores predeterminados no acreditan por sí solos todos los requisitos. La alternativa de seguridad desarrollada desde cero aumenta mantenimiento y riesgo. [Identity en ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0), [configuración de Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0).

### Ciclo de vida y edición tras clarify

**Decisión**: representar la reactivación pendiente como estado lógico sin acceso hasta establecer una contraseña nueva; autorizar reenvío por Super admin o desde recuperación pública con respuesta neutral. Rechazar de manera consistente la desactivación concurrente que dejaría cero Super admin activos; preservar identidad e historial al editar.

**Razón**: son comportamientos acordados en FR-005–FR-008 y FR-018–FR-019. La comparación y la transición deben ser coherentes incluso con solicitudes simultáneas; una comprobación aislada en la interfaz no garantiza el resultado.

**Alternativas consideradas**: restaurar acceso con contraseña previa o depender solo del botón del administrador se descartan por las aclaraciones aceptadas. El mecanismo físico de transacción y estado se decide junto con el proveedor y modelo aprobados. El cambio de correo permanece bloqueado por AUTH-01-P06 y el cambio de perfil del último Super admin por AUTH-01-P07; no se infiere confirmación de correo ni revocación adicional mientras estén pendientes.

## Política de contraseña

**Propuesta**: 15–128 caracteres, al menos una mayúscula, una minúscula y un dígito; permitir espacios y símbolos, sin exigir símbolos. Al cambiar o recuperar se revocan las sesiones abiertas.

**Razón y alternativa**: los 15 caracteres reflejan la guía NIST para autenticación de un factor y 128 permite frases largas. El responsable pidió considerar mayúsculas, minúsculas y números; se incorporan como requisitos propuestos. NIST SP 800-63B-4 recomienda no imponer reglas de composición, por lo que esta propuesta no se presenta como conforme a esa parte de NIST. La alternativa recomendada por NIST es priorizar longitud y bloquear contraseñas comunes o comprometidas sin exigir clases de caracteres. [NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b.html), [OWASP Authentication](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html).

## Correo y secretos

**Decisión**: adaptador de correo configurable por Super admin y ambiente; secretos cifrados en BD sin gestor corporativo. Mantener llaves fuera de la BD y código; P-15 debe definir custodia, permisos, rotación y recuperación antes de uso real.

**Alternativas**: proveedor fijo descartado por la parametrización pedida; gestor corporativo descartado por decisión del responsable. No seleccionar algoritmo ni mecanismo de llaves sin diseño y revisión de seguridad.

## Solicitudes y sesiones

**Decisión**: por el momento no imponer límites de solicitudes de acceso o recuperación. Registrar eventos sin secretos. El riesgo de intentos repetidos y envío abusivo se conserva explícitamente para revisión previa a producción. [OWASP recuperación de contraseña](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html).

## Interfaz y pruebas

La API debe verificar autenticación, roles y datos aunque el frontend valide u oculte controles. [Next.js: seguridad de datos](https://nextjs.org/docs/app/guides/data-security). Utilizar xUnit y Jest existentes; la estrategia de integración/E2E queda pendiente de definición.
