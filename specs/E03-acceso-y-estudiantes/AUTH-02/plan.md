# Plan de implementación: Aplicar permisos de lectura y edición por perfil

**Rama**: `OH_AUTH-02_Permisos-lectura-edición-perfil` | **Fecha**: 2026-12-22 | **Especificación**: [spec.md](spec.md)

**Entrada**: Especificación AUTH-02, criterios AUTH-02-AC01–AC04 y reglas ACC-01–ACC-08.

## Resumen

AUTH-02 añadirá el permiso individual de edición transversal a la cuenta local, una evaluación de autorización reutilizable en `Hub.Business` y un contrato para que cada operación protegida autorice el negocio afectado en el servidor. La evaluación usa el estado vigente de cuenta, rol, permiso, negocio y cobertura en cada operación. Compara el ID del actor con el ID propietario guardado en `BUSINESS`; no consulta HubSpot.

La administración del permiso se incorporará al API y a la página de usuarios existente, protegida para Super admin y con confirmación antes de concederlo o retirarlo. Las decisiones de autorización y cambios que lo requieran tendrán eventos persistentes sin purga automática mientras la política de retención siga pendiente.

El branch ya incluye HUB-01: identidad local de estudiantes, `GET /api/v1/students` y `GET /api/v1/students/{id}/profile`. AUTH-02 conectará estas dos lecturas al evaluador de servidor antes de consultar el estado o perfil CRM y las cubrirá con pruebas unitarias. Coordinación y Super admin activos pueden leer cualquier estudiante; una lectura permitida no genera evento y una denegada con actor identificable sí. El permiso de lectura no concede capacidad de edición.

El modelo de HUB-01 guarda el ID local del estudiante y los IDs de negocio/contacto de HubSpot, pero aún no guarda en la identidad local el `APP_USER.Id` propietario. AUTH-02 no deriva el propietario desde `coordinador_a_cargo`, correo o nombre de perfil CRM; el evaluador de edición seguirá probándose con contexto sintético hasta que el feature propietario del mapeo persista ese ID. AUTH-02 no añade mutaciones de estudiante/negocio, no modifica el sincronizador HUB-01 y no implementa la gestión de coberturas de AUTH-03. SC-005 podrá validar lectura real, pero la medición completa de lectura versus edición espera el dato propietario, AUTH-03 y controles de edición.

## Contexto técnico

**Lenguaje y versiones**: C# con .NET 10; TypeScript con Node.js 24 o superior y menor que 27.

**Dependencias principales**: ASP.NET Core, EF Core y SQL Server para API y persistencia; `Gmg.Common.Core` 1.1.6; Next.js 16 y React 19; Jest y React Testing Library para pruebas unitarias futuras.

**Almacenamiento**: SQL Server existente mediante EF Core. Agregar el permiso a la cuenta y persistir eventos de seguridad. No se almacenará una copia de la propiedad de HubSpot ni se crearán entidades de negocio de alcance futuro sin contrato aprobado.

**Pruebas**: xUnit en backend y Jest/React Testing Library en frontend. La estrategia de integración y extremo a extremo sigue pendiente. Las pruebas unitarias de implementación deben cubrir la matriz de permisos, límites y denegaciones; no se ejecutaron pruebas durante la planificación.

**Plataforma objetivo**: navegador web y API ASP.NET Core autenticada con cookie propia del Hub.

**Tipo de proyecto**: aplicación web con API y soluciones independientes.

**Metas de rendimiento**: no hay objetivo específico de AUTH-02. La evaluación debe evitar depender de claims de larga duración y debe consultar datos de autorización vigentes por operación.

**Restricciones**: respetar la dirección `Hub.Api → Hub.Business/Hub.Repositories`, `Hub.Repositories → Hub.Business/Hub.Models` y `Hub.Business → Hub.Models`; no crear `Infrastructure`, `Application` ni `frontend/src/features`. No escribir en HubSpot. El servidor es la autoridad. Los negocios históricos siempre son de solo lectura. Mantener migración EF y script SQL idempotente en `base-de-datos/` si cambia el esquema.

