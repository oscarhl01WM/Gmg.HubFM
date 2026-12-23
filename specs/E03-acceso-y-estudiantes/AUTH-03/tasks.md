---
description: "Tareas de implementación de AUTH-03"
---

# Tareas: Delegar cobertura temporal de cartera

**Entrada**: `specs/E03-acceso-y-estudiantes/AUTH-03/spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/coberturas.md`, `contracts/autorizacion-auditoria.md` y `quickstart.md`.

**Pruebas**: la constitución y la especificación exigen pruebas unitarias de comportamiento, límites y errores. No agregar suites de integración ni extremo a extremo hasta que exista estrategia aprobada; las comprobaciones funcionales con datos sintéticos y SQL autorizado se registran por separado.

**Formato**: `[P]` indica trabajo simultáneo en archivos distintos una vez cumplidas las dependencias indicadas. `[US1]`, `[US2]` y `[US3]` identifican las historias del spec. Las referencias de campos apuntan al [modelo de datos](data-model.md).

**Límite de entrega**: la regla propia → transversal → cobertura ya fue decidida; las tareas de AUTH-02 implementan esa decisión, sin pedir otra aprobación funcional. La edición real de negocio y la correspondencia del propietario local no existen en este branch: P-06 y las funciones consumidoras condicionan AC03 completo sobre mutaciones reales, pero no la gestión ni las pruebas sintéticas. P-12 mantiene el historial sin purga automática.

## Fase 1: Preparación

**Propósito**: verificar punto de partida y contratos sin crear proyectos ni dependencias nuevas.

- [X] T001 Revisar `specs/E03-acceso-y-estudiantes/AUTH-03/spec.md`, `specs/E03-acceso-y-estudiantes/AUTH-03/plan.md` y el estado del branch; preservar cambios existentes y registrar discrepancias que afecten la ejecución.
- [X] T002 Revisar y usar los contratos ya decididos en `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md` y `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/autorizacion-auditoria.md`; precisar en el primero, antes de implementar clientes y endpoints, la respuesta paginada con `items`, `page`, `pageSize` y `totalCount`, calculando el total después de aplicar autorización y filtros; asignar una sola tarea responsable por cada archivo compartido y verificar la secuencia de `base-de-datos/README.md` antes de generar migración.

## Fase 2: Base común

**Propósito**: crear los modelos, contratos compartidos y persistencia que requieren las tres historias. Los archivos de pruebas identificados se escriben primero, en paralelo solo cuando son independientes.

### Pruebas de la base

- [X] T003 [P] Crear pruebas de `Coverage` y `CoverageChange` en `backend/tests/Hub.UnitTests/Coverages/CoverageModelTests.cs` para validación, inmutabilidad, fechas, cambios y revocación conforme a `specs/E03-acceso-y-estudiantes/AUTH-03/data-model.md`.
- [X] T004 [P] Ampliar `backend/tests/Hub.UnitTests/Identity/SecurityEventTests.cs` con pruebas de referencia de cobertura, bases permitidas y compatibilidad con eventos previos sin cobertura conforme a `specs/E03-acceso-y-estudiantes/AUTH-03/data-model.md`.
- [X] T005 [P] Crear `backend/tests/Hub.UnitTests/Coverages/LocalDateTests.cs` para conversión desde reloj UTC, medianoche local, extremos inclusivos y fallo de zona que no conceda cobertura.
- [X] T006 [P] Crear `frontend/src/shared/coverage/coverage-client.test.ts` para serialización de fechas civiles, credenciales, respuesta paginada y navegación, errores y manejo de `409` conforme a `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`.

### Modelos, contratos y persistencia

