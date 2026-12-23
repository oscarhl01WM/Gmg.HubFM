# Guía de validación propuesta: HUB-01

HUB-01 fue cerrada por decisión de la persona responsable el 2026-12-22, tras confirmar la sincronización manual local y visualizar datos en la lista. La sincronización y la lectura local están conectadas en Development a la sesión real de Super admin. Las migraciones de estudiantes y ejecuciones se aplicaron en la base local autorizada y se validó el repositorio con datos sintéticos revertidos. Las validaciones de fallos, concurrencia, recuperación y revocación siguen diferidas; el cierre no constituye aprobación de producción. La estrategia de pruebas de integración y extremo a extremo está pendiente; esta guía describe validación funcional manual, no selecciona una herramienta o suite de integración/E2E.

## Configuración y validación manual

1. Consultar [plan.md](plan.md) y [contrato](contracts/api-y-worker.md). Las migraciones de estudiantes y ejecuciones ya se aplicaron a la base local autorizada; no se añade una migración en esta refactorización.
2. Configurar `HubSpot:PipelineId` para el ambiente en `backend/src/Hub.Api/appsettings.*.json` y `HubSpot:ServiceKey` en User Secrets de la API, fuera del repositorio. Véase el [README](../../../README.md). Confirmar la cuenta, el pipeline y los datos autorizados antes de consultar HubSpot. User Secrets no cifra valores; la custodia de otros ambientes queda pendiente.
3. Iniciar la API en Development con conexión SQL autorizada y el frontend HTTPS con origen permitido. Acceder como Super admin a Administración → Sincronización de datos. La lectura previa y la sincronización consultan HubSpot desde la API; no requieren compilar ni iniciar el worker. La sincronización puede crear identidades o actualizar su contacto; no escribe en HubSpot.
4. Consultar estado manualmente y verificar resultados. Repetir con datos sintéticos autorizados y comprobar fallo de lectura completa, idempotencia, permisos, concurrencia y recuperación. La confirmación del flujo anterior no valida esta nueva arquitectura.

Los endpoints de inicio y estado siguen disponibles solo en Development. La API usa la búsqueda `2026-09`; si alcanza 10.000 resultados o falla la lectura de páginas/asociaciones, no aplica cambios a estudiantes.

Desde `backend/`: `dotnet restore Hub.sln`, `dotnet build Hub.sln --no-restore -m:1` y `dotnet test Hub.sln`. Desde `worker/`: `dotnet restore Hub.SyncWorker.sln`, `dotnet build Hub.SyncWorker.sln --no-restore -m:1` y `dotnet test Hub.SyncWorker.sln`. Desde `frontend/`: `npm run lint`, `npm run test` y `npm run build`.

## Worker: ejecución manual con cuenta exclusiva

El ejecutable del worker inicia sesión con una cuenta Super admin exclusiva, solicita una sincronización y trata de cerrar la sesión. Es una solución temporal: esa cuenta tiene todos los permisos de Super admin. La programación diaria y la identidad de servicio de permisos limitados permanecen pendientes.

Configurar las siguientes variables en el entorno del proceso, mediante el mecanismo autorizado por TI para cada ambiente. No incluir valores reales en el repositorio, argumentos, historial de comandos ni registros:

| Variable | Contenido |
|---|---|
| `HUB_WORKER_API_URL` | Dirección HTTPS raíz de la API del Hub. |
| `HUB_WORKER_ORIGIN` | Origen HTTPS configurado en `Cors:AllowedOrigins` de la API, sin ruta ni barra final. |
| `HUB_WORKER_EMAIL` | Correo de la cuenta Super admin exclusiva para el worker. |
| `HUB_WORKER_PASSWORD` | Contraseña vigente de esa cuenta. |

El origen lo declara el cliente para cumplir el control actual de la API; no identifica ni autentica al worker. Las variables de entorno no son un gestor de secretos: TI debe aprobar su provisión y el acceso al proceso. La cuenta debe estar activa y haber completado el cambio obligatorio de contraseña inicial. Configurar la confianza HTTPS del ambiente; el cliente no deshabilita la validación de certificados ni sigue redirecciones.

Para iniciar una ejecución una vez configurado el proceso, desde `worker/` ejecutar `dotnet run --project src/Hub.SyncWorker`. La salida informa si la API **aceptó** la solicitud y, cuando está disponible, su identificador; consultar el resultado final en el Hub. Si la respuesta de inicio no llega, comprobar el estado antes de repetir: el worker no reintenta automáticamente. El error de cierre de sesión se informa por separado y no cambia una aceptación ya recibida.

El endpoint de sincronización sigue registrado solo en Development. Validar el recorrido con cuenta, datos y base autorizados; no hay programación ni despliegue configurados. La lectura y las reglas permanecen en la API, y el worker no accede a HubSpot ni a SQL Server.

