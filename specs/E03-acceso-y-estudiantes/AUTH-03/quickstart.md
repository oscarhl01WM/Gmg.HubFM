# Guía de validación: AUTH-03

Esta guía describe las comprobaciones de la funcionalidad implementada y distingue los resultados disponibles de las pruebas pendientes. Utilizar exclusivamente cuentas y negocios sintéticos y una base de pruebas autorizada. No aplicar cambios ni scripts en ambientes compartidos sin la aprobación institucional. Contratos: [HTTP e interfaz](contracts/coberturas.md), [autorización y auditoría](contracts/autorizacion-auditoria.md); estados y concurrencia: [modelo](data-model.md).

## Preparación

1. Usar Node `>=24 <27`, .NET SDK 10 y el acceso autorizado al feed NuGet configurado sin credenciales versionadas. Consultar `README.md` y `base-de-datos/README.md`; comprobar que la base de pruebas pertenece al ambiente de desarrollo autorizado y tiene aplicadas en orden las migraciones anteriores.
2. Revisar la nueva migración EF, su diseñador y snapshot contra el SQL idempotente de intervalo generado según `base-de-datos/README.md`. Aplicar solo con el procedimiento aprobado para la base de pruebas, no desde el arranque de la API. Para verificar repetición y precondiciones del script en una base autorizada, comparar esquema e historial antes y después; no reutilizar entornos compartidos.
3. Preparar cuentas sintéticas: un Super admin activo, coordinaciones A y B activas, C activa con permiso transversal, una Coordinación cubierta desactivada y una delegada desactivada. Crear sesiones válidas y completar cambios obligatorios de contraseña según AUTH-01. Preparar contextos sintéticos de negocio activo/histórico y propietario local; no usar datos personales reales ni deducir cartera desde CRM.
4. En una terminal desde `backend/`:

```powershell
dotnet restore Hub.sln
dotnet build Hub.sln --no-restore -m:1
dotnet test Hub.sln
dotnet run --project src/Hub.Api
```

5. En otra terminal desde `frontend/`:

```powershell
npm ci
npm run lint
npm run test
npm run dev
```

Configurar conexiones locales y HTTPS conforme a los README existentes; usar credenciales sintéticas sin copiarlas a archivos versionados ni al historial de comandos. La sesión y los cambios con cookies siguen las políticas de origen de la API. No elegir ni incorporar una herramienta de pruebas de integración o extremo a extremo hasta aprobación de su estrategia.

## Escenarios y resultados esperados

