# Plan de implementación: Aplicar permisos de lectura y edición por perfil

**Rama**: `OH_AUTH-02_Permisos-lectura-edición-perfil` | **Fecha**: 2026-12-22 | **Especificación**: [spec.md](spec.md)

**Entrada**: Especificación AUTH-02, criterios AUTH-02-AC01–AC04 y reglas ACC-01–ACC-08.

## Resumen

AUTH-02 añadirá el permiso individual de edición transversal a la cuenta local, una evaluación de autorización reutilizable en `Hub.Business` y un contrato para que cada operación protegida autorice el negocio afectado en el servidor. La evaluación usa el estado vigente de cuenta, rol, permiso, negocio y cobertura en cada operación. Compara el ID del actor con el ID propietario guardado en `BUSINESS`; no consulta HubSpot.

La administración del permiso se incorporará al API y a la página de usuarios existente, protegida para Super admin y con confirmación antes de concederlo o retirarlo. Las decisiones de autorización y cambios que lo requieran tendrán eventos persistentes sin purga automática mientras la política de retención siga pendiente.

El repositorio aún no tiene entidad ni ruta de API para estudiantes o negocios. Por eso, el diseño define el servicio y el contrato por registro, pero no inventa endpoints ni una lectura de HubSpot. Los consumidores deben suministrar el ID propietario local de `BUSINESS`; otro feature hará el mapeo/sincronización desde HubSpot y aplicará la correspondencia por email ya aprobada. P-06 no bloquea el diseño ni el evaluador de AUTH-02. La evaluación de coberturas consumirá una interfaz de lectura que AUTH-03 debe proveer.

AUTH-02 no entrega la lista/ficha de estudiantes ni las vistas completas de coberturas o tipos de actividad. La navegación existente se mantiene y prueba solo el acceso actual a Usuarios; FR-011 y SC-005 quedan pendientes de integrar con las features propietarias de esas rutas. Los escenarios de lectura real y usabilidad se medirán cuando HUB-02 entregue la lista/ficha.

## Contexto técnico

**Lenguaje y versiones**: C# con .NET 10; TypeScript con Node.js 24 o superior y menor que 27.

**Dependencias principales**: ASP.NET Core, EF Core y SQL Server para API y persistencia; `Gmg.Common.Core` 1.1.6; Next.js 16 y React 19; Jest y React Testing Library para pruebas unitarias futuras.

**Almacenamiento**: SQL Server existente mediante EF Core. Agregar el permiso a la cuenta y persistir eventos de seguridad. No se almacenará una copia de la propiedad de HubSpot ni se crearán entidades de negocio de alcance futuro sin contrato aprobado.

**Pruebas**: xUnit en backend y Jest/React Testing Library en frontend. La estrategia de integración y extremo a extremo sigue pendiente. Las pruebas unitarias de implementación deben cubrir la matriz de permisos, límites y denegaciones; no se ejecutaron pruebas durante la planificación.

**Plataforma objetivo**: navegador web y API ASP.NET Core autenticada con cookie propia del Hub.

**Tipo de proyecto**: aplicación web con API y soluciones independientes.

**Metas de rendimiento**: no hay objetivo específico de AUTH-02. La evaluación debe evitar depender de claims de larga duración y debe consultar datos de autorización vigentes por operación.

**Restricciones**: respetar la dirección `Hub.Api → Hub.Business/Hub.Repositories`, `Hub.Repositories → Hub.Business/Hub.Models` y `Hub.Business → Hub.Models`; no crear `Infrastructure`, `Application` ni `frontend/src/features`. No escribir en HubSpot. El servidor es la autoridad. Los negocios históricos siempre son de solo lectura. Mantener migración EF y script SQL idempotente en `base-de-datos/` si cambia el esquema.