- [X] T007 Crear `backend/src/Hub.Models/Coverages/Coverage.cs` con los campos y reglas canónicos [data-model.md](data-model.md): `Coverage.Id`, [data-model.md](data-model.md): `Coverage.CoveredAccountId`, [data-model.md](data-model.md): `Coverage.DelegateAccountId`, [data-model.md](data-model.md): `Coverage.CreatedByAccountId`, [data-model.md](data-model.md): `Coverage.StartDate`, [data-model.md](data-model.md): `Coverage.EndDate`, [data-model.md](data-model.md): `Coverage.CreatedAtUtc`, [data-model.md](data-model.md): `Coverage.RevokedAtUtc`, [data-model.md](data-model.md): `Coverage.RevokedByAccountId` y [data-model.md](data-model.md): `Coverage.RowVersion`; conservar participantes inmutables y prohibir edición tras revocación.
- [X] T008 Crear `backend/src/Hub.Models/Coverages/CoverageChange.cs` con [data-model.md](data-model.md): `CoverageChange.Id`, [data-model.md](data-model.md): `CoverageChange.CoverageId`, [data-model.md](data-model.md): `CoverageChange.ActorAccountId`, [data-model.md](data-model.md): `CoverageChange.OccurredAtUtc`, [data-model.md](data-model.md): `CoverageChange.Action`, [data-model.md](data-model.md): `CoverageChange.PreviousStartDate`, [data-model.md](data-model.md): `CoverageChange.PreviousEndDate`, [data-model.md](data-model.md): `CoverageChange.NewStartDate`, [data-model.md](data-model.md): `CoverageChange.NewEndDate` y [data-model.md](data-model.md): `CoverageChange.SecurityEventId`; limitar historial a inserciones.
- [X] T009 Ampliar `backend/src/Hub.Models/Identity/SecurityEvent.cs` y `backend/src/Hub.Models/Enums/SecurityEventAction.cs` con [data-model.md](data-model.md): `SecurityEvent.CoverageId` y acciones administrativas; exigir referencia solo para nuevas decisiones permitidas por cobertura y mantener válidos eventos anteriores con referencia ausente; aplicar la validación estricta en la creación de eventos nuevos sin invalidar la lectura de eventos históricos.
- [X] T010 Configurar entidades y referencia de auditoría en `backend/src/Hub.Repositories/Persistence/HubDbContext.cs` según las restricciones de `specs/E03-acceso-y-estudiantes/AUTH-03/data-model.md`: FK restrictivas, fechas válidas, participantes distintos, par de revocación, `rowversion`, índices no únicos e historial; no imponer unicidad de rangos.
- [X] T011 Generar una migración nueva desde `Auth02AuthorizationAudit` con diseñador y snapshot en `base-de-datos/Migraciones/`, conforme a `base-de-datos/README.md`; no modificar migraciones ya existentes.
- [X] T012 Generar y revisar `base-de-datos/006-auth-03-coberturas.sql` idempotente desde la migración anterior hasta la nueva, o elegir el siguiente consecutivo disponible si cambió, y comparar el SQL con `base-de-datos/Migraciones/HubDbContextModelSnapshot.cs` sin aplicarlo a entornos compartidos.
- [X] T013 Crear `backend/src/Hub.Business/Coverages/LocalDateProvider.cs` usando `backend/src/Hub.Business/Identity/IClock.cs` para fecha de `America/Costa_Rica` del servidor; propagar fallo de zona sin autorizar por cobertura ni usar zona del cliente.
- [X] T014 Definir DTO, resultados, contratos de repositorio y de unidad de trabajo en `backend/src/Hub.Business/Coverages/CoverageContracts.cs` según `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md` y `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/autorizacion-auditoria.md`; incluir respuesta paginada con `items`, `page`, `pageSize`, `totalCount` calculado solo sobre resultados autorizados y filtrados, estado temporal, suspensión, versión opaca e historial acotado por actor.
- [X] T015 Implementar cliente y tipos HTTP reutilizados por ambas vistas en `frontend/src/shared/coverage/coverage-client.ts`, usando `frontend/src/shared/utils/api-client/api-client.ts` y el contrato de `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`; tratar las fechas como texto civil.

**Punto de control**: antes de las historias, las interfaces y campos comunes están definidos y la migración y su SQL representan el mismo cambio. No se aplica la base automáticamente.

## Fase 3: Historia 1 — Delegar y administrar mi cartera (P1, MVP)

**Objetivo**: Coordinación gestiona coberturas de su propia cartera y el evaluador usa el permiso vigente con auditoría y concurrencia.

**Prueba independiente**: con cuentas y negocios sintéticos, crear cobertura de un día, comprobar selección y base de autorización, editar fechas, detectar versión obsoleta y revocar; validar que acciones fuera del rango o sin permiso no cambien datos y que se conserve la auditoría. La edición real del negocio depende de P-06 y de su feature consumidor.

### Pruebas de historia 1

