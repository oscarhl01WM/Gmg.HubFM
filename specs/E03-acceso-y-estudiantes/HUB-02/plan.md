# Plan de implementación: HUB-02

**Estado:** implementación terminada por decisión del responsable. Permanece pendiente la validación con HubSpot autorizado y el diagnóstico del 503 observado al volver a la lista. Una caché de lista con refresco cada hora se considera para trabajo posterior.

**Feature**: HUB-02 | **Fecha**: 2026-12-22 | **Spec**: [spec.md](spec.md)

## Resumen

HUB-02 ofrece a Super admin y Coordinación una lista paginada y una ficha de estudiantes de solo lectura. La lista combina estado actual de HubSpot con identidad sincronizada, ofrece filtros individuales por columna textual y filtra coordinación desde el encabezado. Coordinación inicia con su propia cartera; Super admin inicia sin filtro de coordinación. La ficha incluye correo y teléfono, y obtiene especialidad con prioridad `especialidad_tecnico` y fallback a `especialidad`. Los perfiles se consultan en vivo, sin caché ni escrituras a HubSpot.

## Contexto técnico

**Lenguaje y plataforma**: TypeScript con Next.js/React y C# con .NET 10.

**Dependencias principales**: API ASP.NET Core, `Gmg.Common.Core` 1.1.6, cliente HTTP de HubSpot, frontend Next.js y sus componentes compartidos.

**Persistencia**: SQL Server conserva referencias locales a negocios y contactos sincronizados. HUB-02 no añade tablas ni persiste copias de perfil; los valores CRM se leen al consultar.

**Pruebas**: xUnit para backend y Jest/React Testing Library para frontend. La estrategia de pruebas de integración/E2E sigue pendiente; la validación real autorizada se ejecutará durante la implementación de HUB-02.

**Rendimiento**: no hay objetivo numérico aprobado. Las lecturas CRM mantienen concurrencia limitada; la búsqueda cubre los registros antes de paginar y se validará con datos autorizados.

**Restricciones**: la API obtiene la identidad de la sesión en el servidor; el navegador no envía el correo de Coordinación ni recibe IDs de HubSpot. La autorización sigue vigente por acción y registro conforme a ACC-02/03. No se realizan escrituras a CRM.

**Escala y alcance**: una fila por negocio sincronizado del pipeline SoyCambio configurado. La página conserva el tamaño actual de 20 filas; el estado inicia en `Activo`. Los filtros de columna, estado y coordinación se aplican antes de paginar y se conservan al cambiar de página. «Limpiar filtros» devuelve página y filtros a sus valores iniciales por rol.

## Diseño acordado

- `GET /api/v1/students` recibe `state`, `page`, un mapa de filtros de columna y, cuando se usa, `coordination`. El contrato detallado está en [contracts/students-list.md](contracts/students-list.md).
- Cada columna textual visible tiene un filtro libre independiente; los filtros se evalúan sin distinguir mayúsculas/minúsculas y se combinan con AND en el conjunto completo antes de la paginación. Una columna textual futura expone su propio filtro. Las selecciones se conservan al paginar.
- El estado se elige en un control separado de la tabla. El filtro de coordinación se coloca en el encabezado de esa columna. El filtro por coordinación funciona como filtro de lectura y no concede ni restringe autorización.
- «Limpiar filtros» deja vacíos los filtros de texto, restaura el estado `Activo`, devuelve la coordinación a su valor inicial por rol y cambia a la página `1`.
- La respuesta de la lista devuelve la etiqueta visible de coordinación efectivamente aplicada, o `null` si no hay filtro, para que el encabezado represente el filtro inicial del rol.
- Para Coordinación, la API obtiene el correo de la cuenta autenticada del Hub, consulta HubSpot mediante `GET /crm/v3/owners?email={email}` y compara el `id` del propietario resultante con `deal.coordinador_a_cargo`. La consulta usa la identidad del servidor, no un correo enviado por el navegador. Super admin no recibe filtro de coordinación inicial; ambos roles conservan lectura conforme a ACC-02/03.
- El nombre visible se forma con `contact.firstname` y `contact.lastname`. La especialidad usa primero `deal.especialidad_tecnico` y, si está vacía, `deal.especialidad`. La ficha obtiene correo desde `contact.email` y teléfono desde `contact.telefono_celular`; estos datos no se envían en la lista. La identidad de tabla y ficha conserva el ID local opaco; ningún ID CRM pasa al navegador.
- La lectura CRM de la lista solicita únicamente los campos de contacto usados por sus columnas (`firstname`, `lastname`, `cedula`). La ficha consulta además `email` y `telefono_celular`. Ambas lecturas incluyen las propiedades de negocio necesarias para especialidad y coordinación.
- La ficha presenta la etiqueta verde «Ficha de estudiante» y el nombre junto a sus iniciales dentro de la tarjeta; coordinación aparece en la cuadrícula de datos. La composición se inspira en la referencia adjunta y conserva la consulta de solo lectura, sin pestañas de notas ni selector de ruta.
- La respuesta CRM vacía se presenta como «No disponible»; un fallo de consulta se presenta como indisponibilidad. No se sustituye una lectura fallida por datos locales ni se habilita caché en esta tarea.