**Alcance**: lectura global para Coordinación; edición de negocio activo por cartera propia, cobertura vigente, permiso individual transversal o rol Super admin, con los límites de AUTH-02. Incluye el control administrativo del permiso transversal y auditoría de las decisiones/cambios dentro del alcance. Las rutas de datos de negocio y la cobertura completa corresponden a contratos de sus features respectivas.

## Comprobación de constitución

**Versión revisada**: 3.1.0.

| Tema y principio | Solución o evidencia y referencias | Antes de investigación | Después del diseño |
|---|---|---|---|
| Alcance y trazabilidad (I) | AUTH-02 FR-001–FR-015; ACC-01–ACC-08; historias 1–4. No incluye automatización de buzones ni escritura CRM. La falta actual de rutas de negocio se registra como límite de integración. | Cumple para el diseño de permisos; las rutas y el ID local de propietario esperan sus features consumidor/sincronización. | Parcial por límite de alcance: se entrega el servicio y permiso administrativo; rutas de negocio esperan sus features y el dato de propietario local. La navegación completa de ACC-08/FR-011 espera las vistas de AUTH-03 y las features propietarias de negocio/tipos de actividad. |
| Datos y reglas de negocio (II) | Un negocio activo es el registro autorizable; `Egresado`, `Excluido` y `Retiro voluntario` son históricos. El propietario local se guarda como ID de `APP_USER` en `BUSINESS` y se compara con el ID del actor activo de Coordinación. El ID identifica la cartera aunque su propietario esté inactivo; una cobertura delegada se evalúa aparte. El feature de sincronización aplica la correspondencia CRM por email. Coberturas: coordinación cubierta administra su cartera; delegada consulta solo las recibidas; Super admin administra globalmente. Fechas de Costa Rica inclusivas, solapamientos permitidos y cambios aplicables a evaluaciones futuras. | El campo CRM exacto se difiere al feature de sincronización; reglas de cobertura y cambios de permiso resueltos el 2026-12-22. | AUTH-02 implementa la evaluación por ID local. AUTH-03 provee lectura vigente y operaciones/vistas de cobertura. |
| Seguridad, permisos y privacidad (III) | Sesión y cuenta se revalidan por solicitud en `Program.cs`; autorización se implementa en Business por acción y negocio. Decisiones de mutación y lecturas denegadas registran resultado y base estructurada; las lecturas permitidas no generan evento. El evento de mutación se persiste en su unidad transaccional. Retención final P-12 pendiente; no habrá purga automática. | Cumple en principio; P-12 impide definir la purga final. | Cumple en el alcance aprobado de auditoría; P-12 sigue pendiente solo para plazo/purga. |
| Arquitectura y límites (IV) | Proyectos .NET existentes; EF Core/SQL Server autorizados. El API adapta HTTP, Business aplica política, Repositories persiste, Models define tipos. No se inventa entidad de negocio ni capa de infraestructura. | Cumple. | Cumple; migración y script idempotente se requieren para cambios en cuentas/eventos. |
| HubSpot, IA y efectos externos (IV–V) | HubSpot sigue siendo fuente CRM de solo lectura. Ningún permiso cambia propietarios ni escribe al CRM. No se usa IA. El feature de sincronización resuelve P-06 y pobla el ID de propietario local en `BUSINESS`. | AUTH-02 no consume HubSpot. La asociación CRM productiva pertenece al feature de sincronización. | No aplica escritura/IA; la dependencia CRM queda fuera de AUTH-02. |
| Interfaz y accesibilidad (VI) | Extender la administración de usuarios actual. La concesión y el retiro muestran diálogo de confirmación accesible. Aplicar el sistema visual, foco, teclado, etiquetas y responsividad. La visibilidad de controles es orientativa. | Cumple para la interfaz administrativa existente. | Parcial: se verifica el menú existente de Usuarios. Las entradas Cobertura temporal, Usuarios y coberturas y Tipos de actividad quedan pendientes de las features que implementen esas vistas; API protegida aunque se llame directamente. SC-005 requiere HUB-02. |
| Pruebas unitarias y documentación (VII) | Casos sintéticos para matriz, fechas inclusivas, permisos revocados, históricos, lote y auditoría. Documentar contratos y decisiones. No seleccionar estrategia de integración/E2E. | Cumple como criterio de diseño; sin ejecución durante planificación. | Cumple como requisito para implementación; los tests quedan para la fase de implementación y no se ejecutaron ahora. |

