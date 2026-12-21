---

description: "Task list template for feature implementation"
---

# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Unit tests**: Unit tests are required by the project constitution for source methods and relevant success, error, and boundary behavior. Integration and end-to-end testing tools remain undecided and must not be selected here unless a later project decision authorizes them.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Backend API**: `backend/src/Hub.Api/`, `Hub.Application/`, `Hub.Domain/`, and `Hub.Infrastructure/`
- **Backend unit tests**: `backend/tests/Hub.UnitTests/`
- **Frontend**: `frontend/src/features/[feature]/` for feature-owned UI and logic; `frontend/src/app/` for routes/layouts
- A task plan includes only the frontend or backend work required by the feature. Do not create placeholder tasks for an unaffected side.
- Include exact repository-relative file paths in each task and assign separate files or feature folders to each developer where work can proceed in parallel.

<!--
  ============================================================================
  IMPORTANT: The tasks below are SAMPLE TASKS for illustration purposes only.

  The $speckit-tasks command MUST replace these with actual tasks based on:
  - User stories from spec.md (with their priorities P1, P2, P3...)
  - Feature requirements from plan.md
  - Entities from data-model.md
  - Endpoints from contracts/

  Tasks MUST be organized by user story so each story can be:
  - Implemented independently
  - Tested independently
  - Delivered as an MVP increment

  DO NOT keep these sample tasks in the generated tasks.md file.
  ============================================================================
-->

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure

- [ ] T001 Create project structure per implementation plan
- [ ] T002 Initialize [language] project with [framework] dependencies
- [ ] T003 [P] Configure linting and formatting tools

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

Examples of foundational tasks (include only when the feature actually needs them):

- [ ] T004 Define the approved persistence and migration approach in the feature plan when persistence is required; do not assume a database/provider
- [ ] T005 [P] Add or extend API routing in `backend/src/Hub.Api/Controllers/`
- [ ] T006 [P] Add application use cases in `backend/src/Hub.Application/[Feature]/`
- [ ] T007 Add domain behavior in `backend/src/Hub.Domain/[Feature]/`
- [ ] T008 Add infrastructure adapters in `backend/src/Hub.Infrastructure/[Feature]/` when an external or persistence adapter is required
- [ ] T009 Add feature UI in `frontend/src/features/[feature]/` and wire its route under `frontend/src/app/` when frontend work is required

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - [Title] (Priority: P1) 🎯 MVP

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Unit tests for User Story 1 (required)

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T010 [P] [US1] Unit test for [application/domain behavior] in `backend/tests/Hub.UnitTests/[Feature]/[Name]Tests.cs` (when backend behavior is in scope)
- [ ] T011 [P] [US1] Unit test for [frontend component or utility behavior] in `frontend/src/features/[feature]/[name].test.tsx` (when frontend behavior is in scope)

### Implementation for User Story 1

- [ ] T012 [P] [US1] Add or update domain type in `backend/src/Hub.Domain/[Feature]/[Type].cs` (when required)
- [ ] T013 [US1] Implement application use case in `backend/src/Hub.Application/[Feature]/[UseCase].cs` (depends on T012 when applicable)
- [ ] T014 [P] [US1] Implement the required adapter in `backend/src/Hub.Infrastructure/[Feature]/[Adapter].cs` (only when an adapter is required)
- [ ] T015 [US1] Expose the use case through `backend/src/Hub.Api/Controllers/[Controller].cs` (when API work is in scope)
- [ ] T016 [US1] Implement the feature UI in `frontend/src/features/[feature]/` and connect it through `frontend/src/app/` (when frontend work is in scope)
- [ ] T017 [US1] Add validation and error handling at the relevant layer

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently

---

## Phase 4: User Story 2 - [Title] (Priority: P2)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Unit tests for User Story 2 (required)

