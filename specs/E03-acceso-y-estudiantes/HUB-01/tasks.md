# Tareas: HUB-01 — Sincronización con HubSpot

**Actualización arquitectónica:** la decisión posterior sustituye las tareas históricas que describen el worker como lector CRM o proceso hijo. El código y pruebas de lectura y elegibilidad se trasladaron al backend. El disparador programado y autenticación por credencial de servicio están pendientes; véanse [contrato](contracts/api-y-worker.md) y [guía](quickstart.md). Las tareas anteriores se conservan como trazabilidad histórica, no describen el estado actual.

**Cliente temporal:** el worker implementa la llamada a la API con sesión de Super admin exclusivo. La configuración de la cuenta, validación funcional, programación y futura credencial de servicio siguen pendientes; no se crea una cuenta ni se habilitan endpoints adicionales en este cambio.

**Cierre histórico:** el 2026-12-22 la persona responsable dio por cerrada HUB-01 después de confirmar la sincronización manual local y observar la lista con datos de HubSpot. Las casillas pendientes se conservan como trabajo o validación diferidos; no se marcan como completadas ni se asignan a una tarea futura específica sin decisión adicional. Este cierre no autoriza producción.

**Pendientes diferidos:**

- Validar escenarios de contactos inválidos, negocios activos en conflicto, lectura incompleta y ausencia de escrituras innecesarias, además de completar las pruebas HTTP y de errores (T013, T020, T030, T032, T035 y T037).
- Comprobar concurrencia, recuperación, pérdida de permisos y continuidad tras cierre de sesión contra SQL Server autorizado (T027–T028). El código local existe; estas garantías no se dan por verificadas de extremo a extremo.
- Completar trazabilidad de reintentos, revisión manual de accesibilidad, contratos y documentación de operación (T016, T022, T045–T046 y T048–T049).
- Validar los campos de perfil y sus casos de indisponibilidad o coordinación no resoluble; la pantalla de lectura corresponde a HUB-02 y no habilita edición (T038–T044 y T053).
- Acordar y validar la identidad del proceso, secretos, conexión, seguridad y despliegue para ambientes compartidos; los endpoints de inicio y estado de sincronización están habilitados solo en Development (T023–T024, T029 y T056).

La programación nocturna y el caché previsto de dos horas corresponden a trabajo futuro, fuera de HUB-01. No se han creado ni asignado tareas de seguimiento en este cierre.

**Insumos**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contrato propuesto](contracts/api-y-worker.md) y [quickstart.md](quickstart.md).

**Pruebas**: la constitución y la especificación requieren pruebas unitarias de métodos y comportamientos relevantes, errores y límites. Las tareas de pruebas siguientes se escriben antes del comportamiento que cubren. La estrategia de pruebas de integración y extremo a extremo está pendiente; no seleccionar herramientas ni crear suites para ellas. La validación funcional manual de `quickstart.md` requiere las decisiones y permisos aplicables.

**Formato**: `[P]` indica tareas que pueden ejecutarse en paralelo después de completar sus prerrequisitos, sin modificar los mismos archivos. `[US1]`, `[US2]` y `[US3]` identifican las historias del spec. Las rutas de código son propuestas del plan y se crean durante implementación, no existen todavía necesariamente.

**Bloqueos generales**: las decisiones y validaciones aún pendientes de D01–D05 constan en [plan.md](plan.md); no presentarlas como aprobadas por el implementador. La constitución 3.1.0 permite diseñar e implementar el esquema necesario de esta feature, con migración y SQL en `base-de-datos/`; las conexiones reales y el despliegue requieren validación institucional. No presentar un doble como integración productiva ni usar datos reales sin autorización.

## Fase 1: Preparación

