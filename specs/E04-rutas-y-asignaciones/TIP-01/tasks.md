# Tareas: TIP-01 — Crear tipos de actividad

**Insumos**: [especificación](spec.md), [plan](plan.md), [modelo de datos](data-model.md), [investigación](research.md), [contrato](contracts/api.md) y [guía de validación](quickstart.md).

**Convenciones**: `[P]` identifica tareas que pueden ejecutarse en paralelo dentro de su fase, tras completar sus dependencias y siempre que no compartan archivos. `[US1]`, `[US2]` y `[US3]` corresponden a las historias de la especificación. Las pruebas unitarias son obligatorias; no seleccionar herramientas de integración o extremo a extremo que no hayan sido aprobadas.

**Restricciones**: no crear actividades, capturar resultados, escribir en HubSpot ni habilitar el worker de estudiantes fuera de Development. Una consulta real a metadatos requiere validar antes los permisos del ambiente (`ACCESO-CRM`). Usar datos sintéticos y no registrar credenciales.

## Fase 1: Preparación

**Objetivo**: confirmar límites y puntos de integración antes de implementar.

- [ ] T001 Revisar y coordinar el contrato de búsqueda, creación, consulta, sincronización, permisos y errores de `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md` antes de repartir cambios en componentes compartidos.
- [ ] T002 [P] Revisar las guías instaladas pertinentes para rutas y componentes en `frontend/node_modules/next/dist/docs/` y las instrucciones de `frontend/AGENTS.md` antes de modificar el frontend.
- [ ] T003 [P] Revisar `base-de-datos/README.md`, los archivos de `base-de-datos/Migraciones/` y el último script para preparar una migración nueva y su SQL idempotente sin modificar archivos históricos.
- [ ] T049 Confirmar con administración de HubSpot y documentar con fuente verificable la comparación de nombres internos remotos, incluidas mayúsculas y minúsculas, para IDENTIDAD-CRM; definir casos de prueba para validación e índice SQL Server.
- [ ] T050 Confirmar y documentar con evidencia las señales que detectan opciones externas y permiten establecer si una lista está completa para OPCIONES-CRM; definir casos de prueba para lista vacía completa y respuesta de integridad indeterminada.

## Fase 2: Fundamentos compartidos

**Objetivo**: establecer modelo, persistencia e integración de metadatos para las tres historias. Completar esta fase antes de integrar los flujos.

### Pruebas unitarias

- [ ] T004 [P] Crear pruebas para normalización y unicidad de nombres, conservación de acentos, espacios extremos y casos Unicode en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypeNameTests.cs`, usando [data-model.md](data-model.md): `ActivityType.Name`, `ActivityType.InternalName` y `ActivityType.Claves normalizadas`.
- [ ] T005 [P] Crear pruebas de lectura de metadatos, mapeo `type`/`fieldType`, opciones ocultas, respuesta incompleta, 404, permisos, 429/5xx y cancelación en `backend/tests/Hub.UnitTests/ActivityTypes/HubSpotPropertyClientTests.cs` según `specs/E04-rutas-y-asignaciones/TIP-01/research.md`; cubrir con las señales documentadas en T050 una lista vacía completa y una respuesta de integridad indeterminada.
- [ ] T006 [P] Crear pruebas de persistencia y concurrencia simulada para reservas remotas, atomicidad con JSON y detección de versiones obsoletas en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypeRepositoryTests.cs`, con las reglas de [data-model.md](data-model.md): `ActivityType.SpecialProperties`, `ActivityType.Versión de concurrencia` e `Índice auxiliar de propiedades remotas.ActivityTypeId`.

### Implementación

