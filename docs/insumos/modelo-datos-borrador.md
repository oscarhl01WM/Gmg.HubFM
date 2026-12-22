# Modelo de datos del Hub FM — borrador

**Actualizado:** 17 de diciembre de 2026  
**Alcance:** Estudiantes, Seguimiento de actividades, Rutas, Actividades, Asignaciones, Consultas y Accesos; incluye la estructura conceptual de notas de colegio/CECI.  
**Plataforma objetivo:** SQL Server.  
**Estado:** modelo conceptual para revisión. No es DDL ni esquema aprobado.

Esta versión reemplaza el borrador 0.1. Se basa en las reglas de negocio del 17 de diciembre y el prototipo v3. El prototipo usa datos locales y no ejecuta escrituras reales a HubSpot ni a OpenAI. La configuración futura de integración se documenta como preparación, no como integración habilitada.

## Diagrama entidad-relación

```mermaid
erDiagram
    STUDENT_CONTACT {
        int ContactId PK
        nvarchar HubSpotContactId UK
        nvarchar FullName
        nvarchar Identification
        nvarchar Specialty
        datetime2 LastCrmSyncAt
    }

    BUSINESS {
        int BusinessId PK
        nvarchar HubSpotBusinessId UK
        int ContactId FK
        nvarchar StatusCode
        nvarchar HubSpotOwnerId
        nvarchar HubSpotCoordinatorValue
        int CoordinatorUserId FK
        nvarchar BusinessPeriodValue
        nvarchar StayPeriodValue
        datetime2 LastCrmSyncAt
    }

    APP_USER {
        int UserId PK
        nvarchar InstitutionalEmail UK
        nvarchar HubSpotOwnerId
        bit IsActive
    }

    APP_ROLE {
        int RoleId PK
        nvarchar RoleCode UK
        nvarchar RoleName
    }

    USER_ROLE {
        int UserId PK, FK
        int RoleId PK, FK
    }

    ACCESS_DELEGATION {
        int DelegationId PK
        int OwnerUserId FK
        int DelegateUserId FK
        datetime2 StartsAt
        datetime2 EndsAt
        datetime2 RevokedAt
        int CreatedByUserId FK
    }

    ACCESS_DELEGATION_AUDIT {
        int DelegationAuditId PK
        int DelegationId FK
        int ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    ROUTE {
        int RouteId PK
        nvarchar RouteName
        nvarchar Description
        bit IsActive
        int CreatedByUserId FK
        datetime2 CreatedAt
    }

    ROUTE_VERSION {
        int RouteVersionId PK
        int RouteId FK
        int VersionNumber
        int BasedOnRouteVersionId FK
        int CreatedByUserId FK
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
        int BusinessId FK
        int RouteVersionId FK
        nvarchar AssignmentStatus
        int AssignedByUserId FK
        datetime2 AssignedAt
        int ReplacedByUserId FK
        datetime2 ReplacedAt
    }

    BUSINESS_ACTIVITY_ASSIGNMENT {
        int ActivityAssignmentId PK
        int BusinessId FK
        int BusinessRouteAssignmentId FK
        int ActivityId FK
        int RouteVersionActivityId FK
        int RouteVersionRequirementId FK
        nvarchar AssignmentOrigin
        nvarchar AssignmentStatus
        nvarchar ActivityNameSnapshot
        int AssignedByUserId FK
        datetime2 AssignedAt
        int RemovedByUserId FK
        datetime2 RemovedAt
    }

    ACTIVITY_RESULT_REVISION {
        int ResultRevisionId PK
        int ActivityAssignmentId FK
        int RevisionNumber
        int RecordedByUserId FK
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
        int ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    BUSINESS_ROUTE_ASSIGNMENT_AUDIT {
        int AuditId PK
        int BusinessRouteAssignmentId FK
        int ActorUserId FK
        nvarchar ActionCode
        datetime2 ActionAt
    }

    SCHOOL_GRADE_REPORT {
        int SchoolGradeReportId PK
        int ContactId FK
        nvarchar SchoolPeriodLabel
        nvarchar SourceFileName
        nvarchar SourceDocumentReference
        int CreatedByUserId FK
        datetime2 CreatedAt
    }

    SCHOOL_GRADE_REPORT_VERSION {
        int ReportVersionId PK
        int SchoolGradeReportId FK
        int VersionNumber
        nvarchar ReviewStatus
        int ReviewedByUserId FK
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

    STUDENT_CONTACT ||--o{ BUSINESS : associated_businesses
    APP_USER o|--o{ BUSINESS : mapped_coordinator

    APP_USER ||--o{ USER_ROLE : has
    APP_ROLE ||--o{ USER_ROLE : grants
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

    BUSINESS ||--o{ BUSINESS_ROUTE_ASSIGNMENT : route_history
    ROUTE_VERSION ||--o{ BUSINESS_ROUTE_ASSIGNMENT : assigned_version
    BUSINESS ||--o{ BUSINESS_ACTIVITY_ASSIGNMENT : activity_history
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

    STUDENT_CONTACT ||--o{ SCHOOL_GRADE_REPORT : school_reports
    SCHOOL_GRADE_REPORT ||--o{ SCHOOL_GRADE_REPORT_VERSION : revisions
    SCHOOL_GRADE_REPORT_VERSION ||--o{ SCHOOL_GRADE_ENTRY : subject_grades
    SCHOOL_GRADE_REPORT_VERSION ||--o{ SCHOOL_GRADE_CALCULATION : calculations
    SCHOOL_GRADE_FORMULA_VERSION o|--o{ SCHOOL_GRADE_CALCULATION : formula_used
    APP_USER o|--o{ SCHOOL_GRADE_REPORT_VERSION : reviewer
```

