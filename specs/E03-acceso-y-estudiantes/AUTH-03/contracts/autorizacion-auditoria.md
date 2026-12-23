# Contrato interno de autorización y auditoría: AUTH-03

Este contrato coordina el cambio a `specs/E03-acceso-y-estudiantes/AUTH-02/contracts/autorizacion.md` y sus implementaciones. Debe quedar acordado antes de dividir implementación. El contrato de AUTH-02 que recibe solo `bool` y omite el ID de cobertura queda reemplazado para decisiones nuevas de cobertura.

## Consulta de cobertura

`ICoverageAuthorizationReader` se modifica para devolver un resultado inmutable opcional con `CoverageId`, `CreatedByAccountId` y `CreatedAtUtc` de la cobertura seleccionada. Entrada: actor delegado, cartera y fecha local derivada por servidor (nunca del cliente) y cancelación. Una sola consulta filtra persona, cartera, rango inclusivo, revocación, rol y estado vigentes; elige máximo `CreatedAtUtc`, y en empate exacto mínimo `Id` según orden SQL Server. `null` significa que no hay cobertura válida; un fallo de datos se propaga y no se convierte en autorización. La identidad de cubierta/delegada/creador es inmutable.

El consumidor deriva hoy desde `IClock.UtcNow` y `America/Costa_Rica` dentro del límite de confianza del servidor. Mantener `BusinessAuthorizationContext.LocalDate` solo como contexto suministrado por servicios del servidor, no como entrada HTTP confiable; el diseño de refactor debe impedir que rutas públicas inyecten su fecha. Si no se obtiene fecha/estado/cartera necesarios, no autorizar por cobertura; Super admin y permiso transversal conservan sus reglas independientes.

## Evaluación y resultado

El evaluador mantiene acceso por sesión/cuenta vigente, estado de negocio y rol. Para mutación de negocio activo de Coordinación registra una única base: `OwnPortfolio`, después `CrossPortfolioPermission`, después `ActiveCoverage`. Super admin mantiene `SuperAdmin`; lecturas y denegaciones siguen AUTH-02. Se amplía `AuthorizationDecision` con `CoverageId` opcional y, si corresponde, identificador de evento/decisión para correlación. Para `ActiveCoverage` permitido se exige cobertura concreta; para otras bases es null. El evento de decisión guarda esa referencia; `Coverage.CreatedByAccountId` permite recuperar el creador histórico. Las decisiones de lectura permitida no generan evento y los eventos preexistentes no se alteran.

`BusinessAuthorizationService` actualmente registra `BusinessMutationDecision` antes de un cambio; el valor `Succeeded` describe la decisión permitida, no un cambio ejecutado. No atribuirle éxito funcional. Cada caso de uso que agregue una mutación debe usar una unidad transaccional compartida que: (1) relea actor, recurso, permisos y cobertura con control frente a cambios concurrentes; (2) evalúe la autorización vigente; (3) registre el cambio real y la decisión vinculada, con la cobertura elegida cuando aplique; (4) confirme todo junto o revierta. Manejar denegación durable sin confirmar una mutación. Una revocación confirmada no puede ser ignorada por una operación que se autorice después. Lotes conservan decisión y resultado por negocio.

En el branch no existe operación de edición de negocio ni ID local propietario poblado: validar el evaluador y trazabilidad con datos sintéticos; la integración de mutación confirmada queda a cargo del feature consumidor y P-06. No cambiar el sincronizador HUB-01 ni deducir el propietario desde campos CRM.

## Almacenamiento transaccional

La creación, edición y revocación de cobertura registran acción, actor, resultado, fechas antiguas/nuevas y referencia a evento, dentro de la misma transacción. Usar versión y estado de cobertura para detectar carrera y una política de aislamiento coordinada con cambios de usuario. No reutilizar `IdentityUnitOfWork` sin cambiar su traducción específica de errores de correo. No reescribir eventos antiguos al cambiar fechas, roles o revocar. La falta de auditoría impide confirmar la mutación.
