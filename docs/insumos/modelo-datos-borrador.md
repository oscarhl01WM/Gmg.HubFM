# Modelo de datos del Hub FM — borrador

**Actualizado:** 22 de diciembre de 2026

**Alcance:** Estudiantes, Seguimiento de actividades, Rutas, Actividades, Asignaciones, Consultas y Accesos; incluye la estructura conceptual de notas de colegio/CECI.  
**Plataforma objetivo:** SQL Server.  
**Estado:** modelo conceptual para revisión. No es DDL ni aprobación de los módulos futuros; las entidades de usuarios, sesiones, estudiantes y ejecuciones reflejan la implementación actual de AUTH-01 y HUB-01.

Este documento se basa en el borrador 0.1, las reglas de negocio y el prototipo v3, y se actualiza con las decisiones posteriores del responsable. El diagrama combina entidades ya implementadas con propuestas conceptuales de otras funcionalidades; estas últimas siguen sujetas a revisión y no implican tablas existentes. HUB-01 lee HubSpot y conserva identidades locales; la escritura de resultados hacia HubSpot y la integración de IA siguen siendo futuras.

## Diagrama entidad-relación

```mermaid
erDiagram
    STUDENT {
        uniqueidentifier Id PK
        nvarchar HubspotDealId UK
        nvarchar HubspotContactId
    }

    APP_USER {
        uniqueidentifier Id PK
        nvarchar Email
        int Role
        int Status
        nvarchar PasswordHash
        bit MustChangePassword
        datetimeoffset CreatedAtUtc
        uniqueidentifier CreatedByUserId
    }

    USER_SESSION {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        datetimeoffset CreatedAtUtc
        datetimeoffset ExpiresAtUtc
        datetimeoffset RevokedAtUtc
    }

    STUDENT_SYNC_RUN {
        uniqueidentifier Id PK
        uniqueidentifier ActorId FK
        int Status
        datetimeoffset StartedAtUtc
        datetimeoffset FinishedAtUtc
        int Created
        int ContactUpdated
        int Unchanged
        int Failed
    }

    ACCESS_DELEGATION {
        int DelegationId PK
        uniqueidentifier OwnerUserId FK
        uniqueidentifier DelegateUserId FK
        datetime2 StartsAt
        datetime2 EndsAt
        datetime2 RevokedAt
        uniqueidentifier CreatedByUserId FK
    }

    ACCESS_DELEGATION_AUDIT {
        int DelegationAuditId PK
        int DelegationId FK
        uniqueidentifier ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    ROUTE {
        int RouteId PK
        nvarchar RouteName
        nvarchar Description
        bit IsActive
        uniqueidentifier CreatedByUserId FK
        datetime2 CreatedAt
    }

    ROUTE_VERSION {
        int RouteVersionId PK
        int RouteId FK
        int VersionNumber
        int BasedOnRouteVersionId FK
        uniqueidentifier CreatedByUserId FK
        nvarchar VersionStatus
        datetime2 CreatedAt
    }

    ROUTE_VERSION_ACTIVITY {
        int RouteVersionActivityId PK
        int RouteVersionId FK
        int ActivityId FK
        int SequenceNumber
    }

    ROUTE_VERSION_REQUIREMENT {
        int RouteVersionRequirementId PK
        int RouteVersionId FK
        int ActivityTypeId FK
        nvarchar RequirementLabel
        int SequenceNumber
    }

    ACTIVITY_TYPE {
        int ActivityTypeId PK
        nvarchar TypeName
        nvarchar HubSpotInternalName
        nvarchar CompanyPropertyName
        bit IsActive
    }

    ACTIVITY_TYPE_CRITERION {
        int TypeCriterionId PK
        int ActivityTypeId FK
        nvarchar CriterionCode
        nvarchar OperatorCode
        decimal TargetNumber
        nvarchar TargetCode
        bit IsRequired
    }

    ACTIVITY {
        int ActivityId PK
        nvarchar HubSpotActivityId
        int ActivityTypeId FK
        nvarchar ActivityName
        nvarchar ActivityStatus
        nvarchar CriteriaSource
        nvarchar CompanyPropertyOverride
        datetime2 LastCrmSyncAt
    }

    ACTIVITY_MODULE {
        int ModuleId PK
        int ActivityId FK
        nvarchar ModuleCode
        nvarchar ModuleName
        int SequenceNumber
    }

    ACTIVITY_CRITERION {
        int ActivityCriterionId PK
        int ActivityId FK
        int ModuleId FK
        nvarchar CriterionCode
        nvarchar OperatorCode
        decimal TargetNumber
        nvarchar TargetCode
        bit IsRequired
    }

    ACTIVITY_FIELD_DEFINITION {
        int FieldDefinitionId PK
        int ActivityTypeId FK
        int ActivityId FK
        nvarchar ScopeType
        nvarchar FieldCode
        nvarchar FieldLabel
        nvarchar DataType
        nvarchar HubSpotObject
        nvarchar HubSpotPropertyName
        bit RequiredForSync
    }

    ACTIVITY_FIELD_OPTION {
        int FieldOptionId PK
        int FieldDefinitionId FK
        nvarchar OptionCode
        nvarchar OptionLabel
        int SequenceNumber
    }

    BUSINESS_ROUTE_ASSIGNMENT {
        int BusinessRouteAssignmentId PK
        uniqueidentifier StudentId FK
        int RouteVersionId FK
        nvarchar AssignmentStatus
        uniqueidentifier AssignedByUserId FK
        datetime2 AssignedAt
        uniqueidentifier ReplacedByUserId FK
        datetime2 ReplacedAt
    }

    BUSINESS_ACTIVITY_ASSIGNMENT {
        int ActivityAssignmentId PK
        uniqueidentifier StudentId FK
        int BusinessRouteAssignmentId FK
        int ActivityId FK
        int RouteVersionActivityId FK
        int RouteVersionRequirementId FK
        nvarchar AssignmentOrigin
        nvarchar AssignmentStatus
        nvarchar ActivityNameSnapshot
        uniqueidentifier AssignedByUserId FK
        datetime2 AssignedAt
        uniqueidentifier RemovedByUserId FK
        datetime2 RemovedAt
    }

    ACTIVITY_RESULT_REVISION {
        int ResultRevisionId PK
        int ActivityAssignmentId FK
        int RevisionNumber
        uniqueidentifier RecordedByUserId FK
        datetime2 RecordedAt
    }

    ACTIVITY_RESULT_VALUE {
        int ResultValueId PK
        int ResultRevisionId FK
        int ActivityCriterionId FK
        int FieldDefinitionId FK
        decimal NumberValue
        bit BooleanValue
        nvarchar TextValue
        int SingleOptionId FK
    }

    ACTIVITY_RESULT_MULTI_OPTION {
        int ResultValueId PK, FK
        int FieldOptionId PK, FK
    }

    HUBSPOT_SYNC_ATTEMPT {
        int SyncAttemptId PK
        int ResultRevisionId FK
        nvarchar HubSpotBusinessId
        nvarchar SyncStatus
        datetime2 AttemptedAt
        datetime2 AppliedAt
        nvarchar ErrorCode
        nvarchar ErrorDetails
    }

    ACTIVITY_ASSIGNMENT_AUDIT {
        int AuditId PK
        int ActivityAssignmentId FK
        uniqueidentifier ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    BUSINESS_ROUTE_ASSIGNMENT_AUDIT {
        int AuditId PK
        int BusinessRouteAssignmentId FK
        uniqueidentifier ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    SCHOOL_GRADE_REPORT {
        int SchoolGradeReportId PK
        nvarchar SchoolPeriodLabel
        nvarchar SourceFileName
        nvarchar SourceDocumentReference
        uniqueidentifier CreatedByUserId FK
        datetime2 CreatedAt
    }

    SCHOOL_GRADE_REPORT_VERSION {
        int ReportVersionId PK
        int SchoolGradeReportId FK
        int VersionNumber
        nvarchar ReviewStatus
        uniqueidentifier ReviewedByUserId FK
        datetime2 ReviewedAt
        datetime2 CreatedAt
    }

    SCHOOL_GRADE_ENTRY {
        int GradeEntryId PK
        int ReportVersionId FK
        nvarchar SubjectCode
        nvarchar SubjectName
        nvarchar RawGradeValue
        decimal NumericGradeValue
    }

    SCHOOL_GRADE_FORMULA_VERSION {
        int FormulaVersionId PK
        nvarchar FormulaName
        nvarchar FormulaStatus
        nvarchar ScaleDefinition
        nvarchar RoundingRule
    }

    SCHOOL_GRADE_CALCULATION {
        int CalculationId PK
        int ReportVersionId FK
        int FormulaVersionId FK
        decimal CalculatedValue
        datetime2 CalculatedAt
    }

    APP_USER ||--o{ USER_SESSION : has_sessions
    APP_USER ||--o{ STUDENT_SYNC_RUN : initiates
    APP_USER ||--o{ ROUTE_VERSION : creates
    APP_USER ||--o{ ACCESS_DELEGATION : delegates
    APP_USER ||--o{ ACCESS_DELEGATION : receives
    ACCESS_DELEGATION ||--o{ ACCESS_DELEGATION_AUDIT : changes
    APP_USER ||--o{ ACCESS_DELEGATION_AUDIT : actor

    ROUTE ||--o{ ROUTE_VERSION : versions
    ROUTE_VERSION o|--o{ ROUTE_VERSION : copied_from
    ROUTE_VERSION ||--o{ ROUTE_VERSION_ACTIVITY : contains
    ACTIVITY ||--o{ ROUTE_VERSION_ACTIVITY : included
    ROUTE_VERSION ||--o{ ROUTE_VERSION_REQUIREMENT : requires
    ACTIVITY_TYPE ||--o{ ROUTE_VERSION_REQUIREMENT : requirement_type

    ACTIVITY_TYPE ||--o{ ACTIVITY : classifies
    ACTIVITY_TYPE ||--o{ ACTIVITY_TYPE_CRITERION : default_criteria
    ACTIVITY ||--o{ ACTIVITY_MODULE : has_modules
    ACTIVITY ||--o{ ACTIVITY_CRITERION : effective_criteria
    ACTIVITY_MODULE o|--o{ ACTIVITY_CRITERION : optional_module_scope
    ACTIVITY_TYPE o|--o{ ACTIVITY_FIELD_DEFINITION : type_fields
    ACTIVITY o|--o{ ACTIVITY_FIELD_DEFINITION : local_fields
    ACTIVITY_FIELD_DEFINITION ||--o{ ACTIVITY_FIELD_OPTION : options

    STUDENT ||--o{ BUSINESS_ROUTE_ASSIGNMENT : route_history
    ROUTE_VERSION ||--o{ BUSINESS_ROUTE_ASSIGNMENT : assigned_version
    STUDENT ||--o{ BUSINESS_ACTIVITY_ASSIGNMENT : activity_history
    BUSINESS_ROUTE_ASSIGNMENT o|--o{ BUSINESS_ACTIVITY_ASSIGNMENT : route_context
    ACTIVITY ||--o{ BUSINESS_ACTIVITY_ASSIGNMENT : assigned_activity
    ROUTE_VERSION_ACTIVITY o|--o{ BUSINESS_ACTIVITY_ASSIGNMENT : fulfills_concrete_item
    ROUTE_VERSION_REQUIREMENT o|--o{ BUSINESS_ACTIVITY_ASSIGNMENT : fulfills_requirement

    BUSINESS_ACTIVITY_ASSIGNMENT ||--o{ ACTIVITY_RESULT_REVISION : result_history
    ACTIVITY_RESULT_REVISION ||--o{ ACTIVITY_RESULT_VALUE : values
    ACTIVITY_CRITERION o|--o{ ACTIVITY_RESULT_VALUE : criterion_value
    ACTIVITY_FIELD_DEFINITION o|--o{ ACTIVITY_RESULT_VALUE : special_field_value
    ACTIVITY_FIELD_OPTION o|--o{ ACTIVITY_RESULT_VALUE : single_choice
    ACTIVITY_RESULT_VALUE ||--o{ ACTIVITY_RESULT_MULTI_OPTION : multi_choice
    ACTIVITY_FIELD_OPTION ||--o{ ACTIVITY_RESULT_MULTI_OPTION : selected_option
    ACTIVITY_RESULT_REVISION ||--o{ HUBSPOT_SYNC_ATTEMPT : future_sync
    BUSINESS_ACTIVITY_ASSIGNMENT ||--o{ ACTIVITY_ASSIGNMENT_AUDIT : changes
    BUSINESS_ROUTE_ASSIGNMENT ||--o{ BUSINESS_ROUTE_ASSIGNMENT_AUDIT : changes

    SCHOOL_GRADE_REPORT ||--o{ SCHOOL_GRADE_REPORT_VERSION : revisions
    SCHOOL_GRADE_REPORT_VERSION ||--o{ SCHOOL_GRADE_ENTRY : subject_grades
    SCHOOL_GRADE_REPORT_VERSION ||--o{ SCHOOL_GRADE_CALCULATION : calculations
    SCHOOL_GRADE_FORMULA_VERSION o|--o{ SCHOOL_GRADE_CALCULATION : formula_used
    APP_USER o|--o{ SCHOOL_GRADE_REPORT_VERSION : reviewer
```

