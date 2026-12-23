---
description: "Tareas de implementación de AUTH-02"
---

# Tareas: Aplicar permisos de lectura y edición por perfil

**Entrada**: Documentos de diseño en `specs/E03-acceso-y-estudiantes/AUTH-02/`.

**Prerequisitos**: `plan.md`, `spec.md`, `research.md`, `data-model.md` y `contracts/autorizacion.md`.

**Pruebas unitarias**: requeridas por la constitución para los métodos fuente y comportamientos relevantes, incluidos errores y límites. Estas tareas crean pruebas; no se ejecutan como parte de la generación de tareas. No agregar pruebas de integración o extremo a extremo mientras su estrategia siga pendiente.

**Integración aprobada con HUB-01**: el branch ya contiene la identidad de estudiantes y las rutas `GET /api/v1/students` y `GET /api/v1/students/{id}/profile`. AUTH-02 debe aplicar su evaluador a estas lecturas antes de consultar estado/perfil en HubSpot y probar el acceso directo para Coordinación y Super admin activos. Ambos perfiles pueden leer cualquier estudiante; esto no concede edición. HUB-01 no persiste el `APP_USER.Id` propietario en `STUDENT`, así que las decisiones de edición por cartera se prueban con contextos sintéticos hasta que el feature propietario del mapeo entregue ese ID. AUTH-02 no modifica la sincronización HUB-01, no deduce propiedad desde perfil/correo CRM, no añade mutaciones de estudiante/negocio ni implementa AUTH-03.

## Formato

`- [ ] [ID] [P?] [US?] Descripción con ruta exacta`

- `[P]` indica que la tarea puede avanzar en paralelo sin modificar archivos compartidos con otra tarea activa.
- `[US#]` identifica la historia del `spec.md`.
- Cada tarea incluye ruta de archivo o carpeta de salida.

## Fase 1: Preparación

**Propósito**: confirmar la estructura existente.

Los cuatro proyectos backend, la app frontend y los proyectos de prueba ya existen. No se crean proyectos ni soluciones nuevas; las pruebas de persistencia usan `Microsoft.EntityFrameworkCore.InMemory`.

## Fase 2: Base de persistencia y auditoría

**Propósito**: preparar la cuenta, los eventos y la persistencia que consumen las historias.

