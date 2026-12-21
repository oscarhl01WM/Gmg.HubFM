# Plan de implementación: Administrar usuarios y recuperar contraseña

**Rama**: OH_AUTH-01_Administrar-usuarios-recuperar-contrasenia | **Fecha**: 2026-12-21 | **Especificación**: [spec.md](spec.md)

## Resumen

Super admin crea y desactiva usuarios, asigna un único perfil y configura los parámetros de correo por ambiente. El alta envía un enlace para establecer la primera contraseña; la recuperación envía otro con respuesta pública neutral. Los enlaces son de un uso, vencen según el parámetro en horas (24 por defecto) y una nueva solicitud invalida el anterior. La persona autenticada también puede cambiar su propia contraseña tras verificar la actual; un cambio exitoso revoca todas sus sesiones, incluida la actual.

La API implementa identidad propia, sin control institucional adicional. ASP.NET Core Identity es candidato mantenido; la elección y el diseño de sesiones deben satisfacer el contrato. Los secretos de correo persistidos en BD se cifran y el mecanismo de custodia de llaves queda pendiente.

## Contexto técnico

- **Backend**: .NET 10; proyectos Hub.Api, Hub.Business, Hub.Models y Hub.Repositories; EF Core definido, SQL Server objetivo. Proveedor, conexión, esquema y migraciones pendientes de aprobación.
- **Frontend**: Next.js 16.5.3, React 19.3.1, TypeScript, Node.js 24; rutas bajo `frontend/src/app`.
- **Pruebas**: xUnit 2.9.3 y Jest con React Testing Library. La estrategia y herramienta de integración/E2E permanecen pendientes.
- **Contratos**: OpenAPI versionado; [contrato semántico](contracts/usuarios-y-recuperacion.md) sujeto a diseño del mecanismo de sesión y del proveedor configurable.
- **Seguridad**: comparación de correo sin distinción de mayúsculas; un perfil; secretos cifrados en BD; sin integración con gestor corporativo; sin límite de solicitudes por ahora; sesiones revocadas al cambiar contraseña o desactivar cuenta.
- **Ambientes**: pruebas y producción con parámetros independientes. Pendiente diseño de custodia, rotación y recuperación de llaves, topología y despliegue.
- **Contraseña**: 15–128 caracteres, al menos una mayúscula, una minúscula y un dígito, sin exigir símbolos; permitir espacios y símbolos. La composición responde a la solicitud del responsable y difiere de NIST SP 800-63B-4; ver [investigación](research.md).

## Chequeo de constitución

**Versión**: 2.0.0.

| Tema | Antes de investigación | Después del diseño y evidencia |
|------|------------------------|--------------------------------|
| Alcance y trazabilidad | Cumple: AUTH-01 y decisiones del responsable; GOB-03 no aplica. | Cumple: alta, desactivación, recuperación y parámetros; sin buzones. |
| Datos y reglas | Bloqueado para esquema definitivo hasta aprobación de proveedor/modelo. | Diseño lógico en [data-model.md](data-model.md); correo sin distinción de mayúsculas y un perfil. |
| Seguridad, permisos y privacidad | Cumple en requisitos; P-12 y P-15 pendientes para retención y llaves. | Contrato reserva secretos, exige revocación y no aplica límites de solicitudes por decisión expresa. |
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
| P-15 | Pruebas/producción, cifrado de secretos en BD y ausencia de gestor corporativo resueltos. | Definir y aprobar dónde se guarda la llave fuera de BD y código, acceso, rotación, respaldo y recuperación antes de habilitar secretos reales. Topología y despliegue pendientes. |
| AUTH-01-P04 | Política de contraseña definida según recomendación solicitada. | Documentada en spec; NIST recomienda no imponer composición. |
| AUTH-01-P05 | Incluido el cambio de contraseña autenticado con verificación de la contraseña actual. | Revocar todas las sesiones al completar el cambio; credencial y sesiones intactas ante validación fallida. |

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
