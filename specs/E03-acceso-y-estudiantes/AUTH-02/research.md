# Investigación de AUTH-02

**Fecha**: 2026-12-22

## Hallazgos del repositorio

- La API usa ASP.NET Core y una cookie `__Host-HubSession` con `HttpOnly`, `Secure` y `SameSite=Strict`. En cada solicitud `Program.cs` vuelve a consultar sesión y cuenta y verifica estado y rol. Los identificadores de cuenta/rol están en el principal, pero el permiso transversal y las coberturas no; deben evaluarse con estado vigente y no copiarse a claims persistentes.
- `UserAccount` está en `backend/src/Hub.Models/Identity/UserAccount.cs`; contiene correo, rol, estado y credenciales, sin autorización transversal. `UserRole` tiene solo `SuperAdmin` y `Coordination`.
- `UsersController` expone `GET/POST api/v1/admin/users`, `PATCH api/v1/admin/users/{id}/role`, y acciones de desactivación/reactivación; toda la clase requiere Super admin. Los servicios de usuarios reciben el actor de la identidad y vuelven a validar operaciones de forma atómica.
- `HubDbContext` tiene cuentas y sesiones. EF Core/SQL Server está configurado y el correo de cuenta tiene índice único filtrado e intercalación sin distinción de mayúsculas. `base-de-datos/README.md` exige que cambios de esquema incluyan entidad/configuración, migración EF con metadata y snapshot, y SQL idempotente versionado en la raíz. La API no ejecuta migraciones al arrancar.
- `SecurityEvent` solo guarda actor, acción, resultado y fecha. `SecurityEventSink` escribe a `ILogger`; no hay tabla durable de eventos. Para cubrir FR-014 se amplía el contrato/modelo con destino, base de autorización y motivo opcional, y se persisten cambios y decisiones de autorización de mutaciones y lecturas denegadas. `TargetType`/`TargetId` se exigen en cambios y decisiones, y pueden faltar en eventos sin objetivo. Las lecturas permitidas no generan evento. La auditoría de una mutación debe incluirse en la misma unidad transaccional que el cambio; no usar escritura fire-and-forget. Esto requiere que la interfaz de escritura sea esperable/asíncrona y que los casos de uso la integren en su límite transaccional. El plazo final de retención sigue pendiente; no se configura purga automática.
- No hay entidades/controladores/UI de negocios ni servicio de cobertura. El modelo conceptual aprobado establece que `BUSINESS` guardará el ID del propietario `APP_USER`; AUTH-02 consumirá ese ID. Otro feature implementa el mapeo/sincronización desde HubSpot. AUTH-02 no necesita conocer ahora el objeto ni la propiedad CRM.
- En frontend existe `frontend/src/app/admin/users/users-page.tsx`; la lista se obtiene de la API administrativa. `session-navigation.tsx` oculta la opción Usuarios a Coordinación, pero eso es solo presentación. No hay middleware de ruta como barrera suficiente, así que el servidor conserva la responsabilidad de autorización.

## Decisiones de diseño

### Decisión: autorización en Business, aplicada en cada operación

**Racional**: separar HTTP y presentación de la decisión por negocio. La entrada de la política debe incluir actor vigente, rol, estado del negocio y el ID local de `APP_USER` propietario; la decisión no se deriva de la ruta ni de una selección de la UI. Toda mutación del lote se autoriza individualmente.

**Alternativas consideradas**:

- Controlar solo botones y navegación: descartado porque una llamada directa evitaría la restricción.
- Hacer que los controladores implementen la matriz: descartado porque duplicaría reglas en cada endpoint y contradice la ubicación de lógica de negocio aprobada.
- Agregar claims de cobertura/permiso a la cookie: descartado porque ambos pueden cambiar durante una sesión y la cookie actual no representa autorización por registro.

### Decisión: permiso transversal como indicador persistente de la cuenta

**Racional**: es una autorización individual adicional, no un rol y no una cobertura. Un booleano predeterminado en falso expresa la concesión actual; los eventos de seguridad mantienen el historial de cambios. Solo produce efecto para una cuenta activa de Coordinación.

**Alternativas consideradas**:

- Crear un tercer rol: descartado expresamente por FR-002.
- Representarlo como cobertura: descartado porque amplía acciones de cartera y reglas de temporalidad que el permiso transversal no debe administrar.
- Persistir todos los grants en una tabla aparte: se puede justificar si después se requieren múltiples permisos independientes; para este único permiso global se añade complejidad sin aportar una regla adicional aprobada.

**Reglas confirmadas**: AUTH-02-P02 limpia el indicador al salir de Coordinación. AUTH-02-P03 rechaza cambios para una cuenta inactiva y exige nueva concesión tras reactivarla.

### Decisión: autorización por propietario local de BUSINESS

**Racional**: la política usa el ID local del propietario persistido en `BUSINESS`. Para edición propia se compara con el ID de la cuenta activa de Coordinación. Para coberturas, el ID identifica la cartera aunque la cuenta propietaria esté inactiva; el acceso delegado se decide con el actor y la cobertura vigente. Si el ID falta o no resuelve a una cuenta, no concede edición propia ni por cobertura. El feature de sincronización asigna este ID desde HubSpot usando la correspondencia por email aprobada previamente.

**Alternativas consideradas**:

- Hacer que AUTH-02 consulte correo/propiedad de HubSpot: descartado porque el feature de sincronización será dueño del mapeo y `BUSINESS` provee el ID local a la política.
- Elegir el objeto/campo CRM desde AUTH-02: diferido a la especificación del feature de sincronización; P-06 no bloquea AUTH-02.

### Decisión: interfaz de cobertura consumida mediante contrato de Business

**Racional original**: AUTH-03 mantiene los flujos y persistencia de coberturas; AUTH-02 consulta la vigencia para actor delegado, cartera y fecha de Costa Rica. La premisa inicial de que cualquier cobertura vigente bastaba sin selección queda sustituida por la decisión posterior de AUTH-03: seleccionar la creada más recientemente y, ante empate, el menor ID según SQL Server, para conservar su referencia en auditoría. Las bases se evalúan en orden cartera propia, permiso transversal y cobertura; la fecha se deriva en servidor.

**Alternativas consideradas**:

- Implementar cobertura dentro de AUTH-02: descartado porque AUTH-03 es la feature que define su gestión.
- Guardar una copia de coberturas en la sesión: descartado por revocación/cambio de fechas durante la sesión.
- Usar una marca de tiempo UTC como límite del rango: descartado porque la regla aprobada es de fechas locales y ambos días son inclusivos.

### Decisión: eventos de seguridad persistentes

**Racional**: `ILogger` permite diagnóstico, pero no representa por sí mismo el historial durable requerido por FR-014. Persistir actor, fecha UTC, acción, resultado, tipo/id de destino, base de autorización y motivo disponible permite auditar mutaciones y lecturas denegadas sin guardar contenido sensible. Las lecturas permitidas no generan evento. Los eventos de mutación se confirman en la misma unidad transaccional que su cambio para evitar modificaciones exitosas sin evento. AUTH-02-P04 queda resuelto. No se configurará purga automática mientras P-12 siga pendiente.

**Alternativas consideradas**:

- Conservar solo el sink actual de logs: descartado porque no cumple la trazabilidad persistente requerida.
- Guardar la fila de negocio o payload completo en el evento: descartado porque no es necesario para la auditoría y aumenta exposición de datos.
- Definir ahora un plazo arbitrario y borrar en background: descartado por P-12 y la respuesta del responsable.

## Riesgos y límites conocidos

- La comparación de correo CRM contra cuenta local corresponde al feature de sincronización y debe seguir SEC-01: sin distinción de mayúsculas, sin trim, alias ni cambio de dominio.
- P-06 y el campo CRM exacto bloquean la sincronización productiva, pero no el evaluador AUTH-02. Sin `APP_USER.Id` propietario resuelto en el negocio local, no se concede edición basada en cartera.
- Sin endpoints de negocio, este plan fija el contrato reutilizable de autorización, pero no declara completa la edición de operaciones locales que aún no existen.
- El plazo final de retención sigue pendiente; P-12 mantiene desactivada la purga automática.