## Cómo leer el modelo

### Identidad, negocios y datos de HubSpot

- **STUDENT** es la identidad local de un estudiante por negocio de HubSpot. Contiene un `Id` local estable, `HubspotDealId` y `HubspotContactId`. El ID de negocio es obligatorio y único; el de contacto es obligatorio y puede repetirse cuando varios negocios pertenecen al mismo contacto. Ambos IDs externos son cadenas opacas de hasta 450 caracteres; no se convierten a números.
- El modelo actual no tiene tablas locales separadas para negocios y contactos. Las futuras rutas, asignaciones y resultados se relacionarían con el `Id` de **STUDENT**, que identifica el negocio; las claves y relaciones concretas de esas funcionalidades siguen por definir.
- Nombre y cédula proceden de `contact.firstname` y `contact.cedula`; especialidad y coordinación proceden de `deal.especialidad` y `deal.coordinador_a_cargo`. El estado procede de `deal.estado`. Se consultan en HubSpot cuando se necesitan y no se guardan en **STUDENT**. La lista y la ficha son de solo lectura; un campo vacío se muestra como «No disponible» y un error de consulta se informa como indisponibilidad.
- `periodo_de_ingreso` es la propiedad de HubSpot para el periodo de permanencia. No se usa para filtrar la sincronización ni se guarda en **STUDENT**. Si otra funcionalidad necesita un periodo adicional, debe definir su fuente y significado antes de incorporarlo.
- `coordinador_a_cargo` es de tipo Usuario de HubSpot y se interpreta como ID de propietario para consultar su información. La lista presenta su nombre cuando está disponible. Para futuras reglas de edición de cartera, el correo del usuario de HubSpot se compara con el correo de la cuenta del Hub sin exigir verificación adicional. Un usuario de HubSpot desactivado, con estado desconocido o sin correspondencia única no concede edición por cartera propia. La edición por cartera y sus validaciones reales siguen pendientes; no se guarda actualmente una relación local `CoordinatorUserId` ni se infiere que la coordinación sea el propietario principal del negocio.
- Un contacto puede tener varios negocios históricos, pero como máximo uno puede estar activo simultáneamente dentro del pipeline SoyCambio configurado para el ambiente. El Hub ignora otros pipelines, también al validar esta regla. El valor interno `Activo` identifica un negocio activo; los otros estados confirmados son `Egresado`, `Excluido` y `Retiro voluntario`. La lista inicia en Activo y permite seleccionar uno de los demás estados.

