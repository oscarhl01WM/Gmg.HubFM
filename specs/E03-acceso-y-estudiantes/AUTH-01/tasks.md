# Tareas: Administrar usuarios y recuperar contraseña

> **Alcance actualizado:** implementar funciones que no requieran envío o verificación de correo. Alta mediante contraseña temporal con cambio obligatorio; recuperación por correo diferida con pantalla simulada. SQL Server autorizado, scripts y migraciones en `base-de-datos/`. Correo único entre cuentas activas y pendientes; reutilizable cuando la cuenta anterior está desactivada, sin reactivación si existe conflicto. Las tareas de correo, enlaces y verificación correspondientes quedan pendientes y no se consideran completadas mediante el placeholder.

**Entrada**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [contrato](contracts/usuarios-y-recuperacion.md), [research.md](research.md) y [quickstart.md](quickstart.md).

**Organización**: Tres historias P1; las pruebas unitarias son obligatorias por la constitución. No se seleccionan herramientas de integración o extremo a extremo.

**Formato**: `- [ ] TNNN [P?] [USn?] acción y ruta`. `[P]` indica trabajo en archivos distintos sin dependencia entre sí, una vez cumplidos los prerrequisitos indicados.

**Rutas**: `backend/src/Hub.Api/`, `Hub.Business/`, `Hub.Models/`, `Hub.Repositories/`, `backend/tests/Hub.UnitTests/` y `frontend/src/app/`. No crear `Hub.Infrastructure` ni `frontend/src/features`.

## Fase 1: Preparación y decisiones

**Objetivo**: Usar los proyectos existentes y convertir las decisiones pendientes en condiciones verificables de implementación.

- [X] T001 Revisar `frontend/AGENTS.md` y la documentación instalada de Next.js relevante para formularios, rutas y seguridad en `frontend/node_modules/next/dist/docs/`; registrar las restricciones aplicables en `specs/E03-acceso-y-estudiantes/AUTH-01/plan.md`.
- [X] T002 Precisar con el responsable el aprovisionamiento seguro de la primera cuenta Super admin y documentar quién lo ejecuta y cómo se evita una vía pública en `specs/E03-acceso-y-estudiantes/AUTH-01/plan.md`; hasta su aprobación no habilitar el arranque real.
- [X] T003 Diseñar el modelo necesario de AUTH-01 y la restricción de correo para SQL Server según las decisiones del responsable; ubicar scripts y migraciones en `base-de-datos/`. La ejecución y validación en una instancia real son verificaciones separadas pendientes.
- [ ] T004 Documentar la decisión del responsable de proveer la llave ofuscada en configuración local y revisar con TI los riesgos y la operación antes de activar secretos de correo reales; el correo está diferido.
- [ ] T005 Confirmado Microsoft 365 / Exchange Online por el responsable; precisar método de envío, autenticación y permisos con TI, y documentar campos y validación en `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`; hasta definirlo no habilitar el proveedor.
- [ ] T006 Precisar con responsables P-12: retención y limpieza de eventos y otros datos, conservando usuarios desactivados, y registrar el resultado en `specs/E03-acceso-y-estudiantes/AUTH-01/data-model.md`; bloquear únicamente la política productiva de limpieza.
- [ ] T007 Acordar el mecanismo mantenido de identidad y sesiones propias, el flujo de autenticación y cambio de contraseña, la consulta de cuentas para edición y cambios de estado, la verificación de correo nuevo, el estado operativo de correo, contratos HTTP, manejo de errores y CSRF aplicable; actualizar `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md` antes de implementar los contratos compartidos, aplicando las decisiones T058/T059.

## Fase 2: Fundamentos compartidos

**Objetivo**: Preparar los límites de identidad, sesión, correo y eventos que comparten las historias. Las decisiones T002–T006 bloquean solo el trabajo y la activación indicados; los casos de uso y componentes pueden desarrollarse con dependencias simuladas.

