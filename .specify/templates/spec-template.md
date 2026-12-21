# Feature Specification: [FEATURE NAME]

**Feature Branch**: `[###-feature-name]`

**Created**: [DATE]

**Status**: Draft

**Input**: User description: "$ARGUMENTS"

## User Scenarios & Testing *(mandatory)*

<!--
  IMPORTANT: User stories should be PRIORITIZED as user journeys ordered by importance.
  Each user story/journey must be INDEPENDENTLY TESTABLE - meaning if you implement just ONE of them,
  you should still have a viable MVP (Minimum Viable Product) that delivers value.

  Assign priorities (P1, P2, P3, etc.) to each story, where P1 is the most critical.
  Think of each story as a standalone slice of functionality that can be:
  - Developed independently
  - Tested independently
  - Deployed independently
  - Demonstrated to users independently
-->

### User Story 1 - [Brief Title] (Priority: P1)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently - e.g., "Can be fully tested by [specific action] and delivers [specific value]"]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]
2. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

### User Story 2 - [Brief Title] (Priority: P2)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

### User Story 3 - [Brief Title] (Priority: P3)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

[Add more user stories as needed, each with an assigned priority]

### Edge Cases

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right edge cases.
-->

- What happens when [boundary condition]?
- How does system handle [error scenario]?

## Requirements *(mandatory)*

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right functional requirements.
-->

### Functional Requirements

- **FR-001**: System MUST [specific capability, e.g., "allow users to create accounts"]
- **FR-002**: System MUST [specific capability, e.g., "validate email addresses"]
- **FR-003**: Users MUST be able to [key interaction, e.g., "reset their password"]
- **FR-004**: System MUST [data requirement, e.g., "persist user preferences"]
- **FR-005**: System MUST [behavior, e.g., "log all security events"]

*Example of marking unclear requirements:*

- **FR-006**: System MUST authenticate users via [NEEDS CLARIFICATION: auth method not specified - email/password, SSO, OAuth?]
- **FR-007**: System MUST retain user data for [NEEDS CLARIFICATION: retention period not specified]

### Key Entities *(include if feature involves data)*

- **[Entity 1]**: [What it represents, key attributes without implementation]
- **[Entity 2]**: [What it represents, relationships to other entities]

## Chequeo de constitución *(obligatorio)*

<!--
  Revisar la versión vigente de .specify/memory/constitution.md para esta
  feature. Describir requisitos y límites verificables desde la perspectiva
  funcional; dejar las decisiones de implementación para el plan. Para cada
  tema, indicar cómo aplica y referenciar los requisitos o fuentes relevantes.
  Si un tema no aplica, explicar por qué. Evitar respuestas genéricas como
  «cumple» sin evidencia ni alcance.
-->

**Versión de la constitución revisada**: [versión]

| Tema | Aplicación a esta feature y referencias |
|------|------------------------------------------|
| Alcance y trazabilidad | [Historias del backlog, reglas, exclusiones y conflictos aplicables; distinguir IDs del backlog y de reglas] |
| Datos y reglas de negocio | [Entidades, fuentes de referencia, historial, validaciones y cálculos aplicables] |
| Seguridad, permisos y privacidad | [Acceso por acción y registro, datos personales y restricciones aplicables] |
| Arquitectura y límites | [Restricciones constitucionales y límites entre sistemas que afecten los requisitos] |
| HubSpot, IA y efectos externos | [Lecturas, escrituras, uso de IA, aprobaciones y límites aplicables] |
| Interfaz y accesibilidad | [Sistema visual, marca, accesibilidad y necesidades responsivas aplicables] |
| Pruebas unitarias y documentación | [Comportamientos relevantes y documentación requeridos por la constitución] |

## Decisiones pendientes *(obligatorio)*

<!--
  Registrar conflictos, reglas sin definir y aprobaciones pendientes relevantes
  para esta feature. Conservar los IDs existentes y citar sus fuentes; asignar
  un ID propio cuando no exista. Identificar responsables confirmados o
  propuestos. No inferir reglas productivas ni aprobar decisiones en su nombre.
  Las decisiones sin resolver bloquean implementar el comportamiento afectado
  o habilitar datos y efectos externos reales, según corresponda, sin bloquear
  trabajo independiente. Mantener esta tabla actualizada al resolverlas.
  Si no hay decisiones pendientes, indicarlo explícitamente.
-->

| ID y fuente | Decisión o conflicto | Responsable | Impacto | Trabajo bloqueado y trabajo que puede avanzar | Estado / resolución |
|-------------|----------------------|-------------|---------|-----------------------------------------------|---------------------|
| [ID y referencia] | [Decisión por resolver] | [Persona o área; indicar si es propuesta] | [Requisitos o comportamiento afectados] | [Límite aplicable y trabajo independiente] | [Pendiente o decisión aprobada con referencia] |

## Success Criteria *(mandatory)*

<!--
  ACTION REQUIRED: Define measurable success criteria.
  These must be technology-agnostic and measurable.
-->

### Measurable Outcomes

- **SC-001**: [Measurable metric, e.g., "Users can complete account creation in under 2 minutes"]
- **SC-002**: [Measurable metric, e.g., "System handles 1000 concurrent users without degradation"]
- **SC-003**: [User satisfaction metric, e.g., "90% of users successfully complete primary task on first attempt"]
- **SC-004**: [Business metric, e.g., "Reduce support tickets related to [X] by 50%"]

## Assumptions

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right assumptions based on reasonable defaults
  chosen when the feature description did not specify certain details.
-->

- [Assumption about target users, e.g., "Users have stable internet connectivity"]
- [Assumption about scope boundaries, e.g., "Mobile support is out of scope for v1"]
- [Assumption about data/environment, e.g., "Existing authentication system will be reused"]
- [Dependency on existing system/service, e.g., "Requires access to the existing user profile API"]