### Sincronización de identidades

- La sincronización manual lee negocios no archivados y sus asociaciones en el pipeline configurado, sin filtrar por periodo. Los archivados no se consultan; su ausencia no elimina una identidad guardada anteriormente.
- Se crea **STUDENT** para cada negocio elegible nuevo. Si ya existe con el mismo contacto, no se actualiza. La única excepción es un contacto asociado único diferente: se actualiza solo `HubspotContactId` y se conserva el `Id` local y el ID de negocio. Un negocio sin contacto o con varios contactos distintos se cuenta como fallido sin modificar su identidad.
- Si hay dos o más negocios activos del mismo contacto dentro de SoyCambio, cada negocio activo involucrado se cuenta como fallido, sin elegir uno. Un estado vacío o desconocido también falla. Si la lectura inicial de negocios y asociaciones queda incompleta, no se crea ni actualiza ningún estudiante en esa ejecución.
- **STUDENT_SYNC_RUN** registra la ejecución manual: ID, cuenta que la inició, estado, inicio y fin, y conteos de creados, contactos actualizados, existentes sin cambios y fallidos. Los estados son pendiente, en curso, completada, parcial o fallida. El registro no guarda perfiles, credenciales ni respuestas CRM. Su retención y la identidad de una futura ejecución programada siguen pendientes.
- En Development la API inicia el worker como proceso separado y usa un bloqueo SQL para coordinar ejecuciones; la API conserva el acceso a la base. La persistencia básica se validó en la base local autorizada, pero concurrencia, recuperación y pérdida de permisos siguen pendientes de validación. La programación nocturna y el alojamiento son una tarea futura.
- Se prevé un caché temporal de datos de HubSpot con actualización cada dos horas en una tarea futura. No está implementado ni forma parte de la persistencia actual de estudiantes; sus políticas de frescura, invalidación y acceso siguen pendientes.