**Alcance**: lectura global para Coordinación y Super admin aplicada a las rutas de lista/ficha de HUB-01; edición de negocio activo por cartera propia, cobertura vigente, permiso individual transversal o rol Super admin, con los límites de AUTH-02. Incluye el control administrativo del permiso transversal y auditoría de las decisiones/cambios dentro del alcance. No incorpora rutas de edición de estudiante/negocio; la cobertura completa corresponde a AUTH-03 y el mapeo del propietario local a su feature propietario.

## Comprobación de constitución

**Versión revisada**: 3.1.0.

| Tema y principio | Solución o evidencia y referencias | Antes de investigación | Después del diseño |
|---|---|---|---|
| Alcance y trazabilidad (I) | AUTH-02 FR-001–FR-015; ACC-01–ACC-08; historias 1–4. No incluye automatización de buzones ni escritura CRM. HUB-01 aporta lista/ficha de estudiantes que AUTH-02 debe proteger en lectura. | Cumple para la política, el permiso administrativo y las lecturas existentes; edición real depende de propietario local y operaciones de sus features. | Parcial por límite de alcance: lectura de HUB-01 integrada; ediciones de negocio, rutas de AUTH-03 y vistas de tipos de actividad permanecen en sus features propietarias. |
| Datos y reglas de negocio (II) | HUB-01 conserva IDs CRM y sirve lista/ficha; la autorización de lectura no requiere resolver cartera. Para editar, `BUSINESS` debe exponer `APP_USER.Id`; el feature propietario del mapeo define esa persistencia. Coberturas: coordinación cubierta administra su cartera; delegada consulta solo las recibidas; Super admin administra globalmente. Fechas de Costa Rica inclusivas, solapamientos permitidos y cambios aplicables a evaluaciones futuras. | El dato de propietario y proveedor de coberturas productivos se difieren a sus features; reglas de fechas y permisos están resueltas. | AUTH-02 integra las lecturas HUB-01 y evalúa ediciones por ID local. AUTH-03 provee lectura vigente y operaciones/vistas de cobertura. |
| Seguridad, permisos y privacidad (III) | Sesión y cuenta se revalidan por solicitud en `Program.cs`; autorización se implementa en Business por acción y negocio. Decisiones de mutación y lecturas denegadas registran resultado y base estructurada; las lecturas permitidas no generan evento. El evento de mutación se persiste en su unidad transaccional. Retención final P-12 pendiente; no habrá purga automática. | Cumple en principio; P-12 impide definir la purga final. | Cumple en el alcance aprobado de auditoría; P-12 sigue pendiente solo para plazo/purga. |
| Arquitectura y límites (IV) | Proyectos .NET existentes; EF Core/SQL Server autorizados. El API adapta HTTP, Business aplica política, Repositories persiste, Models define tipos. No se inventa entidad de negocio ni capa de infraestructura. | Cumple. | Cumple; migración y script idempotente se requieren para cambios en cuentas/eventos. |
| HubSpot, IA y efectos externos (IV–V) | HUB-01 ya consulta HubSpot para estado y perfil. AUTH-02 debe autorizar antes de esas lecturas, sin hacer llamadas CRM propias ni derivar propiedad desde datos CRM. No cambia propietarios ni escribe al CRM. El mapeo que poblará `APP_USER.Id` local sigue perteneciendo a otro feature. | La lectura existente se integra al servicio de política; asociación CRM para edición sigue fuera. | No aplica escritura/IA; el evaluador no agrega efectos externos. |
| Interfaz y accesibilidad (VI) | Extender la administración de usuarios actual. La concesión y el retiro muestran diálogo de confirmación accesible. Se conserva la navegación de Estudiantes para ambos roles y Usuarios solo para Super admin; no se crean entradas para vistas ausentes. | Se prueba el menú existente y la confirmación accesible del permiso. | Parcial: las vistas de coberturas y tipos de actividad dependen de sus features. La integración de lectura HUB-01 no incorpora controles de edición; SC-005 completo queda pendiente. |
| Pruebas unitarias y documentación (VII) | Casos sintéticos para matriz, fechas inclusivas, permisos revocados, históricos, lote y auditoría. Documentar contratos y decisiones. No seleccionar estrategia de integración/E2E. | Cumple como criterio de diseño; sin ejecución durante planificación. | Cumple como requisito para implementación; los tests quedan para la fase de implementación y no se ejecutaron ahora. |

