# Tareas: Administrar usuarios y recuperar contraseña

**Entrada**: [spec.md](spec.md), [plan.md](plan.md), [data-model.md](data-model.md), [contrato](contracts/usuarios-y-recuperacion.md), [research.md](research.md) y [quickstart.md](quickstart.md).

**Organización**: Tres historias P1; las pruebas unitarias son obligatorias por la constitución. No se seleccionan herramientas de integración o extremo a extremo.

**Formato**: `- [ ] TNNN [P?] [USn?] acción y ruta`. `[P]` indica trabajo en archivos distintos sin dependencia entre sí, una vez cumplidos los prerrequisitos indicados.

**Rutas**: `backend/src/Hub.Api/`, `Hub.Business/`, `Hub.Models/`, `Hub.Repositories/`, `backend/tests/Hub.UnitTests/` y `frontend/src/app/`. No crear `Hub.Infrastructure` ni `frontend/src/features`.

## Fase 1: Preparación y decisiones

**Objetivo**: Usar los proyectos existentes y convertir las decisiones pendientes en condiciones verificables de implementación.

- [ ] T001 Revisar `frontend/AGENTS.md` y la documentación instalada de Next.js relevante para formularios, rutas y seguridad en `frontend/node_modules/next/dist/docs/`; registrar las restricciones aplicables en `specs/E03-acceso-y-estudiantes/AUTH-01/plan.md`.
- [ ] T002 Precisar con el responsable el aprovisionamiento seguro de la primera cuenta Super admin y documentar quién lo ejecuta y cómo se evita una vía pública en `specs/E03-acceso-y-estudiantes/AUTH-01/plan.md`; hasta su aprobación no habilitar el arranque real.
- [ ] T003 Precisar con TI proveedor de EF Core, modelo físico, comparación de correo sin distinción de mayúsculas, restricción única concurrente y migraciones en `specs/E03-acceso-y-estudiantes/AUTH-01/data-model.md`; hasta la aprobación no crear DbContext, conexión ni migraciones.
- [ ] T004 Precisar con TI custodia de llaves fuera de la BD de secretos y del código, permisos, respaldo, rotación y recuperación en `specs/E03-acceso-y-estudiantes/AUTH-01/plan.md`; hasta aprobación no habilitar secretos reales ni despliegue de su cifrado.
- [ ] T005 Precisar con el responsable qué servicios o protocolos de correo admitirá la configuración y documentar campos y validación en `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`; hasta definirlo no seleccionar un proveedor concreto.
- [ ] T006 Precisar con responsables P-12: retención y limpieza de eventos y otros datos, conservando usuarios desactivados, y registrar el resultado en `specs/E03-acceso-y-estudiantes/AUTH-01/data-model.md`; bloquear únicamente la política productiva de limpieza.
- [ ] T007 Acordar el mecanismo mantenido de identidad y sesiones propias, el flujo de autenticación, la consulta mínima de cuentas para seleccionar una desactivación, contratos HTTP, manejo de errores y CSRF aplicable; actualizar `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md` antes de implementar los contratos compartidos.

## Fase 2: Fundamentos compartidos

**Objetivo**: Preparar los límites de identidad, sesión, correo y eventos que comparten las historias. Las decisiones T002–T006 bloquean solo el trabajo y la activación indicados; los casos de uso y componentes pueden desarrollarse con dependencias simuladas.

### Pruebas unitarias

- [ ] T008 [P] Crear pruebas de autenticación, autorización por perfil, cuenta desactivada y revocación de sesiones en `backend/tests/Hub.UnitTests/Identity/SessionAuthorizationTests.cs` y de inicio/cierre y errores de sesión en `frontend/src/app/login/login-form.test.tsx`.
- [ ] T009 [P] Crear pruebas de validación de contraseña, longitudes, clases de caracteres y registro sin datos sensibles en `backend/tests/Hub.UnitTests/Identity/PasswordPolicyTests.cs`.
- [ ] T010 [P] Crear pruebas para respuestas de errores y redacción de secretos, tokens y enlaces en `backend/tests/Hub.UnitTests/Identity/SecurityEventTests.cs`.

