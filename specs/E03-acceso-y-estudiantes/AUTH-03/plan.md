# Plan de implementación: Delegar cobertura temporal de cartera

**Rama**: `OH_AUTH-03_Delegar_cobertura_temporal_cartera` | **Fecha**: 2026-12-23 | **Especificación**: [spec.md](spec.md)

**Entrada**: AUTH-03 y AUTH-03-AC01–AC04, clarificaciones del responsable de 2026-12-23, AUTH-02 y ACC-05–ACC-08. El nombre `AUTH-03` que informa `setup-plan.sh` identifica la carpeta de feature; la rama real se comprobó con Git.

## Resumen

Implementar gestión de cobertura por Coordinación sobre su cartera y por Super admin globalmente; consulta informativa de coberturas recibidas; vigencia inclusiva en Costa Rica, suspensión, revocación, historial, edición concurrente y decisiones de autorización auditables. Se usa la aplicación Next.js y el backend .NET/EF SQL Server existentes. Se coordina el contrato de AUTH-02 para evaluar primero cartera propia, luego permiso transversal y finalmente la cobertura vigente más recientemente creada; un evento debe conservar la cobertura elegida.

El evaluador actual solo consulta cobertura como `bool`, registra el evento de decisión **antes** de una mutación y no existe proveedor real de coberturas. En este branch tampoco hay operación de modificación de negocio ni propietario local persistido. AUTH-03 entrega gestión, consulta, evaluación y auditoría comprobables con datos sintéticos; la relación de una **mutación real completada** con su decisión requiere el feature consumidor y el mapeo propietario P-06. No se declarará AC03 completo en producción antes de esa integración.

## Contexto técnico

**Lenguajes y versiones**: C#/.NET 10; TypeScript 6; Node `>=24 <27`.

**Dependencias existentes**: ASP.NET Core, EF Core SQL Server 10.0.16, `Gmg.Common.Core` 1.1.6; Next.js 16.5.3, React 19.3.1. No se prevén dependencias nuevas.

**Persistencia**: SQL Server vía EF Core; nueva migración con metadatos y snapshot y script idempotente en `base-de-datos/`. Migración más reciente observada: `Auth02AuthorizationAudit`; consecutivo SQL siguiente 006 sujeto a verificar al implementar.

**Pruebas**: xUnit para reglas y servicios; Jest/React Testing Library para UI. Pruebas unitarias atómicas de métodos nuevos y límites. Verificación funcional de SQL solo en base de pruebas autorizada; no incorporar suites de integración o E2E pendientes de estrategia institucional.

**Plataforma**: navegador web y API propia; fechas civiles de Costa Rica calculadas con `IClock` de servidor. Sin cambios de despliegue, Docker ni telemetría.

**Escala**: carteras y coberturas de las coordinaciones del Hub; el volumen no está aprobado. Consultas paginadas y acotadas por actor; no se promete una capacidad cuantitativa sin datos de carga.

**Restricciones**: sesión real, autorización por acción y registro, historial íntegro y no purga automática; no modificar propiedad CRM, no IA, no buzones. La unidad transaccional debe proteger roles/estados y versión frente a concurrencia y registrar cambios junto con auditoría.

## Chequeo de constitución

**Versión revisada**: 4.0.0. Se comprobó antes de investigar y tras elaborar `research.md`, `data-model.md` y contratos.

| Tema y principio | Solución y evidencia | Antes | Después del diseño |
|------------------|----------------------|-------|--------------------|
| Alcance y trazabilidad (I) | AUTH-03-AC01–AC04; ACC-05–ACC-08; FR-001–FR-014. Exclusión de buzones y escritura CRM. | Cumple | Cumple para gestión y evaluador; AC03 completo en mutaciones reales depende de P-06 y consumidores. |
| Datos y negocio (II) | Identidades locales, rango inclusivo, fechas pasadas, historial y no reescritura; `data-model.md`. | Cumple con dependencia | Cumple con datos sintéticos; bloqueada la edición real por cartera hasta P-06. |
| Seguridad y privacidad (III) | Sesión y rol revalidados, controles por registro, versiones, transacción, mínimo de datos y auditoría; no purga por P-12. | Cumple con dependencia | Cumple diseño; plazo y habilitación institucional de datos reales pendientes de P-12/P-06. |
| Arquitectura y límites (IV) | `Api → Business/Repositories`, `Repositories → Business/Models`, Business → Models; composición en `Program.cs`; EF y SQL Server ya autorizados. | Cumple | Cumple; interfaces y cambios compartidos coordinados en contratos. |
| HubSpot, IA y efectos (IV–V) | No escritura a CRM, cambio de propietario, IA, correo ni otros efectos externos. | No aplica con justificación | No aplica: gestión y auditoría locales; P-06 pertenece al feature de mapeo. |
| Interfaz y accesibilidad (VI) | Rutas por rol, componentes por página y sistema visual; fechas civiles, confirmación, foco, teclado y responsividad. | Cumple | Cumple según `contracts/coberturas.md`; requiere validación tras implementación. |
| Pruebas y documentación (VII) | xUnit/Jest, errores/límites, guía de validación y documentación; sin nuevas suites de integración/E2E. | Cumple | Cumple diseño; pruebas aún no ejecutadas porque no se implementó la funcionalidad. |

