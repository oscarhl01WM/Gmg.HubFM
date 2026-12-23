# Plan de implementación: HUB-01 — Sincronización con HubSpot

**Rama Git real**: `MG_HUB-01_Sincronizar_negocios_y_contactos_hubspot` | **Fecha**: 2026-12-21 | **Especificación**: [spec.md](spec.md)

**Estado**: cerrada por decisión de la persona responsable el 2026-12-22. La sincronización manual y la lectura se comprobaron en el entorno local; las migraciones se aplicaron a la base local autorizada y la persistencia básica se validó con datos sintéticos. Las validaciones y trabajos no realizados se conservan como diferidos en [tasks.md](tasks.md). El cierre no constituye aprobación de producción.

## Resumen

HUB-01 ejecuta la sincronización manual en la API: consulta HubSpot, evalúa elegibilidad en Business y persiste identidades por negocio. El worker separado solo dispara la API y no consulta CRM ni SQL Server; se implementa temporalmente el inicio con cuenta Super admin exclusiva. La credencial de servicio limitada, su endpoint, la programación y la operación quedan pendientes. Se conserva el pipeline configurado por ambiente y la regla de un negocio activo por contacto dentro de SoyCambio.

La lectura local y la sincronización se realizan desde la API. La vista previa devuelve conteos sin persistir estudiantes ni escribir en HubSpot. La validación real de asociaciones y casos extremos sigue pendiente.

La página administrativa y los endpoints de Development usan la sesión real de Super admin. La API consulta HubSpot y procesa los candidatos sin ejecutar el worker. La confirmación anterior del flujo local corresponde a la arquitectura sustituida; debe validarse de nuevo el recorrido refactorizado, incluida concurrencia, recuperación y revocación.

## Contexto técnico

- **Lenguajes y versiones**: C#/.NET 10; TypeScript, Node.js 24, React y Next.js conforme a `frontend/package.json`.
- **Dependencias**: ASP.NET Core, Entity Framework Core como tecnología de acceso a datos, `Gmg.Common.Core` 1.1.6; integración CRM por HTTP con cliente aislado. Como `backend/NuGet.Config`, `backend/Directory.Packages.props` y `backend/global.json` no aplican automáticamente a una solución hermana `worker/`, coordinar para esta su configuración de fuentes, versiones y SDK, mantener NuGet Audit activo y no versionar credenciales. No se elige paquete adicional sin necesidad y revisión.
- **Persistencia**: EF Core con SQL Server y el diseño del esquema necesario de cada feature están autorizados por la constitución 4.0.0. `HubDbContext` incluye estudiantes y resultados de sincronización; existen repositorio, dos migraciones y sus scripts idempotentes en `base-de-datos/`. Los IDs externos son cadenas de hasta 450 caracteres; el de negocio tiene índice único y colación binaria. La lógica usa transacciones serializables para creación y cambio de contacto. Las migraciones EF se aplicaron localmente y se validaron operaciones básicas e índice único; falta validar concurrencia y la aplicación en otros ambientes autorizados.
- **Pruebas**: xUnit en backend y worker; Jest/React Testing Library para UI. La estrategia de integración/E2E permanece pendiente; la guía de validación propone comprobaciones funcionales sin adoptar una herramienta.
- **Escala**: el alcance original menciona hasta 160 estudiantes de la generación 2026–2027; la instrucción posterior no aplica filtro por período ni límite automático de estudiantes o negocios. Su impacto contractual queda pendiente en D01. Históricos no archivados separados; validar sus permisos, campos y asociaciones.
- **Rendimiento**: sin objetivo cuantitativo aprobado. UI asíncrona con estado y conteos; no prometer tiempo de finalización. Acordar límites y caducidad de ejecuciones antes de producción.
- **Extensión futura**: memoria caché para información de negocios y contactos de HubSpot con actualización prevista cada dos horas; fuera de la implementación de HUB-01. La lectura actual conserva el acceso directo por solicitud mediante un puerto sustituible. La semántica y operación del futuro caché esperan D06.
- **Restricciones**: API como límite de datos; servicios separados con contratos propios; autorización del servidor, mínimo acceso y datos; campos CRM de solo lectura; sin programación, Docker, despliegue o telemetría nuevos. No usar datos reales sin autorización.