- [X] T016 [P] [US1] Crear `backend/tests/Hub.UnitTests/Coverages/ManageCoverageTests.cs` para creación, elegibilidad de participantes, fechas pasadas, solapamientos, cancelación y revocación irreversible, cambio exclusivo de fechas, cuentas pendientes, rechazo de actores ajenos y versiones obsoletas.
- [X] T017 [P] [US1] Crear pruebas unitarias directas de los métodos de `backend/src/Hub.Repositories/Coverages/CoverageRepository.cs` en `backend/tests/Hub.UnitTests/Coverages/CoverageRepositoryTests.cs`: filtrar cartera propia y candidatas, persistir cobertura e historial, contar registros autorizados antes de paginar, y cubrir resultados vacíos, límites y errores. Las pruebas con sustitutos no certifican concurrencia real de SQL.
- [X] T018 [P] [US1] Crear `backend/tests/Hub.UnitTests/Coverages/CoverageAuthorizationReaderTests.cs` para rango Costa Rica, suspensión por rol/estado, cubierta inactiva o pendiente, exclusión de revocadas y selección `CreatedAtUtc DESC, Id ASC`, incluido empate.
- [X] T019 [P] [US1] Ampliar `backend/tests/Hub.UnitTests/Authorization/CoordinationBusinessAuthorizationTests.cs` y `backend/tests/Hub.UnitTests/Authorization/CrossPortfolioBusinessAuthorizationTests.cs` para prioridad propia → transversal → cobertura, ID de cobertura, fallos del lector, fechas de servidor, propietario no resuelto y separación de decisión frente a mutación ejecutada.
- [X] T020 [P] [US1] Crear `backend/tests/Hub.UnitTests/Coverages/CoveragesControllerTests.cs` para sesión y rol, campos desconocidos, validaciones, `201`/`400`/`401`/`403`/`404`/`409`, versión obsoleta y ausencia de cambios no autorizados.
- [X] T021 [P] [US1] Crear `backend/tests/Hub.UnitTests/Coverages/CoverageTransactionTests.cs` para rollback ante fallo de auditoría, historial de valores anterior/nuevo y conflicto simulado entre edición, revocación o cambio de cuenta; no presentar la simulación como prueba de carrera real en SQL.
- [X] T022 [P] [US1] Crear `frontend/src/app/coverage/owned-coverages.test.tsx` para creación, rangos válidos e inválidos, fechas pasadas, confirmación/cancelación, revocada no editable, conflicto `409`, acceso por teclado y conservación de texto introducido.

### Implementación de historia 1