### Pruebas unitarias

- [ ] T008 [P] Crear pruebas de autenticación, autorización por perfil, cuenta desactivada y revocación de sesiones en `backend/tests/Hub.UnitTests/Identity/SessionAuthorizationTests.cs` y de inicio/cierre y errores de sesión en `frontend/src/app/shared/login/login-form.test.tsx`.
- [X] T009 [P] Crear pruebas de política de contraseña y del adaptador de credenciales en `backend/tests/Hub.UnitTests/Identity/PasswordPolicyTests.cs` y `backend/tests/Hub.UnitTests/Identity/PasswordCredentialServiceTests.cs`: generación y verificación de hash, credenciales incorrectas y ausencia de contraseña en claro.
- [X] T010 [P] Crear pruebas del registro efectivo de eventos de administración y seguridad, su resultado y la exclusión de contraseñas, secretos, tokens y enlaces en `backend/tests/Hub.UnitTests/Identity/SecurityEventTests.cs`.

### Implementación

- [X] T011 Definir cuenta y perfil en `backend/src/Hub.Models/Identity/UserAccount.cs` y `backend/src/Hub.Models/Enums/UserRole.cs`, aplicando [data-model.md](data-model.md): `Cuenta.Identificador`, `Cuenta.Correo`, `Cuenta.Perfil`, `Cuenta.Estado`, `Cuenta.Credencial` y `Cuenta.Creación y actor`.
- [X] T012 Definir contratos asíncronos de cuentas, unidad de trabajo y resultados en `backend/src/Hub.Business/Identity/IUserAccountRepository.cs` y `backend/src/Hub.Business/Identity/IdentityResult.cs`, usando `Cuenta.Correo` y `Cuenta.Perfil` de [data-model.md](data-model.md).
- [X] T013 Definir los contratos de generación y consumo de enlaces, configuración y construcción de URL, reloj, correo y revocación en `backend/src/Hub.Business/Identity/IPasswordLinkService.cs`, `backend/src/Hub.Business/Identity/IPasswordLinkSettings.cs`, `backend/src/Hub.Business/Identity/IPasswordLinkUrlFactory.cs`, `backend/src/Hub.Business/Identity/IClock.cs`, `backend/src/Hub.Business/Identity/IEmailSender.cs` y `backend/src/Hub.Business/Identity/ISessionRevoker.cs`, conforme a `Enlace de contraseña` y `Sesión y evento de seguridad` de [data-model.md](data-model.md).
- [X] T014 Implementar validación de contraseña y contrato de credenciales en `backend/src/Hub.Business/Identity/PasswordPolicy.cs` y `backend/src/Hub.Business/Identity/IPasswordCredentialService.cs`, y un adaptador concreto de generación y verificación con componente mantenido de hash adaptativo en `backend/src/Hub.Repositories/Identity/PasswordCredentialService.cs`, según FR-010 y `Cuenta.Credencial` de [data-model.md](data-model.md); seleccionar el componente conforme a T007.
- [X] T015 Implementar contrato y modelo de eventos en `backend/src/Hub.Business/Identity/ISecurityEventSink.cs` y `backend/src/Hub.Models/Identity/SecurityEvent.cs`, y un adaptador concreto que escriba eventos de administración y seguridad en `backend/src/Hub.Api/Observability/SecurityEventSink.cs`, sin secretos, según `Sesión y evento de seguridad` de [data-model.md](data-model.md); dejar retención sujeta a T006.
- [ ] T016 Implementar autenticación y autorización de servidor, expiración y revocación de sesiones, verificación de cuenta activa y ausencia de registro público; registrar los adaptadores de T014 y T015 en `backend/src/Hub.Api/Program.cs` y la interfaz de sesión en `backend/src/Hub.Api/Controllers/SessionController.cs`, después de T007; no aplicar límites de solicitudes por decisión vigente.
- [ ] T017 Implementar pantalla y acciones de inicio y cierre de sesión responsivas y accesibles en `frontend/src/app/shared/login/page.tsx` y `frontend/src/app/shared/login/login-form.tsx`, usando el contrato acordado en T007 y sin guardar contraseñas en registros o almacenamiento persistente del navegador.
- [ ] T018 Implementar cliente HTTP propio del frontend y manejo de sesiones y errores coherente con T007 en `frontend/src/shared/utils/api-client/api-client.ts`; aplicar CSRF cuando corresponda.
- [X] T019 Documentar la solución de arranque inicial y sus pruebas con credenciales sintéticas en `docs/architecture/authentication.md`, únicamente después de la aprobación de T002; no incluir secretos ni una ruta pública de creación.