- [ ] T007 Crear el modelo en `backend/src/Hub.Models/ActivityTypes/ActivityType.cs` con los campos y restricciones de [data-model.md](data-model.md): `ActivityType.Id`, `ActivityType.Name`, `ActivityType.InternalName`, `ActivityType.PropertyType`, `ActivityType.SpecialProperties`, `ActivityType.Claves normalizadas` y `ActivityType.Versión de concurrencia`.
- [ ] T008 Crear los modelos JSON en `backend/src/Hub.Models/ActivityTypes/SpecialProperty.cs` y `backend/src/Hub.Models/ActivityTypes/ActivityOption.cs`, conforme a [data-model.md](data-model.md): `SpecialProperty.identificador estable`, `SpecialProperty.name`, `SpecialProperty.propertyType`, `SpecialProperty.isLocal`, `SpecialProperty.isRequiredForCompletion`, `SpecialProperty.internalName`, `SpecialProperty.options`, `Opción de propiedad especial.value`, `Opción de propiedad especial.label` y `Opción de propiedad especial.isActive`.
- [ ] T009 Crear la reserva de nombres remotos en `backend/src/Hub.Models/ActivityTypes/RemotePropertyReservation.cs` conforme a [data-model.md](data-model.md): `Índice auxiliar de propiedades remotas.nombre interno` e `Índice auxiliar de propiedades remotas.ActivityTypeId`.
- [ ] T010 Definir los puertos de lectura de metadatos y persistencia, y los DTOs internos en `backend/src/Hub.Business/ActivityTypes/ActivityTypeContracts.cs`, siguiendo `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md`. El DTO de entrada debe distinguir un `isRequiredForCompletion` omitido de `false` hasta completar la validación.
- [ ] T011 Implementar el cliente de metadatos de negocios, el mapeo documentado y el manejo seguro de respuestas y reintentos en `backend/src/Hub.Api/ActivityTypes/HubSpotPropertyClient.cs`; aplicar las señales documentadas en T050 y no imprimir ni devolver la credencial.
- [ ] T012 Configurar entidades, JSON, índices únicos, colación explícita, FK y control de concurrencia en `backend/src/Hub.Repositories/Persistence/HubDbContext.cs`, aplicando [data-model.md](data-model.md): `ActivityType.Name`, `ActivityType.InternalName`, `ActivityType.PropertyType`, `ActivityType.SpecialProperties`, `ActivityType.Claves normalizadas`, `ActivityType.Versión de concurrencia` e `Índice auxiliar de propiedades remotas.nombre interno`.
- [ ] T013 Implementar persistencia atómica de tipo y reservas, lectura y detección de conflictos en `backend/src/Hub.Repositories/ActivityTypes/ActivityTypeRepository.cs`, conforme a [data-model.md](data-model.md): `ActivityType.SpecialProperties`, `ActivityType.Versión de concurrencia`, `Índice auxiliar de propiedades remotas.nombre interno` e `Índice auxiliar de propiedades remotas.ActivityTypeId`.
- [ ] T014 Generar la migración EF en `base-de-datos/Migraciones/`, su archivo designer y `base-de-datos/Migraciones/HubDbContextModelSnapshot.cs` para el esquema definido en T012, sin alterar migraciones existentes.
- [ ] T015 Generar el siguiente script SQL idempotente disponible en `base-de-datos/006-tip-01-tipos-actividad.sql` —ajustar el consecutivo si ya está ocupado— y revisar su equivalencia con T014 según `base-de-datos/README.md`.
- [ ] T016 Registrar el repositorio, el cliente y sus contratos en `backend/src/Hub.Api/Program.cs`, usando la configuración segura existente `HubSpot:ServiceKey` y preservando el aislamiento de los procesos de estudiantes.

**Punto de control**: se dispone de un modelo, lectura de metadatos y persistencia verificables; no se requiere acceso real a HubSpot para las pruebas con dobles.

## Fase 3: Historia 1 — Crear un tipo desde HubSpot (P1, MVP)

**Objetivo**: un Super admin busca una propiedad principal y crea un tipo persistido.

**Prueba independiente**: buscar una propiedad admitida con un doble de HubSpot, crear el tipo y recuperarlo; comprobar errores para inexistente, no soportada o duplicada y que no se guardan opciones principales.

### Pruebas unitarias