### Rutas y asignaciones por negocio

- **ROUTE** es el catálogo de rutas y no tiene periodo académico. Una ruta activa puede recibir nuevas asignaciones.
- **ROUTE_VERSION** conserva cada configuración. Una versión asignada queda inmutable; al modificarla se crea una copia/version nueva. Las versiones previas y sus asignaciones se conservan.
- **ROUTE_VERSION_ACTIVITY** contiene actividades concretas. **ROUTE_VERSION_REQUIREMENT** representa una unidad requerida por tipo. Repetir un requisito crea otra unidad y aumenta el total de la ruta.
- **BUSINESS_ROUTE_ASSIGNMENT** vincularía el registro **STUDENT** de un negocio con una versión. La relación del diagrama es conceptual y aún no está implementada. Una asignación vigente puede existir por negocio; al reemplazar la ruta, la anterior pasa al historial y la nueva se registra sin sobrescribirla.
- **BUSINESS_ACTIVITY_ASSIGNMENT** es la actividad asignada realmente al negocio. Puede apuntar a una actividad concreta, a una unidad requerida por tipo o ser complementaria. Las actividades complementarias no aumentan el avance de ruta.
- Una asignación retirada conserva sus resultados e historial. Si correspondía a una unidad de la ruta, esa unidad permanece en el denominador y queda pendiente hasta que una asignación activa aprobada la satisfaga.
- Una actividad asignada puede quedar vinculada a una sola unidad de ruta. Así no suma dos veces aunque su tipo coincida con un requisito. Un requisito se satisface con una actividad cuyo tipo coincide y cuyo resultado cumple los criterios.
- La asignación de ruta requiere que sus actividades concretas puedan asignarse. Una actividad sin criterios efectivos no se puede asignar. Las actividades fuera de la ruta y las de una versión histórica no aumentan el avance de la ruta vigente.
- Quitar un elemento en la revisión previa no cambia la plantilla de ruta. Si era un elemento concreto, permanece pendiente aunque todavía no exista una asignación de actividad.