- [X] T023 [US1] Implementar reglas de estado y casos de uso de creación, lectura propia, edición y revocación en `backend/src/Hub.Business/Coverages/ManageCoverageService.cs`, conforme a `specs/E03-acceso-y-estudiantes/AUTH-03/spec.md` FR-001–FR-007 y FR-012; no permitir cambio de participantes, escritura CRM ni reescritura histórica.
- [X] T024 [US1] Implementar consulta de cartera propia, candidatas delegadas mínimas y persistencia de cobertura e historial en `backend/src/Hub.Repositories/Coverages/CoverageRepository.cs`, con filtrado por actor antes de paginar y sin exponer `backend/src/Hub.Api/Controllers/UsersController.cs` a Coordinación.
- [X] T025 [US1] Implementar la unidad de trabajo en `backend/src/Hub.Repositories/Coverages/CoverageUnitOfWork.cs`, releyendo rol/estado dentro de transacción serializable o equivalente, aplicando `RowVersion` y no revocación, y confirmando cobertura, `CoverageChange` y evento juntos; traducir conflictos sin reutilizar el mapeo `DuplicateEmail` de `backend/src/Hub.Repositories/Identity/IdentityUnitOfWork.cs`.
- [X] T026 [US1] Implementar en `backend/src/Hub.Api/Controllers/CoveragesController.cs` los endpoints de creación, `view=owned`, detalle permitido, candidatas delegadas, historial propio, edición de fechas y revocación del contrato `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`; derivar actor de sesión, rechazar campos desconocidos y permisos ajenos, y documentar en OpenAPI los esquemas y respuestas definidos por el contrato.
- [X] T027 [US1] Sustituir el booleano del contrato `backend/src/Hub.Business/Authorization/ICoverageAuthorizationReader.cs` por la selección de cobertura e implementar el proveedor en `backend/src/Hub.Repositories/Coverages/CoverageAuthorizationReader.cs`; consultar permisos y participantes vigentes, fechas inclusivas y desempate estable según `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/autorizacion-auditoria.md`.
- [X] T028 [US1] Actualizar `backend/src/Hub.Business/Authorization/BusinessAuthorizationService.cs`, `backend/src/Hub.Business/Authorization/AuthorizationDecision.cs`, `backend/src/Hub.Business/Authorization/NoCoverageAuthorizationReader.cs` y `backend/src/Hub.Business/Authorization/BusinessBatchAuthorizationService.cs` para el contrato nuevo, prioridad aprobada, una sola base, referencia de cobertura y decisión por negocio; actualizar los dobles y pruebas existentes afectados por la firma en `backend/tests/Hub.UnitTests/Authorization/`, derivar la fecha desde `backend/src/Hub.Business/Coverages/LocalDateProvider.cs` en servidor solo cuando se necesite cobertura e impedir que una fecha HTTP determine autorización; una falla de zona no bloquea por sí misma las bases propia, transversal o Super admin.
- [X] T029 [US1] Integrar el `CoverageId` seleccionado en `backend/src/Hub.Business/Authorization/BusinessAuthorizationService.cs` y `backend/src/Hub.Repositories/Identity/SecurityEventRepository.cs`; diferenciar decisión permitida de cambio de negocio confirmado y dejar operativo el contrato transaccional para futuros consumidores sin afirmar una mutación real inexistente.
- [X] T030 [US1] Registrar servicios, repositorio, lector real de cobertura y reloj en `backend/src/Hub.Api/Program.cs`; conservar la sesión, la validación de Origin y la exigencia de cambio de contraseña existentes.
- [X] T031 [US1] Implementar página, formulario, lista propia y estilos en `frontend/src/app/coverage/page.tsx`, `frontend/src/app/coverage/coverage-page.tsx`, `frontend/src/app/coverage/owned-coverages.tsx` y `frontend/src/app/coverage/coverage.module.css`; conectar el cliente, confirmación, estados, error y `409` accesibles sin convertir fechas al huso del navegador.
- [X] T032 [US1] Actualizar `frontend/src/shared/components/session-navigation/session-navigation.tsx` y `frontend/src/shared/components/session-navigation/session-navigation.test.tsx` para mostrar Cobertura temporal solo a Coordinación con sesión válida y sin cambio de contraseña pendiente; conservar reglas de Super admin y navegación existente.

**Punto de control**: historia 1 verificable por sí sola con sustitutos y contextos sintéticos. Una decisión de autorización no demuestra que se haya realizado una mutación de negocio.

## Fase 4: Historia 2 — Consultar coberturas recibidas (P1)

**Objetivo**: la persona delegada consulta únicamente coberturas recibidas y entiende quién cubre, quién creó la cobertura, fechas y estado.

**Prueba independiente**: con registros sintéticos programados, vigentes, vencidos y revocados, verificar lista/estado vacío y acceso directo; la delegada no puede editar, revocar ni consultar historial administrativo por esa condición.

### Pruebas de historia 2

- [X] T033 [P] [US2] Crear `backend/tests/Hub.UnitTests/Coverages/ReceivedCoverageTests.cs` para alcance exclusivo por delegada, detalle, suspensión, paginación y total filtrado por autorización, lectura denegada, ocultación de historial administrativo y denegación de cambios directos; crear pruebas directas de consultas recibidas en `backend/tests/Hub.UnitTests/Coverages/ReceivedCoverageRepositoryTests.cs`.
- [X] T034 [P] [US2] Crear `frontend/src/app/coverage/received-coverages.test.tsx` para creador distinto de cubierta, estados, suspensión, lista vacía y ausencia de controles de gestión.

### Implementación de historia 2

- [X] T035 [US2] Extender `backend/src/Hub.Business/Coverages/ManageCoverageService.cs` y `backend/src/Hub.Repositories/Coverages/CoverageRepository.cs` con consulta recibida, detalle por relación autorizada, estados derivados y paginación del contrato `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`; registrar solo lecturas denegadas.
- [X] T036 [US2] Extender `backend/src/Hub.Api/Controllers/CoveragesController.cs` con `view=received` y detalle recibido sin acceso a historial ni mutaciones; no devolver datos de carteras o registros ajenos y documentar las operaciones y respuestas en OpenAPI.
- [X] T037 [US2] Crear `frontend/src/app/coverage/received-coverages.tsx` e integrarlo en `frontend/src/app/coverage/coverage-page.tsx`, mostrando cubierta, creador, fechas, estado y suspensión sin controles de edición ni indicador adicional de coberturas otorgadas.