La implementación temporal se verificó con `dotnet test Hub.SyncWorker.sln --no-restore -m:1`: 19 pruebas unitarias aprobadas con respuestas simuladas. Esto no verifica una cuenta real ni la conexión completa con la API y SQL Server.

## Pendiente para completar la operación y la identidad de servicio

- Implementar en la API un endpoint de servicio que invoque el mismo caso de uso, valide la credencial Bearer exclusiva y limite su autorización a iniciar sincronización; mantenerlo deshabilitado hasta contar con configuración segura.
- Definir generación, custodia, aprovisionamiento, rotación, revocación y responsable de la credencial por ambiente. Configurar HTTPS y verificar que no se registren credenciales. La credencial del Hub es distinta de la clave CRM.
- Validar la llamada temporal con la API y el control de origen reales; definir la provisión de configuración y credenciales, y la política de reintentos seguros antes de automatizarla. No añadir lógica de negocio, acceso a HubSpot ni conexión SQL.
- Adaptar la persistencia para identificar el origen de servicio: el modelo actual exige `ActorId` de usuario y valida su rol durante la ejecución. Diseñar la autorización continua del servicio y generar migración EF y script SQL idempotente cuando se implemente.
- Definir alojamiento, horario diario, zona horaria, políticas ante ejecuciones simultáneas y fallos, recuperación, monitoreo y despliegue. Validar con TI y responsables la conectividad y los permisos antes de usar datos reales.
- Validar el flujo programado completo, credenciales inválidas y revocadas, concurrencia con la ejecución manual, reintentos e idempotencia en ambientes autorizados. Los endpoints actuales son exclusivos de Development y no están listos para ambientes compartidos.

La cuenta temporal no sustituye la credencial de servicio prevista. Debe acordarse cuándo retirarla y desactivarla al habilitar la identidad de permisos limitados.

## Resultados de pruebas con datos simulados

Tras la refactorización y la implementación del cliente temporal se ejecutaron `dotnet test Hub.sln` (310 pruebas aprobadas), `dotnet test Hub.SyncWorker.sln --no-restore -m:1` (19 pruebas aprobadas para configuración y llamada del worker) y `npm run test` (69 pruebas aprobadas en 18 suites). Estas pruebas no sustituyen la validación funcional con SQL Server y HubSpot autorizados.

### Resultados anteriores a la refactorización

- Backend: 223 pruebas unitarias aprobadas con `dotnet test Hub.sln --no-restore`.
- Worker: 70 pruebas unitarias aprobadas con `dotnet test Hub.SyncWorker.sln --no-restore`.
- Frontend: 58 pruebas aprobadas, `npm run lint` y `npm run build` completados.

Las pruebas unitarias anteriores corresponden a la arquitectura anterior y usan dobles. Con autorización del responsable se aplicaron las migraciones EF `Hub01Students` y `Hub01SyncRun` en la base local; se comprobó la persistencia básica con datos sintéticos revertidos. La persona responsable confirmó el flujo manual anterior y mostró la lista con datos de HubSpot. Esa confirmación no valida el flujo refactorizado; concurrencia, recuperación, revocación y casos extremos siguen pendientes. Véanse [tasks.md](tasks.md) y [plan.md](plan.md).

## Escenarios funcionales posteriores a la implementación