## Decisiones pendientes y dependencias

| ID y fuente | Decisión o dependencia | Responsable | Impacto técnico y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado |
|---|---|---|---|---|---|---|
| P-06; EST-07; AUTH-02-AC01 | Otro feature resolverá propietario CRM hacia `APP_USER.Id` y guardará ese ID en `BUSINESS`; AUTH-02 usa la relación local. La correspondencia por email aprobada aplica al mapeo de sincronización. | Responsables del feature de sincronización, administración CRM y TI | El campo CRM concreto y la carga del ID local son necesarios para asociación productiva, no para diseñar o implementar el evaluador AUTH-02. | Evaluador por ID, prueba con contextos sintéticos, permiso transversal y Super admin. | El feature de sincronización debe poblar el propietario local antes de habilitar edición por cartera sobre datos sincronizados. | Dependencia externa; no bloquea AUTH-02. |
| AUTH-03; AUTH-02 FR-005/FR-010 | El repositorio no tiene almacén ni servicio de coberturas. AUTH-02 debe depender de un contrato de consulta que exponga delegada, cartera, estado/revocación y fechas locales inclusivas, sin acoplar Business a Repositories. | Responsables de AUTH-03 y equipo Hub | Bloquea la autorización productiva por cobertura hasta que AUTH-03 publique y entregue el proveedor del contrato. | Permiso transversal, Super admin y evaluación de acceso propio con contexto sintético. Las reglas de fechas, solapamiento e historial ya están definidas. | Acordar y entregar contrato compartido de lectura de coberturas conforme a las respuestas del 2026-12-22. | Dependencia técnica abierta; reglas de producto resueltas. |
| P-12; SEC-03; ALC-05 | El plazo institucional de retención de eventos aún no está definido. No configurar borrado automático mientras se decide. | Fundación Monge, TI y responsables de datos | Bloquea configurar política final de retención o purga; no bloquea persistir eventos. | Persistencia y consulta restringida de eventos sin expiración automática. | Aprobación de plazo y tratamiento de eventos. | Pendiente; regla interina de no purga aprobada. |
| AUTH-02-P02; FR-002/FR-009 | Se aprobó limpiar el permiso cuando la cuenta deja Coordinación; volver al rol no restaura la concesión. | Responsable del producto y TI | Evita reactivar permisos anteriores al cambiar de rol. | No bloquea otros casos de autorización. | Limpiar el indicador dentro de la transición de rol. | Resuelto; 2026-12-22. |
| AUTH-02-P03; FR-009 | Se aprobó rechazar cambios para cuentas inactivas y exigir una concesión nueva después de reactivarlas. | Responsable del producto y TI | Determina elegibilidad del objetivo y evita reactivar permisos anteriores. | No bloquea otros casos de autorización. | Validar el estado objetivo y restablecer permiso en la reactivación. | Resuelto; 2026-12-22. |
| AUTH-02-P04; FR-014; P-12 | Se aprobó registrar lecturas denegadas y omitir lecturas permitidas. | Responsable del producto, Fundación Monge y TI | Define eventos de consulta protegida. | Cambios y decisiones de mutación siguen auditados. | Registrar denegación antes de responder al consumidor. | Resuelto; 2026-12-22. |
| AUTH-03 y features propietarias de rutas; FR-010/FR-011 | Faltan las rutas de Cobertura temporal, administración global de coberturas y Tipos de actividad; el menú existente solo expone Usuarios a Super admin. | Responsables de AUTH-03 y features de negocio/configuración | Bloquea completar ACC-08/FR-011 en toda la aplicación y medir SC-005. | Verificación de la navegación actual de Usuarios y evaluación reusable. | Entregar las vistas y rutas; aplicar visibilidad de rol sin sustituir autorización server-side. | Dependencia de integración, fuera de AUTH-02. |
| Contratos futuros de negocio; FR-003–FR-007/FR-012–FR-015 | No existen entidades ni endpoints de estudiantes/negocios en el repositorio actual. | Responsables de las features de negocio | Bloquea conectar la evaluación a operaciones reales y definir DTOs editables. El consumidor entrega estado y propietario `APP_USER.Id`; el mapeo CRM pertenece al feature de sincronización. | Modelo/contrato de autorización, permiso transversal y pruebas sintéticas. | Cada feature acuerda contratos, aplica autorización por registro y entrega estado activo/propietario local resuelto. | Dependencia de alcance; sin endpoint de negocio creado por AUTH-02. |