## Cómo leer el modelo

### Identidad, negocios y datos de HubSpot

- **STUDENT_CONTACT** representa el contacto de HubSpot y conserva sus datos de solo lectura. Un contacto puede relacionarse con varios registros **BUSINESS**.
- **BUSINESS** representa cada negocio de HubSpot. Las rutas, asignaciones y resultados se vinculan a este registro. Guarda el estado del negocio, el periodo de permanencia y la coordinación resuelta para los permisos.
- **HubSpotBusinessId** identifica el negocio; **HubSpotContactId** identifica el contacto. La aplicación muestra primero el negocio activo y permite consultar los históricos.
- **StayPeriodValue** corresponde a la propiedad cuyo nombre interno conocido es `periodo_de_ingreso`; en pantalla se llama “periodo de permanencia”. **BusinessPeriodValue** es otra propiedad posible y su nombre interno queda pendiente de confirmación.
- **HubSpotOwnerId** conserva el propietario informado por HubSpot. La delegación de acceso no transfiere ni cambia esa propiedad.
- **CoordinatorUserId** es una relación conceptual candidata para determinar cartera propia o delegada; su persistencia forma parte del modelo provisional. El responsable confirmó que `coordinador_a_cargo` es de tipo Usuario de HubSpot y que el correo se compara con el nombre de usuario del Hub, sin exigir verificación adicional. Según HubSpot, su valor es el ID de propietario con el que se consulta el correo; falta validar el acceso real. No se infiere una equivalencia por nombre ni que el coordinador sea el propietario principal del negocio.
- Un contacto puede tener varios negocios históricos, pero solo uno puede estar activo simultáneamente. Los estados de negocio son valores de HubSpot; “Excluido” es la etiqueta visible para el estado interno correspondiente.

### Rutas y asignaciones por negocio

- **ROUTE** es el catálogo de rutas y no tiene periodo académico. Una ruta activa puede recibir nuevas asignaciones.
- **ROUTE_VERSION** conserva cada configuración. Una versión asignada queda inmutable; al modificarla se crea una copia/version nueva. Las versiones previas y sus asignaciones se conservan.
- **ROUTE_VERSION_ACTIVITY** contiene actividades concretas. **ROUTE_VERSION_REQUIREMENT** representa una unidad requerida por tipo. Repetir un requisito crea otra unidad y aumenta el total de la ruta.
- **BUSINESS_ROUTE_ASSIGNMENT** vincula un negocio con una versión. Una asignación vigente puede existir por negocio; al reemplazar la ruta, la anterior pasa al historial y la nueva se registra sin sobrescribirla.
- **BUSINESS_ACTIVITY_ASSIGNMENT** es la actividad asignada realmente al negocio. Puede apuntar a una actividad concreta, a una unidad requerida por tipo o ser complementaria. Las actividades complementarias no aumentan el avance de ruta.
- Una asignación retirada conserva sus resultados e historial. Si correspondía a una unidad de la ruta, esa unidad permanece en el denominador y queda pendiente hasta que una asignación activa aprobada la satisfaga.
- Una actividad asignada puede quedar vinculada a una sola unidad de ruta. Así no suma dos veces aunque su tipo coincida con un requisito. Un requisito se satisface con una actividad cuyo tipo coincide y cuyo resultado cumple los criterios.
- La asignación de ruta requiere que sus actividades concretas puedan asignarse. Una actividad sin criterios efectivos no se puede asignar. Las actividades fuera de la ruta y las de una versión histórica no aumentan el avance de la ruta vigente.
- Quitar un elemento en la revisión previa no cambia la plantilla de ruta. Si era un elemento concreto, permanece pendiente aunque todavía no exista una asignación de actividad.

