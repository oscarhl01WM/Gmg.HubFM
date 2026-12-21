# Tareas: HUB-01 — Sincronización con HubSpot

**Insumos**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contrato propuesto](contracts/api-y-worker.md) y [quickstart.md](quickstart.md).

**Pruebas**: la constitución y la especificación requieren pruebas unitarias de métodos y comportamientos relevantes, errores y límites. Las tareas de pruebas siguientes se escriben antes del comportamiento que cubren. La estrategia de pruebas de integración y extremo a extremo está pendiente; no seleccionar herramientas ni crear suites para ellas. La validación funcional manual de `quickstart.md` requiere las decisiones y permisos aplicables.

**Formato**: `[P]` indica tareas que pueden ejecutarse en paralelo después de completar sus prerrequisitos, sin modificar los mismos archivos. `[US1]`, `[US2]` y `[US3]` identifican las historias del spec. Las rutas de código son propuestas del plan y se crean durante implementación, no existen todavía necesariamente.

**Bloqueos generales**: D01–D05 son decisiones de [plan.md](plan.md), no tareas técnicas que el implementador pueda aprobar por cuenta propia. Los requisitos afectados permanecen bloqueados hasta contar con decisión documentada de los responsables. Pueden avanzar en paralelo los componentes independientes y las pruebas con datos sintéticos; no presentar un doble como integración productiva. No usar datos reales sin autorización.

## Fase 1: Preparación

- [ ] T001 Registrar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` la coordinación y propiedad de `backend/src/Hub.Api/Program.cs`, `backend/Directory.Packages.props`, `frontend/src/shared/ui/app-shell.tsx`, contratos HTTP y cambios de AUTH-01/02 y HUB-02; conservar D01–D05 pendientes hasta recibir decisiones documentadas.
- [ ] T002 Actualizar `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md` con la propuesta de contrato público e interno, errores, versión, campos mínimos y responsabilidades de frontend, API y worker; acordar el contrato y su propiedad antes de implementación paralela. No marcar aprobadas las partes sujetas a D01/D02/D05 sin resolución.
- [ ] T003 Crear `worker/Hub.SyncWorker.sln`, `worker/src/Hub.SyncWorker/Hub.SyncWorker.csproj` y `worker/tests/Hub.SyncWorker.UnitTests/Hub.SyncWorker.UnitTests.csproj` como solución .NET 10 separada con dependencias acordes al plan y `Gmg.Common.Core` 1.1.6; preparar `worker/NuGet.Config`, `worker/Directory.Packages.props` y `worker/global.json` para el feed institucional, versiones y SDK acordes al backend, con NuGet Audit activo y sin credenciales versionadas. Coordinar la configuración de la solución conforme a T001; no agregar scheduler, conexión a base de datos, Docker ni despliegue.
- [ ] T004 Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` la configuración de User Secrets por host consumidor, los comandos reales de la solución worker creada en T003 y los prerrequisitos; no incluir claves ni activar lectura real antes de D02.

## Fase 2: Fundamentos compartidos

**Prerrequisito**: T001–T004. Los contratos bloqueados se implementan solo después de su aprobación; los puertos y dobles pueden prepararse sin persistencia ni conexión real.