- [X] T001 Escribir primero pruebas del valor inicial de `Cuenta de usuario.CanEditAcrossPortfolios` y de `Evento de seguridad.Id`, `Evento de seguridad.ActorAccountId`, `Evento de seguridad.Action`, `Evento de seguridad.Outcome`, `Evento de seguridad.OccurredAtUtc`, `Evento de seguridad.TargetType`, `Evento de seguridad.TargetId`, `Evento de seguridad.AuthorizationBasis` y `Evento de seguridad.Reason` en `backend/tests/Hub.UnitTests/Identity/UserAccountTests.cs`, `backend/tests/Hub.UnitTests/Identity/SecurityEventTests.cs`, `backend/tests/Hub.UnitTests/Identity/SecurityEventRepositoryTests.cs` y `backend/tests/Hub.UnitTests/Identity/SecurityEventSinkTests.cs`. Cubrir actor opcional cuando no se identifica, tipo de objetivo obligatorio, ID de objetivo obligatorio para registros (opcional para colección denegada), base obligatoria en decisiones, persistencia durable y fallo de auditoría sin confirmar la mutación. Solo las lecturas denegadas generan evento; las permitidas no. No incluir contenido secreto, según `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T002 [P] Agregar `CanEditAcrossPortfolios` con valor inicial `false` a `Cuenta de usuario.CanEditAcrossPortfolios` en `backend/src/Hub.Models/Identity/UserAccount.cs`, según `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T003 [P] Extender `Evento de seguridad.Id`, `Evento de seguridad.ActorAccountId`, `Evento de seguridad.Action`, `Evento de seguridad.Outcome`, `Evento de seguridad.OccurredAtUtc`, `Evento de seguridad.TargetType`, `Evento de seguridad.TargetId`, `Evento de seguridad.AuthorizationBasis` y `Evento de seguridad.Reason` según `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`, incluyendo la acción de lectura denegada, en `backend/src/Hub.Models/Identity/SecurityEvent.cs` y `backend/src/Hub.Models/Enums/SecurityEventAction.cs`.
- [X] T004 Configurar la persistencia de `Cuenta de usuario.CanEditAcrossPortfolios` y `Evento de seguridad.Id`, `Evento de seguridad.ActorAccountId`, `Evento de seguridad.Action`, `Evento de seguridad.Outcome`, `Evento de seguridad.OccurredAtUtc`, `Evento de seguridad.TargetType`, `Evento de seguridad.TargetId`, `Evento de seguridad.AuthorizationBasis` y `Evento de seguridad.Reason` en `backend/src/Hub.Repositories/Persistence/HubDbContext.cs`.
- [X] T005 Crear el contrato `ISecurityEventRepository` en `backend/src/Hub.Business/Identity/ISecurityEventRepository.cs` y su implementación SQL Server en `backend/src/Hub.Repositories/Identity/SecurityEventRepository.cs` para guardar eventos sin purga automática.
- [X] T006 Hacer asíncrono y durable el sink en `backend/src/Hub.Business/Identity/ISecurityEventSink.cs` y `backend/src/Hub.Api/Observability/SecurityEventSink.cs`; registrarlo en `backend/src/Hub.Api/Program.cs` y adaptar los emisores existentes en `backend/src/Hub.Business/Identity/LoginService.cs`, `backend/src/Hub.Business/Users/CreateTemporaryUserService.cs`, `backend/src/Hub.Business/Users/CreateUserService.cs`, `backend/src/Hub.Business/Users/EditUserRoleService.cs`, `backend/src/Hub.Business/Users/DeactivateUserService.cs`, `backend/src/Hub.Business/Users/ReactivateTemporaryUserService.cs`, `backend/src/Hub.Business/Users/ReactivateUserService.cs` y `backend/src/Hub.Business/PasswordRecovery/ChangePasswordService.cs` para esperar la escritura y no confirmar mutaciones sin su evento.
- [X] T007 Generar la siguiente migración EF en `base-de-datos/Migraciones/` y el script idempotente `base-de-datos/005-auth-02-permisos-y-eventos.sql` para `Cuenta de usuario.CanEditAcrossPortfolios` y los campos definidos de `Evento de seguridad`; verificar que ambos representan el mismo cambio y que las cuentas existentes reciben `CanEditAcrossPortfolios=false`.
- [X] T008 [P] Adaptar las pruebas existentes a la escritura asíncrona en `backend/tests/Hub.UnitTests/Identity/LoginTests.cs`, `backend/tests/Hub.UnitTests/Users/CreateTemporaryUserTests.cs`, `backend/tests/Hub.UnitTests/Users/CreateUserTests.cs`, `backend/tests/Hub.UnitTests/Users/EditUserRoleTests.cs`, `backend/tests/Hub.UnitTests/Users/DeactivateUserTests.cs`, `backend/tests/Hub.UnitTests/Users/ReactivateTemporaryUserTests.cs`, `backend/tests/Hub.UnitTests/Users/ReactivateUserTests.cs` y `backend/tests/Hub.UnitTests/PasswordRecovery/ChangePasswordTests.cs`.

**Punto de control**: el esquema conserva el permiso individual y los eventos; las mutaciones auditadas pueden confirmar su evento dentro de la misma unidad transaccional.

## Fase 3: Historia 1 — Consultar y editar negocios autorizados (P1)

**Objetivo**: implementar el evaluador reutilizable para lectura y edición por negocio, integrarlo a la lista/ficha de HUB-01 en modo lectura y probar la matriz de edición con contextos sintéticos.

**Prueba independiente**: Coordinación y Super admin activos pueden consultar lista y ficha de HUB-01; la autorización sucede antes de las lecturas de estado/perfil CRM y una lectura permitida no genera evento. En contextos sintéticos, la edición propia requiere que `BUSINESS` contenga el mismo `APP_USER.Id` del actor activo; una cobertura vigente autoriza en ambos extremos locales incluso si la cuenta propietaria está inactiva; un ID propietario ausente/no resuelto no concede permiso propio ni cobertura; una lectura denegada se registra; un negocio histórico no admite edición.