## Fase 3: Historia 1 — Crear, editar, desactivar y reactivar usuarios (P1)

**Objetivo**: Super admin crea cuentas con un perfil, edita correo y perfil, desactiva y solicita reactivación conservando identidad e historial. El correo nuevo se verifica antes de activarse y no se cambia el perfil del último Super admin activo.

**Prueba independiente**: Con cuenta Super admin y adaptadores sintéticos, crear y editar una cuenta autorizada, verificar el correo nuevo antes de activarlo y rechazar duplicados por capitalización, desactivarla y solicitar su reactivación; comprobar que conserva historial y no accede hasta establecer contraseña nueva. Verificar rechazo de Coordinación y protección de la última cuenta Super admin activa.

### Pruebas unitarias

- [ ] T020 [P] [US1] Probar alta y edición autorizada, ambos perfiles válidos, permisos al cambiar perfil, conservación de identidad e historial, correo inválido o duplicado, verificación del nuevo correo previa a su activación y revocación de sesiones y enlaces al confirmarlo, protección del perfil del último Super admin y operaciones concurrentes en `backend/tests/Hub.UnitTests/Users/CreateUserTests.cs` y `backend/tests/Hub.UnitTests/Users/EditUserTests.cs`.
- [X] T021 [P] [US1] Probar desactivación, revocación, protección concurrente del último Super admin activo, reactivación pendiente sin acceso con contraseña anterior, conservación de historial y denegación a otros roles en `backend/tests/Hub.UnitTests/Users/DeactivateUserTests.cs` y `backend/tests/Hub.UnitTests/Users/ReactivateUserTests.cs`.
- [ ] T022 [P] [US1] Probar formularios, mensajes accesibles y autorización de alta, edición, desactivación, reactivación y reenvío en `frontend/src/app/admin/users/users-page.test.tsx`.

### Implementación

- [ ] T023 [US1] Implementar alta, comprobación de unicidad, emisión de enlace inicial al correo registrado y estado seguro cuando falle el envío en `backend/src/Hub.Business/Users/CreateUserService.cs`, conforme a `Cuenta.Correo`, `Cuenta.Perfil` y `Cuenta.Creación y actor` de [data-model.md](data-model.md); depende de T011–T015 y del contrato de enlaces.
- [ ] T024 [US1] Completar la reactivación por enlace cuando se habilite correo. La desactivación y la reactivación provisional con contraseña temporal están implementadas; falta validación transaccional en SQL Server.
- [ ] T025 [US1] Implementar edición autorizada que conserve identidad e historial, verificación del correo nuevo previa a su activación con revocación de sesiones y enlaces al confirmarlo, y protección del perfil del último Super admin activo en `backend/src/Hub.Business/Users/EditUserService.cs`; exponer endpoints de administración y verificación en `backend/src/Hub.Api/Controllers/UsersController.cs`, aplicando [data-model.md](data-model.md) `Cuenta.Identificador`, `Cuenta.Correo`, `Cuenta.Perfil` y `Cuenta.Estado`.
- [ ] T026 [US1] Implementar pantalla responsiva de alta, edición, desactivación, reactivación y reenvío, incluidos estados de verificación del correo y entrega, con validación accesible en `frontend/src/app/admin/users/page.tsx` y `frontend/src/app/admin/users/users-form.tsx`, sin exponer operaciones a Coordinación.
- [ ] T027 [US1] Validar en SQL Server la persistencia, unicidad concurrente y conservación transaccional de un Super admin activo. El repositorio y contexto están en `backend/src/Hub.Repositories/Identity/UserAccountRepository.cs` y `backend/src/Hub.Repositories/Persistence/HubDbContext.cs`; las migraciones están en `base-de-datos/Migraciones/`.
- [ ] T028 [US1] Completar la integración y validación funcional de servicios de usuarios; lo dependiente de correo y su verificación está diferido.