- [ ] T005 [P] Crear `backend/tests/Hub.UnitTests/Sync/SyncExecutionTests.cs` con pruebas unitarias de estados, transición terminal y conteos de creados, contactos actualizados, existentes sin cambios y fallidos, incluida lectura parcial y ejecución sin negocios procesados correctamente; usar [data-model.md](data-model.md), entidad `Ejecución de sincronización.estado` y entidad `Ejecución de sincronización.conteos`.
- [ ] T006 [P] Crear `backend/tests/Hub.UnitTests/Students/StudentIdentityTests.cs` con pruebas unitarias de identificadores vacíos, cadenas opacas, dos negocios con un contacto y repetición de negocio; citar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`.
- [ ] T007 Crear `backend/src/Hub.Models/Students/StudentIdentity.cs` como representación lógica sin configurar persistencia, aplicando [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`; no fijar claves físicas ni almacenar perfil CRM.
- [ ] T008 Crear `backend/src/Hub.Business/Sync/SyncExecution.cs` con estados y conteos del contrato y pruebas T005; aplicar [data-model.md](data-model.md), `Ejecución de sincronización.estado` y [data-model.md](data-model.md), `Ejecución de sincronización.conteos`, sin declarar completa una lectura incompleta.
- [ ] T009 Crear `backend/src/Hub.Business/Sync/SyncContracts.cs` y `backend/src/Hub.Business/Students/StudentContracts.cs` con DTOs propios, puertos asíncronos de ejecución, inicio, lectura de perfil y persistencia, y errores sanitizados según `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md`; el puerto de perfil recibe los IDs vigentes de negocio y contacto y permite sustituir o envolver el adaptador directo en una tarea futura. No implementar caché en HUB-01 ni mover la autorización al adaptador.
- [ ] T010 Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` las decisiones efectivamente recibidas para D01–D05 y su evidencia antes de desbloquear el trabajo correspondiente; si no están disponibles, conservar cada estado pendiente y avanzar solo en tareas independientes.
- [ ] T011 Integrar las pruebas T005–T006 con los tipos de T007–T009 en `backend/tests/Hub.UnitTests/Hub.UnitTests.csproj` cuando sea necesario, sin agregar proveedores de base de datos ni cambiar contratos compartidos fuera de la coordinación T001.

## Fase 3: US1 — Iniciar una sincronización a demanda (P1)

**Objetivo**: Super admin inicia el worker separado desde la API y consulta el resultado y conteos en el Hub. **Prueba independiente**: con puertos y datos sintéticos, simular el worker y verificar inicio, autorización, errores y conteos; para demostrar inicio real y datos aprobados se requiere resolver D02/D04/D05 y disponer de AUTH-01/02.

### Pruebas unitarias de US1

- [ ] T012 [P] [US1] Crear `backend/tests/Hub.UnitTests/Sync/StartSynchronizationTests.cs` para inicio autorizado, rechazo de rol, conflicto de ejecución y fallo del lanzador; simular dependencias y no iniciar procesos reales.
- [ ] T013 [P] [US1] Crear `backend/tests/Hub.UnitTests/Sync/StudentSyncControllerTests.cs` para respuestas del contrato, `401`/`403`/`409`/`503`, consulta por ID y ausencia de datos sensibles, con las políticas de identidad simuladas.
- [ ] T014 [P] [US1] Crear `worker/tests/Hub.SyncWorker.UnitTests/HubSpotReaderTests.cs` para pipeline, paginación de negocios y asociaciones, 429/errores transitorios, página incompleta y ausencia de escrituras CRM, usando respuestas sintéticas.
- [ ] T015 [P] [US1] Crear `worker/tests/Hub.SyncWorker.UnitTests/SyncWorkerTests.cs` para resultado completo/parcial/fallido, conteos mutuamente excluyentes de creados, contactos actualizados, existentes sin cambios y fallidos, agrupación de resultados y reporte mediante cliente API simulado; no tratar los elementos no leídos como procesados.
- [ ] T016 [P] [US1] Crear `frontend/src/app/admin/synchronization/synchronization-panel.test.tsx` para control de Super admin, carga, error, resultado y accesibilidad por teclado, con cliente de API simulado.

### Implementación de US1

- [ ] T017 [US1] Crear `backend/src/Hub.Business/Sync/StartSynchronizationService.cs` para validar autorización mediante puerto, solicitar exclusión compartida e iniciar el worker por adaptador, devolver identificador y estados del contrato; con dobles antes de D05, sin habilitar lanzador real.
- [ ] T018 [US1] Crear `backend/src/Hub.Business/Sync/GetSynchronizationService.cs` para consultar ejecución y conteos mediante puerto y autorización de servidor, respetando [data-model.md](data-model.md), `Ejecución de sincronización.estado` y [data-model.md](data-model.md), `Ejecución de sincronización.conteos`.
- [ ] T019 [US1] Crear `worker/src/Hub.SyncWorker/HubSpot/HubSpotReader.cs` con cliente de lectura aislado, pipeline `713763098`, paginación de negocios y asociaciones, reintentos acotados y fallos explícitos; usar respuestas sintéticas hasta que D02 apruebe credencial, objetos y mapeos, sin inferir cohorte ni estado.
- [ ] T020 [US1] Tras la aprobación de D02, implementar en `worker/src/Hub.SyncWorker/HubSpot/HubSpotEligibilityFilter.cs` y cubrir con pruebas unitarias en `worker/tests/Hub.SyncWorker.UnitTests/HubSpotEligibilityFilterTests.cs` los criterios aprobados de cohorte, estado activo y negocios históricos, incluido el tratamiento de archivados y asociaciones según corresponda; no inferir elegibilidad por el pipeline ni limitar a 160 negocios. Esta tarea bloquea el procesamiento real de candidatos y la validación funcional del alcance.
- [ ] T021 [US1] Crear `worker/src/Hub.SyncWorker/Sync/SyncAttemptLogger.cs` y pruebas unitarias en `worker/tests/Hub.SyncWorker.UnitTests/SyncAttemptLoggerTests.cs` para registrar identificador de ejecución, intento, tipo de resultado y error sanitizado, sin claves ni datos personales innecesarios ni agregar telemetría o almacenamiento no aprobados. La política de retención sigue sujeta a TI.
- [ ] T022 [US1] Crear `worker/src/Hub.SyncWorker/Sync/SyncWorker.cs` para orquestar lectura completa y reporte a la API mediante interfaces y contratos propios; conectar el registro T021 a los eventos de fallo y reintento del lector T019, agrupar candidatos antes de evaluar activo único y reflejar resultados incompletos sin borrar registros por ausencia. La regla de activo real espera D02.
- [ ] T023 [US1] Crear `worker/src/Hub.SyncWorker/Program.cs` y `worker/src/Hub.SyncWorker/Sync/HubApiClient.cs` para componer el host ejecutable y su cliente del Hub; la identidad de servicio y el transporte real esperan D05 y la clave de HubSpot se carga solo desde configuración segura del host.
- [ ] T024 [US1] Crear `backend/src/Hub.Api/Controllers/StudentSyncController.cs` con inicio y consulta versionados, DTOs y ProblemDetails conforme a `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md`; no habilitar operaciones funcionales hasta AUTH-01/02 y D05.
- [ ] T025 [US1] Crear `frontend/src/app/admin/synchronization/synchronization-client.ts` para iniciar y consultar únicamente la API del Hub con tipos HTTP propios, estados y errores; no llamar directamente al worker ni recibir claves.
- [ ] T026 [US1] Crear `frontend/src/app/admin/synchronization/page.tsx` y `frontend/src/app/admin/synchronization/synchronization-panel.tsx` para inicio por Super admin, estados, conteos y errores accesibles y responsivos con el sistema visual; la autorización efectiva permanece en servidor.
- [ ] T027 [US1] Tras D04/D05 y T002, implementar en `backend/src/Hub.Repositories/Sync/SyncExecutionRepository.cs` el estado recuperable y exclusión entre instancias aprobados, con sus pruebas unitarias en `backend/tests/Hub.UnitTests/Sync/SyncExecutionRepositoryTests.cs`; no configurar proveedor, conexión ni migraciones antes de D04.
- [ ] T028 [US1] Tras D05 y T002, implementar el adaptador autorizado de inicio en `backend/src/Hub.Api/Sync/WorkerLauncher.cs` y el receptor interno autenticado en `backend/src/Hub.Api/Controllers/InternalSyncController.cs`, con pruebas unitarias en `backend/tests/Hub.UnitTests/Sync/WorkerLauncherTests.cs` y `backend/tests/Hub.UnitTests/Sync/InternalSyncControllerTests.cs`; cubrir revocación según política aprobada, concurrencia, recuperación y no suplantación.
- [ ] T029 [US1] Tras T023, T024, T027 y T028, componer los puertos y adaptadores aprobados exclusivamente en `backend/src/Hub.Api/Program.cs` y `worker/src/Hub.SyncWorker/Program.cs`, coordinando archivos compartidos según T001 y manteniendo deshabilitado el inicio real cuando falte una garantía o decisión.

## Fase 4: US2 — Conservar una identidad local por negocio (P1)

**Objetivo**: mantener una identidad por negocio con los dos IDs, conservar históricos y actualizar el contacto único sin perder vínculos. **Prueba independiente**: con repositorio simulado, procesar dos negocios de un contacto, repetir, variar contactos y observar resultados; la persistencia real espera D04.

### Pruebas unitarias de US2

- [ ] T030 [P] [US2] Crear `backend/tests/Hub.UnitTests/Students/SyncStudentIdentityTests.cs` para creación, repetición idempotente sin escrituras de actualización, contacto único cambiado y actualización exclusiva de ese ID con conservación de demás datos y vínculos; aplicar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`.
- [ ] T031 [P] [US2] Crear `backend/tests/Hub.UnitTests/Students/StudentAssociationTests.cs` para cero contactos, múltiples contactos distintos, etiquetas repetidas de un contacto y preservación de registros previos.
- [ ] T032 [P] [US2] Crear `backend/tests/Hub.UnitTests/Students/ActiveBusinessTests.cs` con estados sintéticos explícitos para conflicto de múltiples activos y lectura incompleta; no asumir que el mapeo de estado real está aprobado.

