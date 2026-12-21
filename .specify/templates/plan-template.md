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

**Language/Version**: [e.g., Python 3.11, Swift 5.9, Rust 1.75 or NEEDS CLARIFICATION]

**Primary Dependencies**: [e.g., FastAPI, UIKit, LLVM or NEEDS CLARIFICATION]

**Storage**: [if applicable, e.g., PostgreSQL, CoreData, files or N/A]

**Testing**: [e.g., pytest, XCTest, cargo test or NEEDS CLARIFICATION]

**Target Platform**: [e.g., Linux server, iOS 15+, WASM or NEEDS CLARIFICATION]

**Project Type**: [e.g., library/cli/web-service/mobile-app/compiler/desktop-app or NEEDS CLARIFICATION]

**Performance Goals**: [domain-specific, e.g., 1000 req/s, 10k lines/sec, 60 fps or NEEDS CLARIFICATION]

**Constraints**: [domain-specific, e.g., <200ms p95, <100MB memory, offline-capable or NEEDS CLARIFICATION]

**Scale/Scope**: [domain-specific, e.g., 10k users, 1M LOC, 50 screens or NEEDS CLARIFICATION]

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
<!--
  ACTION REQUIRED: Replace the placeholder tree below with the concrete layout
  for this feature. Delete unused options and expand the chosen structure with
  real paths (e.g., apps/admin, packages/something). The delivered plan must
  not include Option labels.
-->

```text
# [REMOVE IF UNUSED] Option 1: Single project (DEFAULT)
src/
├── models/
├── services/
├── cli/
└── lib/

tests/
├── contract/
├── integration/
└── unit/

# [REMOVE IF UNUSED] Option 2: Web application (when "frontend" + "backend" detected)
backend/
├── src/
│   ├── models/
│   ├── services/
│   └── api/
└── tests/

frontend/
├── src/
│   ├── components/
│   ├── pages/
│   └── services/
└── tests/

# [REMOVE IF UNUSED] Option 3: Mobile + API (when "iOS/Android" detected)
api/
└── [same as backend above]

ios/ or android/
└── [platform-specific structure: feature modules, UI flows, platform tests]
```

**Structure Decision**: [Document the selected structure and reference the real
directories captured above]

## Complexity Tracking

> Document design complexity and approved exceptions, if any. A justification
> alone does not authorize a violation of a constitutional mandate; resolve the
> conflict or obtain a separate, approved constitution update before proceeding
> with the affected behavior.

| Complexity or approved exception | Why Needed | Simpler Alternative Rejected Because | Approval / Reference |
|----------------------------------|------------|--------------------------------------|----------------------|
| [Design decision or approved exception] | [Current need] | [Reason] | [Approval or applicable reference] |