- [X] T001 Registrar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` la coordinación y propiedad de `backend/src/Hub.Api/Program.cs`, `backend/Directory.Packages.props`, `frontend/src/shared/components/app-shell/app-shell.tsx`, contratos HTTP y cambios de AUTH-01/02 y HUB-02; conservar D01–D05 pendientes hasta recibir decisiones documentadas.
- [X] T002 Actualizar `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md` con la propuesta de contrato público e interno, errores, versión, campos mínimos y responsabilidades de frontend, API y worker; acordar el contrato y su propiedad antes de implementación paralela. No marcar aprobadas las partes sujetas a D01/D02/D05 sin resolución.
- [X] T003 Crear `worker/Hub.SyncWorker.sln`, `worker/src/Hub.SyncWorker/Hub.SyncWorker.csproj` y `worker/tests/Hub.SyncWorker.UnitTests/Hub.SyncWorker.UnitTests.csproj` como solución .NET 10 separada con dependencias acordes al plan y `Gmg.Common.Core` 1.1.6; preparar `worker/NuGet.Config`, `worker/Directory.Packages.props` y `worker/global.json` para el feed institucional, versiones y SDK acordes al backend, con NuGet Audit activo y sin credenciales versionadas. Coordinar la configuración de la solución conforme a T001; no agregar scheduler, conexión a base de datos, Docker ni despliegue.
- [X] T004 Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` la configuración de User Secrets por host consumidor, los comandos reales de la solución worker creada en T003 y los prerrequisitos; no incluir claves ni activar lectura real antes de D02.

## Fase 2: Fundamentos compartidos

**Prerrequisito**: T001–T004. Los contratos bloqueados se implementan solo después de su aprobación; los puertos y dobles pueden prepararse sin persistencia ni conexión real.

