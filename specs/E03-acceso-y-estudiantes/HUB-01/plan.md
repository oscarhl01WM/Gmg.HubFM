# Plan de implementación: HUB-01 — Sincronización con HubSpot

**Rama Git real**: `MG_HUB-01_Sincronizar_negocios_y_contactos_hubspot` | **Fecha**: 2026-12-21 | **Especificación**: [spec.md](spec.md)

**Estado**: implementación parcial y prueba local de lectura autorizada por el responsable; los bloqueos identificados permanecen para los comportamientos afectados. `setup-plan.sh` informó `HUB-01` como identificador de feature; la rama real se verificó con Git.

## Resumen

HUB-01 incorpora un worker ejecutable en una solución separada y una acción de Super admin que lo inicia a demanda. El worker lee negocios del pipeline configurado para el ambiente y contactos de HubSpot; crea mediante la API una identidad local por negocio nuevo. El responsable confirmó `default` para Development y Staging y `713763098` para Production. Los estudiantes existentes no se actualizan, salvo su `HubspotContactId` cuando cambia el contacto único asociado. El perfil restante se consulta en vivo al requerirse. El alojamiento, la programación diaria nocturna y el despliegue del worker son posteriores.

El responsable autorizó una prueba local de lectura real sin persistencia ni autenticación del Hub. El worker incluye un adaptador HTTP y un comando `--preview` que presenta solo conteos y no escribe datos; una consulta real del pipeline inicial completó la lectura y devolvió cero negocios, por lo que no validó asociaciones ni datos de negocios. La propiedad de negocio `estado` identifica un negocio activo con el valor interno `Activo`; un estado vacío o desconocido se informa y no modifica el registro. No se filtra por período de permanencia y se excluyen los deals archivados del pipeline por instrucción posterior del responsable. Permanecen pendientes la validación técnica de asociaciones, el esquema de persistencia, el control de acceso y la identidad del worker. Véanse [research.md](research.md), [data-model.md](data-model.md) y [contracts](contracts/).

El responsable autorizó además iniciar esa lectura desde una página de administración local con usuario administrador simulado. El navegador llama a la API de desarrollo y esta inicia el worker compilado; el resultado contiene solo conteos. Es una excepción temporal limitada a Development, sin persistencia ni autenticación del Hub, y no habilita la sincronización productiva ni resuelve D05. Las rutas se organizan en `src/app/admin`, `src/app/coordination` y `src/app/shared`; los componentes transversales en `src/shared/components` y las utilidades en `src/shared/utils`. Se coordinó el traslado de `AppShell` y el cambio de navegación con esta feature; AUTH y otras páginas deberán incorporar la identidad real cuando estén disponibles.

## Contexto técnico

- **Lenguajes y versiones**: C#/.NET 10; TypeScript, Node.js 24, React y Next.js conforme a `frontend/package.json`.
- **Dependencias**: ASP.NET Core, Entity Framework Core como tecnología de acceso a datos, `Gmg.Common.Core` 1.1.6; integración CRM por HTTP con cliente aislado. Como `backend/NuGet.Config`, `backend/Directory.Packages.props` y `backend/global.json` no aplican automáticamente a una solución hermana `worker/`, coordinar para esta su configuración de fuentes, versiones y SDK, mantener NuGet Audit activo y no versionar credenciales. No se elige paquete adicional sin necesidad y revisión.
- **Persistencia**: TI aprobó el proveedor de Entity Framework Core para SQL Server. Esquema final, conexión y migraciones siguen pendientes; no crear `DbContext` ni configuración real hasta su aprobación. `Estudiante` y estado de ejecución del diseño son conceptuales.
- **Pruebas**: xUnit en backend y worker; Jest/React Testing Library para UI. La estrategia de integración/E2E permanece pendiente; la guía de validación propone comprobaciones funcionales sin adoptar una herramienta.
- **Escala**: el alcance original menciona hasta 160 estudiantes de la generación 2026–2027; la instrucción posterior no aplica filtro por período ni límite automático de estudiantes o negocios. Su impacto contractual queda pendiente en D01. Históricos no archivados separados; validar sus permisos, campos y asociaciones.
- **Rendimiento**: sin objetivo cuantitativo aprobado. UI asíncrona con estado y conteos; no prometer tiempo de finalización. Acordar límites y caducidad de ejecuciones antes de producción.
- **Extensión futura**: memoria caché para información de negocios y contactos de HubSpot con actualización prevista cada dos horas; fuera de la implementación de HUB-01. La lectura actual conserva el acceso directo por solicitud mediante un puerto sustituible. La semántica y operación del futuro caché esperan D06.
- **Restricciones**: API como límite de datos; servicios separados con contratos propios; autorización del servidor, mínimo acceso y datos; campos CRM de solo lectura; sin programación, Docker, despliegue o telemetría nuevos. No usar datos reales sin autorización.