| Escenario | Acción con datos sintéticos | Resultado esperado |
|---|---|---|
| Inicio y autorización | Super admin inicia desde el Hub; otro usuario intenta iniciar y consultar. | La API inicia la sincronización y el Super admin ve estado y conteos; la API rechaza accesos no autorizados. Comprobar la política de revocación aprobada en D05. |
| Pérdida de permisos durante la ejecución | Desactivar la cuenta iniciadora o quitarle Super admin después de que se haya aplicado al menos un cambio; repetir antes del primer cambio. | La ejecución se detiene antes del siguiente cambio, conserva los cambios guardados, informa el resultado incompleto y no cuenta negocios no procesados. |
| Cierre o vencimiento de sesión | Cerrar o dejar vencer la sesión que inició la sincronización, manteniendo activa la cuenta con rol Super admin. | La ejecución continúa y produce su resultado; se sigue aplicando la regla de pérdida de permisos si cambia la cuenta. |
| Filtro y páginas | Sincronizar más de una página con negocios del pipeline acordado y otro pipeline. | Solo procesa los elegibles del pipeline indicado; página incompleta no se presenta como éxito completo. |
| Lectura incompleta | Interrumpir la lectura de una página de negocios o de asociaciones antes de completar el conjunto. | La ejecución falla sin crear ni actualizar estudiantes; no cuenta los negocios leídos como procesados y permite un nuevo intento. |
| Conflictos entre pipelines | Preparar un contacto con un negocio activo en SoyCambio y otro activo en un pipeline diferente. | HUB-01 ignora el negocio del otro pipeline; este no genera conflicto para la regla de un activo por contacto dentro de SoyCambio. |
| Conflictos dentro de SoyCambio | Preparar dos negocios no archivados con estado `Activo` para el mismo contacto dentro de SoyCambio. | Se informa el conflicto y ambos negocios se cuentan como fallidos, sin seleccionar uno de ellos. |
| Período y estados | Tras aprobar D02, usar negocios sintéticos de distintos períodos y valores internos de `estado`: `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`, solo no archivados. | Se identifica como activo únicamente `estado = Activo`; se procesan los elegibles conforme a D02 sin filtrar por `periodo_de_ingreso` ni limitar automáticamente a 160 estudiantes o negocios. |
| Archivados | Simular negocios archivados y no archivados, incluidos históricos. | Solo se consultan los no archivados; no se infiere la eliminación de identidades locales a partir de su ausencia. |
| Estado inválido | Sincronizar un negocio sin valor de `estado` y otro con un valor desconocido, incluyendo un registro local previamente existente. | Cada negocio se reporta como fallido; no se crea un registro nuevo ni se modifica el existente. |
| Identidad e historia | Dos negocios históricos/activo elegibles comparten contacto; repetir la ejecución sin cambios. | Una identidad por negocio; ninguna duplicada y ninguna actualización de estudiantes en la repetición. Los existentes se cuentan sin cambios. La comprobación de activo aplica el mapeo aprobado. |
| Contactos inválidos | Sincronizar negocios con cero y varios contactos distintos. | Cada uno se reporta fallido sin alterar su identidad local anterior; no se elige arbitrariamente. |
| Cambio de contacto | Cambiar a un único contacto diferente en un negocio ya sincronizado. | Se actualiza únicamente `HubspotContactId` en la misma identidad, se conservan los demás datos y vínculos locales y se cuenta un contacto actualizado. |
| Conteos | Procesar un negocio nuevo, uno existente sin cambio, uno con contacto cambiado y uno con contactos inválidos. | Resultado con uno creado, un contacto actualizado, uno existente sin cambios y uno fallido; categorías excluyentes. |
| Perfil e indisponibilidad | Consultar un perfil autorizado con `firstname` y `cedula` del contacto y `especialidad` y `coordinador_a_cargo` del negocio; simular fallo de HubSpot. | Cada campo procede del objeto indicado y se consulta en vivo; al fallar se comunica indisponibilidad sin mostrar copia local obsoleta. Se obtiene el correo usando `coordinador_a_cargo` como ID de propietario y se compara con el nombre de usuario del Hub sin verificación adicional; el acceso real al propietario espera validación técnica en D02. |
| Campo de perfil vacío | En una respuesta correcta de HubSpot, dejar vacía la cédula o especialidad; repetir con coordinación no determinable. | Se muestran los demás datos disponibles y el campo vacío como «No disponible»; la coordinación no determinable no concede edición por cartera propia. Un fallo de consulta se informa como indisponibilidad. |
| Correo no disponible o sin coincidencia única | Con datos sintéticos, simular una coordinación de HubSpot cuyo correo no está disponible o no corresponde de forma única a una cuenta del Hub. | No se concede permiso de edición por cartera propia a partir de esa correspondencia; se aplican las demás reglas de autorización. |
| Coordinación desactivada o con estado desconocido | Con datos sintéticos, simular un usuario desactivado en HubSpot con cuenta activa en el Hub; repetir cuando su estado no pueda determinarse. | No se concede edición por cartera propia a partir de esa asignación; las demás autorizaciones se evalúan por sus propias reglas. |
| Concurrencia y recuperación | Intentar dos inicios y simular una interrupción según diseño aprobado D05. | No hay dos ejecuciones simultáneas aceptadas; se obtiene un estado recuperable o error explícito, sin declarar completa una lectura incompleta. |
| Controles y secretos | Revisar respuestas, logs, configuración y el origen de credenciales por host. | No se exponen claves ni datos personales innecesarios; no hay escrituras de HUB-01 hacia HubSpot. |
| Trazabilidad de reintentos | Simular fallos transitorios y un fallo final con datos sintéticos. | Los eventos permiten relacionar ejecución, intento y resultado mediante mensajes sanitizados, sin registrar claves ni datos personales innecesarios. |

Revisar accesibilidad por teclado, foco, estados de carga/error y diseño móvil de la acción administrativa. Registrar resultados y excepciones según el proceso de aceptación acordado; no activar el job nocturno en esta tarea.