### Implementación de US2

- [ ] T033 [US2] Crear `backend/src/Hub.Business/Students/SyncStudentIdentityService.cs` para aplicar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId` mediante el puerto de persistencia: crear nuevos, no actualizar existentes con el mismo contacto, actualizar solo el ID de contacto si cambia, conservar demás datos y vínculos, y rechazar cero o varios contactos distintos.
- [ ] T034 [US2] Crear `backend/src/Hub.Business/Students/ActiveBusinessValidator.cs` para evaluar un conjunto completo de estados provistos por un puerto explícito, reportar conflictos sin elegir un negocio y rechazar conclusiones con lectura incompleta; activar con valores reales solo tras D02.
- [ ] T035 [US2] Tras D04, implementar `backend/src/Hub.Repositories/Students/StudentRepository.cs` y sus pruebas unitarias aisladas en `backend/tests/Hub.UnitTests/Students/StudentRepositoryTests.cs`, aplicando atomicidad, unicidad y concurrencia aprobadas para [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`; verificar que un contacto sin cambios no provoque escrituras de actualización y que solo cambie ese campo si es distinto.
- [ ] T036 [US2] Tras D04 y su decisión explícita de esquema, configurar el modelo y migraciones aprobados en `backend/src/Hub.Repositories/Students/StudentDbContext.cs` y `backend/src/Hub.Repositories/Migrations/`; si D04 no está resuelta, no crear `DbContext`, proveedor, conexión ni migraciones.
- [ ] T037 [US2] Tras T002, D02/D04/D05, T020 y T028/T033–T036, conectar la recepción interna de candidatos a `backend/src/Hub.Api/Controllers/InternalSyncController.cs` mediante DTOs autorizados y `backend/src/Hub.Business/Students/SyncStudentIdentityService.cs`; correlacionar resultados por negocio y aplicar cambios idempotentes sin acceso directo del worker a la base de datos.

