# Implementation Plan: [FEATURE]

**Branch**: `[###-feature-name]` | **Date**: [DATE] | **Spec**: [link]

**Input**: Feature specification from `/specs/[###-feature-name]/spec.md`

**Note**: This template is filled in by the `$speckit-plan` command; its definition describes the execution workflow.

## Summary

[Extract from feature spec: primary requirement + technical approach from research]

## Technical Context

<!--
  ACTION REQUIRED: Replace the content in this section with the technical details
  for the project. The structure here is presented in advisory capacity to guide
  the iteration process.
-->

**Language/Version**: TypeScript with Node.js 24; C# with .NET 10

**Primary Dependencies**: Next.js and React for the frontend; ASP.NET Core and Gmg.Common.Core 1.1.6 for the backend

**Storage**: Not selected. Specify a provider only when an approved feature decision requires persistence.

**Testing**: Jest and React Testing Library for frontend unit tests; xUnit for backend unit tests

**Target Platform**: Web browser and ASP.NET Core API

**Project Type**: Web application with a separate API

**Performance Goals**: Define measurable goals when the feature has a specific performance requirement; otherwise N/A.

**Constraints**: Keep domain and use-case logic out of API controllers and UI components; do not assume persistence, deployment, containers, or telemetry tooling unless approved.

**Scale/Scope**: [feature-specific scope from the specification]

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

<!--
  Revisar la constitución vigente y el chequeo del spec. Para cada tema,
  describir la solución técnica o evidencia concreta, citar el principio y los
  artefactos relevantes e indicar el resultado antes de investigación y después
  del diseño. Si no aplica, explicar por qué. Identificar decisiones pendientes
  por ID y relacionarlas con la tabla siguiente. No dar por aprobada una
  excepción ni inferir reglas productivas.

  Un conflicto con un mandato de la constitución debe resolverse en el diseño
  o mediante una actualización constitucional separada y aprobada. Las
  decisiones sin resolver bloquean el comportamiento afectado o la activación
  de datos y efectos externos reales, según corresponda; documentar el trabajo
  independiente que sí puede avanzar.
-->

**Versión de la constitución revisada**: [versión]

| Tema y principio | Solución o evidencia y referencias | Antes de investigación | Después del diseño |
|------------------|------------------------------------|------------------------|--------------------|
| Alcance y trazabilidad (I) | [Historias, reglas, exclusiones y conflictos aplicables] | [Resultado] | [Resultado] |
| Datos y reglas de negocio (II) | [Fuentes, identidad, historial, validaciones y cálculos] | [Resultado] | [Resultado] |
| Seguridad, permisos y privacidad (III) | [Controles por acción y registro, datos y secretos] | [Resultado] | [Resultado] |
| Arquitectura y límites (IV) | [Componentes, contratos, almacenamiento y restricciones] | [Resultado] | [Resultado] |
| HubSpot, IA y efectos externos (IV–V) | [Controles, aprobaciones, mapeos y efectos externos] | [Resultado] | [Resultado] |
| Interfaz y accesibilidad (VI) | [Sistema visual, marca, accesibilidad y diseño responsivo] | [Resultado] | [Resultado] |
| Pruebas unitarias y documentación (VII) | [Cobertura, CI y documentación aplicables] | [Resultado] | [Resultado] |

En cada resultado indicar **Cumple**, **No aplica** con justificación o
**Bloqueado** con el ID de la decisión o conflicto y su efecto. Registrar
evidencia y cambios derivados de la revisión posterior al diseño.

## Decisiones pendientes y dependencias

<!--
  Trasladar las decisiones del spec que afecten al diseño o a la entrega,
  conservando IDs y referencias, y añadir las nuevas que se identifiquen.
  La tabla debe permitir relacionar cada decisión con el trabajo afectado y
  con su condición de desbloqueo. Documentar las resoluciones aprobadas y
  actualizar el spec cuando corresponda. Estas dependencias deben reflejarse
  posteriormente en tasks.md. Si no hay decisiones pendientes, indicarlo.
-->

| ID y fuente | Decisión o conflicto | Responsable | Impacto técnico y trabajo bloqueado | Trabajo independiente | Condición de desbloqueo | Estado / resolución |
|-------------|----------------------|-------------|--------------------------------------|-----------------------|-------------------------|---------------------|
| [ID y referencia] | [Decisión por resolver] | [Persona o área; indicar si es propuesta] | [Componentes o comportamiento afectados] | [Trabajo que puede avanzar] | [Decisión o aprobación necesaria] | [Pendiente o decisión aprobada con referencia] |

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file ($speckit-plan command output)
├── research.md          # Phase 0 output ($speckit-plan command)
├── data-model.md        # Phase 1 output ($speckit-plan command)
├── quickstart.md        # Phase 1 output ($speckit-plan command)
├── contracts/           # Phase 1 output ($speckit-plan command)
└── tasks.md             # Phase 2 output ($speckit-tasks command - NOT created by $speckit-plan)
```

### Source Code (repository root)

```text
backend/
├── src/
│   ├── Hub.Api/Controllers/
│   ├── Hub.Application/[Feature]/
│   ├── Hub.Domain/[Feature]/
│   └── Hub.Infrastructure/[Feature]/
└── tests/Hub.UnitTests/[Feature]/

frontend/
├── src/app/                 # Routes and shared layouts
├── src/features/[feature]/  # Feature UI and client-side logic
└── src/__tests__/           # Shared frontend tests where appropriate
```

**Structure Decision**: Use the existing monorepo layers. A feature plan must name the exact files it changes, include only the frontend/backend work in scope, and assign independent feature folders or files to each developer to reduce merge conflicts. Shared contracts and cross-project integration points must be agreed in the plan before parallel implementation.

## Complexity Tracking

> Document design complexity and approved exceptions, if any. A justification
> alone does not authorize a violation of a constitutional mandate; resolve the
> conflict or obtain a separate, approved constitution update before proceeding
> with the affected behavior.

| Complexity or approved exception | Why Needed | Simpler Alternative Rejected Because | Approval / Reference |
|----------------------------------|------------|--------------------------------------|----------------------|
| [Design decision or approved exception] | [Current need] | [Reason] | [Approval or applicable reference] |