### Catálogo, criterios, resultados y campos especiales

- **ACTIVITY_TYPE**, para TIP-01, se propone con columnas para nombre visible, nombre interno y tipo de dato de la propiedad principal de negocio de HubSpot, y JSON para las propiedades especiales. Se propone una reserva auxiliar transaccional para la unicidad de propiedades especiales vinculadas y control de concurrencia para el JSON. El diseño detallado y las decisiones pendientes están en `specs/E04-rutas-y-asignaciones/TIP-01/data-model.md`; todavía no implica un esquema aplicado ni escrituras en HubSpot.
- Los criterios predeterminados se guardan en **ACTIVITY_TYPE_CRITERION**. Al configurar una actividad, sus criterios efectivos se copian a **ACTIVITY_CRITERION**. La copia conserva la configuración recibida aunque después cambie el predeterminado del tipo.
- **CriteriaSource** indica si los criterios efectivos provienen de la configuración copiada del tipo o de una sobrescritura local. Una actividad sin criterios efectivos no se puede asignar.
- Los códigos previstos incluyen nota mínima, aprobado/reprobado, asistencia y completitud de módulos. Todos los criterios efectivos se evalúan con AND.
- **ACTIVITY_MODULE** registra los módulos de una actividad. Los criterios por módulo se asocian a **ModuleId**. Los valores permitidos, escalas y validaciones de cada criterio aún deben concretarse.
- **ACTIVITY_RESULT_REVISION** guarda cada registro o corrección. **ACTIVITY_RESULT_VALUE** conserva los valores de criterios y campos especiales de esa revisión. Aprobación y completitud se derivan de los criterios y valores vigentes, no se mantienen como estados editables duplicados.
- Un valor requerido vacío es faltante, no aprobado. La actividad sigue pendiente si falta un dato necesario. Un curso se considera llevado cuando hay un dato explícito para su criterio de aprobación; una nota vacía no cuenta como curso llevado.
- El porcentaje de fallos considera solo actividades con resultado registrado. Los datos faltantes no entran al numerador ni al denominador. Si no hay resultados, se muestra “Sin resultados”.
- **ACTIVITY_FIELD_DEFINITION** representa conceptualmente campos especiales del tipo o de una actividad. Para TIP-01, la configuración del tipo se propone en JSON: los campos locales admiten texto o texto de varias líneas; los vinculados utilizan los tipos confirmados en TIP-01 y conservan sus opciones por valor interno con el booleano `hidden`. La configuración de campos propios de actividades y otros tipos de datos pertenece a funcionalidades posteriores.
- Cada propiedad especial del tipo guarda si es requerida para completar una actividad. Una propiedad opcional vacía no cuenta como dato faltante al evaluar la completitud. La captura y evaluación son posteriores a TIP-01 y se distinguen de la obligatoriedad para sincronizar.
- Los campos definidos en el tipo pueden guardar objeto y nombre interno de una propiedad existente de HubSpot, y marcarse como requeridos para sincronizar. No se crearán propiedades en HubSpot. Los campos locales definidos directamente en una actividad no se sincronizan.
- **RequiredForSync** es distinto de un criterio de aprobación. Un campo requerido para sincronizar vacío no bloquea guardar el resultado local; se omite de los datos preparados y el envío futuro queda pendiente.
- La propiedad especial Compañía se guarda como predeterminada en el tipo y puede tener una sobrescritura por actividad. No aparece como columna del catálogo.
- **HUBSPOT_SYNC_ATTEMPT** es una propuesta para la futura escritura de resultados hacia HubSpot; es distinta de **STUDENT_SYNC_RUN**, que registra la lectura y sincronización actual de identidades.