1. **Propia y recibida**: con A crear cobertura para B con inicio y fin iguales; A ve su registro editable y B lo ve en recibidas, con cubierta y creador. B no puede editar/revocar ni leer historial de gestión; solicitudes directas no autorizadas dejan datos sin cambios. Un Super admin crea una cobertura para cartera de A y A puede administrarla.
2. **Límites temporales**: con reloj controlado del servidor probar día anterior, ambos extremos y día posterior en Costa Rica, incluido cruce de medianoche UTC. B solo obtiene base de cobertura en el rango inclusivo; simular fallo de conversión de zona no concede autorización por cobertura.
3. **Fecha pasada y edición**: crear un rango totalmente pasado, revisar estado vencido y después modificar fechas de un registro no revocado; la decisión posterior usa fechas nuevas y la auditoría histórica no cambia. Intentar invertir fechas o cambiar participantes se rechaza. Registrar dos coberturas coincidentes para B y A: ambas se conservan.
4. **Prioridad**: para un contexto sintético activo probar propiedad junto con permiso/cobertura, permiso junto con cobertura y, finalmente, cobertura sola; verificar una única base en el orden propia → transversal → cobertura. Con dos coberturas elegibles elegir la creada más recientemente; ante igual instante verificar desempate por ID; al revocar la elegida, elegir la restante si sigue vigente.
5. **Revocación y suspensión**: cancelar confirmación no genera solicitud ni cambio; confirmar conserva historia y evita que la cobertura autorice acciones posteriores. Intentar editarla se rechaza. Desactivar delegada o cambiar rol de cubierta/delegada suspende, y restituir elegibilidad dentro del rango reanuda si no está revocada. La cubierta desactivada o pendiente de activación/reactivación que aún tiene rol Coordinación no suspende; Super admin puede crear cobertura para cualquiera de esas cuentas si la delegada está activa. Una cuenta sin sesión válida o con cambio de contraseña pendiente no accede a operaciones protegidas.
6. **Concurrencia**: abrir la misma cobertura desde dos sesiones autorizadas; guardar fechas desde la primera e intentar guardar versión anterior desde la segunda. Esperar `409`, conservar primera modificación y datos introducidos en la interfaz, y exigir recarga/revisión. Repetir edición contra revocación y cambios de rol/estado con base autorizada: nunca confirmar una edición obsoleta ni permitir que una revocación confirmada se ignore por una acción autorizada después.
7. **Auditoría y errores**: inspeccionar con una herramienta autorizada eventos y cambios de cobertura: actor, fechas anteriores/nuevas, acción, resultado y recurso. Forzar fallo de auditoría en pruebas de unidad y verificar rollback de la operación; no debe haber claves, cookies ni contraseñas. El evento de evaluación permitido no prueba por sí solo que se realizó una mutación de negocio. Los eventos previos sin ID de cobertura siguen consultables y no se reescriben.
8. **Interfaz y acceso**: comprobar navegación por rol, acceso directo rechazado, listas vacías/errores, confirmación accesible, foco y teclado en móvil/tableta/escritorio; no usar reloj de navegador ni identidad de demostración para decidir permisos. Comparar texto, campos y errores con el contrato HTTP.

Las pruebas unitarias de AUTH-03 deben cubrir los límites, ramas de autorización, persistencia fallida, clasificación de estado, concurrencia simulada y validaciones de UI; las pruebas con reloj y repositorios sustitutos no sustituyen la comprobación de concurrencia en SQL. No hay todavía rutas de mutación real de negocios ni relación local de propietario: validar evaluador con contextos sintéticos y dejar constancia de que el cumplimiento completo de AUTH-03-AC03 sobre cambios reales depende de los consumidores futuros y P-06. La retención P-12 permanece sin purga automática.

## Resultados de implementación — 2026-12-23

- Backend: `dotnet test Hub.sln --no-restore` completó 301 pruebas unitarias; se observó el aviso preexistente `xUnit2031` en `CrossPortfolioEditControllerTests.cs`.
- Frontend: `npm run lint`, `npm run test` (98 pruebas), `npx tsc --noEmit --incremental false` y `npm run build` completaron correctamente.
- EF Core: `migrations has-pending-model-changes` con `Hub.Migrations.csproj` confirmó que el modelo coincide con el snapshot. El script `006-auth-03-coberturas.sql` se generó para el intervalo idempotente desde `Auth02AuthorizationAudit` hasta `Auth03Coverages` y se revisó junto con la migración. La referencia de cobertura en eventos es nullable para conservar los anteriores. En esta primera revisión no se aplicó el script; los resultados posteriores en SQL local se detallan abajo.
- OpenAPI generado en Development: se contrastaron los siete pares ruta/método de coberturas, parámetros, cuerpos, paginación, esquemas y respuestas 200, 201, 400, 401, 403, 404 y 409 según corresponda. La API temporal se inició con un destino local ficticio; consultar OpenAPI no requirió conexión a SQL.
- Las pruebas unitarias cubren gestión y consulta por roles, fechas, selección de cobertura, auditoría y conflictos simulados. La comprobación de acceso directo, accesibilidad y adaptación visual en un entorno completo todavía requiere sesiones y datos de prueba autorizados; las pruebas de componentes no certifican por sí solas la experiencia completa.
- **T048 — SQL local autorizado**: se aplicó `006-auth-03-coberturas.sql` en `HubFM` de `.\SQLEXPRESS`, con las cuatro migraciones anteriores presentes; el historial quedó con cinco migraciones y se conservaron los seis eventos existentes. Una segunda ejecución no modificó el esquema ni los conteos. No se insertaron cuentas ni coberturas de prueba en `HubFM`.
- En una base temporal aislada de la misma instancia, con cuentas sintéticas y contextos EF independientes, se comprobaron edición simultánea, versión obsoleta con fechas iguales, carrera de edición/revocación, bloqueo durante cambio de rol, suspensión y restitución por estado, e historial de revocación. Se forzó un fallo después de escribir auditoría y se verificó el rollback SQL de creación y edición. La base y los archivos temporales se eliminaron al terminar.
- La primera carrera reprodujo un interbloqueo SQL `1205` envuelto por EF que no se traducía a conflicto. Se corrigió la búsqueda de la excepción anidada y se reprodujo un interbloqueo controlado para confirmar que devuelve conflicto y revierte la mutación. Las pruebas usaron directamente servicios y repositorios; no verifican sesiones HTTP ni interacción visual desde dos navegadores.
- **Pendiente AUTH-03-AC03 y P-06**: la selección y el evento de autorización se verifican con contextos sintéticos; falta validar el vínculo con una mutación real confirmada cuando existan propietario local y consumidor transaccional. P-12 continúa pendiente, sin purga.
- **Pendiente SC-004**: no se realizó una evaluación representativa de al menos diez participantes; no se afirma el objetivo de nueve de cada diez en menos de tres minutos.