- [X] T009 [US1] Escribir pruebas unitarias para lectura global, edición cuando coincide `APP_USER.Id`, cobertura vigente con propietario inactivo, fecha local inclusiva, propietario local ausente/no resuelto, base de autorización, denegación histórica y auditoría de lectura denegada/sin evento de lectura permitida en `backend/tests/Hub.UnitTests/Authorization/CoordinationBusinessAuthorizationTests.cs`. Extender `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs` y `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs` para verificar que lista/ficha de HUB-01 autorizan por actor de servidor antes de leer HubSpot, que ambos roles activos leen estudiantes de cualquier coordinación y que una denegación no consulta el perfil. Cubrir `Contexto de autorización por operación.Actor`, `Contexto de autorización por operación.Acción protegida`, `Contexto de autorización por operación.Negocio`, `Contexto de autorización por operación.Propietario local (APP_USER.Id)`, `Contexto de autorización por operación.Fecha local`, `Contexto de autorización por operación.Cobertura vigente`, `Contexto de autorización por operación.Permiso transversal`, `Decisión de autorización.Allowed`, `Decisión de autorización.AuthorizationBasis` y `Decisión de autorización.ReasonCode` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T010 [US1] Definir `BusinessAuthorizationContext`, `AuthorizationDecision` y los motivos controlados en `backend/src/Hub.Business/Authorization/BusinessAuthorizationContext.cs` y `backend/src/Hub.Business/Authorization/AuthorizationDecision.cs`, incluyendo explícitamente `Contexto de autorización por operación.Actor`, `Contexto de autorización por operación.Acción protegida`, `Contexto de autorización por operación.Negocio`, `Contexto de autorización por operación.Propietario local (APP_USER.Id)`, `Contexto de autorización por operación.Fecha local`, `Contexto de autorización por operación.Cobertura vigente`, `Contexto de autorización por operación.Permiso transversal`, `Decisión de autorización.Allowed`, `Decisión de autorización.AuthorizationBasis` y `Decisión de autorización.ReasonCode` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T011 [P] [US1] Definir `ICoverageAuthorizationReader` en `backend/src/Hub.Business/Authorization/ICoverageAuthorizationReader.cs` para consultar persona delegada, cartera, estado/revocación y fecha `DateOnly`; cualquier cobertura vigente autoriza al delegado correspondiente durante sus fechas inclusivas, sin precedencia para solapamientos y sin reescribir evaluaciones pasadas. No crear almacenamiento ni flujos de AUTH-03.
- [X] T012 [US1] Extender o reutilizar `IUserAccountRepository` en `backend/src/Hub.Business/Identity/IUserAccountRepository.cs` y `UserAccountRepository` en `backend/src/Hub.Repositories/Identity/UserAccountRepository.cs` para resolver por ID el `Contexto de autorización por operación.Propietario local (APP_USER.Id)` y obtener `Cuenta de usuario.Id`, `Cuenta de usuario.Role` y `Cuenta de usuario.Status`. La resolución por ID admite una cuenta propietaria inactiva para identificar la cartera; AUTH-02 no busca ni normaliza correos CRM.
- [X] T013 [US1] Implementar `BusinessAuthorizationService` en `backend/src/Hub.Business/Authorization/BusinessAuthorizationService.cs` para leer cualquier cartera y permitir edición de negocio activo por ID de propietario local propio o cobertura vigente; denegar negocios históricos y no resolver carteras desde CRM. Un propietario inactivo no edita su cartera, pero una cobertura vigente de otra persona se evalúa por ID de cartera. Integrar el evaluador de lectura con `StudentDirectoryService` en `backend/src/Hub.Business/Students/StudentDirectoryService.cs` y hacer que `StudentsController` en `backend/src/Hub.Api/Controllers/StudentsController.cs` pase el ID autenticado del principal, nunca el rol/actor del cuerpo. Autorizar lista y ficha antes de consultar estado/perfil CRM; no crear rutas de mutación. Retirar o reemplazar el servicio no conectado `GetStudentProfileService` y `IStudentProfileAccess` que infieren edición por comparación del correo CRM, junto con sus pruebas, para que no quede una política alternativa. Para una lectura denegada, persistir y esperar el evento antes de responder; las lecturas permitidas no generan evento. Aplicar `Cuenta de usuario.Id`, `Role`, `Status`, `Negocio.Estado`, el contexto y decisión de `data-model.md`.

**Límite de fase**: las lecturas actuales de HUB-01 ya consumen el evaluador. El feature propietario del mapeo debe poblar/exponer el propietario local para que consumidores conecten edición propia; AUTH-02 recibe `APP_USER.Id` y no lee un campo CRM. La cobertura productiva espera el proveedor AUTH-03; las mutaciones reales quedan en las features que las implementen.