### Notas de colegio / CECI

- El prototipo mantiene reportes de notas bajo el contacto. El esquema actual no tiene una tabla local de contactos; queda por decidir cómo relacionar **SCHOOL_GRADE_REPORT** con la identidad pertinente y si el reporte pertenece al contacto o a un negocio. El diagrama no fija esa relación.
- **SCHOOL_GRADE_REPORT** identifica el reporte y su periodo escolar. **SourceDocumentReference** es una referencia a un archivo administrado por la aplicación; no guarda la imagen como base64 ni implica enviarla a un servicio externo.
- **SCHOOL_GRADE_REPORT_VERSION** conserva revisiones y revisión humana. **SCHOOL_GRADE_ENTRY** guarda materia y valor original. **NumericGradeValue** puede quedar vacío si no se puede convertir el valor con seguridad.
- **SCHOOL_GRADE_CALCULATION** conserva el resultado asociado a una versión de fórmula. **SCHOOL_GRADE_FORMULA_VERSION** permite reproducir cálculos históricos cuando se aprueben escala, pesos y redondeo.
- La fórmula y los datos actuales del prototipo son ejemplos. No hay fórmula productiva aprobada. La imagen se previsualiza localmente; la extracción del prototipo es simulada y la revisión es humana.

### Accesos y auditoría

