# Plan de implementación: Administrar usuarios y recuperar contraseña

> **Actualización del responsable:** se implementa SQL Server para AUTH-01 y se ubican scripts y migraciones en `base-de-datos/`. Se difieren la recuperación y cualquier operación que requiera envío o verificación por correo; su pantalla usará datos simulados. Super admin asigna contraseña temporal al alta y la persona debe cambiarla antes de acceder a las demás funciones. El correo es único sin distinguir mayúsculas entre cuentas activas y pendientes; puede reutilizarse si la cuenta anterior está desactivada y no se permite reactivarla mientras exista conflicto. La llave se proveerá ofuscada en configuración local de la aplicación, una decisión con riesgo porque la ofuscación no protege la llave frente a quien acceda al programa y archivo. Esta actualización prevalece sobre los bloqueos y flujos anteriores de este plan.

**Rama**: OH_AUTH-01_Administrar-usuarios-recuperar-contrasenia | **Fecha**: 2026-12-21 | **Especificación**: [spec.md](spec.md)

## Resumen

Super admin crea, edita, desactiva y solicita la reactivación de usuarios; cada cuenta tiene un perfil y conserva su identidad e historial. El alta y la reactivación envían un enlace para establecer contraseña; la reactivación no concede acceso hasta completarlo. Super admin o la persona pueden solicitar un nuevo enlace para cuentas nuevas o pendientes de reactivación, con respuesta pública neutral. Los enlaces son de un uso, vencen según el parámetro en horas (24 por defecto) y una nueva solicitud invalida el anterior. La persona autenticada puede cambiar su contraseña tras verificar la actual; un cambio exitoso revoca todas sus sesiones, incluida la actual.

La API implementa identidad propia, sin control institucional adicional. ASP.NET Core Identity es candidato mantenido; la elección y el diseño de sesiones deben satisfacer el contrato. Los secretos de correo persistidos en BD se cifran y el mecanismo de custodia de llaves queda pendiente.

## Contexto técnico

- **Backend**: .NET 10; proyectos Hub.Api, Hub.Business, Hub.Models y Hub.Repositories; EF Core y SQL Server confirmados por el responsable. El modelo físico, la conexión y las migraciones siguen pendientes de aprobación.
- **Frontend**: Next.js 16.5.3, React 19.3.1, TypeScript, Node.js 24; rutas bajo `frontend/src/app`.
- **Pruebas**: xUnit 2.9.3 y Jest con React Testing Library. La estrategia y herramienta de integración/E2E permanecen pendientes.
- **Contratos**: OpenAPI versionado; [contrato semántico](contracts/usuarios-y-recuperacion.md) sujeto a diseño del mecanismo de sesión y del proveedor configurable.
- **Seguridad**: comparación de correo sin distinción de mayúsculas; un perfil y autorización efectiva por operación; secretos cifrados en BD; sin integración con gestor corporativo; sin límite de solicitudes por ahora; sesiones revocadas al cambiar contraseña o desactivar cuenta. El correo nuevo se verifica antes de activarse y al confirmarlo se revocan sesiones y enlaces. La última cuenta Super admin activa no se desactiva ni cambia de perfil, incluso con solicitudes concurrentes.
- **Ambientes**: pruebas y producción con parámetros independientes. Pendiente diseño de custodia, rotación y recuperación de llaves, topología y despliegue.
- **Contraseña**: 8–128 caracteres, al menos una mayúscula, una minúscula y un dígito, sin exigir símbolos; permitir espacios y símbolos. El adaptador aislado usa `PasswordHasher<UserAccount>` de ASP.NET Core Identity para el hash; el mecanismo de sesiones sigue sujeto a T007. El mínimo y la composición responden a la solicitud del responsable y difieren de NIST SP 800-63B-4; ver [investigación](research.md).

### Guías locales de Next.js revisadas

La documentación instalada de Next.js 16.5.3 para formularios, autenticación, seguridad de datos, variables de entorno y Route Handlers indica que las acciones y rutas del servidor deben validar autenticación y autorización en cada operación. La validación del navegador mejora el formulario, pero la API debe volver a validar y autorizar. Los secretos no deben exponerse mediante variables `NEXT_PUBLIC_` ni enviarse al cliente. Los Route Handlers viven bajo `app` y no pueden compartir el mismo segmento con `page.tsx`. Estas guías no sustituyen el contrato de sesión pendiente de T007.

## Chequeo de constitución

**Versión**: 2.0.0.