## Fase 5: US3 — Consultar datos actuales del estudiante (P1)

**Objetivo**: una función autorizada obtiene el perfil CRM directamente de HubSpot cuando lo necesita, sin persistirlo. **Prueba independiente**: con identidad y cliente CRM simulados, verificar respuesta permitida y error de indisponibilidad; la lectura real y permisos por cartera dependen de D01/D02/D05.

### Pruebas unitarias de US3

- [ ] T038 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/GetStudentProfileTests.cs` para consulta en vivo en cada solicitud, IDs vigentes de negocio y contacto, permisos por registro en cada solicitud, campos aprobados, respuesta no autorizada e indisponibilidad sin caché local; usar un doble del puerto de lectura para verificar el límite intercambiable.
- [ ] T039 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/StudentProfilesControllerTests.cs` para `401`/`403`/`404`/`502`/`503`, DTO filtrado y errores sin trazas o secretos, conforme al contrato acordado.
- [ ] T040 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/HubSpotProfileClientTests.cs` para campos configurados, fallos y reintentos acotados usando un transporte simulado; no acceder a HubSpot real.

### Implementación de US3

- [ ] T041 [US3] Crear `backend/src/Hub.Business/Students/GetStudentProfileService.cs` para resolver identidad local vigente, autorizar por acción y registro en cada solicitud y consultar el perfil en vivo mediante el puerto sustituible con los IDs de negocio y contacto; no implementar caché ni persistir nombre, identificación, especialidad o coordinación CRM.
- [ ] T042 [US3] Crear `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` como adaptador de solo lectura para los campos acordados, con configuración de secretos por host y errores sanitizados; la consulta real y mapeos esperan D02.
- [ ] T043 [US3] Crear `backend/src/Hub.Api/Controllers/StudentProfilesController.cs` y DTOs en `backend/src/Hub.Business/Students/StudentProfileDto.cs`, aplicar contrato y autorización de servidor; acordar ruta/campos con HUB-02 y no habilitar hasta D01/D02/D05 y AUTH-02.
- [ ] T044 [US3] Tras T041–T043 y las decisiones aplicables, registrar el cliente y el caso de uso en `backend/src/Hub.Api/Program.cs`; coordinar el archivo compartido según T001 y no incluir credenciales en configuración versionada.

## Fase 6: Validación y documentación transversal

- [ ] T045 [P] Actualizar `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` con comandos efectivos del worker, configuración User Secrets de cada host y recuperación aprobada, sin valores secretos ni instrucciones de scheduler productivo.
- [ ] T046 [P] Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md` los contratos finales acordados, autorización, errores, estado y reglas de revocación y concurrencia una vez resueltas las decisiones pertinentes; sincronizar OpenAPI de `backend/src/Hub.Api/Program.cs` y controladores después de T029/T044.
- [ ] T047 Ejecutar las pruebas unitarias y comprobaciones de build/lint descritas en `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` desde `backend/`, `worker/` y `frontend/` cuando los proyectos existan; registrar resultados y bloqueos sin seleccionar herramientas de integración/E2E.
- [ ] T048 Tras D01/D02/D04/D05, T020, T021, credenciales y datos sintéticos autorizados, ejecutar la validación funcional manual de `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` y registrar resultados y excepciones en ese mismo archivo; no activar ejecución nocturna ni modificar datos reales de HubSpot.
- [ ] T049 Revisar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` y `specs/E03-acceso-y-estudiantes/HUB-01/spec.md` la trazabilidad de D01–D05, la decisión de implementación y su impacto; actualizar la documentación pertinente sin dar por aprobadas decisiones aún pendientes.

## Dependencias y orden de ejecución

```text
T001–T004 preparación
       ↓