## Comprobación de la constitución

**Versión revisada**: 1.1.0. Resultado de diseño productivo: cumple en lo independiente; **bloqueado** para los comportamientos identificados. El responsable autorizó una excepción temporal para la lectura local de desarrollo con identidad simulada; no sustituye las garantías productivas de autenticación y autorización.

| Tema y principio | Evidencia y alcance | Antes de investigación | Después del diseño |
|---|---|---|---|
| Alcance y trazabilidad (I) | HUB-01, EST-01/05, aclaraciones; diferencia con PDF y consulta en vivo en D01. | Bloqueado D01 | Bloqueado D01 para impacto de alcance y contratos dependientes; pruebas sintéticas independientes posibles. |
| Datos y reglas (II) | ID de negocio único, contacto no único; historial y validación de activo; [data-model.md](data-model.md). | Bloqueado D02, D04 | Bloqueado D02/D04: estado, modelo y persistencia; no inferirlos ni borrar ausencias. El período no es filtro. |
| Seguridad y privacidad (III) | Super admin en servidor; cuenta de servicio independiente; autorización por registro para perfil; secretos fuera del repo y logs. | Bloqueado D02, D05 | Bloqueado D02/D05: integración de identidad y revocación por acordar; no habilitar endpoints funcionales sin protección. |
| Arquitectura (IV) | API → Business/Repositories; worker separado con contrato propio y acceso a datos por API. Sin Infrastructure ni proveedor prematuro. | Bloqueado D04/D05 | Bloqueado D04/D05 para persistencia, transporte e inicio real; puertos y lógica sintética pueden avanzar. |
| HubSpot y efectos externos (IV–V) | Solo lectura aprobada; pipeline, paginación, reintentos y fallos; sin IA ni escrituras CRM. | Bloqueado D02 | Bloqueado D02 para objetos/propiedades, servicio, permisos, datos y asociaciones; contratos y dobles sintéticos pueden avanzar. |
| Interfaz y accesibilidad (VI) | Botón administrativo y estados accesibles y responsivos; tokens y componentes locales; errores sin datos sensibles. | Cumple como diseño | Cumple como diseño; autorización real depende de D05. |
| Pruebas y documentación (VII) | Casos unitarios, contratos, operación y guía; pruebas externas sujetas a estrategia acordada. | Cumple como planificación | Cumple como planificación; no afirmar validación funcional hasta ejecutarla tras desbloqueos. |

## Decisiones pendientes y dependencias