## Decisiones pendientes y dependencias

| ID y fuente | Decisión o dependencia | Responsable | Impacto técnico y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado |
|---|---|---|---|---|---|---|
| P-06; EST-07; AUTH-02-AC01 | HUB-01 entrega la identidad por estudiante y sus IDs CRM, pero no persiste el `APP_USER.Id` propietario en `STUDENT`/`BUSINESS`. El feature propietario del mapeo guardará ese ID aplicando la correspondencia por email aprobada. AUTH-02 usa solo el ID local; no usa campos CRM para decidir propiedad. | Responsables del feature propietario del mapeo, administración CRM y TI | No bloquea la autorización de lectura de lista/ficha ni el evaluador; bloquea aplicar edición propia/delegada a estudiantes reales hasta que el recurso entregue un ID local resuelto. | Integración de lectura HUB-01, matriz de edición sintética, permiso transversal y Super admin. | El consumidor debe exponer el `APP_USER.Id` propietario y AUTH-03 debe proveer cobertura para habilitar edición real completa. | Dependencia externa parcial; no bloquea lecturas ni evaluación reusable. |
| AUTH-03; AUTH-02 FR-005/FR-010 | El repositorio no tiene almacén ni servicio de coberturas. AUTH-02 debe depender de un contrato de consulta que exponga delegada, cartera, estado/revocación y fechas locales inclusivas, sin acoplar Business a Repositories. | Responsables de AUTH-03 y equipo Hub | Bloquea la autorización productiva por cobertura hasta que AUTH-03 publique y entregue el proveedor del contrato. | Permiso transversal, Super admin y evaluación de acceso propio con contexto sintético. Las reglas de fechas, solapamiento e historial ya están definidas. | Acordar y entregar contrato compartido de lectura de coberturas conforme a las respuestas del 2026-12-22. | Dependencia técnica abierta; reglas de producto resueltas. |
| P-12; SEC-03; ALC-05 | El plazo institucional de retención de eventos aún no está definido. No configurar borrado automático mientras se decide. | Fundación Monge, TI y responsables de datos | Bloquea configurar política final de retención o purga; no bloquea persistir eventos. | Persistencia y consulta restringida de eventos sin expiración automática. | Aprobación de plazo y tratamiento de eventos. | Pendiente; regla interina de no purga aprobada. |
| AUTH-02-P02; FR-002/FR-009 | Se aprobó limpiar el permiso cuando la cuenta deja Coordinación; volver al rol no restaura la concesión. | Responsable del producto y TI | Evita reactivar permisos anteriores al cambiar de rol. | No bloquea otros casos de autorización. | Limpiar el indicador dentro de la transición de rol. | Resuelto; 2026-12-22. |
| AUTH-02-P03; FR-009 | Se aprobó rechazar cambios para cuentas inactivas y exigir una concesión nueva después de reactivarlas. | Responsable del producto y TI | Determina elegibilidad del objetivo y evita reactivar permisos anteriores. | No bloquea otros casos de autorización. | Validar el estado objetivo y restablecer permiso en la reactivación. | Resuelto; 2026-12-22. |
| AUTH-02-P04; FR-014; P-12 | Se aprobó registrar lecturas denegadas y omitir lecturas permitidas. | Responsable del producto, Fundación Monge y TI | Define eventos de consulta protegida. | Cambios y decisiones de mutación siguen auditados. | Registrar denegación antes de responder al consumidor. | Resuelto; 2026-12-22. |
| AUTH-03 y features propietarias de rutas; FR-010/FR-011 | HUB-01 ya proporciona Estudiantes y HUB-01/AUTH-02 integrarán su lectura. Aún faltan las vistas de Cobertura temporal, administración global de coberturas y Tipos de actividad. | Responsables de AUTH-03 y features de negocio/configuración | Bloquea completar ACC-08/FR-011 para esas vistas y medir la distinción completa de SC-005; no bloquea probar lista/ficha ni su autorización de lectura. | Integrar y probar acceso directo a estudiantes, menú de Usuarios y evaluación reusable. | Entregar las vistas pendientes y aplicar visibilidad de rol sin sustituir autorización server-side. | Dependencia parcial de integración, fuera del alcance de AUTH-02. |
| Ediciones de negocio/estudiante; FR-004–FR-008/FR-012–FR-015 | HUB-01 no entrega operaciones de edición ni el `APP_USER.Id` propietario local. | Responsables de las features de negocio y del mapeo propietario | Bloquea conectar decisiones de edición a mutaciones reales y definir campos editables; la lectura y la política sintética se pueden integrar/probar ahora. | Evaluador por registro, lista/ficha HUB-01 en modo lectura, permiso transversal y Super admin. | Cada feature de escritura debe suministrar estado y propietario local resuelto, aplicar la decisión por registro y respetar datos CRM de solo lectura. | Dependencia de alcance; AUTH-02 no crea endpoints de edición. |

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
    ├── Controllers/StudentsController.cs  # Actor del servidor para lecturas protegidas HUB-01
    ├── Observability/SecurityEventSink.cs
    └── Program.cs