No se identifican violaciones constitucionales justificadas ni excepciones. Las dependencias afectan únicamente el trabajo indicado; no se presenta una integración futura como entregada.

## Decisiones pendientes y dependencias

| ID y fuente | Decisión o conflicto | Responsable | Impacto técnico y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado / resolución |
|-------------|----------------------|-------------|--------------------------------------|-----------------------|-------------------------|---------------------|
| AUTH-03-P01; FR-007 | Se permiten rangos solapados, incluso de misma cubierta y delegada. | Responsable del producto | No imponer unicidad de intervalos. | Gestión y autorización. | Ninguna. | Resuelto 2026-12-23. |
| AUTH-03-P02; AUTH-03-AC03; AUTH-02 | Una sola base: propia → transversal → cobertura vigente más reciente. AUTH-02 hoy usa booleano, otro orden y no persiste ID de cobertura. | Responsables de AUTH-03, AUTH-02 y features consumidoras | Se cambia contrato, decisión, registro y lectores compartidos; modificación real y evento deben vincularse transaccionalmente. | Gestionar coberturas y probar evaluación/auditoría con recursos sintéticos. | Coordinar contratos y adaptar consumidores reales; propiedad local resuelta mediante P-06. | Orden aprobado; desempate técnico `CreatedAtUtc DESC, Id ASC` diseñado; integración real pendiente. |
| AUTH-03-P03; FR-012 | Cambio de rol/estado suspende o restituye conforme al spec. | Responsable del producto | Consulta debe releer participantes; se conservan fechas e historial. | Diseñar y probar estados sintéticos. | Ninguna. | Resuelto 2026-12-23. |
| AUTH-03-P04; FR-002 y aclaración de planificación | La cubierta con rol Coordinación puede estar pendiente de activación o reactivación; delegada debe estar activa al crear. | Responsable del producto | Candidatas y validación deben incluir los estados pendientes solo para cubierta; no dan sesión. | Gestión y pruebas de elegibilidad. | Ninguna. | Resuelto 2026-12-23; incorporado al spec. |
| P-06; EST-07; AUTH-02 | HUB-01 no persiste el ID local de la coordinación propietaria; estado y correspondencia CRM deben validarse. | Administración CRM, TI y responsables del mapeo | Bloquea autorización real por cartera y acreditación completa de AC03 sobre cambios de negocio. No inferir propiedad desde nombre o campos de perfil. | Gestión de cobertura, selección y autorización sintética; permisos independientes. | Feature propietario entrega ID local válido y validación institucional del mapeo. | Dependencia externa pendiente. |
| P-12; SEC-03 | Plazo institucional de retención de eventos y demás datos. | Fundación Monge, TI y responsables de datos | Bloquea definir plazo final y habilitar tratamiento real sin las aprobaciones aplicables. | Registrar y conservar sin purga automática. | Aprobación institucional de retención y privacidad. | Pendiente; regla interina aprobada. |
| AUTH-03-D01; constitución VII | Estrategia y herramientas de pruebas de integración/E2E no definidas. | Responsables técnicos y producto | No agregar suites nuevas de esos tipos. La validación de concurrencia real en SQL requiere base autorizada. | Pruebas unitarias y guía funcional con datos sintéticos. | Aprobación de estrategia y disponibilidad de base de pruebas. | Pendiente institucional; no bloquea pruebas unitarias. |

## Estructura del proyecto

### Documentación

```text
specs/E03-acceso-y-estudiantes/AUTH-03/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── contracts/coberturas.md
├── contracts/autorizacion-auditoria.md
├── quickstart.md
└── tasks.md                 # etapa posterior, no creada por este comando
```

### Código previsto