### Implementación

- [ ] T011 Definir cuenta y perfil en `backend/src/Hub.Models/Identity/UserAccount.cs` y `backend/src/Hub.Models/Identity/UserRole.cs`, aplicando [data-model.md](data-model.md): `Cuenta.Identificador`, `Cuenta.Correo`, `Cuenta.Perfil`, `Cuenta.Estado`, `Cuenta.Credencial` y `Cuenta.Creación y actor`.
- [ ] T012 Definir contratos asíncronos de cuentas, unidad de trabajo y resultados en `backend/src/Hub.Business/Identity/IUserAccountRepository.cs` y `backend/src/Hub.Business/Identity/IdentityResult.cs`, usando `Cuenta.Correo` y `Cuenta.Perfil` de [data-model.md](data-model.md).
- [ ] T013 Definir los contratos de generación y consumo de enlaces, reloj, correo y revocación en `backend/src/Hub.Business/Identity/IPasswordLinkService.cs`, `backend/src/Hub.Business/Identity/IClock.cs`, `backend/src/Hub.Business/Identity/IEmailSender.cs` y `backend/src/Hub.Business/Identity/ISessionRevoker.cs`, conforme a `Enlace de contraseña` y `Sesión y evento de seguridad` de [data-model.md](data-model.md).
- [ ] T014 Implementar validación de contraseña y uso de un componente mantenido de hash adaptativo en `backend/src/Hub.Business/Identity/PasswordPolicy.cs` y `backend/src/Hub.Business/Identity/IPasswordCredentialService.cs`, según FR-010 y `Cuenta.Credencial` de [data-model.md](data-model.md).
- [ ] T015 Implementar registro de eventos por abstracción sin secretos en `backend/src/Hub.Business/Identity/ISecurityEventSink.cs` y `backend/src/Hub.Models/Identity/SecurityEvent.cs`, según `Sesión y evento de seguridad` de [data-model.md](data-model.md); dejar retención sujeta a T006.
- [ ] T016 Implementar autenticación y autorización de servidor, expiración y revocación de sesiones, verificación de cuenta activa y ausencia de registro público en `backend/src/Hub.Api/Program.cs` y `backend/src/Hub.Api/Controllers/SessionController.cs`, después de T007; no aplicar límites de solicitudes por decisión vigente.
- [ ] T017 Implementar pantalla y acciones de inicio y cierre de sesión en `frontend/src/app/login/page.tsx` y `frontend/src/app/login/login-form.tsx`, usando el contrato acordado en T007 y sin guardar contraseñas en registros o almacenamiento persistente del navegador.
- [ ] T018 Implementar cliente HTTP propio del frontend y manejo de sesiones y errores coherente con T007 en `frontend/src/app/login/session-client.ts`; aplicar CSRF cuando corresponda.
- [ ] T019 Documentar la solución de arranque inicial y sus pruebas con credenciales sintéticas en `docs/architecture/authentication.md`, únicamente después de la aprobación de T002; no incluir secretos ni una ruta pública de creación.

## Fase 3: Historia 1 — Crear y desactivar usuarios (P1)

**Objetivo**: Super admin crea cuentas con un perfil, envía el enlace inicial y desactiva cuentas conservando su historial.

**Prueba independiente**: Con cuenta Super admin y adaptadores sintéticos, crear un usuario, comprobar el destino del enlace y rechazar duplicados por capitalización; desactivarlo y verificar que no mantiene acceso. Las llamadas de Coordinación deben denegarse.

### Pruebas unitarias

- [ ] T020 [P] [US1] Probar alta con dos perfiles válidos, consulta autorizada de cuentas, dominios distintos, duplicados por capitalización, error de entrega y concurrencia de altas en `backend/tests/Hub.UnitTests/Users/CreateUserTests.cs`.
- [ ] T021 [P] [US1] Probar desactivación sin eliminación, revocación de sesiones y enlaces y denegación a roles no autorizados en `backend/tests/Hub.UnitTests/Users/DeactivateUserTests.cs`.
- [ ] T022 [P] [US1] Probar formulario y mensajes accesibles de alta y desactivación en `frontend/src/app/users/users-page.test.tsx`.