| Tema | Antes de investigación | Después del diseño y evidencia |
|------|------------------------|--------------------------------|
| Alcance y trazabilidad | Cumple: AUTH-01 y decisiones del responsable; GOB-03 no aplica. | Cumple: alta, edición, desactivación, reactivación, reenvío, recuperación y parámetros; sin buzones. |
| Datos y reglas | Bloqueado para esquema definitivo hasta aprobación de proveedor/modelo. | Diseño lógico en [data-model.md](data-model.md); correo sin distinción de mayúsculas y un perfil. |
| Seguridad, permisos y privacidad | Pendientes P-12 y P-15 para retención y llaves. | Contrato reserva secretos y exige autorización, revocación, reactivación con contraseña nueva, verificación de correo y protección del último Super admin. |
| Arquitectura | Cumple con proyectos existentes y API propia. | Cumple en diseño; implementación de identidad y claves pendiente de definir. |
| HubSpot, IA y efectos externos | No aplica a HubSpot e IA; correo sujeto a configuración y conectividad. | Cumple: adaptador de correo por ambiente, sin dependencia de GOB-03. |
| Interfaz y accesibilidad | Aplican sistema visual, roles y responsividad. | Formularios de acceso, usuarios, recuperación, cambio de contraseña y parámetros; verificar teclado, foco, etiquetas, contraste, tamaños y zoom. Permisos efectivos en API. |
| Pruebas y documentación | Aplican pruebas unitarias y guía operativa. | Escenarios en [quickstart.md](quickstart.md); no se selecciona integración/E2E. |

## Decisiones pendientes y dependencias

| ID | Estado y condición | Impacto |
|----|--------------------|---------|
| P-11 | Resuelto: acceso propio sin control institucional adicional. | Elegir componente y contrato de sesiones durante diseño técnico. |
| AUTH-01-P01/P02/P03 | Resueltos: enlace inicial, correo sin distinción de mayúsculas y un perfil por cuenta. | Actualizar implementación y aceptación según spec. |
| GOB-03 | Resuelto: no es dependencia. | No incorporar automatización de buzones. |
| D-08 | Resuelto funcionalmente: servicio, remitente y credenciales son parámetros por ambiente. | Configurar valores reales y verificar conectividad antes de enviar. |
| P-12 | Desactivación sin eliminación resuelta; plazo de retención de eventos y otros datos pendiente con responsables. | No cerrar política productiva de limpieza hasta decisión. |
| P-15 | Pruebas/producción, cifrado de secretos en BD y ausencia de gestor corporativo resueltos. El responsable indicó que la llave se proveerá ofuscada en configuración local de la aplicación. | La ofuscación no es protección criptográfica de la llave. Correo y secretos reales quedan diferidos; topología y despliegue pendientes. |
| AUTH-01-P04 | Política de contraseña definida según recomendación solicitada. | Documentada en spec; NIST recomienda no imponer composición. |
| AUTH-01-P05 | Incluido el cambio de contraseña autenticado con verificación de la contraseña actual. | Revocar todas las sesiones al completar el cambio; credencial y sesiones intactas ante validación fallida. |
| AUTH-01-P06 | Resuelto por el responsable: verificar el nuevo correo antes de activarlo y revocar sesiones y enlaces al confirmarlo. | Conservar correo anterior hasta confirmación y mantener unicidad al completar el cambio. |
| AUTH-01-P07 | Resuelto por el responsable: no permitir cambiar el perfil de la última cuenta Super admin activa. | Proteger el invariante también ante desactivaciones y cambios de perfil concurrentes. |
| T002 | El responsable eligió un script de base de datos controlado y ejecutado por TI para crear la primera cuenta Super admin. | No se habilita un endpoint público de alta inicial. El script concreto depende del modelo aprobado y no contendrá credenciales en claro ni secretos versionados. |
| T003 | El responsable autorizó SQL Server y el modelo necesario de AUTH-01. | El esquema, la migración y el script están en `base-de-datos/`; falta validarlos en una instancia real y configurar conexiones por ambiente. |
| T005 | El responsable confirmó que el correo remitente está alojado en Microsoft 365 / Exchange Online. | Pendientes método de envío, autenticación moderna y autorizaciones de TI; no guardar contraseñas reales en el repositorio. |

**Gate tras el diseño**: el esquema SQL Server puede implementarse y debe validarse antes del uso real. La integración de correo, los secretos reales, la política de retención y la topología permanecen pendientes.

## Estructura del proyecto

### Documentación

`spec.md`, `plan.md`, `research.md`, `data-model.md`, `quickstart.md` y `contracts/usuarios-y-recuperacion.md` viven en este directorio.

### Código existente y rutas propuestas

- `backend/src/Hub.Api/Controllers/`: controladores HTTP de usuarios, recuperación, cambio de contraseña y parámetros.
- `backend/src/Hub.Business/`: casos de uso, contratos y DTOs; `backend/src/Hub.Models/`: entidades.
- `backend/src/Hub.Repositories/`: persistencia EF Core una vez aprobado el esquema.
- `backend/tests/Hub.UnitTests/`: pruebas unitarias.
- `frontend/src/app/`: rutas de usuarios, recuperación, cambio de contraseña y parámetros generales. `frontend/src/shared/` solo para elementos transversales.

No crear `Hub.Infrastructure` ni `frontend/src/features`. Consultar `frontend/AGENTS.md` y la documentación local de Next.js antes de implementar.

## Seguimiento de complejidad

Sin excepciones constitucionales propuestas. El responsable decidió no limitar solicitudes por el momento; ello deja expuesto el acceso y el envío de enlaces a intentos repetidos y debe constar en la revisión de seguridad previa a producción.
