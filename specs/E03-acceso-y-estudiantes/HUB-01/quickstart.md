# Guía de validación propuesta: HUB-01

HUB-01 fue cerrada por decisión de la persona responsable el 2026-12-22, tras confirmar la sincronización manual local y visualizar datos en la lista. La sincronización y la lectura local están conectadas en Development a la sesión real de Super admin. Las migraciones de estudiantes y ejecuciones se aplicaron en la base local autorizada y se validó el repositorio con datos sintéticos revertidos. Las validaciones de fallos, concurrencia, recuperación y revocación siguen diferidas; el cierre no constituye aprobación de producción. La estrategia de pruebas de integración y extremo a extremo está pendiente; esta guía describe validación funcional manual, no selecciona una herramienta o suite de integración/E2E.

## Prerrequisitos

1. Revisar [plan.md](plan.md), [modelo](data-model.md) y [contratos](contracts/api-y-worker.md). La constitución 4.0.0 autoriza diseñar e implementar el esquema por feature. Las migraciones se aplicaron a la base local autorizada; faltan comprobar concurrencia, recuperación y revocación. D02 conserva validaciones de acceso y mapeo. La programación nocturna y alojamiento siguen en una tarea posterior.
2. Tener .NET 10, Node compatible con `frontend/package.json`, dependencias del repositorio y una cuenta autorizada. Las pruebas unitarias usan datos sintéticos; utilizar datos reales únicamente con autorización expresa.
3. Configurar secretos de desarrollo **fuera del repositorio**. User Secrets se asocia al proyecto que consume la credencial: si el worker lee HubSpot, configurar su host; si la API consulta perfiles en vivo, configurar también su host. No pegar la clave en código, documentación, terminal compartida, argumentos ni logs. La identidad del worker ante el Hub es distinta de la clave CRM. Otros ambientes requieren gestor aprobado.
4. Aprobar el conjunto sintético: negocios activos e históricos elegibles en el pipeline configurado, distintos valores de período de permanencia, un negocio en otro pipeline, dos negocios de un contacto, cero y varios contactos, cambio de contacto y fallos simulados. Preparar los campos de estado solo con el mapeo aprobado, sin filtrar por período.
5. La lectura de perfil usa el puerto intercambiable con el adaptador directo a HubSpot; el caché previsto para actualización cada dos horas se implementará en una tarea futura y no se habilita en esta guía.

## Comandos disponibles y comandos futuros

Desde `backend/`, una vez preparadas las dependencias aprobadas:

```bash
dotnet restore Hub.sln
dotnet build Hub.sln --no-restore -m:1
dotnet test Hub.sln
dotnet run --project src/Hub.Api
```

Desde `frontend/`:

```bash
npm ci
npm run lint
npm run test
npm run build
npm run dev
```

Desde `worker/`, para comprobar la solución independiente:

```bash
dotnet restore Hub.SyncWorker.sln
dotnet build Hub.SyncWorker.sln --no-restore -m:1
dotnet test Hub.SyncWorker.sln
dotnet run --project src/Hub.SyncWorker -- --preview
```

El comando `--preview` consulta HubSpot y muestra solo conteos agregados; no escribe en HubSpot ni crea o actualiza estudiantes. Una lectura incompleta termina con código `2` y no se presenta como completa. La API usa `--preview-json` para la lectura y `--sync-json` para recibir los candidatos de sincronización por un canal privado. La ejecución programada no está configurada.

### Lectura y sincronización desde la interfaz local

1. Revisar `base-de-datos/003-hub-01-estudiantes.sql` y `base-de-datos/004-hub-01-ejecuciones.sql` junto con sus migraciones EF. Aplicarlos en orden solo a una base de pruebas autorizada, después de confirmar el servidor, la base y los prerrequisitos de autenticación conforme a `base-de-datos/README.md`. La API no aplica migraciones al arrancar.
2. Con la service key configurada en User Secrets del worker, compilar desde `worker/` con `dotnet build Hub.SyncWorker.sln --no-restore -m:1`. La API y el proceso hijo deben ejecutarse con el usuario del sistema que configuró esos secretos.
3. Iniciar la API en Development con una conexión autorizada a esa base. Iniciar el frontend con HTTPS y un origen incluido en `Cors:AllowedOrigins`, y configurar `NEXT_PUBLIC_HUB_API_URL` con la dirección HTTPS de la API. La cookie del Hub exige HTTPS; revisar las instrucciones de AUTH para la configuración local.
4. Iniciar sesión con una cuenta Super admin y abrir Administración → Sincronización de datos. **Ejecutar lectura** solo consulta HubSpot; **Sincronizar datos** crea estudiantes nuevos o actualiza exclusivamente el ID de contacto cuando corresponde. La operación no escribe en HubSpot. Usar datos de prueba autorizados.

Los endpoints de este incremento están registrados solo en Development. La sincronización adquiere un bloqueo de aplicación de SQL Server, conserva resultados por ejecución y vuelve a comprobar la cuenta antes de cada cambio. La aplicación de migraciones, la concurrencia real y el recorrido completo requieren validación en la base autorizada.

### Pipeline por ambiente