- [ ] T017 [P] [US1] Cubrir búsqueda, revalidación al guardar, falta de propiedad, tipo no soportado, errores del proveedor, duplicados y ausencia de opciones principales en `backend/tests/Hub.UnitTests/ActivityTypes/CreateActivityTypeTests.cs`.
- [ ] T018 [P] [US1] Cubrir el contrato de búsqueda, creación y consulta, incluidos 401/403 y respuestas seguras, en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypesControllerTests.cs`.
- [ ] T019 [P] [US1] Cubrir búsqueda, datos de solo lectura, mensajes y guardado en `frontend/src/app/admin/activity-types/activity-type-form.test.tsx`.

### Implementación

- [ ] T020 [US1] Implementar búsqueda y creación del tipo con relectura de HubSpot, validación y manejo de duplicados en `backend/src/Hub.Business/ActivityTypes/CreateActivityTypeService.cs`, aplicando [data-model.md](data-model.md): `ActivityType.Name`, `ActivityType.InternalName`, `ActivityType.PropertyType` y `ActivityType.SpecialProperties`.
- [ ] T021 [US1] Crear búsqueda, POST y consulta por ID en `backend/src/Hub.Api/Controllers/ActivityTypesController.cs`, con autorización SuperAdmin, DTOs, errores documentados y OpenAPI según `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md`.
- [ ] T022 [US1] Registrar `CreateActivityTypeService` y los servicios de consulta en `backend/src/Hub.Api/Program.cs`, conservando la composición y autorización existentes.
- [ ] T023 [P] [US1] Crear el cliente autenticado y los tipos de respuesta en `frontend/src/app/admin/activity-types/activity-types-client.ts`, usando el contrato de `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md`.
- [ ] T024 [US1] Crear la ruta y formulario en `frontend/src/app/admin/activity-types/page.tsx`, `frontend/src/app/admin/activity-types/activity-type-form.tsx` y `frontend/src/app/admin/activity-types/activity-type-form.module.css`, con búsqueda, estado de carga, errores y datos remotos de solo lectura.
- [ ] T025 [US1] Agregar la entrada de tipos y pruebas de visibilidad por sesión en `frontend/src/shared/components/session-navigation/session-navigation.tsx` y `frontend/src/shared/components/session-navigation/session-navigation.test.tsx`; adaptar el menú actualmente oculto en producción para que SuperAdmin pueda acceder a TIP-01 sin habilitar el proceso de estudiantes fuera de Development.
- [ ] T051 [US1] Probar el listado y su autorización, incluida una lista vacía, en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypesControllerTests.cs`, coordinando el archivo con T018.
- [ ] T052 [US1] Implementar la consulta y el listado autorizado de tipos en el repositorio, servicio y `backend/src/Hub.Api/Controllers/ActivityTypesController.cs` según `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md`.
- [ ] T053 [US1] Implementar la lista, estado vacío y navegación al detalle de un tipo creado en `frontend/src/app/admin/activity-types/`, con pruebas de esos recorridos.

**Punto de control**: US1 puede demostrarse sin propiedades especiales ni sincronización de tipos.

## Fase 4: Historia 2 — Configurar propiedades especiales (P1)

**Objetivo**: crear un tipo con propiedades locales o vinculadas, conservando su configuración y unicidad.

**Prueba independiente**: crear un tipo con una propiedad local de texto y otra vinculada con opciones; consultarlo y verificar origen, configuración y rechazo de una propiedad remota ya asignada.

### Pruebas unitarias