### Implementación

- [ ] T023 [US1] Implementar alta, comprobación de unicidad, emisión de enlace inicial al correo registrado y estado seguro cuando falle el envío en `backend/src/Hub.Business/Users/CreateUserService.cs`, conforme a `Cuenta.Correo`, `Cuenta.Perfil` y `Cuenta.Creación y actor` de [data-model.md](data-model.md); depende de T011–T015 y del contrato de enlaces.
- [ ] T024 [US1] Implementar desactivación y revocación de sesiones y enlaces sin borrar cuenta ni historial en `backend/src/Hub.Business/Users/DeactivateUserService.cs`, conforme a `Cuenta.Estado` y `Sesión y evento de seguridad` de [data-model.md](data-model.md).
- [ ] T025 [US1] Implementar consulta mínima de cuentas para administración y los endpoints autorizados de alta y desactivación con respuestas seguras en `backend/src/Hub.Api/Controllers/UsersController.cs`, siguiendo T007 y `contracts/usuarios-y-recuperacion.md`.
- [ ] T026 [US1] Implementar pantalla de alta y desactivación, estados de entrega y validación accesible en `frontend/src/app/users/page.tsx` y `frontend/src/app/users/users-form.tsx`, sin exponer operaciones a Coordinación.
- [ ] T027 [US1] Implementar la persistencia aprobada de cuentas y unicidad concurrente en `backend/src/Hub.Repositories/Identity/UserAccountRepository.cs`, el contexto en `backend/src/Hub.Repositories/Persistence/HubDbContext.cs` y migraciones en `backend/src/Hub.Repositories/Migrations/`, aplicando `Cuenta.Identificador`, `Cuenta.Correo`, `Cuenta.Perfil`, `Cuenta.Estado`, `Cuenta.Credencial` y `Cuenta.Creación y actor` de [data-model.md](data-model.md); bloqueada hasta T003.
- [ ] T028 [US1] Integrar el repositorio y servicios de usuarios mediante `backend/src/Hub.Api/Program.cs` después de T016, T023–T025 y T027; preservar el bloqueo de persistencia de T003.

## Fase 4: Historia 2 — Establecer y recuperar contraseña (P1)

**Objetivo**: Establecer la primera contraseña o recuperarla con enlaces de un uso, respuesta neutral e invalidación de sesiones.

**Prueba independiente**: Con cuenta activa y servicios simulados, emitir y consumir un enlace; rechazar vencidos, usados, alterados o reemplazados y comprobar que un cambio cierra sesiones. Comparar respuestas para correos existentes e inexistentes.

### Pruebas unitarias

- [ ] T029 [P] [US2] Probar confirmación neutral para cuentas existentes e inexistentes, cuenta desactivada, envío al correo registrado y fallo del transporte en `backend/tests/Hub.UnitTests/PasswordRecovery/RecoveryRequestTests.cs`.
- [ ] T030 [P] [US2] Probar vencimiento con reloj controlado, reemplazo de enlace anterior incluso si falla el envío, consumo simultáneo, política de contraseña y revocación de sesiones en `backend/tests/Hub.UnitTests/PasswordRecovery/PasswordResetTests.cs`.
- [ ] T031 [P] [US2] Probar formularios accesibles, mensaje neutral y errores de contraseña o enlace en `frontend/src/app/forgot-password/forgot-password.test.tsx` y `frontend/src/app/reset-password/reset-password.test.tsx`.

### Implementación