**Punto de control**: la historia 2 se puede comprobar con registros sintéticos ya preparados, sin necesidad de la pantalla global de Super admin.

## Fase 5: Historia 3 — Administrar coberturas globalmente (P1)

**Objetivo**: Super admin crea, consulta, corrige fechas y revoca coberturas de cualquier cartera con auditoría.

**Prueba independiente**: Super admin crea y modifica coberturas de varias carteras, incluidas cubiertas desactivadas o pendientes, y revisa historial; Coordinación y delegada no obtienen acceso global.

### Pruebas de historia 3

- [X] T038 [P] [US3] Crear `backend/tests/Hub.UnitTests/Coverages/AdminCoverageTests.cs` para lista global, candidatas cubiertas en todos los estados aprobados, delegadas activas, administración por Super admin, historial, conflicto concurrente y rechazo de gestión global por Coordinación; crear pruebas directas de consultas globales, candidatas e historial en `backend/tests/Hub.UnitTests/Coverages/AdminCoverageRepositoryTests.cs`.
- [X] T039 [P] [US3] Crear `frontend/src/app/admin/users/coverages-panel.test.tsx` para selección de cartera y delegada, administración global, validación de fechas, confirmación, errores, `409` y acceso por rol.

### Implementación de historia 3

- [X] T040 [US3] Extender `backend/src/Hub.Business/Coverages/ManageCoverageService.cs` y `backend/src/Hub.Repositories/Coverages/CoverageRepository.cs` con administración global, historial y candidatas cubiertas para Super admin, incluida cuenta cubierta `Active`, `Deactivated`, `PendingInitialPassword` o `PendingReactivation`; mantener elegibilidad de delegada y controles transaccionales.
- [X] T041 [US3] Extender `backend/src/Hub.Api/Controllers/CoveragesController.cs` con `view=all`, candidatas de cubierta e historial global según `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`; validar Super admin en servidor, conservar respuestas y no conceder administración global por permiso transversal; documentar también estas operaciones y respuestas en OpenAPI.
- [X] T042 [US3] Implementar `frontend/src/app/admin/users/coverages-panel.tsx` y `frontend/src/app/admin/users/coverages-panel.module.css`, reutilizando `frontend/src/shared/coverage/coverage-client.ts`, con administración global, historial, confirmación, paginación y conflicto accesibles.
- [X] T043 [US3] Integrar la navegación al panel global desde `frontend/src/app/admin/users/users-page.tsx`, actualizar `frontend/src/app/admin/users/users-page.test.tsx` y el rótulo en `frontend/src/shared/components/session-navigation/session-navigation.tsx` a Usuarios y coberturas sin habilitar la vista global a Coordinación.

**Punto de control**: el panel global es verificable con cuentas y carteras sintéticas; los cambios administrativos quedan auditados y la cubierta conserva sus facultades sobre registros creados por Super admin.

## Fase 6: Acabado y validación transversal

- [X] T044 Revisar `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`, `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/autorizacion-auditoria.md` y `specs/E03-acceso-y-estudiantes/AUTH-02/contracts/autorizacion.md` frente a DTO, autorización y eventos implementados; actualizar también `specs/E03-acceso-y-estudiantes/AUTH-02/data-model.md` y revisar `specs/E03-acceso-y-estudiantes/AUTH-02/plan.md` y `specs/E03-acceso-y-estudiantes/AUTH-02/research.md` para identificar o marcar como sustituida la premisa previa que omitía el ID de cobertura, preservar la trazabilidad de la decisión y reflejar la regla ya aprobada; señalar que una decisión no prueba una mutación confirmada.
- [X] T045 Revisar `base-de-datos/README.md`, el snapshot de `base-de-datos/Migraciones/` y `base-de-datos/006-auth-03-coberturas.sql` —o su consecutivo definitivo— para equivalencia, migración idempotente de intervalo, compatibilidad de eventos previos y ausencia de alteraciones a migraciones aplicadas.
- [X] T046 Actualizar `README.md` y `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md` con ejecución, alcance, estados, auditoría, respuestas de conflicto y dependencias P-06/P-12 conforme a lo implementado; no documentar credenciales reales ni despliegue no aprobado.
- [X] T047 Ejecutar las pruebas unitarias y comprobaciones de `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md` desde `backend/` y `frontend/`, registrar resultados y errores en `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md`, y mantener sin reclamar las validaciones que requieran SQL o cuentas no autorizadas.
- [X] T048 Verificar con base de pruebas autorizada los escenarios de `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md` sobre migración, repetición idempotente, edición concurrente, revocación/cambio de rol y auditoría transaccional; si no existe base autorizada, registrar el bloqueo y no afirmar validación de carreras SQL.
- [X] T049 Revisar en `specs/E03-acceso-y-estudiantes/AUTH-03/spec.md` y `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md` la trazabilidad de AUTH-03-AC01–AC04 y FR-001–FR-014, el acceso directo por rol, accesibilidad y responsividad, dejar AC03 sobre cambios reales pendiente hasta disponer de consumidores y P-06, y medir SC-004 con una evaluación representativa o registrarlo como pendiente si no se dispone de ella.
- [X] T050 Comparar el documento generado en desarrollo por `backend/src/Hub.Api/Program.cs` (`/openapi/v1.json`) con `specs/E03-acceso-y-estudiantes/AUTH-03/contracts/coberturas.md`: comprobar rutas y métodos, versión de API, parámetros, cuerpos y esquemas, incluidos paginación y versión opaca, y las respuestas 200, 201, 400, 401, 403, 404 y 409 que correspondan a cada operación; registrar el resultado o bloqueo en `specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md` sin añadir herramientas ni suites de integración o extremo a extremo.