El worker lee `HubSpot:PipelineId` desde `appsettings.json` y el archivo correspondiente a `DOTNET_ENVIRONMENT`. Si la variable no está definida, usa `Development`. Los archivos del proyecto están en `worker/src/Hub.SyncWorker/`:

El Hub usa únicamente el pipeline SoyCambio configurado para cada ambiente. La configuración existente conserva los valores indicados por el responsable; antes de habilitar operaciones reales, confirmar que el ID configurado identifica el pipeline previsto en la cuenta de cada ambiente. No se consultan otros pipelines para validar negocios activos.

| Ambiente | Archivo | ID configurado |
|---|---|---|
| Development | `appsettings.Development.json` | `default` |
| Staging | `appsettings.Staging.json` | `default` |
| Production | `appsettings.Production.json` | `713763098` |

El ID es configurable y no es una credencial; no incluir la service key en estos archivos. El archivo base deja el ID vacío para evitar usar un valor de otro ambiente cuando falte configuración. El worker valida el ID antes de leer User Secrets o consultar HubSpot y muestra en la salida el ambiente y el pipeline seleccionados. Tras editar un archivo, ejecutar `dotnet run` para que se copie al directorio de ejecución; el proceso debe reiniciarse para leer cambios.

Desde `worker/`, para elegir un ambiente explícitamente:

```bash
DOTNET_ENVIRONMENT=Staging dotnet run --project src/Hub.SyncWorker -- --preview
DOTNET_ENVIRONMENT=Production dotnet run --project src/Hub.SyncWorker -- --preview
```

La service key se configura por separado. Seleccionar otro ambiente no cambia automáticamente la cuenta de HubSpot de la clave; usar la credencial autorizada para la cuenta correspondiente. Los mecanismos de secretos y despliegue de Staging y Production permanecen sujetos a la decisión de TI.

### User Secrets en desarrollo

El proyecto worker ya tiene un identificador propio de User Secrets. Desde `worker/`, configurar la clave en una terminal **zsh** local, sin escribirla en el historial ni pasarla como argumento del proceso:

```bash
read -rs 'hubspotPreviewKey?Service key: '
printf '\n'
export HUBSPOT_PREVIEW_KEY="$hubspotPreviewKey"
python3 -c 'import json, os; print(json.dumps({"HubSpot:ServiceKey": os.environ["HUBSPOT_PREVIEW_KEY"]}))' | dotnet user-secrets set --project src/Hub.SyncWorker/Hub.SyncWorker.csproj
unset HUBSPOT_PREVIEW_KEY hubspotPreviewKey
```

Después ejecutar `dotnet run --project src/Hub.SyncWorker -- --preview`. El worker carga `HubSpot:ServiceKey` mediante el proveedor de User Secrets y la envía como credencial Bearer; no imprime la clave ni la incluye en argumentos. Usar una cuenta y datos autorizados, y no compartir el secreto en conversaciones o registros. User Secrets no cifra sus valores; en Development la API usa el mismo identificador de almacén que el worker para la lectura de perfiles. Otros ambientes requieren una configuración de secretos aprobada.

El lector usa la API de HubSpot `2026-09`: busca negocios no archivados por pipeline y no consulta los archivados. La búsqueda de HubSpot admite hasta 10.000 resultados por consulta: si alcanza ese umbral la prueba informa lectura incompleta, sin aplicar un límite de negocio ni afirmar que obtuvo todos los registros. Si no pueden recuperarse propiedades o asociaciones de los negocios incluidos también informa lectura incompleta. La revisión de conflictos de activos solo abarca el pipeline indicado y no sustituye la validación global de identidad.

## Resultado de pruebas con datos simulados

- Backend: 223 pruebas unitarias aprobadas con `dotnet test Hub.sln --no-restore`.
- Worker: 70 pruebas unitarias aprobadas con `dotnet test Hub.SyncWorker.sln --no-restore`.
- Frontend: 58 pruebas aprobadas, `npm run lint` y `npm run build` completados.

Las pruebas unitarias anteriores usan dobles y no validan todos los escenarios en navegador. Con autorización del responsable se aplicaron las migraciones EF `Hub01Students` y `Hub01SyncRun` en `HubFM` de `localhost,1433`; se comprobó la creación de una identidad, la repetición sin cambios, la actualización del contacto, la estabilidad del ID local, dos negocios con el mismo contacto, el rechazo de negocios duplicados y el registro de una ejecución con cuenta sintética. Los registros sintéticos se revirtieron en una transacción. La persona responsable confirmó que la sincronización manual funciona localmente y mostró la lista con datos de HubSpot, incluida una coordinación resuelta; esto no valida por sí solo todos los campos o casos del perfil. La concurrencia, recuperación, revocación y los casos extremos siguen sin validarse; véanse [tasks.md](tasks.md) y [plan.md](plan.md).

## Escenarios funcionales posteriores a la implementación

| Escenario | Acción con datos sintéticos | Resultado esperado |
|---|---|---|
| Inicio y autorización | Super admin inicia desde el Hub; otro usuario intenta iniciar y consultar. | El worker realmente inicia y el Super admin ve estado y conteos; la API rechaza accesos no autorizados. Comprobar la política de revocación aprobada en D05. |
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