- **APP_USER** es la cuenta implementada: conserva correo, un único rol principal, estado, hash de contraseña y estado de cambio obligatorio. El correo no tiene restricción de dominio y es único entre cuentas no desactivadas; puede reutilizarse después de desactivar la cuenta anterior. Los roles principales son Super admin y Coordinación; el permiso de edición transversal es una autorización adicional pendiente, no un rol.
- **USER_SESSION** registra las sesiones del Hub y su expiración o revocación. La autenticación y la autorización se comprueban en el servidor; una cuenta desactivada no conserva acceso.
- Coordinación puede consultar todas las carteras y editar la propia o una delegada vigente. Coordinación con permiso de edición puede editar datos de Hub FM de cualquier negocio y registrar notas CECI. Super admin administra registros, usuarios y delegaciones.
- **ACCESS_DELEGATION** guarda inicio, fin, revocación y creador. La delegación vence por fecha y no cambia el propietario del negocio en HubSpot.
- Las tablas de auditoría registran actor, acción y fecha para asignaciones, cambios de ruta y delegaciones. El historial no se borra al retirar una asignación o reemplazar una ruta.

## Vistas y cálculos derivados

Los conteos gerenciales se derivan de vistas o consultas, no de columnas duplicadas:

1. **Directorio de negocios.** Una fila por negocio con datos de HubSpot; la implementación actual muestra nombre, cédula, especialidad y coordinación, inicia en Activo y permite seleccionar otro estado. La búsqueda y los filtros de especialidad y avance se contemplan para funcionalidades posteriores. Cuando se implementen los filtros de avance, sus reglas y los valores de negocios sin ruta deberán respetar las decisiones vigentes.
2. **Avance de ruta vigente.** Total = actividades concretas más unidades requeridas de la versión asignada. Completadas = unidades aprobadas. Las actividades complementarias no cuentan. Una actividad completa una sola unidad; una asignación retirada deja la unidad pendiente.
3. **Estado de seguimiento.** Se calcula entre resultados registrados: verde 0–10 %, amarillo >10–30 %, naranja >30–60 % y rojo >60–100 %. Sin resultados registrados se muestra “Sin resultados”.
4. **Aviso de curso llevado.** Compara por ahora el nombre de actividad guardado en la asignación con resultados de negocios previos del mismo contacto. La comparación por identificador puede reemplazarla cuando se valide un ID estable.
5. **Consulta por ruta, actividad y tipo.** Total cuenta negocios con ruta; Completadas cuenta negocios con todas las unidades aprobadas; En curso incluye avance parcial y 0/N. Coordinación y demás filtros se combinan con AND.

La condición para una ruta con cero actividades concretas y cero requisitos se debe definir antes de cerrar el cálculo productivo. El modelo no supone que esté completada.

## Restricciones candidatas para SQL Server