- [ ] T032 [US2] Definir el estado y las transiciones del enlace en `backend/src/Hub.Models/Identity/PasswordLink.cs`, conforme a `Enlace de contraseña` de [data-model.md](data-model.md), sin persistir el secreto en claro.
- [ ] T033 [US2] Implementar solicitud y emisión para cuentas activas, respuesta neutral, invalidación de enlace anterior, error de entrega seguro y correo al destinatario registrado en `backend/src/Hub.Business/PasswordRecovery/RequestPasswordRecoveryService.cs`; aplicar `Enlace de contraseña` de [data-model.md](data-model.md).
- [ ] T034 [US2] Implementar cambio y establecimiento de contraseña con validación, consumo único aun concurrente y revocación de sesiones en `backend/src/Hub.Business/PasswordRecovery/ResetPasswordService.cs`, conforme a `Cuenta.Credencial`, `Enlace de contraseña` y `Sesión y evento de seguridad` de [data-model.md](data-model.md).
- [ ] T035 [US2] Implementar persistencia o proveedor mantenido de enlaces y consumo atómico en `backend/src/Hub.Repositories/Identity/PasswordLinkRepository.cs`, con cambios aprobados del esquema en `backend/src/Hub.Repositories/Migrations/`, conforme a `Enlace de contraseña` de [data-model.md](data-model.md); coordinar con T027; requiere T003 y, para llaves cuando aplique, T004.
- [ ] T036 [US2] Implementar endpoints de solicitud y consumo en `backend/src/Hub.Api/Controllers/PasswordRecoveryController.cs`, con respuestas neutrales, HTTPS y sin agregar límites de solicitudes.
- [ ] T037 [US2] Implementar solicitud de recuperación accesible y respuesta neutral en `frontend/src/app/forgot-password/page.tsx` y `frontend/src/app/forgot-password/forgot-password-form.tsx`.
- [ ] T038 [US2] Implementar establecimiento de contraseña, presentación de política y tratamiento seguro de enlace en `frontend/src/app/reset-password/page.tsx` y `frontend/src/app/reset-password/reset-password-form.tsx`; evitar filtraciones por referer y registros.
- [ ] T039 [US2] Integrar servicios de recuperación y revocación en `backend/src/Hub.Api/Program.cs` después de T028 y T033–T036; coordinar el archivo compartido y mantener las condiciones de T003/T004.

## Fase 5: Historia 3 — Configurar correo y vigencia por ambiente (P1)

**Objetivo**: Super admin administra remitente, servicio, credenciales y vigencia en horas, con secretos cifrados y aislamiento entre pruebas y producción.

**Prueba independiente**: Con repositorio y cifrador simulados, guardar y consultar parámetros sintéticos, confirmar 24 horas por defecto, aislamiento de ambientes, rechazo de acceso no autorizado y que la credencial no se devuelve.

### Pruebas unitarias

- [ ] T040 [P] [US3] Probar 24 horas por defecto, valores positivos, aislamiento por ambiente y permisos en `backend/tests/Hub.UnitTests/Settings/GeneralSettingsTests.cs`.
- [ ] T041 [P] [US3] Probar cifrado antes de persistir, ausencia del secreto en respuestas y registros y errores de configuración en `backend/tests/Hub.UnitTests/Settings/EmailSecretsTests.cs`.
- [ ] T042 [P] [US3] Probar formulario accesible, campo de credencial sin revelar el valor guardado y estados de validación en `frontend/src/app/general-settings/general-settings.test.tsx`.

### Implementación