- [ ] T026 [P] [US2] Cubrir propiedades locales y remotas, tipos admitidos, ausencia de `internalName` local, revalidación, origen inmutable, duplicados remotos y valores booleanos explícitos, ausentes o inválidos de obligatoriedad para completar en `backend/tests/Hub.UnitTests/ActivityTypes/SpecialPropertyTests.cs`.
- [ ] T027 [P] [US2] Cubrir agregar campos locales o remotos, selección explícita de obligatoriedad para completar, búsqueda, opciones de solo lectura, errores y restricciones de origen en `frontend/src/app/admin/activity-types/special-properties-form.test.tsx`.
- [ ] T054 [US2] Probar la deserialización y validación de `POST /activity-types` en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypesControllerTests.cs`. Para propiedades locales y vinculadas, comprobar que `isRequiredForCompletion: true` y `false` se aceptan y conservan, y que omitirlo, enviar `null` o un valor no booleano se rechaza sin guardar el tipo. Cubrir mediante pruebas unitarias tanto la deserialización y el estado de validación como el componente de ASP.NET Core que transforma los errores de entrada en una respuesta `400`, usando contextos sintéticos y dependencias aisladas. Registrar que estas pruebas no verifican el recorrido HTTP completo. Coordinar el archivo con T018 y T051.

### Implementación

- [ ] T028 [US2] Extender `backend/src/Hub.Business/ActivityTypes/CreateActivityTypeService.cs` para validar y guardar propiedades locales y metadatos remotos sin confiar en el cliente, según [data-model.md](data-model.md): `SpecialProperty.name`, `SpecialProperty.propertyType`, `SpecialProperty.isLocal`, `SpecialProperty.isRequiredForCompletion`, `SpecialProperty.internalName` y `SpecialProperty.options`.
- [ ] T029 [US2] Integrar la reserva única de propiedades vinculadas y el guardado sin cambios parciales ante conflicto en `backend/src/Hub.Repositories/ActivityTypes/ActivityTypeRepository.cs`, conforme a [data-model.md](data-model.md): `Índice auxiliar de propiedades remotas.nombre interno` e `Índice auxiliar de propiedades remotas.ActivityTypeId`.
- [ ] T030 [US2] Extender los DTOs y la consulta en `backend/src/Hub.Api/Controllers/ActivityTypesController.cs` para devolver la configuración y opciones de propiedades especiales de acuerdo con [data-model.md](data-model.md): `SpecialProperty.identificador estable`, `SpecialProperty.name`, `SpecialProperty.propertyType`, `SpecialProperty.isLocal`, `SpecialProperty.isRequiredForCompletion`, `SpecialProperty.internalName`, `SpecialProperty.options`, `Opción de propiedad especial.value`, `Opción de propiedad especial.label` y `Opción de propiedad especial.isActive`.
- [ ] T031 [US2] Implementar el editor previo al guardado en `frontend/src/app/admin/activity-types/special-properties-form.tsx` y conectarlo en `frontend/src/app/admin/activity-types/activity-type-form.tsx`, distinguiendo propiedades locales y búsquedas en HubSpot y solicitando para cada una si es requerida u opcional para completar la actividad.

**Punto de control**: US2 se verifica sobre el tipo creado por US1; no requiere implementar actividades ni registro de valores de teléfono.

## Fase 5: Historia 3 — Sincronizar y revisar resultados (P2)

**Objetivo**: actualizar nombres y opciones de propiedades vinculadas de forma independiente de estudiantes, conservando resultados parciales.

**Prueba independiente**: sincronizar datos simulados con opciones nuevas, renombradas, ocultas y reactivadas, junto con un fallo; verificar estado persistido y resumen por propiedad sin iniciar el worker de estudiantes.

### Pruebas unitarias

- [ ] T032 [P] [US3] Cubrir reconciliación por valor interno, etiquetas, opciones ocultas y ausentes, reactivación, respuestas incompletas e idempotencia en `backend/tests/Hub.UnitTests/ActivityTypes/ReconcileOptionsTests.cs`.
- [ ] T033 [P] [US3] Cubrir fallos parciales, cambio de tipo, conflicto de nombre, concurrencia, conservación de la obligatoriedad para completar y conteos de todos los estados en `backend/tests/Hub.UnitTests/ActivityTypes/SynchronizeActivityTypesTests.cs`.
- [ ] T034 [P] [US3] Cubrir autorización, errores sanitizados y contrato del resultado en `backend/tests/Hub.UnitTests/ActivityTypes/ActivityTypeSynchronizationsControllerTests.cs`.
- [ ] T035 [P] [US3] Cubrir pestañas, botones independientes, resumen y acceso por ambiente en `frontend/src/app/admin/synchronization/activity-type-synchronization.test.tsx`.

### Implementación

- [ ] T036 [US3] Implementar la reconciliación sin eliminar historial en `backend/src/Hub.Business/ActivityTypes/ReconcileOptions.cs`, conforme a [data-model.md](data-model.md): `Opción de propiedad especial.value`, `Opción de propiedad especial.label` y `Opción de propiedad especial.isActive`.
- [ ] T037 [US3] Implementar el servicio de sincronización en `backend/src/Hub.Business/ActivityTypes/SynchronizeActivityTypesService.cs`, con lectura fuera de transacción, actualizaciones por propiedad, reintentos acotados, conservación de [data-model.md](data-model.md): `SpecialProperty.isRequiredForCompletion`, y resultado de [data-model.md](data-model.md): `Resultado de sincronización.status`, `Resultado de sincronización.total`, `Resultado de sincronización.updated`, `Resultado de sincronización.unchanged`, `Resultado de sincronización.failed` y `Resultado de sincronización.errors`.
- [ ] T038 [US3] Agregar las operaciones de actualización con control de versión y transacción corta en `backend/src/Hub.Repositories/ActivityTypes/ActivityTypeRepository.cs`, siguiendo [data-model.md](data-model.md): `ActivityType.Name`, `ActivityType.SpecialProperties` y `ActivityType.Versión de concurrencia`.
- [ ] T039 [US3] Crear `backend/src/Hub.Api/Controllers/ActivityTypeSynchronizationsController.cs` y registrar el servicio en `backend/src/Hub.Api/Program.cs`, siguiendo `specs/E04-rutas-y-asignaciones/TIP-01/contracts/api.md` y sin invocar el worker de estudiantes.
- [ ] T040 [P] [US3] Implementar el cliente de sincronización de tipos y sus pruebas de respuesta en `frontend/src/app/admin/synchronization/activity-type-synchronization-client.ts` y `frontend/src/app/admin/synchronization/activity-type-synchronization-client.test.ts`.
- [ ] T041 [US3] Implementar pestañas accesibles y resumen por propiedad en `frontend/src/app/admin/synchronization/page.tsx`, `frontend/src/app/admin/synchronization/activity-type-synchronization.tsx` y `frontend/src/app/admin/synchronization/activity-type-synchronization.module.css`, conservando la restricción Development de estudiantes y vista previa.

**Punto de control**: una falla por propiedad no revierte otras actualizaciones; los botones de estudiantes y tipos inician únicamente su propio proceso.

## Fase 6: Cierre y verificaciones transversales

- [ ] T042 [P] Actualizar `docs/insumos/reglas-negocio-y-decisiones-tecnicas.md` con el flujo y tipos acordados para TIP-01, distinguiendo explícitamente las reglas y tareas futuras.
- [ ] T043 [P] Actualizar `docs/insumos/modelo-datos-borrador.md` con columnas, JSON, reserva auxiliar, estado de opciones y límites de alcance de TIP-01.
- [ ] T044 Documentar configuración por ambiente, User Secrets, scopes por validar, uso y limitaciones del proceso manual en `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md` y la documentación operativa pertinente, sin valores reales.
- [ ] T045 Ejecutar los comandos de backend y frontend de `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md` y registrar resultados, cobertura de reglas y cualquier prueba no ejecutada en `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md`.
- [ ] T046 Verificar en una base sintética autorizada restricciones, concurrencia, equivalencia de migración y SQL y ejecución idempotente según `base-de-datos/README.md`; si no hay ambiente autorizado, dejarlo expresamente pendiente en `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md`.
- [ ] T047 Validar navegación con teclado, foco, estados y presentación responsiva de `frontend/src/app/admin/activity-types/page.tsx` y `frontend/src/app/admin/synchronization/page.tsx`, y registrar la evidencia en `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md`.
- [ ] T048 Confirmar con TI y administración de HubSpot los permisos de lectura de metadatos antes de habilitar la conexión real en cada ambiente y registrar el resultado sin secretos en `specs/E04-rutas-y-asignaciones/TIP-01/quickstart.md`.

## Dependencias y orden

- **Fase 1 → fase 2 → US1 → US2 → US3 → cierre.** Las confirmaciones T049 y T050 bloquean únicamente el trabajo afectado que se indica abajo; los componentes independientes pueden avanzar. US2 extiende la creación de US1; US3 necesita tipos existentes y, para probar opciones, propiedades especiales de US2. Se pueden usar dobles o datos preparados para validar por separado los casos de US3, pero no se considera completa sin sus dependencias.
- T049 precede a la implementación de la unicidad de reservas en T009, T012 y T013; si la regla no se confirma, el trabajo afectado permanece bloqueado. T050 precede a los casos de T005 y al comportamiento de T011 que acepta listas de opciones como completas; mientras tanto pueden avanzar los componentes independientes.
- T007–T010 preceden a la configuración y persistencia; T012 precede a T014 y T015. No generar SQL antes de revisar la migración.
- T010 precede a T011 y T013; T016 registra los componentes disponibles. T020–T022 preceden a la integración final de T024.
- T028 precede a T029–T031; T036 precede a T037, y T037–T039 preceden a la integración de T041. T040 puede desarrollarse en paralelo con backend usando el contrato acordado.
- T018, T051 y T054 se coordinan por compartir archivo; T052 precede a la integración final de T053.
- T042 y T043 pueden prepararse en paralelo tras confirmar el diseño. T044 precede al registro de resultados de T045–T048 para evitar ediciones simultáneas de `quickstart.md`.
- `Program.cs`, `HubDbContext.cs`, `ActivityTypeRepository.cs`, `ActivityTypesController.cs`, navegación compartida y `quickstart.md` se modifican secuencialmente o con un responsable coordinador; no asignar el mismo archivo a varias tareas paralelas.

## Ejemplos de ejecución paralela

- **Fundamentos**: T004, T005 y T006 usan archivos de prueba diferentes; T002 y T003 revisan áreas independientes.
- **US1**: T017, T018 y T019 preparan pruebas en archivos distintos. T023 puede avanzar con el contrato acordado mientras se implementa el backend, antes de conectar T024.
- **US2**: T026 y T027 cubren backend y frontend en archivos diferentes; T028–T031 se integran después en orden por sus archivos compartidos.
- **US3**: T032–T035 preparan pruebas independientes y T040 desarrolla el cliente en archivos propios; el servicio, repositorio y controlador se integran en el orden indicado.

## Estrategia de implementación

1. Completar fundamentos y US1 como primer incremento verificable: creación y consulta segura de un tipo sin propiedades especiales.
2. Agregar US2 para configurar propiedades locales o vinculadas durante la creación, con validaciones y unicidad transaccional.
3. Agregar US3 para sincronización independiente y resultados parciales; ejecutar las verificaciones transversales y registrar las condiciones pendientes por ambiente.