## Fase 4: Historia 2 — Establecer, recuperar y cambiar contraseña (P1)

**Objetivo**: Establecer o recuperar la contraseña con enlaces de un uso, o cambiarla con sesión activa verificando la contraseña actual; revocar todas las sesiones tras un cambio exitoso.

**Prueba independiente**: Con cuenta activa y servicios simulados, consumir un enlace y cambiar la contraseña con sesión activa y contraseña actual válida; confirmar que todas las sesiones se cierran. Rechazar enlaces vencidos, usados, alterados o reemplazados, contraseña actual incorrecta y nueva inválida sin cambiar credencial ni sesiones en estos dos últimos casos.

### Pruebas unitarias

- [ ] T029 [P] [US2] Probar respuesta neutral y reenvío por Super admin o vía pública a cuentas nuevas y pendientes de reactivación, rechazo de envío a cuenta desactivada fuera de reactivación, correo registrado y estado operativo sin secretos al fallar el transporte en `backend/tests/Hub.UnitTests/PasswordRecovery/RecoveryRequestTests.cs`.
- [ ] T030 [P] [US2] Probar vencimiento con reloj controlado, reenvíos y consumo simultáneos, sustitución aun con error de envío, reactivación solo tras contraseña nueva y revocación en `backend/tests/Hub.UnitTests/PasswordRecovery/PasswordResetTests.cs`; probar cambio autenticado propio, contraseña actual incorrecta, nueva inválida, sesión ausente, cuenta desactivada y revocación de todas las sesiones solo al éxito en `backend/tests/Hub.UnitTests/PasswordRecovery/ChangePasswordTests.cs`.
- [ ] T031 [P] [US2] Probar formularios accesibles, mensaje neutral y errores de contraseña o enlace en `frontend/src/app/shared/forgot-password/forgot-password.test.tsx`, `frontend/src/app/reset-password/reset-password.test.tsx` y `frontend/src/app/shared/change-password/change-password.test.tsx`.

### Implementación