```text
backend/src/Hub.Api/Controllers/CoveragesController.cs       # nuevo, HTTP/sesión
backend/src/Hub.Api/Program.cs                               # composición compartida
backend/src/Hub.Business/Coverages/                           # nuevos DTO, reglas, casos de uso e interfaces
backend/src/Hub.Business/Authorization/                        # evaluador, decisión y contrato compartidos
backend/src/Hub.Business/Identity/                             # consultas de candidatas y unidad de trabajo coordinadas
backend/src/Hub.Models/Coverages/                              # cobertura e historial
backend/src/Hub.Models/Identity/SecurityEvent.cs               # referencia de auditoría compartida
backend/src/Hub.Models/Enums/SecurityEventAction.cs            # acciones administrativas
backend/src/Hub.Repositories/Coverages/                        # repositorio y transacción
backend/src/Hub.Repositories/Persistence/HubDbContext.cs         # configuración EF compartida
backend/tests/Hub.UnitTests/                                   # nuevas unidades y ajustes AUTH-02
base-de-datos/Migraciones/                                    # migración, diseñador y snapshot
base-de-datos/006-auth-03-coberturas.sql                      # nombre sujeto a secuencia
frontend/src/app/coverage/                                    # nueva vista de Coordinación
frontend/src/app/admin/users/                                 # administración global
frontend/src/shared/components/session-navigation/session-navigation.tsx # navegación por rol compartida
frontend/src/shared/utils/api-client/api-client.ts            # reutilizar; cambiar solo si necesario
frontend/src/shared/                                           # promover solo piezas realmente usadas por ambas vistas
```

**Decisión de estructura**: agregar comportamiento de feature en carpetas propias; mantener controladores HTTP, reglas y DTO en Business, repositorios/EF en Repositories y entidades en Models. No usar `Infrastructure` ni `frontend/src/features`. El mapeo de estudiantes/propietarios no se implementa aquí. Las rutas concretas, campos, alcance de roles, errores y `version` se acuerdan en [contrato HTTP](contracts/coberturas.md); lector, auditoría y transacción en [contrato interno](contracts/autorizacion-auditoria.md). Se coordinan antes de implementar en paralelo `Program.cs`, `HubDbContext`, `SecurityEvent`, `BusinessAuthorizationService`, `ICoverageAuthorizationReader`, migración/snapshot, navegación y componentes compartidos; una sola tarea responsable de cada archivo común. Mantener `NoCoverageAuthorizationReader` solo como sustituto explícito de pruebas si sigue siendo útil; producción registra el proveedor real.

## Fases de diseño e implementación previstas

1. **Investigación completada**: [research.md](research.md) documenta opciones, decisión, razones y límites del branch; [data-model.md](data-model.md) define campos, estados, concurrencia y auditoría.
2. **Contratos acordados**: HTTP/UI y autorización/auditoría publicados para frontend/backend; acordar cambio de AUTH-02 y estrategia de transacción con el trabajo consumidor antes de modificar contratos compartidos.
3. **Persistencia y seguridad**: entidades, control de versión, historial append-only, migración EF y SQL; consultas de candidatas mínimas, elegibilidad, transacciones, fecha local y pruebas de errores/límites. No automatizar migraciones ni purga.
4. **Casos de uso y API**: gestión de cartera propia/global y consulta recibida, validación de cuentas en transacción, errores 400/401/403/404/409, auditoría y revalidación ante revocación/cambios de estado.
5. **Integración del evaluador**: proveedor de cobertura, orden decidido, selección estable y referencia a auditoría; no convertir evento de decisión en evidencia de mutación. Probar con contextos sintéticos. Cambios de negocio futuros deben vincular decisión y modificación real en su unidad transaccional.
6. **UI**: navegación por rol, gestión propia y global, vistas recibidas, fechas sin conversión del navegador, conflictos, confirmación y accesibilidad. Las pantallas no sustituyen controles del servidor.
7. **Validación y documentación**: ejecutar guía [quickstart.md](quickstart.md) tras implementar, revisar SQL y trazabilidad, actualizar documentación pertinente y resultados por escenario. Medir SC-004 mediante tareas representativas; ninguna métrica se considera lograda en planificación.

## Seguimiento de complejidad

| Complejidad | Por qué se necesita | Alternativa descartada | Referencia |
|-------------|---------------------|------------------------|------------|
| Historial, evento y referencia de cobertura | Reconstruir quién creó la delegación y qué decisión/cambio utilizó esa autorización. | Conservar solo estado actual o inferir la cobertura desde fechas perdería evidencia. | AUTH-03-AC03, FR-010–FR-011. |
| Versión y transacción coherente con cambios de usuario | Evitar sobrescritura y autorización obsoleta durante revocación/edición/cambio de rol. | Última escritura gana contradice clarificación; lectura fuera de transacción puede quedar obsoleta. | FR-005–FR-006/FR-012. |

No se solicita ni se autoriza una excepción a la constitución.