## Comprobación de la constitución

**Versión revisada**: 4.0.0. El alcance de negocios se limita a SoyCambio y la regla de un activo por contacto se valida dentro de ese pipeline; se ignoran otros pipelines. La constitución autoriza implementar el esquema necesario por feature; existen integración de estudiantes y ejecución protegida solo en Development, pendientes de validación funcional. El acceso a la API usa la autenticación propia del Hub y no requiere control institucional adicional. Las conexiones reales y el despliegue siguen sujetos a validación institucional.

| Tema y principio | Evidencia y alcance | Antes de investigación | Después del diseño |
|---|---|---|---|
| Alcance y trazabilidad (I) | HUB-01, EST-01/05, aclaraciones; diferencia con PDF y consulta en vivo en D01. | Bloqueado D01 | Bloqueado D01 para impacto de alcance y contratos dependientes; pruebas sintéticas independientes posibles. |
| Datos y reglas (II) | ID de negocio único, contacto no único; historial y validación de activo; [data-model.md](data-model.md). | Pendiente D02, D04 | Diseñar e implementar persistencia por feature; validar reglas y asociaciones no resueltas y no borrar por ausencia. |
| Seguridad y privacidad (III) | Super admin en servidor; autorización por registro para perfil; secretos fuera del repo y logs. | Bloqueado D02, D05 | La sesión real y la comprobación de cuenta están integradas en Development; falta validar revocación contra SQL Server y completar la autorización por registro y la identidad operativa para otros ambientes. |
| Arquitectura (IV) | API → Business/Repositories; sincronización en API y worker limitado a disparar por HTTP. | Pendiente D04/D05 | Inicio manual y cliente temporal implementados; validación real y operación programada pendientes. |
| HubSpot y efectos externos (IV–V) | Solo lectura aprobada; pipeline, paginación, reintentos y fallos; sin IA ni escrituras CRM. | Bloqueado D02 | La lectura local real fue probada previamente; falta validar asociaciones, propietario y el flujo completo con persistencia. |
| Interfaz y accesibilidad (VI) | Botón administrativo y estados accesibles y responsivos; tokens y componentes locales; errores sin datos sensibles. | Cumple como diseño | La interfaz usa la sesión real en Development; faltan validación funcional y revisión manual de accesibilidad. |
| Pruebas y documentación (VII) | Casos unitarios, contratos, operación y guía; pruebas externas sujetas a estrategia acordada. | Cumple como planificación | Cumple como planificación; no afirmar validación funcional hasta ejecutarla tras desbloqueos. |

## Decisiones pendientes y dependencias