| ID y fuente | Decisión o conflicto | Responsable | Impacto y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado |
|---|---|---|---|---|---|---|
| HUB-01-D01, spec y HUB §2.1/3.3 | PDF propone guardar perfil y menciona una carga inicial de hasta 160 estudiantes de 2026–2027; las instrucciones posteriores conservan solo dos IDs, consultan en vivo y no filtran por período ni imponen límite automático. | Responsable del Hub y administración CRM | Impacto contractual, disponibilidad y contratos dependientes, incluida búsqueda HUB-02. | Definir puertos y validar con datos sintéticos. | Registrar aceptación del impacto por responsables. | Pendiente; instrucciones funcionales vigentes. |
| HUB-01-D02, spec y EST-01/05/07/09 | El responsable confirmó permisos de lectura de negocios, contactos y usuarios y autorizó una prueba local de solo lectura. `coordinador_a_cargo` es de tipo Usuario de HubSpot: se consulta el propietario por su `id` y se compara su correo con el nombre de usuario del Hub sin verificación adicional. Si está desactivado o no se puede determinar su estado, no se concede edición por cartera propia. Definir campos adicionales y tratamiento de datos faltantes; validar acceso al propietario y su estado y lectura de propiedades y asociaciones de negocios no archivados. | TI, administración HubSpot y responsable de negocio | Sin validación técnica del acceso y de las asociaciones no hay sincronización real ni autorización de cartera completa. | Prueba local de lectura sin guardar ni modificar datos; cliente aislado y pruebas sintéticas. | Validar lectura del propietario y su estado y las asociaciones y definir manejo de datos faltantes. | Prueba local autorizada; validaciones técnicas pendientes, sin afirmar aprobación de producción. |
| HUB-01-D03, spec y OTR-03 | Configurar horario, zona, reintentos programados y alojamiento para worker futuro; OTR-03 cubre envío saliente distinto. | TI/operación y CRM, propuestos | Programación/despliegue nocturnos bloqueados. | Worker ejecutable e inicio manual según D05. | Decisión operativa en la tarea futura. | Pendiente. |
| HUB-01-D04, constitución IV | TI aprobó el proveedor EF Core para SQL Server, confirmado por el responsable en Codex el 2026-12-21. El responsable confirmó que todavía no existe un modelo definitivo aprobado; [data-model.md](data-model.md) contiene una propuesta conceptual para revisión. Faltan modelo final, conexión, restricciones/migraciones y persistencia de estados de ejecución. El eventual cambio de paquetes y configuración compartida debe coordinarse en esta feature/PR conforme a T001. | TI y responsables de datos, propuestos | Sin `DbContext`, conexión, migración ni implementación persistente hasta las aprobaciones restantes. La exclusión entre ejecuciones necesita una garantía adecuada al entorno. | Interfaces, pruebas sintéticas, contrato, DTOs y revisión de la propuesta conceptual. | Aprobación explícita de modelo, conexión y migraciones por TI y responsables. | Proveedor aprobado; no existe aún modelo definitivo aprobado y las demás decisiones siguen pendientes. |
| HUB-01-D05, constitución III–IV y FR-005/011 | Acordar autenticación de usuario y servicio, transporte y arranque del worker, estado recuperable, concurrencia y efecto de revocación durante la ejecución. | TI/seguridad y responsable de arquitectura, propuestos | Inicio real, endpoints protegidos y operación distribuida bloqueados; no se considera suficiente un proceso local o un bloqueo en memoria. | Diseñar y probar reglas de autorización y adaptadores simulados; contrato propuesto. | TI aprueba identidad, transporte, ciclo de vida, control de concurrencia y política de revocación; AUTH-01/02 disponibles. | Pendiente. |
| HUB-01-D06, instrucción posterior sobre caché | Para una tarea futura, definir el alcance de negocio/contacto y los detalles de la actualización prevista cada dos horas: mecanismo, referencia temporal, vencimiento y fallos; además de invalidación, seguridad, retención y comportamiento con múltiples instancias. | Responsable del Hub, TI/seguridad y administración CRM, propuestos | Bloquea implementar y habilitar el caché futuro; afecta expectativas de frescura, permisos y disponibilidad. No bloquea la consulta directa de HUB-01. | Aislar la lectura actual detrás de un puerto y mantener la autorización en el servicio por solicitud. | Decisión documentada en la futura feature; actualizar FR-007/008 y sus criterios antes de habilitar caché. | Pendiente para tarea futura; no se implementa caché en HUB-01. |