- [ ] T032 [US2] Definir el estado y las transiciones del enlace en `backend/src/Hub.Models/Identity/PasswordLink.cs`, conforme a `Enlace de contraseña` de [data-model.md](data-model.md), sin persistir el secreto en claro.
- [ ] T033 [US2] Implementar solicitud y emisión para cuentas activas, nuevas pendientes y pendientes de reactivación, reenvío por Super admin o vía pública con respuesta neutral, invalidación de enlace anterior aun si falla el envío y estado operativo sin destinatarios ni secretos en `backend/src/Hub.Business/PasswordRecovery/RequestPasswordRecoveryService.cs`; aplicar `Enlace de contraseña` y `Estado operativo de correo` de [data-model.md](data-model.md).
- [ ] T034 [US2] Implementar establecimiento inicial, reactivación y recuperación con validación, consumo único concurrente, cambio de estado y revocación en `backend/src/Hub.Business/PasswordRecovery/ResetPasswordService.cs`; implementar cambio autenticado solo para la cuenta de la sesión, verificación de contraseña actual, validación de nueva contraseña y revocación de todas las sesiones únicamente al éxito en `backend/src/Hub.Business/PasswordRecovery/ChangePasswordService.cs`, conforme a `Cuenta.Credencial`, `Cuenta.Estado`, `Enlace de contraseña` y `Sesión y evento de seguridad` de [data-model.md](data-model.md).
- [ ] T035 [US2] Implementar persistencia o proveedor mantenido de enlaces y consumo atómico en `backend/src/Hub.Repositories/Identity/PasswordLinkRepository.cs`, con cambios aprobados del esquema en `backend/src/Hub.Repositories/Migrations/`, conforme a `Enlace de contraseña` de [data-model.md](data-model.md); coordinar con T027; requiere T003 y, para llaves cuando aplique, T004.
- [ ] T036 [US2] Implementar endpoints de solicitud y consumo en `backend/src/Hub.Api/Controllers/PasswordRecoveryController.cs`, y cambio autenticado de contraseña propia en `backend/src/Hub.Api/Controllers/PasswordChangeController.cs`; aplicar validación de cuenta activa, HTTPS, CSRF cuando corresponda y sin agregar límites de solicitudes.
- [ ] T037 [US2] Implementar solicitud de recuperación responsiva y accesible y respuesta neutral en `frontend/src/app/shared/forgot-password/page.tsx` y `frontend/src/app/shared/forgot-password/forgot-password-form.tsx`.
- [ ] T038 [US2] Implementar establecimiento de contraseña en `frontend/src/app/reset-password/page.tsx` y `frontend/src/app/reset-password/reset-password-form.tsx`, y cambio autenticado en `frontend/src/app/shared/change-password/page.tsx` y `frontend/src/app/shared/change-password/change-password-form.tsx`; presentar la política, manejar el cierre de sesión y evitar filtraciones de secretos; ambas interfaces serán responsivas y accesibles.
- [ ] T039 [US2] Integrar servicios de recuperación y revocación en `backend/src/Hub.Api/Program.cs` después de T028 y T033–T036; coordinar el archivo compartido y mantener las condiciones de T003/T004.

## Fase 5: Historia 3 — Configurar correo y vigencia por ambiente (P1)

**Objetivo**: Super admin administra remitente, servicio, credenciales y vigencia en horas, con secretos cifrados y aislamiento entre pruebas y producción.

**Prueba independiente**: Con repositorio y cifrador simulados, guardar y consultar parámetros sintéticos, confirmar 24 horas por defecto, aislamiento de ambientes, rechazo de acceso no autorizado y que la credencial no se devuelve.

### Pruebas unitarias

- [ ] T040 [P] [US3] Probar 24 horas por defecto, valores positivos, aislamiento por ambiente, consulta del estado operativo y rechazo a perfiles sin autorización en `backend/tests/Hub.UnitTests/Settings/GeneralSettingsTests.cs`.
- [ ] T041 [P] [US3] Probar cifrado antes de persistir, ausencia del secreto y destinatarios en respuestas y registros, y estado operativo con resultado y fecha ante falta de configuración o errores de envío en `backend/tests/Hub.UnitTests/Settings/EmailSecretsTests.cs`.
- [ ] T042 [P] [US3] Probar formulario accesible, campo de credencial sin revelar el valor guardado y estado operativo de correo sin destinatarios ni secretos en `frontend/src/app/general-settings/general-settings.test.tsx`.

### Implementación

