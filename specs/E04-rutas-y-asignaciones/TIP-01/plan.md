# Plan de implementación: TIP-01 — Crear tipos de actividad

**Rama actual**: `main` | **Fecha**: 2026-12-23 | **Especificación**: [spec.md](spec.md)

## Resumen

Crear el catálogo de tipos de actividad a partir de propiedades de negocio existentes en HubSpot, con propiedades especiales locales o vinculadas, persistencia y sincronización manual independiente. La API autenticada consulta metadatos y persiste la configuración; el navegador nunca accede directamente a HubSpot. Esta entrega no crea actividades, no registra resultados y no escribe en HubSpot.

Cada propiedad especial guarda si será requerida para completar una actividad. La captura de valores y la evaluación de completitud se implementarán en la funcionalidad de resultados; la sincronización de metadatos conserva esta decisión local.

El diseño de esta fase se detalla en [research.md](research.md), [data-model.md](data-model.md), [contracts/api.md](contracts/api.md) y [quickstart.md](quickstart.md). Son contratos propuestos para implementar y revisar, no endpoints ya disponibles.

## Contexto técnico

- **Lenguajes y dependencias**: C#/.NET 10, ASP.NET Core, EF Core y SQL Server; TypeScript, Next.js y React, según las versiones del repositorio.
- **Persistencia**: `ActivityType` con columnas solicitadas por el responsable y configuración de propiedades especiales en JSON. Una tabla índice auxiliar mantiene la unicidad global de los nombres internos remotos con integridad transaccional; el JSON sigue siendo la fuente de la configuración.
- **Integración**: adaptador de metadatos de negocio en la API mediante `HttpClient`, configuración existente `HubSpot:ServiceKey` y lectura de propiedades. Contratos en Business; ninguna credencial en frontend ni repositorio.
- **Ejecución**: la sincronización de tipos es una operación manual independiente servida por la API; no invoca el worker ni cambia el proceso de estudiantes. El diseño no incluye ejecución nocturna, cola duradera ni hosting del worker.
- **Pruebas**: xUnit para comportamiento backend; Jest y React Testing Library para frontend. Dobles de HubSpot y datos sintéticos; la estrategia de integración/E2E institucional no está definida.
- **Rendimiento**: no hay volumen ni objetivo temporal aprobado. Usar solicitudes limitadas y cancelación; medir antes de adoptar un proceso en segundo plano.
- **Entornos**: el formulario y el servicio TIP-01 pueden componerse por ambiente con autorización y configuración validada. La sincronización existente de estudiantes y la vista previa siguen limitadas a Development; no se habilitan en otros ambientes por esta feature.

## Comprobación de constitución

**Versión revisada**: 4.0.0. La revisión se realizó antes y después del diseño.

| Tema | Evidencia | Antes | Después |
|------|-----------|-------|---------|
| Alcance y trazabilidad (I) | RF-001–RF-020; E04/TIP-01; exclusiones y precedencia de decisiones del responsable en spec. | Cumple | Cumple |
| Datos y reglas (II) | [data-model.md](data-model.md) define identidad, unicidad, JSON, proyección, estados e idempotencia. | Cumple | Cumple |
| Seguridad y privacidad (III) | Rol SuperAdmin en servidor, sesión y controles existentes, secretos solo backend, datos sintéticos y errores sanitizados. | Cumple | Cumple |
| Arquitectura (IV) | Api → Business/Repositories, Repositories → Business/Models; EF/SQL Server, contratos HTTP y composición en Program. | Cumple | Cumple |
| HubSpot y efectos externos (IV–V) | Solo lectura de metadatos de negocio; scopes y acceso real sujetos a ACCESO-CRM. No hay IA ni escrituras CRM. | Condicionado a ACCESO-CRM | Condicionado a ACCESO-CRM |
| Interfaz y accesibilidad (VI) | Páginas por ruta, pestañas con teclado, etiquetas y estados visibles; sistema visual y vista responsiva. | Cumple | Cumple |
| Pruebas y documentación (VII) | Pruebas unitarias, migración y script equivalentes; actualizar insumos afectados. No seleccionar herramienta E2E. | Cumple | Cumple |

## Decisiones pendientes y dependencias