| ID y fuente | Decisión o conflicto | Responsable | Impacto y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado |
|---|---|---|---|---|---|---|
| HUB-01-D01, spec y HUB §2.1/3.3 | PDF propone guardar perfil y menciona una carga inicial de hasta 160 estudiantes de 2026–2027; las instrucciones posteriores conservan solo dos IDs, consultan en vivo y no filtran por período ni imponen límite automático. | Responsable del Hub y administración CRM | Impacto contractual, disponibilidad y contratos dependientes, incluida búsqueda HUB-02. | Definir puertos y validar con datos sintéticos. | Registrar aceptación del impacto por responsables. | Pendiente; instrucciones funcionales vigentes. |
| HUB-01-D02, spec y EST-01/05/07/09 | El responsable confirmó la lectura CRM de solo lectura y los campos de perfil `firstname`, `lastname`, `cedula`, `especialidad`, `coordinador_a_cargo` y `estado`; su presentación ya se verificó en una etapa anterior. Para el filtro inicial de HUB-02, la API obtiene el correo de la cuenta autenticada y consulta el propietario de HubSpot por correo; usa el `id` del propietario para compararlo con `coordinador_a_cargo`. | TI, administración HubSpot y responsable de negocio | El perfil y el filtro inicial de coordinación de HUB-02 dependen de resolver el propietario y asociar negocio y contacto; la validación real sigue pendiente. | Mantener el contrato, pruebas con dobles y trabajo de UI sin datos reales. | Durante la implementación de HUB-02, validar con configuración autorizada la consulta del propietario, el estado, las asociaciones y los perfiles; no escribir en HubSpot. | Campos y modo de lectura confirmados; ejecución de validación CRM asignada a HUB-02. |
| HUB-01-D03, spec y OTR-03 | Configurar horario, zona, reintentos programados y alojamiento para worker futuro; OTR-03 cubre envío saliente distinto. | TI/operación y CRM, propuestos | Programación/despliegue nocturnos bloqueados. | Worker ejecutable e inicio manual según D05. | Decisión operativa en la tarea futura. | Pendiente. |
| HUB-01-D04, constitución 4.0.0 IV | EF Core/SQL Server y el diseño del esquema por feature están autorizados. Se implementaron estudiantes, resultados de ejecución, repositorio y migraciones de HUB-01. | Equipo de la feature; TI para conexiones reales y aplicación en ambientes compartidos | La concurrencia aún requiere validación contra SQL Server; la exclusión entre ejecuciones también depende de D05. | Revisar migraciones y scripts idempotentes y validar con datos sintéticos según `base-de-datos/README.md`. | Validar la conexión y aplicación de scripts según ambiente; comprobar las garantías de ejecución de D05. | Migraciones aplicadas en `HubFM` local autorizado; operaciones básicas e índice único comprobados con datos sintéticos revertidos. |
| HUB-01-D05, constitución III–IV y FR-005/011 | La API ejecuta la sincronización; el worker la solicita temporalmente mediante una cuenta Super admin exclusiva. Se prevé una credencial de servicio propia y limitada. | Responsable de arquitectura y seguridad; coordinación con AUTH | El inicio manual permanece con Super admin y exclusión SQL. El inicio de servicio necesita identidad, custodia y registro del origen. | Validar el cliente temporal y definir operación y autenticación antes de programarlo. | Decisión solicitada en Codex el 2026-12-23; cliente temporal implementado, validación y operación automáticas pendientes. Véase la trazabilidad siguiente. |
| HUB-01-D06, instrucción posterior sobre caché | Para una tarea futura, definir el alcance de negocio/contacto y los detalles de la actualización prevista cada dos horas: mecanismo, referencia temporal, vencimiento y fallos; además de invalidación, seguridad, retención y comportamiento con múltiples instancias. | Responsable del Hub, TI/seguridad y administración CRM, propuestos | Bloquea implementar y habilitar el caché futuro; afecta expectativas de frescura, permisos y disponibilidad. No bloquea la consulta directa de HUB-01. | Aislar la lectura actual detrás de un puerto y mantener la autorización en el servicio por solicitud. | Decisión documentada en la futura feature; actualizar FR-007/008 y sus criterios antes de habilitar caché. | Pendiente para tarea futura; no se implementa caché en HUB-01. |

**Trazabilidad de HUB-01-D05 — 2026-12-23:** en la conversación de Codex de HUB-01 se indicó que el worker no debe contener lógica de negocio ni acceso a base de datos, y que la API debe ejecutar el mismo flujo para los inicios manual y programado. Posteriormente se autorizó implementar la llamada del worker con una cuenta Super admin exclusiva como solución temporal. Según la confirmación de la persona solicitante en esa conversación, **Marco Gamboa y Oscar Huertas aprobaron el cambio el 23 de diciembre de 2026**. Estas instrucciones sustituyen la decisión anterior de iniciar el worker como proceso hijo.

