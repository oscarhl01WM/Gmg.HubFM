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

[Gates determined based on constitution file]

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

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| [e.g., 4th project] | [current need] | [why 3 projects insufficient] |
| [e.g., Repository pattern] | [specific problem] | [why direct DB access insufficient] |
