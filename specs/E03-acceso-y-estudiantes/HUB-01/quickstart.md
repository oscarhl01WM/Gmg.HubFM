# Guía de validación propuesta: HUB-01

La sincronización completa requiere resolver las decisiones que afectan cada escenario. El worker incluye una prueba local de lectura de HubSpot autorizada por el responsable, sin persistencia ni autenticación del Hub. Puede ejecutarse desde la UI a través de una conexión local de desarrollo API↔worker; no sincroniza estudiantes ni habilita el contrato productivo. La estrategia de pruebas de integración y extremo a extremo está pendiente; esta guía describe validación funcional manual, no selecciona una herramienta o suite de integración/E2E.

## Prerrequisitos

1. Revisar [plan.md](plan.md), [modelo](data-model.md) y [contratos](contracts/api-y-worker.md); acordar D01–D05 antes de los comportamientos afectados. El responsable autorizó la prueba local de solo lectura. D04 habilita persistencia real; D05 autoriza identidad de servicio, inicio, concurrencia y revocación; D02 mantiene la validación técnica de los accesos y mapeos de los negocios incluidos. La programación nocturna y alojamiento siguen en una tarea posterior.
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

El comando `--preview` consulta HubSpot y muestra solo conteos agregados; no escribe en HubSpot ni crea o actualiza estudiantes. Una lectura incompleta termina con código `2` y no se presenta como completa. La API local utiliza `--preview-json` para obtener esos conteos de forma estructurada; sin ninguno de estos argumentos el worker no inicia ninguna operación. La ejecución programada no está configurada.

### Ejecutar la lectura desde la interfaz local