- En las tablas implementadas, las identidades internas de usuarios, sesiones, estudiantes y ejecuciones son `uniqueidentifier`. **STUDENT** usa IDs externos como `nvarchar(450)` con colación binaria, y un índice único para `HubspotDealId`; no existe índice único para `HubspotContactId`. Los tipos de las demás entidades del diagrama son candidatos y no establecen el esquema definitivo.
- Las relaciones físicas ya implementadas incluyen sesión y ejecución hacia **APP_USER**. Las claves foráneas hacia rutas, actividades, asignaciones, resultados y reportes son propuestas sujetas a las decisiones de esas funcionalidades; actualmente no hay tabla local de contacto ni de negocio separada de **STUDENT**.
- Propuesta conceptual de restricciones: como máximo un negocio Activo por contacto dentro del pipeline SoyCambio configurado, una sola asignación de ruta vigente por negocio y una sola asignación activa de la misma actividad por negocio. El diseño físico y la validación del estado de HubSpot se definen en la feature correspondiente; no se infiere que estos índices ya existan ni que deban validar otros pipelines.
- Evaluar índices para asignaciones y resultados cuando se definan esos esquemas. Estado y coordinación se consultan en HubSpot y no son columnas locales indexadas en **STUDENT**.
- Una asignación de ruta debe apuntar a una actividad concreta o a un requisito, nunca a ambos. Ambos vínculos vacíos identifican una asignación complementaria.
- Un campo especial pertenece al tipo o a la actividad, no a ambos. Solo los campos de tipo pueden tener mapeo a HubSpot.
- Un valor de resultado corresponde a un criterio o a un campo especial, nunca a ambos. Las opciones múltiples se usan solo para campos multiselección.
- Para los esquemas futuros, evaluar `DATE` para límites de calendario y `DATETIME2` en UTC para eventos y auditoría. Las sesiones y ejecuciones implementadas usan `datetimeoffset` en UTC.
- La consistencia entre negocio, asignación de ruta, versión y elemento requiere claves compuestas o validación transaccional en el servicio.
- Estados, visibilidad y permisos se aplican en la capa de servicio además de las restricciones referenciales.

## Decisiones y validaciones pendientes

1. Validar formato y longitud del eventual `HubSpotActivityId` y el esquema de actividades. Ya se confirmó que negocio corresponde a Deal y que **STUDENT** conserva los IDs de negocio y contacto como cadenas de hasta 450 caracteres.
2. Si una funcionalidad futura requiere otro periodo además de `periodo_de_ingreso`, definir su significado y propiedad de origen; HUB-01 no filtra por periodo.
3. Validar los casos de acceso al propietario identificado por `coordinador_a_cargo`, especialmente su estado y la correspondencia para edición. Ya se observó en la lista local al menos una coordinación resuelta. Su correo se compara con el de **APP_USER**, sin exigir verificación adicional; si está desactivado o no se puede determinar su estado, esa asignación no concede edición por cartera propia.
4. Definir valores y escalas de nota, asistencia, aprobado/reprobado y completitud de módulos, incluidos datos válidos y correcciones.
5. Aprobar escala, pesos, materias, fórmula y redondeo de notas de colegio/CECI. Confirmar política de retención y referencia del archivo de imagen.
6. Para la futura escritura de resultados en HubSpot, definir objeto y propiedades destino, negocio al que escribe, permisos, estados, errores, reintentos y trazabilidad. Esta escritura es distinta de la sincronización actual de estudiantes, que solo lee HubSpot.
7. Confirmar si el nombre guardado de actividad será el criterio temporal para identificar cursos repetidos y cuándo podrá usarse un ID estable.
8. Definir el comportamiento de avance y consulta para rutas sin unidades.

## Cambios respecto al borrador 0.1

- Se separó el contacto del negocio de HubSpot; rutas y resultados pertenecen al negocio.
- Se retiró el periodo académico local de rutas y versiones.
- Se añadieron versiones de ruta, requisitos por tipo y relaciones para evitar doble conteo.
- Se ampliaron criterios, historial de resultados, campos especiales y sincronización futura.
- Se incorporaron permisos por cartera/delegación y notas de colegio con revisión e historial.
- Aprobación, porcentajes, avance y conteos se documentan como cálculos derivados.
- Las decisiones posteriores de HUB-01 sustituyen las tablas conceptuales separadas de contacto y negocio por la identidad implementada **STUDENT**; los perfiles se consultan en HubSpot y las entidades futuras conservan sus decisiones pendientes.