## Fase 4: Historia 2 — Usar el permiso individual transversal (P1)

**Objetivo**: permitir que Super admin gestione el permiso transversal de una cuenta de Coordinación con confirmación y auditoría.

**Prueba independiente**: Super admin puede conceder y retirar el permiso; cancelar la confirmación no envía la operación; Coordinación no puede modificarlo por UI ni por llamada directa; el cambio tiene evento durable.

- [X] T014 [US2] Escribir pruebas para que `EditUserRoleService` limpie `Cuenta de usuario.CanEditAcrossPortfolios` al cambiar desde Coordinación y para que la reactivación deje el permiso desactivado hasta una concesión nueva, en `backend/tests/Hub.UnitTests/Users/EditUserRoleTests.cs`, `backend/tests/Hub.UnitTests/Users/ReactivateUserTests.cs` y `backend/tests/Hub.UnitTests/Users/ReactivateTemporaryUserTests.cs`, citando `Cuenta de usuario.Role`, `Cuenta de usuario.Status` y `Cuenta de usuario.CanEditAcrossPortfolios` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T015 [US2] Escribir pruebas unitarias para actor Super admin, actor no autorizado, objetivo de rol distinto o inactivo, concurrencia y evento de permiso en `backend/tests/Hub.UnitTests/Users/SetCrossPortfolioEditTests.cs`, citando `Cuenta de usuario.Id`, `Cuenta de usuario.CanEditAcrossPortfolios`, `Cuenta de usuario.Role` y `Cuenta de usuario.Status` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T016 [US2] Implementar `SetCrossPortfolioEditService` en `backend/src/Hub.Business/Users/SetCrossPortfolioEditService.cs` usando la unidad de trabajo y el sink durable; exigir actor Super admin activo y objetivo Coordinación activa, rechazar objetivos inactivos o con otro rol, guardar la transición de `Cuenta de usuario.CanEditAcrossPortfolios` para `Cuenta de usuario.Id` y su `Evento de seguridad.Id`, `Evento de seguridad.ActorAccountId`, `Evento de seguridad.Action`, `Evento de seguridad.Outcome`, `Evento de seguridad.OccurredAtUtc`, `Evento de seguridad.TargetType`, `Evento de seguridad.TargetId`, `Evento de seguridad.AuthorizationBasis` y `Evento de seguridad.Reason` según `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T017 [US2] Escribir pruebas del evaluador con `Cuenta de usuario.CanEditAcrossPortfolios` activado/desactivado, retiro mientras hay sesión y negocio histórico en `backend/tests/Hub.UnitTests/Authorization/CrossPortfolioBusinessAuthorizationTests.cs`, citando `Cuenta de usuario.Id`, `Cuenta de usuario.Status`, `Cuenta de usuario.Role`, `Cuenta de usuario.CanEditAcrossPortfolios` y `Negocio.Estado` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T018 [US2] Extender `backend/src/Hub.Business/Authorization/BusinessAuthorizationService.cs` para consultar `Cuenta de usuario.CanEditAcrossPortfolios` por `Cuenta de usuario.Id` en cada operación y autorizar cualquier negocio activo solo para Coordinación activa con el permiso; conservar la denegación histórica. En `backend/src/Hub.Business/Users/EditUserRoleService.cs`, `ReactivateUserService.cs` y `ReactivateTemporaryUserService.cs`, limpiar `Cuenta de usuario.CanEditAcrossPortfolios` cuando `Cuenta de usuario.Role` deje de ser `Coordination` y establecer `Cuenta de usuario.CanEditAcrossPortfolios` a `false` antes de completar una transición a `Cuenta de usuario.Status` `Active`, según `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T019 [US2] Escribir pruebas de `GET` y `PATCH` del permiso, respuestas HTTP, rechazo de solicitudes directas no autorizadas y rechazo de objetivo inactivo/no Coordinación en `backend/tests/Hub.UnitTests/Users/CrossPortfolioEditControllerTests.cs`.
- [X] T020 [US2] Extender `backend/src/Hub.Api/Controllers/UsersController.cs` para devolver `Cuenta de usuario.CanEditAcrossPortfolios` en el listado y exponer `PATCH /api/v1/admin/users/{id}/cross-portfolio-edit`, documentando en OpenAPI errores de objetivo inactivo/no elegible; conservar autorización Super admin y las protecciones existentes de cookie/origen para mutaciones.
- [X] T021 [P] [US2] Escribir pruebas de concesión, retiro, cuenta objetivo inactiva y cancelación del diálogo en `frontend/src/app/admin/users/users-page.test.tsx` antes de modificar la interfaz.
- [X] T022 [US2] Extender `frontend/src/app/admin/users/users-page.tsx` para mostrar y cambiar el permiso solo en cuentas activas de Coordinación con diálogo accesible de confirmación, estado de carga y error; cancelar no debe llamar al endpoint.