1. Con la service key ya configurada en User Secrets del worker, compilar desde `worker/` con `dotnet build Hub.SyncWorker.sln --no-restore -m:1`. Recompilar después de modificar el worker o sus archivos de configuración.
2. En otra terminal, desde `backend/`, ejecutar `dotnet run --project src/Hub.Api`. La API debe estar en Development y usar el mismo usuario del sistema que configuró los User Secrets del worker.
3. Desde `frontend/`, ejecutar `npm run dev` y abrir [la página de sincronización](http://localhost:3000/admin/synchronization), o entrar por Administración → SSincronización de datos. La API espera por defecto el origen `http://localhost:3000`; si cambia la dirección local de la API, ajustar `NEXT_PUBLIC_HUB_API_URL` y reiniciar el frontend.
4. Seleccionar **Ejecutar lectura**. El worker usa el pipeline de Development (`default`) y la página muestra los conteos o un resultado parcial si la consulta falla.

La página y el endpoint solo están disponibles en desarrollo, con un administrador simulado y controles para solicitudes locales. No son autenticación real ni habilitan producción. Se requiere tener API y frontend ejecutándose; la API lanza el worker para cada lectura y su bloqueo de concurrencia es local al proceso.

### Pipeline por ambiente

El worker lee `HubSpot:PipelineId` desde `appsettings.json` y el archivo correspondiente a `DOTNET_ENVIRONMENT`. Si la variable no está definida, usa `Development`. Los archivos del proyecto están en `worker/src/Hub.SyncWorker/`:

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

Después ejecutar `dotnet run --project src/Hub.SyncWorker -- --preview`. El worker carga `HubSpot:ServiceKey` mediante el proveedor de User Secrets y la envía como credencial Bearer; no imprime la clave ni la incluye en argumentos. Usar una cuenta y datos autorizados, y no compartir el secreto en conversaciones o registros. User Secrets no cifra sus valores y no comparte automáticamente la configuración entre hosts; la configuración de secretos de la API queda pendiente y otros ambientes requieren un gestor aprobado.

El lector usa la API de HubSpot `2026-09`: busca negocios no archivados por pipeline y no consulta los archivados. La búsqueda de HubSpot admite hasta 10.000 resultados por consulta: si alcanza ese umbral la prueba informa lectura incompleta, sin aplicar un límite de negocio ni afirmar que obtuvo todos los registros. Si no pueden recuperarse propiedades o asociaciones de los negocios incluidos también informa lectura incompleta. La revisión de conflictos de activos solo abarca el pipeline indicado y no sustituye la validación global de identidad.

## Resultado del incremento con datos simulados

- Backend: 107 pruebas unitarias aprobadas con `dotnet test Hub.sln --no-restore`.
- Worker: 62 pruebas unitarias aprobadas con `dotnet test Hub.SyncWorker.sln --no-restore`.
- Frontend: 21 pruebas aprobadas, `npm run lint` y `npm run build` completados.

Las pruebas unitarias usan dobles y respuestas sintéticas. La persona responsable verificó después una lectura real de `default` con dos negocios, uno activo y uno histórico, ambos con un contacto; también se verificó el recorrido local API→worker con los mismos conteos. La API de perfiles no está registrada y no hay persistencia ni autenticación del Hub; las tareas y decisiones restantes se conservan en [tasks.md](tasks.md) y [plan.md](plan.md).

## Escenarios funcionales posteriores a la implementación

| Escenario | Acción con datos sintéticos | Resultado esperado |
|---|---|---|
| Inicio y autorización | Super admin inicia desde el Hub; otro usuario intenta iniciar y consultar. | El worker realmente inicia y el Super admin ve estado y conteos; la API rechaza accesos no autorizados. Comprobar la política de revocación aprobada en D05. |
| Filtro y páginas | Sincronizar más de una página con negocios del pipeline acordado y otro pipeline. | Solo procesa los elegibles del pipeline indicado; página incompleta no se presenta como éxito completo. |
| Período y estados | Tras aprobar D02, usar negocios sintéticos de distintos períodos y valores internos de `estado`: `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`, solo no archivados. | Se identifica como activo únicamente `estado = Activo`; se procesan los elegibles conforme a D02 sin filtrar por `periodo_de_ingreso` ni limitar automáticamente a 160 estudiantes o negocios. |
| Archivados | Simular negocios archivados y no archivados, incluidos históricos. | Solo se consultan los no archivados; no se infiere la eliminación de identidades locales a partir de su ausencia. |
| Estado inválido | Sincronizar un negocio sin valor de `estado` y otro con un valor desconocido, incluyendo un registro local previamente existente. | Cada negocio se reporta como fallido; no se crea un registro nuevo ni se modifica el existente. |
| Identidad e historia | Dos negocios históricos/activo elegibles comparten contacto; repetir la ejecución sin cambios. | Una identidad por negocio; ninguna duplicada y ninguna actualización de estudiantes en la repetición. Los existentes se cuentan sin cambios. La comprobación de activo aplica el mapeo aprobado. |
| Contactos inválidos | Sincronizar negocios con cero y varios contactos distintos. | Cada uno se reporta fallido sin alterar su identidad local anterior; no se elige arbitrariamente. |
| Cambio de contacto | Cambiar a un único contacto diferente en un negocio ya sincronizado. | Se actualiza únicamente `HubspotContactId` en la misma identidad, se conservan los demás datos y vínculos locales y se cuenta un contacto actualizado. |
| Conteos | Procesar un negocio nuevo, uno existente sin cambio, uno con contacto cambiado y uno con contactos inválidos. | Resultado con uno creado, un contacto actualizado, uno existente sin cambios y uno fallido; categorías excluyentes. |
| Perfil e indisponibilidad | Consultar un perfil autorizado con `firstname` y `cedula` del contacto y `especialidad` y `coordinador_a_cargo` del negocio; simular fallo de HubSpot. | Cada campo procede del objeto indicado y se consulta en vivo; al fallar se comunica indisponibilidad sin mostrar copia local obsoleta. Se obtiene el correo usando `coordinador_a_cargo` como ID de propietario y se compara con el nombre de usuario del Hub sin verificación adicional; el acceso real al propietario espera validación técnica en D02. |
| Correo no disponible o sin coincidencia única | Con datos sintéticos, simular una coordinación de HubSpot cuyo correo no está disponible o no corresponde de forma única a una cuenta del Hub. | No se concede permiso de edición por cartera propia a partir de esa correspondencia; se aplican las demás reglas de autorización. |
| Coordinación desactivada o con estado desconocido | Con datos sintéticos, simular un usuario desactivado en HubSpot con cuenta activa en el Hub; repetir cuando su estado no pueda determinarse. | No se concede edición por cartera propia a partir de esa asignación; las demás autorizaciones se evalúan por sus propias reglas. |
| Concurrencia y recuperación | Intentar dos inicios y simular una interrupción según diseño aprobado D05. | No hay dos ejecuciones simultáneas aceptadas; se obtiene un estado recuperable o error explícito, sin declarar completa una lectura incompleta. |
| Controles y secretos | Revisar respuestas, logs, configuración y el origen de credenciales por host. | No se exponen claves ni datos personales innecesarios; no hay escrituras de HUB-01 hacia HubSpot. |
| Trazabilidad de reintentos | Simular fallos transitorios y un fallo final con datos sintéticos. | Los eventos permiten relacionar ejecución, intento y resultado mediante mensajes sanitizados, sin registrar claves ni datos personales innecesarios. |

Revisar accesibilidad por teclado, foco, estados de carga/error y diseño móvil de la acción administrativa. Registrar resultados y excepciones según el proceso de aceptación acordado; no activar el job nocturno en esta tarea.