### Catálogo, criterios, resultados y campos especiales

- **ACTIVITY_TYPE** se configura con nombre visible y nombre interno de HubSpot. El nombre interno es metadato obligatorio; el prototipo no lo usa para escribir en HubSpot.
- Los criterios predeterminados se guardan en **ACTIVITY_TYPE_CRITERION**. Al configurar una actividad, sus criterios efectivos se copian a **ACTIVITY_CRITERION**. La copia conserva la configuración recibida aunque después cambie el predeterminado del tipo.
- **CriteriaSource** indica si los criterios efectivos provienen de la configuración copiada del tipo o de una sobrescritura local. Una actividad sin criterios efectivos no se puede asignar.
- Los códigos previstos incluyen nota mínima, aprobado/reprobado, asistencia y completitud de módulos. Todos los criterios efectivos se evalúan con AND.
- **ACTIVITY_MODULE** registra los módulos de una actividad. Los criterios por módulo se asocian a **ModuleId**. Los valores permitidos, escalas y validaciones de cada criterio aún deben concretarse.
- **ACTIVITY_RESULT_REVISION** guarda cada registro o corrección. **ACTIVITY_RESULT_VALUE** conserva los valores de criterios y campos especiales de esa revisión. Aprobación y completitud se derivan de los criterios y valores vigentes, no se mantienen como estados editables duplicados.
- Un valor requerido vacío es faltante, no aprobado. La actividad sigue pendiente si falta un dato necesario. Un curso se considera llevado cuando hay un dato explícito para su criterio de aprobación; una nota vacía no cuenta como curso llevado.
- El porcentaje de fallos considera solo actividades con resultado registrado. Los datos faltantes no entran al numerador ni al denominador. Si no hay resultados, se muestra “Sin resultados”.
- **ACTIVITY_FIELD_DEFINITION** permite campos especiales de multiselección, selección única, número o texto. Cada campo pertenece al tipo de actividad o a una actividad, nunca a ambos.
- Los campos definidos en el tipo pueden guardar objeto y nombre interno de una propiedad existente de HubSpot, y marcarse como requeridos para sincronizar. No se crearán propiedades en HubSpot. Los campos locales definidos directamente en una actividad no se sincronizan.
- **RequiredForSync** es distinto de un criterio de aprobación. Un campo requerido para sincronizar vacío no bloquea guardar el resultado local; se omite de los datos preparados y el envío futuro queda pendiente.
- La propiedad especial Compañía se guarda como predeterminada en el tipo y puede tener una sobrescritura por actividad. No aparece como columna del catálogo.

### Notas de colegio / CECI

- El prototipo mantiene reportes de notas bajo el contacto, por eso **SCHOOL_GRADE_REPORT** se relaciona con **STUDENT_CONTACT**. Si el negocio debe ser la unidad propietaria del reporte, habrá que cambiar esa relación.
- **SCHOOL_GRADE_REPORT** identifica el reporte y su periodo escolar. **SourceDocumentReference** es una referencia a un archivo administrado por la aplicación; no guarda la imagen como base64 ni implica enviarla a un servicio externo.
- **SCHOOL_GRADE_REPORT_VERSION** conserva revisiones y revisión humana. **SCHOOL_GRADE_ENTRY** guarda materia y valor original. **NumericGradeValue** puede quedar vacío si no se puede convertir el valor con seguridad.
- **SCHOOL_GRADE_CALCULATION** conserva el resultado asociado a una versión de fórmula. **SCHOOL_GRADE_FORMULA_VERSION** permite reproducir cálculos históricos cuando se aprueben escala, pesos y redondeo.
- La fórmula y los datos actuales del prototipo son ejemplos. No hay fórmula productiva aprobada. La imagen se previsualiza localmente; la extracción del prototipo es simulada y la revisión es humana.

### Accesos y auditoría

- **APP_USER**, **APP_ROLE** y **USER_ROLE** son un diseño provisional de acceso. La constitución 2.0.0 prevalece: cada usuario tiene exactamente un rol principal, Super admin o Coordinación; el permiso de edición transversal es individual y no es un rol. El esquema y cardinalidad del diagrama deben ajustarse antes del DDL.
- Coordinación puede consultar todas las carteras y editar la propia o una delegada vigente. Coordinación con permiso de edición puede editar datos de Hub FM de cualquier negocio y registrar notas CECI. Super admin administra registros, usuarios y delegaciones.
- **ACCESS_DELEGATION** guarda inicio, fin, revocación y creador. La delegación vence por fecha y no cambia el propietario del negocio en HubSpot.
- Las tablas de auditoría registran actor, acción y fecha para asignaciones, cambios de ruta y delegaciones. El historial no se borra al retirar una asignación o reemplazar una ruta.