| ID / fuente | Decisión | Responsable | Impacto y trabajo bloqueado | Trabajo independiente | Desbloqueo | Estado |
|-------------|----------|-------------|-----------------------------|----------------------|------------|--------|
| ACCESO-CRM / spec | Confirmar permisos de lectura de definiciones de propiedades y conectividad para cada ambiente. Los permisos ya confirmados para negocios, contactos y usuarios no demuestran por sí solos acceso a metadatos. | TI y administración HubSpot | No habilitar acceso real sin validación del ambiente. | Diseño, lógica y pruebas con dobles. | Confirmar scope y una lectura autorizada sin exponer secretos. | Pendiente por ambiente. |
| TIP-01 / alcance | El responsable acotó la historia histórica a creación, modelo y sincronización; RUT-01 no es dependencia previa. | Responsable del producto | Actualizar documentos antiguos para evitar contradicciones. | El diseño puede continuar. | Decisión ya tomada. | Resuelto; alineación documental en implementación. |
| TIP-02–TIP-03 / spec | Herencia, asignaciones y evaluación de criterios quedan para sus tareas. | Responsable del producto | No diseñar ni activar esos flujos en TIP-01. | Modelo de tipos y regla 0–100 para futura configuración. | Tareas posteriores. | Diferido. |
| AMBIENTES / HUB-01 | La página y endpoints de sincronización de estudiantes son Development-only en el código actual. | TI y responsable del producto | No habilitar el worker de estudiantes fuera de desarrollo. | Implementar TIP-01 sin depender de dicho worker. | Decisión y diseño de alojamiento de HUB-01 en tarea futura. | Diferido; no bloquea TIP-01 con acceso autorizado. |
| IDENTIDAD-CRM / spec | Confirmar la comparación de nombres internos remotos con evidencia, incluidas mayúsculas y minúsculas. | Administración de HubSpot y equipo técnico | Bloquea implementar la unicidad de reservas remotas y el índice correspondiente. | Componentes que no dependan de esa regla. | Documentar la regla y pruebas aplicables. | Pendiente. |
| OPCIONES-CRM / spec | Confirmar las señales de opciones externas y de integridad de listas. | Administración de HubSpot y equipo técnico | Bloquea aceptar listas de opciones como completas sin evidencia. | Otros tipos y pruebas con dobles. | Documentar señales y comportamiento ante integridad no comprobable. | Pendiente. |

## Diseño y secuencia

1. **Contrato y seguridad**: acordar [contracts/api.md](contracts/api.md), mantener cookie, validación de origen y autorización SuperAdmin por operación; no confiar en los campos de solo lectura del navegador.
2. **Metadatos HubSpot**: definir puerto en Business y adaptador en API, consultar por nombre interno, validar `type` + `fieldType` y la integridad de opciones; clasificar 404, fallo de permisos, límites, indisponibilidad y datos inválidos. Mantener límite de reintentos y evitar registrar credenciales.
3. **Modelo y persistencia**: agregar entidad y configuración EF, columnas normalizadas y restricción única, JSON, índice auxiliar de propiedades remotas y control de concurrencia. Generar una migración EF con designer y snapshot y el siguiente SQL idempotente disponible; revisar equivalencia con [flujo de base de datos](../../../base-de-datos/README.md).
4. **Crear y consultar tipos**: recibir nombres internos, propiedades locales y la indicación explícita de obligatoriedad para completar por cada propiedad especial; volver a leer metadatos en servidor, validar tipos y duplicados, y guardar tipo y reservas de nombres remotos en una transacción. El cliente no envía etiquetas ni opciones como autoridad. Ofrecer a Super admin una lista de tipos y acceso al detalle para volver a consultar su configuración.
5. **Sincronizar tipos**: leer metadatos por propiedad fuera de transacciones, validar respuesta completa y aplicar cada actualización en transacción corta, con control de concurrencia. Mantener éxitos cuando otra propiedad falle; informar resultados por propiedad. No sobreescribir JSON a partir de una copia obsoleta.
6. **Interfaz**: crear formulario administrativo, búsqueda y propiedades especiales. Adaptar la página de sincronización a pestañas independientes; mantener la vista previa y la operación de estudiantes solo donde ya están habilitadas. Mostrar estados y errores sin datos sensibles.
7. **Validar y documentar**: pruebas unitarias relevantes y comandos de [quickstart.md](quickstart.md); alinear reglas y modelo conceptual con el alcance confirmado, preservando las tareas futuras.

## Estructura y propiedad de cambios

```text
backend/src/Hub.Models/ActivityTypes/             # entidad y modelos de configuración
backend/src/Hub.Business/ActivityTypes/           # casos de uso y contratos
backend/src/Hub.Repositories/ActivityTypes/       # acceso a datos
backend/src/Hub.Repositories/Persistence/HubDbContext.cs
backend/src/Hub.Api/Controllers/ActivityTypesController.cs
backend/src/Hub.Api/ActivityTypes/                # adaptador HubSpot
backend/src/Hub.Api/Program.cs                   # composición compartida
backend/tests/Hub.UnitTests/                      # pruebas de comportamiento
base-de-datos/Migraciones/                        # nueva migración, designer y snapshot
base-de-datos/006-tip-01-tipos-actividad.sql       # nombre propuesto; verificar disponibilidad
frontend/src/app/admin/activity-types/             # creación y pruebas por página
frontend/src/app/admin/synchronization/            # pestañas y cliente de sincronización
frontend/src/shared/                              # solo reutilización transversal real
docs/insumos/                                     # alinear reglas y modelo borrador
```

Los nombres nuevos son propuestos; contratos, `HubDbContext`, `Program.cs`, la navegación compartida y la página de sincronización son puntos compartidos que deben coordinarse antes de trabajo paralelo. No agregar `Infrastructure` ni `src/features`.

## Complejidad y excepciones

| Decisión | Justificación | Alternativa considerada | Referencia |
|----------|---------------|------------------------|------------|
| Índice auxiliar de nombres remotos junto al JSON | Garantizar unicidad global con creaciones concurrentes sin abandonar la configuración JSON pedida. | Validar únicamente en memoria o recorrer JSON no garantiza unicidad bajo concurrencia. | [data-model.md](data-model.md); RF-010. |
| Control de concurrencia por tipo y cambios parciales | Evitar pérdida de datos al sincronizar varias propiedades del mismo JSON. | Reemplazar el JSON completo con una copia vieja podría borrar cambios válidos. | RF-018. |

No se propone ninguna excepción a la constitución.