- [ ] T018 [P] [US2] Unit test for [application/domain behavior] in backend/tests/Hub.UnitTests/[feature]/[name]Tests.cs
- [ ] T019 [P] [US2] Unit test for [frontend component or utility behavior] in frontend/src/features/[feature]/[name].test.tsx

### Implementation for User Story 2

- [ ] T020 [P] [US2] Add or update domain behavior in `backend/src/Hub.Domain/[Feature]/` (when backend behavior is in scope)
- [ ] T021 [US2] Implement the use case in `backend/src/Hub.Application/[Feature]/` (when backend behavior is in scope)
- [ ] T022 [US2] Add the required API or UI in `backend/src/Hub.Api/Controllers/` or `frontend/src/features/[feature]/` based on the feature scope
- [ ] T023 [US2] Integrate with User Story 1 components (if needed)

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - [Title] (Priority: P3)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Unit tests for User Story 3 (required)

- [ ] T024 [P] [US3] Unit test for [application/domain behavior] in `backend/tests/Hub.UnitTests/[Feature]/[Name]Tests.cs` (when backend behavior is in scope)
- [ ] T025 [P] [US3] Unit test for [frontend component or utility behavior] in `frontend/src/features/[feature]/[name].test.tsx` (when frontend behavior is in scope)

### Implementation for User Story 3

- [ ] T026 [P] [US3] Add or update domain behavior in `backend/src/Hub.Domain/[Feature]/` (when backend behavior is in scope)
- [ ] T027 [US3] Implement the use case in `backend/src/Hub.Application/[Feature]/` (when backend behavior is in scope)
- [ ] T028 [US3] Add the API or UI entry point required by this story in its owning project

**Checkpoint**: All user stories should now be independently functional

---

[Add more user story phases as needed, following the same pattern]

---

## Phase N: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

- [ ] TXXX [P] Documentation updates in docs/
- [ ] TXXX Code cleanup and refactoring
- [ ] TXXX Performance optimization across all stories
- [ ] TXXX [P] Additional unit tests for relevant boundary and error behavior in the feature test paths
- [ ] TXXX Security hardening
- [ ] TXXX Run quickstart.md validation

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel (if staffed)
  - Or sequentially in priority order (P1 → P2 → P3)
- **Polish (Final Phase)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational (Phase 2) - No dependencies on other stories
- **User Story 2 (P2)**: Can start after Foundational (Phase 2) - May integrate with US1 but should be independently testable
- **User Story 3 (P3)**: Can start after Foundational (Phase 2) - May integrate with US1/US2 but should be independently testable

### Within Each User Story

- Tests (if included) MUST be written and FAIL before implementation
- Models before services
- Services before endpoints
- Core implementation before integration
- Story complete before moving to next priority

### Parallel Opportunities

- All Setup tasks marked [P] can run in parallel
- All Foundational tasks marked [P] can run in parallel (within Phase 2)
- Once Foundational phase completes, all user stories can start in parallel (if team capacity allows)
- All tests for a user story marked [P] can run in parallel
- Models within a story marked [P] can run in parallel
- Different user stories can be worked on in parallel by different team members

---

## Parallel Example: User Story 1

```bash
# Parallel work should use different files or feature-owned folders. Agree on
# shared API contracts and ownership in the plan before splitting implementation.
Task: "Implement domain behavior in backend/src/Hub.Domain/[Feature]/..."
Task: "Implement the independent UI in frontend/src/features/[feature]/..."
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Test User Story 1 independently
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 → Test independently → Deploy/Demo (MVP!)
3. Add User Story 2 → Test independently → Deploy/Demo
4. Add User Story 3 → Test independently → Deploy/Demo
5. Each story adds value without breaking previous stories

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together
2. Once Foundational is done:
   - Developer A: User Story 1
   - Developer B: User Story 2
   - Developer C: User Story 3
3. Stories complete and integrate independently

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests fail before implementing
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- Avoid: vague tasks, same file conflicts, cross-story dependencies that break independence