## Diseño y secuencia de trabajo

1. **Contratos primero**: acordar [API y worker](contracts/api-y-worker.md), campos de perfil, errores, responsabilidades y coordinación con AUTH-01/02 y HUB-02. El contrato es propuesta versionada, no endpoint existente.
2. **Lógica independiente**: definir modelos y puertos en `Hub.Models`/`Hub.Business`, y pruebas unitarias con dobles: pipeline, página incompleta, un contacto, múltiples contactos, cambio de contacto, activo duplicado, concurrencia y reintento. La validación de unicidad de activo solo opera cuando el mapeo y la lectura completa estén aprobados.
3. **Worker y CRM**: crear solución separada con modelos propios; leer el pipeline y asociaciones paginadas, sin filtrar por período, agrupar por contacto y detectar inconsistencias antes de aplicar cambios. Excluir los archivados: la búsqueda de HubSpot no los devuelve y no se realiza una consulta separada para obtenerlos. La ausencia de un negocio archivado no autoriza borrar su identidad local. Si no se pueden verificar pipeline, estado o asociaciones necesarias, informar la lectura incompleta o el fallo sin suponer éxito. Tras D02, activar la lectura real. Registrar ejecución, intentos, resultado y errores sanitizados sin secretos ni datos personales innecesarios; la retención espera definición de TI y no se añade telemetría. El worker accede a datos del Hub mediante la API y credencial de servicio aprobados.
4. **API y persistencia**: controlador HTTP fino, casos de uso en Business y acceso de datos en Repositories; `Program.cs` compone. La persistencia real, exclusión durable e integración con el worker esperan D04/D05. Crear por ID de negocio de forma atómica e idempotente; para una identidad existente, escribir únicamente `HubspotContactId` si su contacto único cambió, sin alterar otros datos ni vínculos. Si no cambia, no ejecutar actualización.
5. **Inicio y consulta**: Super admin solicita una ejecución; la API inicia el worker mediante un adaptador autorizado y devuelve una referencia de estado. El worker informa resultado por canal interno autorizado. La elección de transporte y garantía de una sola ejecución esperan D05; no definir ejecución distribuida en memoria como solución final.
6. **Perfil y UI**: el backend consulta HubSpot en vivo solo para los campos aprobados y previa autorización por acción y registro. El caso de uso consume un puerto de lectura con los IDs de negocio y contacto, implementado en HUB-01 por el adaptador directo; se podrá sustituir o envolver en la tarea futura sin vincular la autorización al proveedor. Crear control de sincronización con estados y conteos; no incluir lista completa HUB-02. En error de CRM, presentar indisponibilidad sin perfil local obsoleto.
7. **Validación y transferencia**: tras resolver las puertas aplicables, seguir [quickstart.md](quickstart.md), validar manualmente con datos sintéticos autorizados y actualizar documentación de operación, secretos y recuperación.

## Estructura prevista del proyecto

Rutas propuestas para implementación futura; no existen todavía y los detalles compartidos deben coordinarse antes de repartir trabajo:

```text
backend/src/Hub.Models/Students/Student.cs
backend/src/Hub.Business/Students/                 # casos de uso, DTOs y puertos
backend/src/Hub.Business/Sync/                     # sincronización, resultados y puertos
backend/src/Hub.Repositories/Students/             # solo tras D04
backend/src/Hub.Api/Controllers/StudentSyncController.cs
backend/src/Hub.Api/Controllers/StudentProfilesController.cs
backend/src/Hub.Api/Program.cs                     # composición compartida; coordinar AUTH
backend/tests/Hub.UnitTests/Students/
backend/tests/Hub.UnitTests/Sync/
worker/Hub.SyncWorker.sln                          # solución independiente propuesta
worker/src/Hub.SyncWorker/                         # host, cliente CRM y cliente API propios
worker/tests/Hub.SyncWorker.UnitTests/
frontend/src/app/admin/synchronization/             # ruta propuesta; confirmar navegación
frontend/src/app/admin/synchronization/*.test.tsx
```