T005–T009 y T011 fundamentos; T010 documenta decisiones cuando existan
       ├── US1: T012–T019 y T021–T026 con dobles; T020 tras D02 → T027–T029 tras D04/D05 y AUTH
       ├── US2: T030–T034 con dobles → T035–T037 tras D02/D04/D05
       └── US3: T038–T042 con dobles → T043–T044 tras D01/D02/D05 y AUTH
                         ↓
       Integrar US1 con US2 (T037), verificar y documentar T045–T049
```

- **D01** condiciona el impacto de alcance de almacenar solo IDs y los contratos de perfiles dependientes. **D02** condiciona datos y lectura reales, criterios de cohorte/activo y propiedades; no es suficiente conocer el pipeline, y T020 requiere el criterio aprobado antes de procesar datos reales. **D03** queda para la futura programación nocturna. **D04** bloquea persistencia física, proveedor, conexión y migraciones. **D05** y AUTH-01/02 bloquean identidad de servicio, endpoints funcionales, exclusión durable e inicio real. **D06** corresponde solo al caché futuro y no bloquea el puerto ni la consulta directa de HUB-01.
- **US1** se prueba aisladamente con un servicio de identidad simulado; la sincronización completa requiere integrar US2 mediante T037. **US2** se prueba sin interfaz con repositorio simulado. **US3** se prueba con identidad y CRM simulados, sin depender de la interfaz de US1.
- Las tareas dentro de cada fase siguen el orden pruebas → comportamiento → controlador/adaptador. La habilitación real requiere cerrar los bloqueos y no se deduce del éxito de las pruebas con dobles.

## Ejemplos de trabajo paralelo

- **US1**: T012, T013, T014, T015 y T016 se pueden preparar al completar fundamentos; cada una utiliza un archivo distinto. El desarrollo posterior coordina contratos antes de unir UI, API y worker.
- **US2**: T030, T031 y T032 cubren archivos de pruebas distintos y pueden prepararse en paralelo; T033 y T034 se integran después con T037.
- **US3**: T038, T039 y T040 pueden prepararse en paralelo. El controlador y el cliente se integran tras fijar contrato y política de acceso.
- La composición en `backend/src/Hub.Api/Program.cs`, `worker/src/Hub.SyncWorker/Program.cs`, las dependencias y los contratos compartidos tienen un responsable coordinado; no editarlos simultáneamente.

## Estrategia de implementación

El primer incremento demostrable es **US1 con datos y adaptadores simulados**, incluyendo el host separado y la interfaz. No se presenta como sincronización real completa. Después se integra US2 para identidad e idempotencia y US3 para consulta en vivo; cada historia conserva su prueba independiente. La demostración funcional con HubSpot y persistencia reales solo procede cuando las decisiones y autorizaciones aplicables estén resueltas. La programación nocturna, el alojamiento y el despliegue no forman parte de esta entrega.