## Fase 5: Historia 3 — Administrar operaciones globales con Super admin (P1)

**Objetivo**: cubrir la autorización de Super admin en el evaluador compartido y mantener el veto de edición histórica.

**Prueba independiente**: Super admin puede editar un negocio activo de cualquier cartera y recibe denegación para cualquier negocio histórico.

- [X] T023 [US3] Escribir pruebas unitarias de Super admin en negocio activo propio/ajeno y denegación histórica en `backend/tests/Hub.UnitTests/Authorization/SuperAdminBusinessAuthorizationTests.cs`, citando `Contexto de autorización por operación.Actor` y `Contexto de autorización por operación.Negocio` de `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md`.
- [X] T024 [US3] Extender `backend/src/Hub.Business/Authorization/BusinessAuthorizationService.cs` para autorizar Super admin sobre cualquier negocio activo y aplicar la denegación histórica antes de cualquier excepción de rol, permiso o cobertura.

**Límite de fase**: AUTH-01 ya administra cuentas; AUTH-03 define CRUD global de coberturas. Esta fase no crea endpoints de estudiantes ni duplica esos módulos.

## Fase 6: Historia 4 — Hacer cumplir permisos en cada acción (P1)

**Objetivo**: asegurar evaluación por registro para lotes y mantener los límites de autorización aunque la UI se omita.

**Prueba independiente**: en una selección mixta, cada negocio recibe una decisión independiente; los denegados no cambian y su motivo queda disponible para el endpoint consumidor.

- [X] T025 [US4] Escribir pruebas unitarias para lote con negocios propios, cubiertos, ajenos no autorizados e históricos, incluida una colección de estudiantes de HUB-01 con una decisión independiente por registro, en `backend/tests/Hub.UnitTests/Authorization/BusinessBatchAuthorizationServiceTests.cs`.
- [X] T026 [US4] Implementar `BusinessBatchAuthorizationService` en `backend/src/Hub.Business/Authorization/BusinessBatchAuthorizationService.cs` para devolver una decisión por negocio, sin heredar permisos de la selección ni convertir una denegación parcial en autorización global; usarlo para evaluar los registros de lista HUB-01 antes de consultar datos CRM.
- [X] T027 [P] [US4] Extender pruebas de navegación en `frontend/src/shared/components/session-navigation.test.tsx` para confirmar que Estudiantes aparece a ambos roles autorizados, Usuarios solo a Super admin y el permiso transversal no cambia el menú por rol. No crear enlaces a vistas de cobertura ni tipos de actividad que pertenecen a sus features propietarias.

**Límite de fase**: las rutas GET actuales de lista/ficha HUB-01 quedan protegidas por AUTH-02. La aplicación a mutaciones reales, rutas de asignación/resultados y el UI que distingue registro legible de editable se entrega con sus features propietarias; AUTH-02 no crea esas mutaciones.

## Fase 7: Pulido y contratos

- [X] T028 [P] Verificar que `specs/E03-acceso-y-estudiantes/AUTH-02/contracts/autorizacion.md` coincida con los DTO/estados HTTP implementados, conserve la integración GET de HUB-01, la autorización por actor de sesión, las reglas ACC-05–ACC-07, el uso futuro de `APP_USER.Id` y las dependencias AUTH-03/mapeo propietario.
- [X] T029 [P] Validar `specs/E03-acceso-y-estudiantes/AUTH-02/quickstart.md` con lista/ficha HUB-01 para ambos roles, autorización antes de leer CRM, lecturas denegadas auditadas y permitidas sin evento; mantener la edición real por propietario/cobertura y la medición completa de SC-005 como escenarios futuros.
- [X] T030 Revisar `specs/E03-acceso-y-estudiantes/AUTH-02/plan.md` y `spec.md` para reflejar la integración de lectura HUB-01, el límite del propietario local, AUTH-03 y P-12 sin purga automática; eliminar las premisas obsoletas de ausencia de lista/ficha.