**Correcciones posteriores a la revisión del PR**: se verificaron 303 pruebas del backend y 103 del frontend, además de lint y revisión de tipos del frontend. Se cubrieron el rechazo de versiones obsoletas con fechas sin cambios, las fechas previas de revocación, el historial de la cartera propia y los fallos al recargar después de mutaciones confirmadas. T048 quedó validada en SQL local con los límites indicados arriba.

**Segunda revisión del PR**: se verificaron 109 pruebas del frontend, lint y revisión de tipos. Las pruebas cubren envíos repetidos durante una creación pendiente, reintentos tras fallo y creación posterior deliberada; también comprueban que, después de un conflicto, las fechas recuperadas permanezcan visibles si falla la lista y que el guardado siga bloqueado si no se puede recuperar la cobertura.

### Trazabilidad de requisitos

| Requisitos | Evidencia disponible y límite |
|------------|-------------------------------|
| FR-001–FR-002 | Casos de gestión propia/global, participantes, cuentas pendientes y rangos en pruebas unitarias y componentes. |
| FR-003–FR-004, FR-007 | Evaluación sintética de cartera, fechas inclusivas, estado y solapamientos; falta la integración con cambios reales por P-06. |
| FR-005–FR-006 | Revocación, historial, fechas y conflictos probados con sustitutos y carreras controladas en SQL local; interacción con sesiones HTTP y navegadores pendiente. |
| FR-008–FR-009 | Componentes y navegación por rol, listas recibidas y controles de servidor; validación de acceso directo con sesiones reales pendiente. |
| FR-010–FR-012 | Pruebas de decisión, prioridad, referencia y elegibilidad; rollback de creación y edición comprobado en SQL local. Integración de cambios reales de negocio pendiente por P-06. |
| FR-013–FR-014 | Política sintética de negocio histórico y componentes adaptables; falta comprobación manual de accesibilidad y pantallas con usuarios. |
| AUTH-03-AC01 | Designación y vigencia inclusiva verificadas por pruebas unitarias; edición real de estudiantes pendiente del propietario local P-06 y el consumidor. |
| AUTH-03-AC02 | Vencimiento y revocación verificados en el evaluador sintético y carrera de revocación en SQL local; la comprobación sobre edición real permanece pendiente. |
| AUTH-03-AC03 | La decisión registra la cobertura seleccionada y permite identificar a su creador; asociarla a un cambio de negocio confirmado queda pendiente de P-06 y el consumidor transaccional. |
| AUTH-03-AC04 | Gestión de Super admin verificada mediante pruebas unitarias; transacciones de cobertura y auditoría comprobadas en SQL con cuentas sintéticas de Coordinación. Validación manual con sesión HTTP de Super admin pendiente. |