- [ ] T043 [US3] Definir parámetros y estado de configuración en `backend/src/Hub.Models/Settings/GeneralSettings.cs`, aplicando [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Vigencia del enlace`.
- [ ] T044 [US3] Implementar lectura y actualización autorizadas, preservación o reemplazo explícito de credenciales y respuestas sin secretos en `backend/src/Hub.Business/Settings/GeneralSettingsService.cs`; aplicar [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Vigencia del enlace`.
- [ ] T045 [US3] Definir interfaz de cifrado y acceso a parámetros en `backend/src/Hub.Business/Settings/ISecretProtector.cs` y `backend/src/Hub.Business/Settings/IGeneralSettingsRepository.cs`; aplicar `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Ambiente` de [data-model.md](data-model.md).
- [ ] T046 [US3] Implementar el cifrado mantenido y la custodia aprobada en `backend/src/Hub.Repositories/Settings/SecretProtector.cs`, conforme a `Parámetros generales por ambiente.Credenciales` de [data-model.md](data-model.md); bloqueada hasta T004 y sin integrar un gestor corporativo.
- [ ] T047 [US3] Implementar persistencia de parámetros y credenciales cifradas en `backend/src/Hub.Repositories/Settings/GeneralSettingsRepository.cs` y cambios aprobados del esquema en `backend/src/Hub.Repositories/Migrations/`, aplicando [data-model.md](data-model.md): `Parámetros generales por ambiente.Ambiente`, `Parámetros generales por ambiente.Remitente y servicio`, `Parámetros generales por ambiente.Credenciales` y `Parámetros generales por ambiente.Vigencia del enlace`; coordinar con T027 y T035; bloqueada hasta T003 y T046.
- [ ] T048 [US3] Implementar el adaptador de correo configurado por ambiente y errores sin secretos en `backend/src/Hub.Repositories/Settings/ConfiguredEmailSender.cs`; bloqueado hasta T005 y T046–T047.
- [ ] T049 [US3] Implementar endpoints autorizados de lectura y modificación sin devolver credenciales en `backend/src/Hub.Api/Controllers/GeneralSettingsController.cs`, conforme al contrato acordado en T007.
- [ ] T050 [US3] Implementar pantalla de parámetros, vigencia en horas y escritura de credenciales sin exponer su valor previo en `frontend/src/app/general-settings/page.tsx` y `frontend/src/app/general-settings/general-settings-form.tsx`.
- [ ] T051 [US3] Integrar configuración, cifrado y transporte en `backend/src/Hub.Api/Program.cs` después de T039 y T044–T049; no activar correo real hasta completar T003–T005 y validar conectividad del ambiente.

## Fase 6: Acabado y verificaciones

- [ ] T052 Actualizar `docs/architecture/authentication.md` con el ciclo de enlaces, sesiones, cuentas desactivadas, comportamiento sin límite de solicitudes, riesgos y decisiones de T002–T007; no incluir secretos.
- [ ] T053 Actualizar `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md` con configuración por ambiente, reemplazo de credenciales, operación y recuperación de llaves acordadas en T004, usando solo datos sintéticos.
- [ ] T054 Ejecutar las pruebas unitarias del backend mediante `backend/Hub.sln` y registrar resultados y bloqueos en `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md`.
- [ ] T055 Ejecutar pruebas unitarias, lint y build del frontend mediante `frontend/package.json` y registrar resultados en `specs/E03-acceso-y-estudiantes/AUTH-01/quickstart.md`.
- [ ] T056 Revisar OpenAPI, autorización, mensajes neutrales y ausencia de secretos en `backend/src/Hub.Api/Program.cs` y `specs/E03-acceso-y-estudiantes/AUTH-01/contracts/usuarios-y-recuperacion.md`; documentar en el contrato lo pendiente de validación funcional.

## Dependencias y orden

- T001–T007 preparan decisiones y acuerdos. T003–T006 no impiden escribir pruebas o implementar lógica aislada con dobles; bloquean los adaptadores y activaciones que indican.
- T008–T015 preparan el núcleo compartido; T016–T018 dependen del acuerdo T007. T019 depende de la aprobación T002. Escribir las pruebas de cada comportamiento antes de su implementación y comprobar que fallan por la razón esperada.
- US1 utiliza el contrato de emisión de enlaces de T013; la entrega funcional real del enlace inicial requiere US2 y el transporte de US3. Se puede comprobar US1 independientemente con un emisor simulado.
- US2 utiliza los parámetros de vigencia y correo de US3; se puede comprobar independientemente con valores y transporte simulados. La emisión real requiere T003–T005 y T046–T048.
- US3 usa autenticación y autorización de T016; se puede comprobar de forma aislada con repositorio y cifrador simulados. El almacenamiento real requiere T003 y T004.
- T028, T039 y T051 modifican `backend/src/Hub.Api/Program.cs`: ejecutarlos en ese orden y coordinar el archivo. T052–T056 siguen a las implementaciones correspondientes; T006 bloquea la política productiva de limpieza, no los demás entregables.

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