**Impacto:** el worker autentica una cuenta de usuario con todos los permisos de Super admin, no una identidad de servicio de permisos limitados. La API registra esa cuenta como iniciadora y vuelve a comprobar su estado y rol durante la ejecución. Quedan pendientes la custodia y rotación de la contraseña, la validación funcional y de seguridad, la programación y el despliegue, así como el diseño de la futura identidad de servicio y el registro de su origen. La aprobación del cambio arquitectónico no constituye autorización de producción ni sustituye las validaciones pendientes de TI.

Por decisión posterior del responsable, el alcance de la regla de un activo es SoyCambio y la revisión ignora totalmente otros pipelines. Esta decisión sustituye la interpretación global anterior; se conserva en D01 la gestión del impacto contractual que corresponda, sin exigir verificar otros pipelines.

## Diseño y secuencia de trabajo

1. **Contratos primero**: mantener [API y worker](contracts/api-y-worker.md) alineado con AUTH-01/02 y HUB-02. El contrato de la lista, búsqueda y perfil de HUB-02 está en `specs/E03-acceso-y-estudiantes/HUB-02/contracts/students-list.md`; los endpoints de sincronización de inicio y estado siguen limitados a Development.
2. **Lógica independiente**: definir modelos y puertos en `Hub.Models`/`Hub.Business`, y pruebas unitarias con dobles: pipeline, página incompleta, un contacto, múltiples contactos, cambio de contacto, activo duplicado, concurrencia y reintento. La validación de unicidad de activo solo opera cuando el mapeo y la lectura completa estén aprobados.
3. **Worker y CRM**: la API lee el pipeline y las asociaciones y Business aplica elegibilidad. El worker no consulta HubSpot ni accede a SQL Server; el disparador programado queda pendiente.
4. **API y persistencia**: los casos de uso están en Business, el acceso de datos en Repositories y `Program.cs` compone las dependencias. El contexto existente incluye estudiantes y ejecuciones, con migraciones y SQL idempotente en `base-de-datos/`. La API implementa la creación por ID de negocio y solo cambia `HubspotContactId` si corresponde; sus garantías transaccionales aún requieren validación en SQL Server autorizado.
5. **Inicio y consulta**: en Development Super admin inicia la sincronización en la API y consulta el resultado. La exclusión usa un bloqueo de aplicación de SQL Server; faltan validación integral y decisiones de operación.
6. **Perfil y UI**: el backend consulta HubSpot en vivo solo para los campos aprobados y previa autorización por acción y registro. El caso de uso consume un puerto de lectura con los IDs de negocio y contacto, implementado en HUB-01 por el adaptador directo; se podrá sustituir o envolver en la tarea futura sin vincular la autorización al proveedor. Crear control de sincronización con estados y conteos; no incluir lista completa HUB-02. En error de CRM, presentar indisponibilidad sin perfil local obsoleto.
7. **Validación y transferencia**: tras resolver las puertas aplicables, seguir [quickstart.md](quickstart.md), validar manualmente con datos sintéticos autorizados y actualizar documentación de operación, secretos y recuperación.

## Estructura prevista del proyecto

Rutas existentes y propuestas para implementación; los detalles compartidos deben coordinarse antes de repartir trabajo:

```text
backend/src/Hub.Models/Students/Student.cs
backend/src/Hub.Business/Students/                 # casos de uso, DTOs y puertos
backend/src/Hub.Business/Sync/                     # sincronización, resultados y puertos
backend/src/Hub.Repositories/Students/             # repositorio implementado; validación SQL pendiente
backend/src/Hub.Repositories/Persistence/HubDbContext.cs # contexto compartido existente
base-de-datos/Migraciones/                         # migraciones EF y snapshot compartidos
base-de-datos/                                     # SQL idempotente por migración
backend/src/Hub.Api/Program.cs                     # endpoints locales de sincronización
backend/src/Hub.Api/Controllers/StudentProfilesController.cs
backend/src/Hub.Api/Program.cs                     # composición compartida; coordinar AUTH
backend/tests/Hub.UnitTests/Students/
backend/tests/Hub.UnitTests/Sync/
worker/Hub.SyncWorker.sln                          # solución independiente existente
worker/src/Hub.SyncWorker/                         # disparador manual con cuenta temporal
worker/tests/Hub.SyncWorker.UnitTests/
frontend/src/app/admin/synchronization/             # ruta existente; falta integración completa
frontend/src/app/admin/synchronization/*.test.tsx
```