## Vistas y cálculos derivados

Los conteos gerenciales se derivan de vistas o consultas, no de columnas duplicadas:

1. **Directorio de negocios.** Una fila por negocio, datos del contacto asociados, filtro inicial Activo, selección múltiple de especialidad y rango inclusivo de avance. Los filtros se combinan con AND. Un negocio sin ruta muestra 0 %.
2. **Avance de ruta vigente.** Total = actividades concretas más unidades requeridas de la versión asignada. Completadas = unidades aprobadas. Las actividades complementarias no cuentan. Una actividad completa una sola unidad; una asignación retirada deja la unidad pendiente.
3. **Estado de seguimiento.** Se calcula entre resultados registrados: verde 0–10 %, amarillo >10–30 %, naranja >30–60 % y rojo >60–100 %. Sin resultados registrados se muestra “Sin resultados”.
4. **Aviso de curso llevado.** Compara por ahora el nombre de actividad guardado en la asignación con resultados de negocios previos del mismo contacto. La comparación por identificador puede reemplazarla cuando se valide un ID estable.
5. **Consulta por ruta, actividad y tipo.** Total cuenta negocios con ruta; Completadas cuenta negocios con todas las unidades aprobadas; En curso incluye avance parcial y 0/N. Coordinación y demás filtros se combinan con AND.

La condición para una ruta con cero actividades concretas y cero requisitos se debe definir antes de cerrar el cálculo productivo. El modelo no supone que esté completada.

## Restricciones candidatas para SQL Server

- IDs internos **INT IDENTITY**; IDs externos de HubSpot como **NVARCHAR**, con longitud pendiente de validar.
- Claves foráneas entre contactos, negocios, rutas, actividades, asignaciones, resultados y usuarios.
- Índices únicos filtrados para permitir un solo negocio Activo por contacto, una sola asignación de ruta vigente por negocio y una sola asignación activa de la misma actividad por negocio.
- Índices para IDs externos, estado, coordinación, asignaciones por negocio/actividad y resultados por revisión.
- Una asignación de ruta debe apuntar a una actividad concreta o a un requisito, nunca a ambos. Ambos vínculos vacíos identifican una asignación complementaria.
- Un campo especial pertenece al tipo o a la actividad, no a ambos. Solo los campos de tipo pueden tener mapeo a HubSpot.
- Un valor de resultado corresponde a un criterio o a un campo especial, nunca a ambos. Las opciones múltiples se usan solo para campos multiselección.
- Fechas de vigencia como DATE cuando sean límites de calendario; eventos y auditoría como DATETIME2 en UTC.
- La consistencia entre negocio, asignación de ruta, versión y elemento requiere claves compuestas o validación transaccional en el servicio.
- Estados, visibilidad y permisos se aplican en la capa de servicio además de las restricciones referenciales.

## Decisiones pendientes antes del DDL y la integración

1. Confirmar que “negocio” corresponde al objeto Deal de HubSpot y validar tipo, formato y longitud de **HubSpotBusinessId**, **HubSpotContactId** y el eventual **HubSpotActivityId**.
2. Confirmar el nombre interno de la propiedad del periodo del negocio si es distinto de **periodo_de_ingreso** (periodo de permanencia).
3. Validar el acceso al propietario identificado por `coordinador_a_cargo` y a su estado. Su correo se compara con el nombre de usuario de **APP_USER**, sin exigir verificación adicional; si está desactivado o no se puede determinar su estado, esa asignación no concede edición por cartera propia.
4. Definir valores y escalas de nota, asistencia, aprobado/reprobado y completitud de módulos, incluidos datos válidos y correcciones.
5. Aprobar escala, pesos, materias, fórmula y redondeo de notas de colegio/CECI. Confirmar política de retención y referencia del archivo de imagen.
6. Definir el worker de HubSpot: objeto y propiedades destino, negocio al que escribe, permisos, estados, errores, reintentos y trazabilidad. El prototipo no hace escrituras reales.
7. Confirmar si el nombre guardado de actividad será el criterio temporal para identificar cursos repetidos y cuándo podrá usarse un ID estable.
8. Definir el comportamiento de avance y consulta para rutas sin unidades.

## Cambios respecto al borrador 0.1

- Se separó el contacto del negocio de HubSpot; rutas y resultados pertenecen al negocio.
- Se retiró el periodo académico local de rutas y versiones.
- Se añadieron versiones de ruta, requisitos por tipo y relaciones para evitar doble conteo.
- Se ampliaron criterios, historial de resultados, campos especiales y sincronización futura.
- Se incorporaron permisos por cartera/delegación y notas de colegio con revisión e historial.
- Aprobación, porcentajes, avance y conteos se documentan como cálculos derivados.