## Dependencias y orden de ejecución

- Fase 1 → Fase 2. T003–T006 pueden redactarse a la vez; T007–T010 fijan modelo y configuración antes de T011–T012. T013–T015 usan archivos propios y pueden avanzar después de acordar T002 y redactar las pruebas T005–T006; los cambios comunes se integran antes de las historias.
- Historia 1 depende de la base. Sus pruebas T016–T022 son paralelas entre sí. T023–T030 se coordinan en el orden de contratos y archivos compartidos; el proveedor T027 precede la integración T028–T030. T031 puede trabajarse en su carpeta una vez disponible T015; T032 modifica navegación compartida y se integra antes de T043.
- Historia 2 depende de la base y de las operaciones comunes creadas por T023–T026; sus pruebas T033–T034 pueden redactarse en paralelo en archivos propios, y T037 usa la página y el cliente de historia 1. Historia 3 depende de esas mismas operaciones comunes; sus pruebas T038–T039 y el panel aislado T042 pueden prepararse tras la base, pero T040–T041 deben integrarse después de T035–T036 porque comparten servicios, repositorio y controlador. T043 sigue a T032 y T042.
- Fase 6 sigue a las historias seleccionadas; T044–T046 dependen de sus archivos reales y no se marcan `[P]` por posibles ediciones concurrentes de documentación. T047–T050 distinguen verificaciones completadas de dependencias externas; T050 se ejecuta después de implementar los endpoints y sus anotaciones de T026, T036 y T041. La validación con base autorizada no habilita automáticamente conexiones o despliegues institucionales.

### Ejemplos de trabajo paralelo por historia

- **US1**: tras la base, T016, T017, T018, T020 y T022 escriben pruebas en archivos diferentes; implementación de UI T031 puede prepararse junto con el backend una vez fijado el contrato, sin editar archivos comunes a la vez.
- **US2**: T033 y T034 prueban backend y UI en archivos distintos; el componente recibido de T037 puede prepararse en su propio archivo tras T015, integrando `coverage-page.tsx` una sola vez después de T031.
- **US3**: T038 y T039 se redactan en paralelo; T042 puede construirse aislado tras T015 mientras se prepara la administración del backend. Las modificaciones a servicios/controlador se serializan después de T035–T036, y la integración de navegación espera T032.

## Estrategia de implementación

1. Completar preparación y base; verificar coherencia del modelo, contratos, migración y pruebas base.
2. Completar US1 y validar de manera independiente la gestión de cartera propia, vencimiento, permisos, auditoría y concurrencia simulada; este es el MVP propuesto, con P-06 y mutaciones reales expresamente fuera de ese punto de control.
3. Añadir US2 y US3 como incrementos verificables, respetando la propiedad de archivos comunes y sin degradar las historias anteriores.
4. Ejecutar validaciones disponibles de la fase final y documentar limitaciones: AC03 completo depende de consumidor de mutación real y propietario local P-06; la política final de retención P-12 y la estrategia de pruebas de integración/E2E continúan pendientes.
