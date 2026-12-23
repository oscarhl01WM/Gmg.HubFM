# Investigación de diseño: HUB-01

**Antecedentes históricos:** las referencias siguientes al worker como lector CRM y a su inicio desde la API describen decisiones sustituidas. La decisión vigente asigna lectura, reglas y persistencia a la API; el worker futuro será únicamente un disparador autenticado. Véase el [contrato actual](contracts/api-y-worker.md).

## Prueba local de lectura real

- **Decisión posterior**: el responsable autorizó implementar comunicación de solo lectura con HubSpot y un modo local `--preview` usando User Secrets, sin persistencia de estudiantes ni autenticación del Hub en ese incremento. El modo solo informa conteos y no habilita sincronización ni escritura. La autenticación propia de usuarios se incorporó después; HUB-01 aún debe integrarla.
- **API**: el nuevo lector del worker usa las rutas versionadas `2026-09`, recomendadas por [HubSpot para integraciones nuevas](https://developers.hubspot.com/docs/api-reference/latest/overview). La [búsqueda CRM](https://developers.hubspot.com/docs/api-reference/latest/crm/search-the-crm) excluye archivados y admite hasta 10.000 resultados por consulta; al alcanzar ese umbral la prueba devuelve lectura incompleta. Por instrucción posterior del responsable se excluyen los archivados y no se hace una lectura separada para ellos.

**Fecha**: 2026-12-21. Las decisiones siguientes son de diseño propuesto; no sustituyen las aprobaciones de D01–D05 ni la definición futura D06 en [plan.md](plan.md). No se consultaron datos ni configuración de la cuenta de HubSpot.

## Identidad y alcance

- **Decisión**: usar `HubspotDealId` como llave externa opaca por identidad local y `HubspotContactId` como vínculo no único; solo el pipeline SoyCambio configurado para el ambiente, incluidos activos e históricos elegibles. Se permite como máximo un negocio activo por contacto dentro de ese pipeline; no se comprueban otros pipelines. El responsable confirmó `default` para Development y Staging y `713763098` para Production; confirmar la correspondencia del ID con el pipeline previsto en cada cuenta. Crear estudiantes nuevos; conservar sin actualización los existentes cuyo contacto único no haya cambiado. Cero o varios contactos distintos: fallo del negocio; uno diferente: actualizar solo `HubspotContactId`, conservando los demás datos y relaciones.
- **Motivo**: FR-002–004/015–018 y aclaraciones del responsable; un contacto puede tener varios negocios.
- **Alternativas**: llave de contacto, fusionar negocios, actualizar estudiantes existentes sin cambio de contacto o escoger un contacto entre varios; descartadas por las reglas y aclaraciones.
- **Pendiente**: D01/D02/D04; el modelo físico y los permisos no se deducen del pipeline. El responsable decidió excluir archivados y confirmó que `estado = Activo` identifica un negocio activo y que un estado vacío o desconocido causa fallo sin alterar el registro. La instrucción posterior no usa `periodo_de_ingreso` como filtro ni establece un límite automático; D01 conserva pendiente el impacto contractual frente a la referencia inicial de 160 estudiantes.

## Lectura de HubSpot

- **Decisión**: diseñar un cliente de solo lectura que seleccione el pipeline, recorra todas las páginas y lea asociaciones deal–contact de forma completa. Excluir negocios archivados sin consultar un listado separado. Contar contactos distintos, no etiquetas de asociación; no inferir unicidad desde una página parcial. Solicitar solo campos aprobados.
- **Motivo**: [HubSpot CRM Search](https://developers.hubspot.com/docs/api-reference/latest/crm/search-the-crm) documenta filtros y paginación y advierte consistencia eventual y exclusión de objetos archivados. El [listado de deals](https://developers.hubspot.com/docs/api-reference/latest/crm/objects/deals/get-deals) documenta `archived=true` para obtener solo archivados, y [asociaciones CRM](https://developers.hubspot.com/docs/api-reference/latest/crm/associations/associate-records/guide) documenta asociaciones y etiquetas. Histórico de negocio y objeto archivado no son sinónimos.
- **Alternativas**: listar todo y filtrar nombres localmente, aceptar solo la primera página o usar la primera asociación; descartadas por alcance y calidad de identidad.
- **Pendiente**: D02 determina las demás propiedades, permisos y cuenta; debe validar el acceso a los campos y asociaciones de negocios no archivados. No asumir que se puedan recuperar registros purgados. La propiedad de estado y el tratamiento de valores ausentes/desconocidos fueron confirmados; no aplicar filtro por `periodo_de_ingreso`. Paginación interrumpida no implica ausencia ni autoriza borrar.

## Worker e inicio manual

- **Decisión**: worker ejecutable en solución independiente; el Hub inicia la ejecución y consulta su estado por el contrato de [API y worker](contracts/api-y-worker.md). El worker accede a datos del Hub mediante la API, con identidad de servicio independiente. La composición y el adaptador de inicio dependen del entorno aprobado.
- **Motivo**: aclaración del responsable y constitución IV; preserva el límite de acceso a datos y permite preparar la ejecución nocturna.
- **Alternativas**: proceso programado dentro de la API, acceso directo del worker a base de datos o tratar una cola en memoria como solución distribuida; descartadas por el alcance o los límites institucionales.
- **Pendiente**: D05 para mecanismo de arranque/transporte, identidad, exclusión durable y revocación; D03 para alojamiento y programación futura. No asumir que la arquitectura de hosting existe.

## Estado, concurrencia y fallos

- **Decisión**: propuesta de una ejecución activa por entorno, con identificador, estados y conteos de creados, contactos actualizados, existentes sin cambios y fallidos; rechazo explícito de un inicio simultáneo. Registro de fin `parcial` o `fallida` si faltan páginas o fallan operaciones, sin atribuir conteos a negocios no procesados. Creación y cambio de contacto atómicos e idempotentes por deal; sin actualización cuando el contacto no cambia.
- **Motivo**: el operador debe distinguir finalización de una lectura incompleta y los reintentos no deben duplicar. El control debe ser compartido y recuperable para múltiples instancias.
- **Alternativas**: borrar negocios que no aparecen, marcar todo completo tras un fallo, o exclusión solo en memoria; descartadas por riesgo de pérdida o concurrencia.
- **Pendiente**: D04/D05 para persistencia del estado, expiración, recuperación y garantía de exclusión. Cuando no puedan garantizarse, mantener el inicio deshabilitado; en unitarias usar dobles.

## Identidad y secretos

- **Decisión**: el responsable confirmó que la service key de HubSpot ya tiene autorizada la lectura de negocios, contactos y usuarios. Los nombres concretos de los scopes y su funcionamiento en los escenarios de asociaciones no se han comprobado en esta sesión. En desarrollo cada host que necesite la credencial la carga mediante User Secrets asociado a ese host; User Secrets no cifra sus valores. API y worker no comparten secretos automáticamente. Un secreto de HubSpot nunca es la identidad API↔worker.
- **Motivo**: mínimo privilegio y aislamiento; [Microsoft, secretos en desarrollo](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0); [HubSpot, Service Keys](https://developers.hubspot.com/changelog/service-keys).
- **Alternativas**: almacenar la clave en `appsettings`, comandos versionados, navegador o logs; descartadas. No asumir Private App ni sistema de secretos productivo específico.
- **Pendiente**: D02/D05, validar los escenarios de asociaciones, la gestión de secretos de HubSpot por ambiente y permisos de cada host. La constitución 3.1.0 confirma autenticación propia del Hub sin control institucional adicional de acceso a la API.

## Consulta en vivo y revocación

- **Decisión**: el perfil CRM se obtiene cuando se solicita, con campos aprobados y permiso de servidor por registro; si no está disponible se informa el error. El responsable confirmó `contact.firstname`, `contact.cedula`, `deal.especialidad` y `deal.coordinador_a_cargo`. El cambio de contacto altera la persona consultada pero conserva los vínculos del negocio según FR-018.
- **Motivo**: FR-007/008/018 y constitución II–III.
- **Alternativas**: caché persistente de nombre/responsable como sustituto de la fuente, inferir permiso por nombre o exponer DTOs de HubSpot sin filtrar; descartadas.
- **Coordinación**: el responsable confirmó que `coordinador_a_cargo` es de tipo Usuario de HubSpot y que su correo se compara con el nombre de usuario del Hub, sin verificación adicional. La [documentación de propiedades](https://developers.hubspot.com/docs/api-reference/legacy/crm/properties/guide) indica usar el `id` de propietario para propiedades de usuario, y la [API de propietarios](https://developers.hubspot.com/docs/api-reference/legacy/crm/owners/guide) permite consultar ese `id` y devuelve el correo. El responsable observó que `id` y `userId` coinciden en los coordinadores consultados; esa muestra no demuestra que sean intercambiables. La propiedad tampoco implica ser el propietario principal del negocio.
- **Estado de coordinación**: el responsable confirmó que un usuario desactivado en HubSpot no conserva edición por cartera propia a partir de esa asignación, aunque su cuenta del Hub siga activa. Si el estado no puede determinarse, tampoco se concede ese permiso; se mantienen las demás reglas de autorización. La API de propietarios documenta propietarios archivados para usuarios desactivados; la lectura y evaluación del estado requieren validación técnica.
- **Pendiente**: D01/D02 para efecto contractual, validación técnica de acceso al propietario y su estado y consultas de HUB-02; D05 para definir la revocación durante una ejecución asíncrona, sin afirmar que una validación inicial la resuelve.

## Memoria caché futura

- **Decisión**: mantener en HUB-01 un puerto de lectura de perfil que reciba los IDs vigentes de negocio y contacto, con implementación directa a HubSpot por cada solicitud. Preparar el límite para una futura memoria caché con actualización prevista cada dos horas, sin crearla ni habilitarla ahora.
- **Motivo**: la consulta directa respeta FR-007/008 hoy y permite añadir luego una implementación o capa que reutilice el puerto. La autorización debe seguir en el servicio y verificarse por acción y registro en cada solicitud.
- **Alternativas**: implementar caché o programar una actualización en HUB-01; descartadas por el alcance solicitado. Cachear permisos o servir el perfil anterior después de cambiar el contacto también se descarta como sustituto de la validación.
- **Pendiente**: D06 define datos permitidos, protección, retención, aislamiento, cómo se aplica la actualización cada dos horas, invalidación ante cambio de contacto, permisos con cambios de responsable y manejo de vencimiento/fallo. La feature futura debe revisar FR-007/008 y aceptación antes de habilitarlo.