backend/tests/Hub.UnitTests/            # Casos de política/servicio en implementación
└── Students/                            # Integración de política en lista/ficha HUB-01
base-de-datos/
├── Migraciones/                        # Migración EF, designer y snapshot
└── 005-auth-02-permisos-y-eventos.sql  # Siguiente a 004-hub-01-ejecuciones.sql
frontend/src/app/admin/users/
├── users-page.tsx
└── users-page.test.tsx                 # Pruebas de UI en implementación
frontend/src/shared/components/
├── session-navigation.tsx
└── session-navigation.test.tsx          # Verifica la navegación que ya existe
```

**Decisión de estructura**: se extiende el modelo de identidad y la administración de usuarios existente. La política vive en `Hub.Business/Authorization`, separada de controladores y componentes. `StudentDirectoryService` consulta esa política por actor y estudiante antes de pedir estado/perfil al adaptador HUB-01; el adaptador CRM no decide permisos. La abstracción para leer coberturas se declara en Business y AUTH-03 entrega su implementación. AUTH-02 no crea entidad de negocio, sincronización propietaria ni endpoints de edición; no se crea `src/features` ni una capa .NET nueva. La siguiente migración y su script corresponden a `005-auth-02-permisos-y-eventos.sql`, después de los scripts `001`–`004` existentes.

**Actualización posterior de AUTH-03**: la consulta ya no se limita a un indicador de vigencia: selecciona una cobertura concreta y permite registrar su ID en decisiones nuevas. La prioridad y la compatibilidad de eventos anteriores se detallan en [el contrato de autorización y auditoría de AUTH-03](../AUTH-03/contracts/autorizacion-auditoria.md). Las referencias anteriores a dependencias pendientes describen el momento original de planificación; la mutación real de negocios continúa dependiendo de P-06 y de sus consumidores.

## Complejidad

| Decisión de diseño | Motivo | Alternativa más simple descartada | Aprobación/referencia |
|---|---|---|---|
| Persistir eventos de seguridad en SQL Server con destino, base de autorización y motivo opcional | FR-014 requiere trazabilidad durable; el sink actual solo emite a `ILogger` y no satisface historial consultable ni retención. Las decisiones de mutación y lecturas denegadas registran su base; los eventos de mutaciones se guardan en la misma unidad transaccional para no confirmar un cambio sin su auditoría. | Mantener solo logs operativos: no garantiza retención del evento de negocio ni consulta confiable. | FR-014; principio III; P-12 mantiene sin purga hasta aprobación; AUTH-02-P04 limita las lecturas auditadas a denegaciones. |
| Evaluar autorización por operación y negocio con dependencias de lectura explícitas | Permiso, cuenta y cobertura pueden cambiar durante una sesión; los claims actuales no contienen estos permisos. | Copiar autorizaciones a claims o confiar en UI: produciría decisiones obsoletas o saltables. | FR-005, FR-012 y edge cases de `spec.md`. |