## Revisión de constitución

**Versión revisada**: 4.0.0.

| Principio | Solución | Estado |
|---|---|---|
| I. Alcance verificable | Sigue HUB-02 y EST-06; búsqueda, coordinación y estado quedan descritos en spec y contrato; se preserva la lectura aprobada. | Cumple; impacto contractual de D01 permanece registrado en HUB-01. |
| II. Datos e identidad | Cada fila representa un negocio; los campos de contacto y negocio permanecen diferenciados; especialidad aplica fallback documentado y la coordinación proviene de `coordinador_a_cargo`. | Cumple; validación CRM real se hace durante HUB-02. |
| III. Seguridad y privacidad | Acceso por rol/registro en el servidor, búsqueda de propietario por correo de la cuenta autenticada, sin IDs CRM en navegador ni datos sensibles en logs. | Cumple como diseño; validación con configuración autorizada pendiente. |
| IV. Arquitectura | Se amplían API, Business y frontend existentes; no se crea `Infrastructure`, proyecto adicional ni esquema nuevo. | Cumple. |
| V. Integraciones | Lectura CRM únicamente, propietario resuelto en servidor, errores sanitizados y sin copia local de perfil. | Cumple como contrato; validación real pendiente. |
| VI. Interfaz | Filtros por columna, filtro de estado separado, filtro de coordinación en el encabezado y ficha responsiva inspirada en la referencia. | Cumple como requisito; revisión manual pendiente. |
| VII. Pruebas y documentación | Se agregan pruebas unitarias para apellido, owner lookup, búsqueda y filtros; quickstart detalla validación real sin registrar datos personales. | Cumple como planificación; ejecución pendiente. |

## Decisiones pendientes y dependencias

| ID | Decisión o dependencia | Impacto | Condición/estado |
|---|---|---|---|
| HUB-01-D01 | Impacto contractual de consultas en vivo, sin límite automático de registros ni filtro por período. | Puede afectar disponibilidad y volumen de búsqueda HUB-02. | Pendiente con responsables; no se inventa un límite. |
| HUB-01-D02 | Los campos y su visualización ya fueron confirmados; Coordinación se busca por correo y se usa el owner ID de HubSpot. | Resuelve el filtro inicial; el acceso real a owner/estado/asociaciones debe validarse. | Validar con configuración autorizada durante la implementación HUB-02. |

## Estructura del proyecto

Se reutilizan los proyectos existentes. El trabajo de implementación previsto toca `backend/src/Hub.Api/Controllers/StudentsController.cs`, `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` y el lector de propietarios, `backend/src/Hub.Business/Students/StudentContracts.cs`, `backend/src/Hub.Business/Students/StudentDirectoryService.cs`, `frontend/src/app/shared/students/students-list.tsx`, `frontend/src/app/shared/students/[id]/student-profile.tsx` y `frontend/src/shared/utils/students-api/students-api.ts`. Los contratos compartidos se coordinan en `specs/E03-acceso-y-estudiantes/HUB-01/contracts/api-y-worker.md` y el contrato específico de lista está en `contracts/students-list.md`.

## Complejidad y validación

Buscar en columnas de perfil a través de toda la lista paginada requiere evaluar valores CRM antes de devolver una página. Se mantiene concurrencia limitada y no se persisten perfiles ni se añade caché, según el alcance confirmado. La validación autorizada durante la implementación debe revisar el owner lookup por correo, los estados, la búsqueda y filtros combinados, los errores del origen y la presentación accesible en móvil y escritorio. No se fija un objetivo de latencia que no haya sido aprobado.