Los adaptadores de HubSpot pertenecen a la API y las reglas de sincronización a Business. Program.cs, la configuración y los contratos compartidos se coordinan en HUB-01 y con AUTH/HUB-02.

### Coordinación de archivos y dependencias

- HUB-01 coordina los contratos públicos y el futuro contrato de servicio con AUTH y HUB-02. La autenticación de usuarios se reutiliza para los endpoints locales; HUB-02 implementó la lectura de perfiles para ambos roles. La validación real y los permisos de edición por registro siguen pendientes.
- `backend/src/Hub.Api/Program.cs` pertenece a la composición compartida de la API; coordinar con AUTH-01/02 cualquier registro. No conectar endpoints funcionales antes de sus decisiones y controles.
- `backend/Directory.Packages.props` mantiene las versiones del backend; coordinar cambios de paquetes con las features que consuman la solución. El worker separado conserva configuración propia alineada y sin credenciales.
- `frontend/src/shared/components/app-shell/app-shell.tsx` es navegación compartida; coordinar su modificación con la feature responsable de la interfaz y no usar la visibilidad como autorización.
- El contrato de lista, búsqueda, filtro por coordinación y perfil afecta HUB-02. El owner ID se resuelve en servidor por el correo de la cuenta autenticada y no se expone al navegador. La validación con HubSpot real se ejecutará durante HUB-02; la sincronización y los endpoints internos siguen dependiendo de AUTH-01/02 y D05.

## Complejidad y límites

- El worker separado responde a la aclaración explícita. API y worker tienen identidades y configuración propias; una service key de HubSpot no autoriza llamadas internas al Hub.
- Lecturas paginadas pueden ser incompletas o eventualmente consistentes; no borrar por ausencia ni declarar completo un lote interrumpido. La detección de activos utiliza una vista completa del pipeline SoyCambio configurado e ignora totalmente otros pipelines; el Hub no exige ni verifica una regla global de activos entre pipelines.
- Resumen de conteos y arranque distribuido requieren estado recuperable y exclusión; tecnología y retención pendientes, no sustituidos por estado local de proceso.
- La API usa User Secrets para su lectura local de HubSpot. Las migraciones existentes se aplicaron en la base local autorizada; no se modifica el esquema en este cambio.

### Preparación para el caché futuro

- Mantener la autorización por acción y registro en el servicio antes de cada lectura, no dentro de una implementación de caché ni ligada a una respuesta anterior. La futura decisión D06 debe definir cómo verificar permisos y cambios de responsable con datos suficientemente actuales; no se cachean decisiones de acceso como sustituto de esa validación.
- Mantener la asociación vigente de `HubspotDealId` y `HubspotContactId` en el contrato de lectura para que un futuro caché pueda distinguir los datos de ambos objetos. Al cambiar el contacto, la futura implementación deberá impedir que el perfil del contacto anterior se devuelva para la nueva asociación; definir invalidación o claves y tratamiento de concurrencia en D06.
- La memoria caché prevista es temporal y distinta del registro persistente de estudiante que contiene los IDs. Su diseño futuro debe definir datos permitidos, aislamiento, tiempos, retención, protección, manejo de caída de HubSpot y datos vencidos; no se presupone almacenamiento distribuido, un proveedor o una política de datos obsoletos.
- La actualización prevista es cada dos horas; D06 aclarará si se aplica por entrada o mediante un proceso programado y qué sucede si una actualización falla. HUB-01 no registra temporizadores, caché ni infraestructura, y conserva el error de indisponibilidad de FR-008.