## Dependencias y orden de ejecución

### Dependencias de fases

- Preparación: sin tareas de configuración; HUB-01 ya proporciona lista/ficha y rutas protegidas por sesión/rol que AUTH-02 conectará al evaluador.
- Base de persistencia/auditoría: T001 se escribe primero; T002 y T003 pueden avanzar en paralelo; T004 depende de ambos; T005 depende de T004; T006 depende de T005; T007 depende de T004; T008 depende de T006.
- US1: depende de la base de identidad y de HUB-01; T009 cubre el servicio de autorización y las lecturas HUB-01 antes de T010–T013; T013 depende de T010–T012. T025–T026 convierten la autorización por registro de la lista en evaluación por lote sin cambiar su semántica.
- US2: depende de T001–T008. T014 cubre con pruebas los cambios de rol/reactivación antes de T018; T015 precede a T016; T017 precede a T018; T019 precede a T020; T021 precede a T022.
- US3: depende de la política base de US1/US2; T023 se escribe antes de T024.
- US4: depende de la política de US1–US3 y del contrato de errores; T025 precede a T026. T027 puede avanzar en paralelo con T025.
- Pulido: T028–T030 dependen de los contratos/decisiones finales de las historias que apliquen.

### Bloqueos externos

- **Feature propietario del mapeo / P-06**: HUB-01 sincroniza identidades de estudiante y consulta HubSpot, pero no guarda el `APP_USER.Id` propietario local en `STUDENT`/`BUSINESS`. No bloquea lectura de lista/ficha ni el evaluador; bloquea conectar edición propia/delegada a registros reales. AUTH-02 no añade esa sincronización ni usa correo/propiedades CRM para decidir acceso.
- **AUTH-03**: bloquea cobertura productiva y sus operaciones de gestión; su proveedor debe implementar `ICoverageAuthorizationReader` respetando fechas inclusivas, solapamientos y revocación vigente.
- **Features de mutación y mapeo propietario**: bloquean editar estudiantes/negocios reales y mostrar capacidad de edición por registro. Las rutas GET de lista/ficha de HUB-01 sí se integran ahora para lectura; cada futura mutación debe invocar la política por negocio.
- **P-12**: el plazo final de retención permanece pendiente; no se agrega purga automática.
- **AUTH-02-P02/P03**: reglas resueltas; T014 prueba y T018 implementa limpieza por cambio de rol, rechazo de objetivos inactivos y permiso apagado al reactivar.
- **AUTH-02-P04**: regla resuelta; T001/T009/T013 auditan lecturas denegadas y no generan eventos para lecturas permitidas.
- **FR-011/SC-005**: Estudiantes ya existe para ambos roles y Usuarios para Super admin; AUTH-02 prueba esa navegación. Las vistas de cobertura/tipos de actividad y la medición completa lectura-versus-edición esperan las features propietarias, el propietario local y AUTH-03.

### Orden entre historias

- US1 proporciona el evaluador y el contrato reusable con datos sintéticos.
- US2 añade el control administrativo del indicador transversal y depende del campo de cuenta y auditoría.
- US3 añade el caso de Super admin al evaluador, con precedencia del veto a históricos.
- US4 añade resultado por registro para lotes y verifica el menú por rol.

## Oportunidades de paralelización

- T002 y T003 modifican entidades separadas y pueden empezar en paralelo después de T001.
- Dentro de US2, T014/T015/T017 y T021 pueden prepararse en archivos separados; T016/T018 pueden implementarse después de sus pruebas, y T022 espera T020.
- T023 (pruebas de Super admin) y T027 (pruebas de navegación existente) pueden prepararse en paralelo con archivos distintos cuando US1 y US2 hayan fijado sus contratos.
- Las tareas de historia no son totalmente independientes: US2 usa la entidad de cuenta de la base y US3/US4 amplían el evaluador de US1.

## Estrategia de entrega

La entrega incluye evaluación sintética de lectura/edición, administración auditada del permiso transversal e integración de lectura en la lista/ficha existentes de HUB-01. No incluye edición real de estudiantes/negocios. Esa integración requiere que el feature propietario del mapeo proporcione el ID local de propietario, AUTH-03 entregue el proveedor de coberturas y las features de escritura apliquen el contrato por registro.