- [X] T005 [P] Crear `backend/tests/Hub.UnitTests/Sync/SyncExecutionTests.cs` con pruebas unitarias de estados, transición terminal y conteos de creados, contactos actualizados, existentes sin cambios y fallidos, incluida lectura parcial y ejecución sin negocios procesados correctamente; usar [data-model.md](data-model.md), entidad `Ejecución de sincronización.estado` y entidad `Ejecución de sincronización.conteos`.
- [X] T006 [P] Crear `backend/tests/Hub.UnitTests/Students/StudentIdentityTests.cs` con pruebas unitarias de identificadores vacíos, cadenas opacas y dos negocios con un contacto; la repetición de negocio se cubre en `SyncStudentIdentityTests.cs`. Aplicar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y `Estudiante.HubspotContactId`.
- [X] T007 Crear `backend/src/Hub.Models/Students/StudentIdentity.cs` como representación lógica sin configurar persistencia, aplicando [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`; no fijar claves físicas ni almacenar perfil CRM.
- [X] T008 Crear `backend/src/Hub.Business/Sync/SyncExecution.cs` con estados y conteos del contrato y pruebas T005; aplicar [data-model.md](data-model.md), `Ejecución de sincronización.estado` y [data-model.md](data-model.md), `Ejecución de sincronización.conteos`, sin declarar completa una lectura incompleta.
- [X] T009 Crear `backend/src/Hub.Business/Sync/SyncContracts.cs` y `backend/src/Hub.Business/Students/StudentContracts.cs` con DTOs propios, puertos asíncronos de ejecución, inicio, lectura de perfil y persistencia, y errores sanitizados según `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md`; el puerto de perfil recibe los IDs vigentes de negocio y contacto y permite sustituir o envolver el adaptador directo en una tarea futura. No implementar caché en HUB-01 ni mover la autorización al adaptador.
- [X] T010 Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` las decisiones efectivamente recibidas para D01–D05 y su evidencia antes de desbloquear el trabajo correspondiente; si no están disponibles, conservar cada estado pendiente y avanzar solo en tareas independientes.
- [X] T011 Integrar las pruebas T005–T006 con los tipos de T007–T009 en `backend/tests/Hub.UnitTests/Hub.UnitTests.csproj` cuando sea necesario, sin agregar proveedores de base de datos ni cambiar contratos compartidos fuera de la coordinación T001.

## Fase 3: US1 — Iniciar una sincronización a demanda (P1)

**Objetivo**: Super admin inicia el worker separado desde la API y consulta el resultado y conteos en el Hub. **Prueba independiente**: con puertos y datos sintéticos, simular el worker y verificar inicio, autorización, errores y conteos; para demostrar inicio real y datos aprobados se requiere resolver D02/D04/D05 y disponer de AUTH-01/02.

### Pruebas unitarias de US1

- [X] T012 [P] [US1] Crear `backend/tests/Hub.UnitTests/Sync/StartSynchronizationTests.cs` para inicio autorizado, rechazo de rol, conflicto de ejecución y fallo del lanzador; simular dependencias y no iniciar procesos reales.
- [ ] T013 [P] [US1] Crear `backend/tests/Hub.UnitTests/Sync/StudentSyncControllerTests.cs` para respuestas del contrato, `401`/`403`/`409`/`503`, consulta por ID y ausencia de datos sensibles, con las políticas de identidad simuladas.
- [X] T014 [P] [US1] Cubrir en `worker/tests/Hub.SyncWorker.UnitTests/HubSpotReaderTests.cs` y `HubSpotHttpSourceTests.cs` el pipeline, paginación de negocios no archivados y sus asociaciones, exclusión de archivados, 429/errores transitorios, página o asociaciones incompletas y métodos de solo lectura, usando respuestas sintéticas. La validación de la cuenta real sigue pendiente en T052.
- [X] T015 [P] [US1] Crear `worker/tests/Hub.SyncWorker.UnitTests/SyncWorkerTests.cs` para resultado completo/parcial/fallido, conteos mutuamente excluyentes de creados, contactos actualizados, existentes sin cambios y fallidos, agrupación de resultados y reporte mediante cliente API simulado; no tratar los elementos no leídos como procesados.
- [ ] T016 [P] [US1] Crear `frontend/src/app/admin/synchronization/synchronization-panel.test.tsx` para control de Super admin, carga, error, resultado y accesibilidad por teclado, con cliente de API simulado. Las pruebas cubren los estados y el foco del botón nativo; falta validar la activación por teclado en el navegador.

### Implementación de US1

- [X] T017 [US1] Crear `backend/src/Hub.Business/Sync/StartSynchronizationService.cs` para validar autorización mediante puerto, solicitar exclusión compartida e iniciar el worker por adaptador, devolver identificador y estados del contrato; con dobles antes de D05, sin habilitar lanzador real.
- [X] T018 [US1] Crear `backend/src/Hub.Business/Sync/GetSynchronizationService.cs` para consultar ejecución y conteos mediante puerto y autorización de servidor, respetando [data-model.md](data-model.md), `Ejecución de sincronización.estado` y [data-model.md](data-model.md), `Ejecución de sincronización.conteos`.
- [X] T019 [US1] Crear `worker/src/Hub.SyncWorker/HubSpot/HubSpotReader.cs` y `HubSpotHttpSource.cs` con lectura aislada del pipeline configurado para el ambiente, paginación de negocios no archivados y sus asociaciones, con exclusión de archivados, reintentos acotados y fallos explícitos; no filtrar por `periodo_de_ingreso` ni aplicar límites de negocio. El adaptador se probó con transporte sintético y una consulta real sin resultados; las validaciones de asociaciones y D02 siguen pendientes en T052. El límite de 10.000 resultados de búsqueda se informa como lectura incompleta.
- [ ] T020 [US1] Implementar en `worker/src/Hub.SyncWorker/HubSpot/HubSpotEligibilityFilter.cs` y cubrir con pruebas unitarias en `worker/tests/Hub.SyncWorker.UnitTests/HubSpotEligibilityFilterTests.cs` las reglas de `estado`, históricos no archivados y asociaciones; excluir archivados y otros pipelines. El filtro y las pruebas sintéticas están implementados; falta la validación funcional con datos autorizados y condiciones D02.
- [X] T021 [US1] Crear `worker/src/Hub.SyncWorker/Sync/SyncAttemptLogger.cs` y pruebas unitarias en `worker/tests/Hub.SyncWorker.UnitTests/SyncAttemptLoggerTests.cs` para registrar identificador de ejecución, intento, tipo de resultado y error sanitizado, sin claves ni datos personales innecesarios ni agregar telemetría o almacenamiento no aprobados. La política de retención sigue sujeta a TI.
- [ ] T022 [US1] Crear `worker/src/Hub.SyncWorker/Sync/SyncWorker.cs` para orquestar lectura completa y reporte a la API mediante interfaces y contratos propios; conectar el registro T021 a los eventos de fallo y reintento del lector T019, agrupar candidatos antes de evaluar activo único y reflejar resultados incompletos sin borrar registros por ausencia. La orquestación y la traza de fallos transitorios se prueban con dobles; falta conectar todos los errores y la validación real de activo tras D02.
- [ ] T023 [US1] Completar y validar el worker ejecutable. En Development la API inicia un proceso hijo en el mismo servidor y recibe candidatos por su salida privada; no se implementó un cliente HTTP interno. Falta validar el flujo con datos autorizados y acordar la identidad y configuración de ambientes compartidos en D05.
- [ ] T024 [US1] Completar y validar inicio y consulta versionados, DTOs y ProblemDetails conforme a `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md`. Los endpoints locales se registran en `Program.cs` solo en Development y requieren sesión real de Super admin; falta la validación funcional y la configuración para ambientes compartidos.
- [X] T025 [US1] Conectar `frontend/src/app/admin/synchronization/synchronization-client.ts` a la API del Hub mediante la sesión real, con tipos HTTP propios y errores sanitizados; no llamar directamente al worker ni recibir claves. El transporte se prueba con respuestas simuladas; la validación funcional local permanece en T048.
- [ ] T026 [US1] Completar `frontend/src/app/admin/synchronization/page.tsx` y `frontend/src/app/admin/synchronization/synchronization-panel.tsx` para inicio por Super admin, estados, conteos y errores accesibles y responsivos con el sistema visual; la autorización efectiva permanece en servidor. La navegación, lectura y sincronización se conectaron en Development; faltan validación funcional, accesibilidad manual y configuración de otros ambientes.
- [ ] T027 [US1] Validar estado recuperable y exclusión entre instancias. La implementación local usa `StudentSyncRun`, bloqueo de aplicación SQL y recuperación al consultar o iniciar otra ejecución; se generaron migración y SQL. Faltan pruebas de concurrencia, recuperación y pérdida de conexión contra SQL Server autorizado.
- [ ] T028 [US1] Validar el inicio autorizado y el canal al worker elegido en D05. En Development la API inicia un proceso hijo y recibe candidatos por su salida privada, sin endpoint interno de red; las pruebas sintéticas cubren la orquestación y parada. Falta validar contra SQL Server la detención por pérdida de rol, continuidad tras cierre de sesión, exclusión y recuperación, y definir la identidad operativa para otros ambientes.
- [ ] T029 [US1] Tras T023, T024, T027 y T028, componer los puertos y adaptadores aprobados exclusivamente en `backend/src/Hub.Api/Program.cs` y `worker/src/Hub.SyncWorker/Program.cs`, coordinando archivos compartidos según T001 y manteniendo deshabilitado el inicio real cuando falte una garantía o decisión.

## Fase 4: US2 — Conservar una identidad local por negocio (P1)

**Objetivo**: mantener una identidad por negocio con los dos IDs, conservar históricos y actualizar el contacto único sin perder vínculos. **Prueba independiente**: con repositorio simulado, procesar dos negocios de un contacto, repetir, variar contactos y observar resultados; el repositorio y las migraciones están implementados, pero falta validar su aplicación en una base autorizada.

### Pruebas unitarias de US2

- [ ] T030 [P] [US2] Crear `backend/tests/Hub.UnitTests/Students/SyncStudentIdentityTests.cs` para creación, repetición idempotente sin escrituras de actualización, contacto único cambiado y actualización exclusiva de ese ID con conservación de demás datos y vínculos; aplicar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y [data-model.md](data-model.md), `Estudiante.HubspotContactId`.
- [X] T031 [P] [US2] Cubrir en `backend/tests/Hub.UnitTests/Students/SyncStudentIdentityTests.cs` cero contactos, múltiples contactos distintos, etiquetas repetidas de un contacto y preservación de registros previos.
- [ ] T032 [P] [US2] Crear `backend/tests/Hub.UnitTests/Students/ActiveBusinessTests.cs` con los valores internos confirmados `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`, estado ausente o desconocido como fallo sin cambios, conflicto de múltiples activos dentro de SoyCambio y lectura incompleta. Comprobar que cada negocio activo en conflicto se cuenta como fallido y que otro activo en un pipeline distinto no se consulta ni genera conflicto. Las pruebas del validador están creadas; falta verificar que la integración no modifique registros rechazados.

### Implementación de US2

- [ ] T033 [US2] Crear `backend/src/Hub.Business/Students/SyncStudentIdentityService.cs` para aplicar [data-model.md](data-model.md), `Estudiante.HubspotDealId` y `Estudiante.HubspotContactId` mediante el puerto de persistencia: crear nuevos, no actualizar existentes con el mismo contacto, actualizar solo el ID de contacto si cambia, conservar demás datos y vínculos, y rechazar cero o varios contactos distintos. El servicio y las pruebas con dobles están creados; la conservación de vínculos y atomicidad reales deben verificarse en T035.
- [X] T034 [US2] Crear `backend/src/Hub.Business/Students/ActiveBusinessValidator.cs` para evaluar un conjunto completo de estados provistos por un puerto explícito, identificar `Activo` como valor interno activo, informar como fallido un estado vacío o desconocido, reportar conflictos sin elegir un negocio y rechazar conclusiones con lectura incompleta; el acceso real y la integración para impedir modificaciones esperan D02 y T037.
- [ ] T035 [US2] Validar `backend/src/Hub.Repositories/Students/StudentRepository.cs`, su atomicidad, unicidad y concurrencia para `Estudiante.HubspotDealId` y `Estudiante.HubspotContactId`. En SQL Server local se verificaron creación, repetición, cambio de contacto, conservación de identidad e índice único con datos sintéticos revertidos. Falta comprobar la ausencia de escritura para contacto sin cambios a nivel de SQL y la concurrencia.
- [X] T036 [US2] Diseñar y configurar estudiantes y resultados en el `HubDbContext` compartido; generar las migraciones EF con metadatos, snapshot y SQL idempotente `003-hub-01-estudiantes.sql` y `004-hub-01-ejecuciones.sql` en `base-de-datos/`. Las migraciones EF se aplicaron a `HubFM` local autorizado; la validación completa sigue en T035/T048.
- [ ] T037 [US2] Validar la aplicación de candidatos por la API mediante `SyncStudentIdentityService`. En Development los candidatos llegan por la salida privada del proceso hijo; la API verifica el rol y aplica cada cambio y conteo en una transacción serializable. Falta comprobar atomicidad, idempotencia y revocación contra SQL Server autorizado y resolver las condiciones aplicables de D02/D05.

## Fase 5: US3 — Consultar datos actuales del estudiante (P1)

**Objetivo**: una función autorizada obtiene el perfil CRM directamente de HubSpot cuando lo necesita, sin persistirlo. **Prueba independiente**: con identidad y cliente CRM simulados, verificar respuesta permitida y error de indisponibilidad; la lectura real y permisos por cartera dependen de D01/D02/D05.

### Pruebas unitarias de US3

- [ ] T038 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/GetStudentProfileTests.cs` para consulta en vivo en cada solicitud, IDs vigentes de negocio y contacto, permisos por registro en cada solicitud, mapeo de `contact.firstname`, `contact.cedula`, `deal.especialidad` y `deal.coordinador_a_cargo`, coincidencia del correo de HubSpot con el nombre de usuario del Hub sin verificación adicional, rechazo de edición por cartera propia ante coordinador desactivado o estado desconocido, correo no disponible o correspondencia ambigua, campos vacíos en respuesta correcta sin ocultar los demás e indisponibilidad ante fallo sin caché local; comprobar que otras autorizaciones se evalúan por sus propias reglas y usar dobles sin datos personales reales. Las reglas del servicio están probadas; falta comprobar el mapeo del adaptador y la integración con las demás autorizaciones.
- [ ] T039 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/StudentProfilesControllerTests.cs` para `401`/`403`/`404`/`502`/`503`, DTO filtrado y errores sin trazas o secretos, conforme al contrato acordado.
- [X] T040 [P] [US3] Crear `backend/tests/Hub.UnitTests/Students/HubSpotProfileClientTests.cs` para solicitar `firstname` y `cedula` al contacto, `especialidad` y `coordinador_a_cargo` al negocio, consultar el propietario por su `id` para obtener el correo y estado, incluso cuando `id` y `userId` sean distintos, filtrar campos adicionales y manejar propietario activo, desactivado o ausente, estado desconocido, correo ausente, fallos y reintentos acotados usando un transporte simulado; no acceder a HubSpot real.

### Implementación de US3

- [X] T041 [US3] Crear `backend/src/Hub.Business/Students/GetStudentProfileService.cs` para resolver identidad local vigente, autorizar por acción y registro en cada solicitud y consultar el perfil en vivo mediante el puerto sustituible con los IDs de negocio y contacto; comprobar que el usuario de HubSpot esté activo y comparar su correo con el nombre de usuario del Hub al evaluar cartera propia, sin exigir verificación adicional, y denegar ese motivo de edición ante usuario desactivado o estado desconocido, correo no disponible o correspondencia no única. La validación de acceso real espera D02; no implementar caché ni persistir nombre, identificación, especialidad o coordinación CRM.
- [ ] T042 [US3] Crear `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` como adaptador de solo lectura para `firstname` y `cedula` del contacto y `especialidad` y `coordinador_a_cargo` del negocio; usar este último como `id` de propietario para consultar su correo, con configuración de secretos por host y errores sanitizados. HUB-02 compuso el adaptador y comparte User Secrets localmente; falta validar el acceso real y configurar secretos en los demás ambientes. Los campos adicionales esperan D02.
- [ ] T043 [US3] HUB-02 implementó la ruta de perfil y DTO de solo lectura en `StudentsController`, con autorización de ambos roles conforme a ACC-02/03. Validar la consulta real y completar los contratos y permisos de edición cuando se definan las tareas correspondientes.
- [ ] T044 [US3] HUB-02 registró el cliente y la lectura de perfil en `backend/src/Hub.Api/Program.cs`, sin credenciales versionadas. Falta validar la integración real, configuración de otros ambientes y permisos adicionales antes de habilitar edición.

## Fase 6: Validación y documentación transversal

- [ ] T045 [P] Actualizar `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` con comandos efectivos del worker, configuración User Secrets de cada host y recuperación aprobada, sin valores secretos ni instrucciones de scheduler productivo.
- [ ] T046 [P] Documentar en `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md` los contratos finales acordados, autorización, errores, estado y reglas de revocación y concurrencia una vez resueltas las decisiones pertinentes; sincronizar OpenAPI de `backend/src/Hub.Api/Program.cs` y controladores después de T029/T044.
- [X] T047 Ejecutar las pruebas unitarias y comprobaciones de build/lint descritas en `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` desde `backend/`, `worker/` y `frontend/`; resultados con dobles registrados en la guía. La validación contra SQL Server y en navegador permanece en T048.
- [ ] T048 Tras D01/D02/D04/D05, T020, T021, credenciales y datos sintéticos autorizados, ejecutar la validación funcional manual de `specs/E03-acceso-y-estudiantes/HUB-01/quickstart.md` y registrar resultados y excepciones en ese mismo archivo; no activar ejecución nocturna ni modificar datos reales de HubSpot.
- [ ] T049 Revisar en `specs/E03-acceso-y-estudiantes/HUB-01/plan.md` y `specs/E03-acceso-y-estudiantes/HUB-01/spec.md` la trazabilidad de D01–D05, la decisión de implementación y su impacto; actualizar la documentación pertinente sin dar por aprobadas decisiones aún pendientes.
- [X] T050 Implementar `--preview` local de solo lectura con User Secrets del worker y resumen agregado, sin persistencia, autenticación del Hub ni escrituras CRM; no habilitar el worker programado ni endpoints de usuario.
- [X] T051 Probar el adaptador HTTP, la paginación, reintentos, errores sanitizados, argumentos, credencial ausente y resumen sin datos personales mediante respuestas sintéticas.
- [ ] T052 Con la service key configurada por la persona responsable y datos autorizados, ejecutar `--preview` y registrar únicamente el resultado agregado. Validar en D02 los accesos a asociaciones; una prueba local no aprueba persistencia, autorización ni producción.
- [ ] T053 Validar por separado el acceso real al perfil de contacto y negocio y al propietario de `coordinador_a_cargo`, con los permisos y campos autorizados. El comando `--preview` no consulta propiedades de perfil ni propietarios.
- [X] T054 Configurar el ID de pipeline por ambiente sin mover la service key fuera de User Secrets; usar el mismo valor en la búsqueda y el filtrado, detener la lectura si falta un ID válido y cubrir los ambientes y errores con datos sintéticos.
- [ ] T055 Reintegrar y verificar la página y submenú de administración con la sesión real para ejecutar la lectura local sin persistencia ni escritura CRM. El código y las pruebas con sesión simulada están conectados; falta la validación manual con cuenta y datos autorizados.
- [ ] T056 Reintegrar la conexión de la API de desarrollo al worker compilado con autorización real de Super admin, controles locales y respuestas sanitizadas. El endpoint y las pruebas aisladas están implementados; falta validar el recorrido funcional con la sesión real y datos autorizados.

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

- **D01** condiciona el impacto de alcance de almacenar solo IDs, consultar perfiles en vivo y no filtrar por período ni limitar automáticamente los registros. **D02** conserva validaciones de datos, accesos y propiedades; T020 no puede darse por validada con datos reales sin sus condiciones aplicables. **D03** queda para la futura programación nocturna. **D04** tiene modelo y repositorio implementados; las migraciones se aplicaron localmente y falta la validación integral de concurrencia. **D05** tiene un diseño e implementación locales de proceso hijo, exclusión y revocación; faltan validación funcional e identidad y configuración para ambientes compartidos. **D06** corresponde solo al caché futuro y no bloquea la consulta directa de HUB-01.
- **US1** se prueba aisladamente con un servicio de identidad simulado; la sincronización completa requiere integrar US2 mediante T037. **US2** se prueba sin interfaz con repositorio simulado. **US3** se prueba con identidad y CRM simulados, sin depender de la interfaz de US1.
- Las tareas dentro de cada fase siguen el orden pruebas → comportamiento → controlador/adaptador. La habilitación real requiere cerrar los bloqueos y no se deduce del éxito de las pruebas con dobles.

## Ejemplos de trabajo paralelo

- **US1**: T012, T013, T014, T015 y T016 se pueden preparar al completar fundamentos; cada una utiliza un archivo distinto. El desarrollo posterior coordina contratos antes de unir UI, API y worker.
- **US2**: T030, T031 y T032 cubren archivos de pruebas distintos y pueden prepararse en paralelo; T033 y T034 se integran después con T037.
- **US3**: T038, T039 y T040 pueden prepararse en paralelo. El controlador y el cliente se integran tras fijar contrato y política de acceso.
- La composición en `backend/src/Hub.Api/Program.cs`, `worker/src/Hub.SyncWorker/Program.cs`, las dependencias y los contratos compartidos tienen un responsable coordinado; no editarlos simultáneamente.

## Estrategia de implementación

El primer incremento demostrable es **US1 con datos y adaptadores simulados**, incluyendo el host separado y la interfaz. No se presenta como sincronización real completa. Después se integra US2 para identidad e idempotencia y US3 para consulta en vivo; cada historia conserva su prueba independiente. La demostración funcional con HubSpot y persistencia reales solo procede cuando las decisiones y autorizaciones aplicables estén resueltas. La programación nocturna, el alojamiento y el despliegue no forman parte de esta entrega.