## Estructura del proyecto

### Documentación de esta feature

```text
specs/E03-acceso-y-estudiantes/AUTH-02/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── autorizacion.md
```

`tasks.md` corresponde a la fase `$speckit-tasks` y no se genera en este plan.

### Código fuente previsto

```text
backend/src/
├── Hub.Models/
│   ├── Identity/UserAccount.cs
│   ├── Identity/SecurityEvent.cs
│   └── Enums/SecurityEventAction.cs
├── Hub.Business/
│   ├── Authorization/                  # Nuevo: contexto, decisión y política
│   ├── Identity/ISecurityEventSink.cs
│   └── Users/                          # Nuevo: servicio de permiso transversal
├── Hub.Repositories/
│   ├── Persistence/HubDbContext.cs
│   └── Identity/                       # Cuenta y eventos persistentes
└── Hub.Api/
    ├── Controllers/UsersController.cs
    ├── Observability/SecurityEventSink.cs
    └── Program.cs
backend/tests/Hub.UnitTests/            # Casos de política/servicio en implementación
base-de-datos/
├── Migraciones/                        # Migración EF, designer y snapshot
└── 003-auth-02-permisos-y-eventos.sql  # Nombre tentativo; secuencia a verificar
frontend/src/app/users/
├── users-page.tsx
└── users-page.test.tsx                 # Pruebas de UI en implementación
frontend/src/shared/ui/
├── session-navigation.tsx
└── session-navigation.test.tsx          # Verifica la navegación que ya existe
```

**Decisión de estructura**: se extiende el modelo de identidad y la administración de usuarios existente. La política vive en `Hub.Business/Authorization`, separada de controladores y componentes. La abstracción para leer coberturas se declara en Business y AUTH-03 entrega su implementación. Las operaciones de estudiantes y negocios permanecen en sus features; no se crea `src/features` ni una capa .NET nueva. El número/nombre de script SQL se confirma contra el historial de migraciones antes de implementación.

## Complejidad

| Decisión de diseño | Motivo | Alternativa más simple descartada | Aprobación/referencia |
|---|---|---|---|
| Persistir eventos de seguridad en SQL Server con destino, base de autorización y motivo opcional | FR-014 requiere trazabilidad durable; el sink actual solo emite a `ILogger` y no satisface historial consultable ni retención. Las decisiones de mutación y lecturas denegadas registran su base; los eventos de mutaciones se guardan en la misma unidad transaccional para no confirmar un cambio sin su auditoría. | Mantener solo logs operativos: no garantiza retención del evento de negocio ni consulta confiable. | FR-014; principio III; P-12 mantiene sin purga hasta aprobación; AUTH-02-P04 limita las lecturas auditadas a denegaciones. |
| Evaluar autorización por operación y negocio con dependencias de lectura explícitas | Permiso, cuenta y cobertura pueden cambiar durante una sesión; los claims actuales no contienen estos permisos. | Copiar autorizaciones a claims o confiar en UI: produciría decisiones obsoletas o saltables. | FR-005, FR-012 y edge cases de `spec.md`. |