- [ ] T043 [US3] Definir parámetros y estado de configuración en `backend/src/Hub.Models/Settings/GeneralSettings.cs`, aplicando [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Vigencia del enlace`.
- [ ] T044 [US3] Implementar lectura y actualización autorizadas, preservación o reemplazo explícito de credenciales y consulta del resultado y fecha del estado operativo del correo sin destinatarios ni secretos en `backend/src/Hub.Business/Settings/GeneralSettingsService.cs`; aplicar [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales`, `Parámetros generales por ambiente.Vigencia del enlace` y `Estado operativo de correo`.
- [ ] T045 [US3] Definir interfaz de cifrado y acceso a parámetros en `backend/src/Hub.Business/Settings/ISecretProtector.cs` y `backend/src/Hub.Business/Settings/IGeneralSettingsRepository.cs`; aplicar `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Ambiente` de [data-model.md](data-model.md).
- [ ] T046 [US3] Implementar el cifrado mantenido y la custodia aprobada en `backend/src/Hub.Repositories/Settings/SecretProtector.cs`, conforme a `Parámetros generales por ambiente.Credenciales` de [data-model.md](data-model.md); bloqueada hasta T004 y sin integrar un gestor corporativo.
- [ ] T047 [US3] Implementar persistencia de parámetros, credenciales cifradas y estado operativo por ambiente en `backend/src/Hub.Repositories/Settings/GeneralSettingsRepository.cs` y cambios aprobados del esquema en `backend/src/Hub.Repositories/Migrations/`, aplicando [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales`, `Parámetros generales por ambiente.Vigencia del enlace` y `Estado operativo de correo`; coordinar con T027 y T035; bloqueada hasta T003 y T046.
- [ ] T048 [US3] Implementar el adaptador de correo configurado por ambiente y errores sin secretos en `backend/src/Hub.Repositories/Settings/ConfiguredEmailSender.cs`; bloqueado hasta T005 y T046–T047.
- [ ] T049 [US3] Implementar endpoints autorizados de lectura y modificación, incluida consulta de estado operativo por ambiente sin destinatarios ni secretos, en `backend/src/Hub.Api/Controllers/GeneralSettingsController.cs`, conforme al contrato acordado en T007.
- [ ] T050 [US3] Implementar pantalla responsiva y accesible de parámetros, vigencia en horas, estado operativo de correo y escritura de credenciales sin exponer su valor previo en `frontend/src/app/general-settings/page.tsx` y `frontend/src/app/general-settings/general-settings-form.tsx`.
- [ ] T051 [US3] Integrar configuración, cifrado y transporte en `backend/src/Hub.Api/Program.cs` después de T039 y T044–T049; no activar correo real hasta completar T003–T005 y validar conectividad del ambiente.

## Fase 6: Acabado y verificaciones

- [ ] T052 Actualizar `docs/architecture/authentication.md` con el ciclo de enlaces, sesiones, cuentas desactivadas, comportamiento sin límite de solicitudes, riesgos y decisiones de T002–T007; no incluir secretos.
- [ ] T053 Actualizar `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md` con configuración por ambiente, reemplazo de credenciales, operación y recuperación de llaves acordadas en T004, usando solo datos sintéticos.
- [ ] T054 Ejecutar las pruebas unitarias del backend mediante `backend/Hub.sln` y registrar resultados y bloqueos en `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md`.
- [ ] T055 Ejecutar pruebas unitarias, lint y build del frontend mediante `frontend/package.json` y registrar resultados en `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md`.
- [ ] T056 Revisar OpenAPI, autorización, mensajes neutrales y ausencia de secretos en `backend/src/Hub.Api/Program.cs` y `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`; documentar en el contrato lo pendiente de validación funcional.
- [ ] T057 Validar manualmente las rutas de `frontend/src/app/shared/login/page.tsx`, `frontend/src/app/admin/users/page.tsx`, `frontend/src/app/shared/forgot-password/page.tsx`, `frontend/src/app/reset-password/page.tsx`, `frontend/src/app/shared/change-password/page.tsx` y `frontend/src/app/general-settings/page.tsx` en móvil, tableta y escritorio, con zoom representativo, teclado, foco visible, etiquetas y contraste; registrar resultados en `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md`.
- [X] T058 Resolver con responsable y TI AUTH-01-P06: verificación del nuevo correo y tratamiento de sesiones y enlaces vigentes; registrar la decisión en `specs/E03-acceso-y-estudiantes/AUTH-01/spec.md` y `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`.
- [X] T059 Resolver con el responsable AUTH-01-P07: si se permite cambiar el perfil de la última cuenta Super admin activa y cómo se conserva la administración; registrar la decisión en `specs/E03-acceso-y-estudiantes/AUTH-01/spec.md` y `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`.
- [X] T060 Registrar SQL Server, carpeta `base-de-datos/`, unicidad de correo entre cuentas activas y pendientes, y reutilización al desactivar en la constitución y el modelo de la feature.
- [X] T061 Implementar alta y reactivación provisional con contraseña temporal y cambio obligatorio, con pruebas unitarias y sin envío de correo.
- [X] T062 Incorporar el script de migración SQL Server y el script controlado por TI para el primer Super admin en `base-de-datos/`.
- [X] T063 Implementar la vista de recuperación deshabilitada con datos de ejemplo y pruebas de interfaz; la recuperación real permanece diferida.
- [ ] T064 Validar esquema, unicidad y concurrencia en una instancia SQL Server de pruebas; validar inicio de sesión, revocación y operación desde frontend con HTTPS y configuración real de pruebas.
- [ ] T065 Revisar con TI los riesgos de la llave ofuscada, la custodia de las claves de cookies y la operación de correo antes de activar secretos o efectos reales.

## Dependencias y orden

- T001–T007 preparan decisiones y acuerdos. T003–T006 no impiden escribir pruebas ni lógica independiente con dobles, pero bloquean los adaptadores y comportamientos que indican. T058 y T059 están resueltas por el responsable.
- T008–T015 preparan el núcleo compartido; T016–T018 dependen del acuerdo T007. T019 depende de la aprobación T002. Escribir las pruebas de cada comportamiento antes de su implementación y comprobar que fallan por la razón esperada.
- US1 utiliza el contrato de emisión de enlaces de T013; la entrega funcional real del enlace inicial requiere US2 y el transporte de US3. Se puede comprobar US1 independientemente con un emisor simulado.
- US2 utiliza los parámetros de vigencia y correo de US3; se puede comprobar independientemente con valores y transporte simulados. La emisión real requiere T003–T005 y T046–T048.
- US3 usa autenticación y autorización de T016; se puede comprobar de forma aislada con repositorio y cifrador simulados. El almacenamiento real requiere T003 y T004.
- T016, T028, T039 y T051 modifican `backend/src/Hub.Api/Program.cs`: ejecutarlos en ese orden y coordinar el archivo. T052–T057 siguen a las implementaciones correspondientes; T006 bloquea la política productiva de limpieza.

## Oportunidades de trabajo paralelo

- **US1**: T020, T021 y T022 usan archivos distintos; tras definir T007 y contratos compartidos, T023/T024 y el trabajo de interfaz T026 pueden avanzar por separado.
- **US2**: T029, T030 y T031 pueden prepararse en paralelo; T037 y T038 trabajan rutas distintas después de acordar T007.
- **US3**: T040, T041 y T042 usan archivos distintos; T050 puede avanzar con respuestas simuladas mientras se resuelve T004 para T046.

Las implementaciones que comparten interfaces, DTOs, contratos o configuración requieren coordinación previa; la marca `[P]` no autoriza editar simultáneamente los mismos archivos.

## Estrategia de entrega

1. Acordar T007 y crear fundamentos con pruebas unitarias y dobles sintéticos.
2. Demostrar US1 de forma aislada con emisor simulado y verificar autorización y desactivación.
3. Incorporar US2 y US3; el MVP funcional para personas reales requiere las tres historias, un Super admin inicial aprobado, persistencia aprobada y envío configurado y validado.
4. Resolver T002–T006 según el efecto que desbloquean, validar `quickstart.md` y documentar los resultados. No interpretar esta lista como autorización de despliegue o uso de secretos reales.
