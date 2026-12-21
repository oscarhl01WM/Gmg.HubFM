# Guía de validación propuesta: HUB-01

Esta guía se ejecutará **después de implementar y resolver las decisiones que afectan cada escenario**. Hoy el repositorio solo contiene el cascarón de API; no hay worker, autenticación, persistencia ni contratos de HUB-01 implementados. No se ha ejecutado esta guía. La estrategia de pruebas de integración y extremo a extremo está pendiente; esta guía describe validación funcional manual, no selecciona una herramienta o suite de integración/E2E.

## Prerrequisitos

1. Revisar [plan.md](plan.md), [modelo](data-model.md) y [contratos](contracts/api-y-worker.md); acordar D01–D05 antes de los comportamientos afectados. D04 habilita persistencia real; D05 autoriza identidad de servicio, inicio, concurrencia y revocación; D02 valida las condiciones restantes de acceso y mapeos, incluidos archivados. El responsable confirmó permisos de lectura de negocios, contactos y usuarios. La programación nocturna y alojamiento siguen en una tarea posterior.
2. Tener .NET 10, Node compatible con `frontend/package.json`, dependencias del repositorio y una cuenta de prueba autorizada. Usar exclusivamente datos sintéticos; no usar datos reales sin autorización expresa.
3. Configurar secretos de desarrollo **fuera del repositorio**. User Secrets se asocia al proyecto que consume la credencial: si el worker lee HubSpot, configurar su host; si la API consulta perfiles en vivo, configurar también su host. No pegar la clave en código, documentación, terminal compartida, argumentos ni logs; no usar credenciales de producción. La identidad del worker ante el Hub es distinta de la clave CRM. Otros ambientes requieren gestor aprobado.
4. Aprobar el conjunto sintético: negocios activos e históricos elegibles en pipeline `713763098`, distintos valores de período de permanencia, un negocio en otro pipeline, dos negocios de un contacto, cero y varios contactos, cambio de contacto y fallos simulados. Preparar los campos de estado solo con el mapeo aprobado, sin filtrar por período.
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

Los comandos anteriores corresponden a scripts existentes del repositorio; por sí solos no validan HUB-01. El nombre y comando de arranque del worker se documentarán al implementarlo; no asumir que la solución propuesta ya existe ni que su ejecución programada está configurada.

## Escenarios funcionales posteriores a la implementación

| Escenario | Acción con datos sintéticos | Resultado esperado |
|---|---|---|
| Inicio y autorización | Super admin inicia desde el Hub; otro usuario intenta iniciar y consultar. | El worker realmente inicia y el Super admin ve estado y conteos; la API rechaza accesos no autorizados. Comprobar la política de revocación aprobada en D05. |
| Filtro y páginas | Sincronizar más de una página con negocios del pipeline acordado y otro pipeline. | Solo procesa los elegibles del pipeline indicado; página incompleta no se presenta como éxito completo. |
| Período y estados | Tras aprobar D02, usar negocios sintéticos de distintos períodos y valores internos de `estado`: `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`, incluyendo archivados y no archivados. | Se identifica como activo únicamente `estado = Activo`; se procesan los elegibles conforme a D02 sin filtrar por `periodo_de_ingreso` ni limitar automáticamente a 160 estudiantes o negocios. |
| Archivados | Tras validar permisos, propiedades y asociaciones en D02, simular páginas archivadas y no archivadas con negocios de ambos pipelines, y una lectura archivada incompleta. | Se consideran los negocios archivados y no archivados del pipeline indicado, se excluyen otros pipelines y una lectura incompleta no se reporta como completa. |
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