El cliente de HubSpot para consultas de perfil en API y el del worker pueden tener modelos propios; decidir reutilización sin acoplar soluciones ni duplicar reglas de negocio. El archivo `frontend/src/shared/components/app-shell.tsx`, `Program.cs`, la configuración de paquetes, contratos HTTP y los mecanismos de identidad son puntos compartidos: acordar propiedad y cambios en la feature/PR antes de trabajo paralelo.

### Coordinación de archivos y dependencias

- HUB-01 mantiene en esta feature y su revisión la propuesta de contratos públicos e internos; AUTH-01/02 y HUB-02 deben revisar los cambios que afecten autenticación, permisos por registro y perfiles antes de implementar en paralelo o habilitar operaciones.
- `backend/src/Hub.Api/Program.cs` pertenece a la composición compartida de la API; coordinar con AUTH-01/02 cualquier registro. No conectar endpoints funcionales antes de sus decisiones y controles.
- `backend/Directory.Packages.props` mantiene las versiones del backend; coordinar cambios de paquetes con las features que consuman la solución. El worker separado conserva configuración propia alineada y sin credenciales.
- `frontend/src/shared/components/app-shell.tsx` es navegación compartida; coordinar su modificación con la feature responsable de la interfaz y no usar la visibilidad como autorización.
- Los contratos de perfil y búsqueda afectan HUB-02. Los endpoints internos y el inicio del worker dependen también de AUTH-01/02 y de D05; el documento de contrato sigue siendo una propuesta y no implica aprobación.

## Complejidad y límites

- El worker separado responde a la aclaración explícita. API y worker tienen identidades y configuración propias; una service key de HubSpot no autoriza llamadas internas al Hub.
- Lecturas paginadas pueden ser incompletas o eventualmente consistentes; no borrar por ausencia ni declarar completo un lote interrumpido. Para detectar varios activos por contacto se necesita una vista suficientemente completa y el mapeo D02.
- Resumen de conteos y arranque distribuido requieren estado recuperable y exclusión; tecnología y retención pendientes, no sustituidos por estado local de proceso.
- El worker incorpora `Microsoft.Extensions.Configuration.UserSecrets` para la prueba local solicitada; no se agregan migraciones ni configuración de persistencia. La prueba local no implica aprobación de producción ni de las decisiones pendientes.

### Preparación para el caché futuro

- Mantener la autorización por acción y registro en el servicio antes de cada lectura, no dentro de una implementación de caché ni ligada a una respuesta anterior. La futura decisión D06 debe definir cómo verificar permisos y cambios de responsable con datos suficientemente actuales; no se cachean decisiones de acceso como sustituto de esa validación.
- Mantener la asociación vigente de `HubspotDealId` y `HubspotContactId` en el contrato de lectura para que un futuro caché pueda distinguir los datos de ambos objetos. Al cambiar el contacto, la futura implementación deberá impedir que el perfil del contacto anterior se devuelva para la nueva asociación; definir invalidación o claves y tratamiento de concurrencia en D06.
- La memoria caché prevista es temporal y distinta del registro persistente de estudiante que contiene los IDs. Su diseño futuro debe definir datos permitidos, aislamiento, tiempos, retención, protección, manejo de caída de HubSpot y datos vencidos; no se presupone almacenamiento distribuido, un proveedor o una política de datos obsoletos.
- La actualización prevista es cada dos horas; D06 aclarará si se aplica por entrada o mediante un proceso programado y qué sucede si una actualización falla. HUB-01 no registra temporizadores, caché ni infraestructura, y conserva el error de indisponibilidad de FR-008.
