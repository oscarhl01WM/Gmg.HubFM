# Tareas: HUB-02 — Lista y perfil de estudiantes de solo lectura

**Entrada**: Artefactos de diseño en `specs/E03-acceso-y-estudiantes/HUB-02/`

**Prerrequisitos**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/students-list.md`, `quickstart.md`

**Pruebas unitarias**: Agregar pruebas para la lógica nueva y casos relevantes de éxito, error y límites, conforme a la constitución. No se seleccionan herramientas de integración o E2E.

## Estado de la base

La autenticación por rol, lectura base de estado y perfil, lista paginada, filtro de estado y pruebas existentes ya están implementados. Las tareas siguientes cubren las extensiones confirmadas de apellido, búsqueda y coordinación.

## Fase 1: Preparación

Se reutilizan las soluciones, proyectos, autenticación y configuración existentes. No se crean proyectos ni tablas para HUB-02.

## Fase 2: Fundamentos

No hay prerrequisitos técnicos nuevos fuera de los contratos documentados en `contracts/students-list.md`; el trabajo se organiza por historia.

## Fase 3: Historia de usuario 1 — Consultar y buscar en el directorio (Prioridad: P1)

**Objetivo**: Mostrar los datos aprobados, nombre completo, filtro de estado separado y búsqueda en todas las columnas visibles antes de paginar.

**Validación independiente**: Como Super admin, abrir la lista, confirmar nombre completo y columnas, buscar por valores de cada columna (incluidos los que estén fuera de la página visible) y cambiar estado; las coincidencias deben aparecer con paginación correcta.

### Pruebas unitarias de US1

- [ ] T001 [P] [US1] Probar lectura de `contact.lastname` y propiedad ausente en `backend/tests/Hub.UnitTests/Students/HubSpotProfileClientTests.cs`.
- [ ] T002 [P] [US1] Probar nombre completo con nombre, apellido y valores vacíos en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [ ] T003 [US1] Probar búsqueda por nombre, apellido, cédula, especialidad y coordinación a través de páginas en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [ ] T004 [P] [US1] Probar envío de texto de búsqueda, reinicio de página y control de estado separado en `frontend/src/app/shared/students/students-list.test.tsx` y `frontend/src/shared/utils/students-api.test.ts`.

### Implementación de US1

- [ ] T005 [US1] Leer `contact.lastname` en el adaptador CRM y agregarlo al contrato de perfil en `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` y `backend/src/Hub.Business/Students/StudentContracts.cs`.
- [ ] T006 [US1] Formar el nombre completo del DTO de directorio y aplicar `search` sobre todos los valores de columnas visibles, junto con estado, antes de paginar en `backend/src/Hub.Business/Students/StudentDirectoryService.cs`.
- [ ] T007 [US1] Aceptar los parámetros de búsqueda y estado del contrato en `backend/src/Hub.Api/Controllers/StudentsController.cs`.
- [ ] T008 [US1] Mostrar el nombre completo y agregar búsqueda libre a la lista, reiniciando la página al cambiar texto en `frontend/src/app/shared/students/students-list.tsx`.
- [ ] T009 [US1] Enviar los parámetros `search`, `state` y `page` de la lista mediante los tipos y funciones de `frontend/src/shared/utils/students-api.ts`.

**Punto de validación**: La lista permite buscar en todos sus valores visibles antes de paginar y mantiene el filtro de estado fuera de la tabla.

## Fase 4: Historia de usuario 2 — Consultar y cambiar la coordinación (Prioridad: P1)

**Objetivo**: Ubicar el filtro de coordinación en el encabezado, aplicar la cartera de sesión por defecto a Coordinación y dejar a Super admin sin filtro inicial.

**Validación independiente**: Consultar la lista con una sesión de Coordinación y otra de Super admin; comprobar el filtro inicial según rol, seleccionar otra coordinación y verificar los resultados sin exponer IDs CRM.

### Pruebas unitarias de US2

- [ ] T010 [P] [US2] Probar owner lookup por correo, resultado ausente/ambiguo, error CRM y lectura del campo `id` en `backend/tests/Hub.UnitTests/Students/HubSpotOwnerLookupClientTests.cs`.
- [ ] T011 [P] [US2] Probar filtro inicial de Coordinación, lista inicial sin filtro para Super admin y selección explícita de otra coordinación en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`; probar correo autenticado y error sanitizado cuando no puede resolverse en `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs`.
- [ ] T012 [P] [US2] Probar que el encabezado refleja `selectedCoordination` al cargar y conserva la selección al paginar en `frontend/src/app/shared/students/students-list.test.tsx`.

### Implementación de US2

- [ ] T013 [US2] Definir el contrato interno de consulta de owners por correo de sesión en `backend/src/Hub.Business/Students/StudentContracts.cs`.
- [ ] T014 [US2] Implementar y registrar la lectura de owners de HubSpot por correo autenticado, mapear IDs a etiquetas visibles dentro del servidor y registrar el cliente en `backend/src/Hub.Api/Students/HubSpotOwnerLookupClient.cs` y `backend/src/Hub.Api/Program.cs`.
- [ ] T015 [US2] Aplicar el owner inicial de Coordinación, filtro explícito por etiqueta, opciones visibles y filtrado antes de paginar en `backend/src/Hub.Business/Students/StudentDirectoryService.cs`.
- [ ] T016 [US2] Obtener el correo únicamente de la identidad autenticada, aceptar el filtro por coordinación y responder errores sanitizados en `backend/src/Hub.Api/Controllers/StudentsController.cs`.
- [ ] T017 [US2] Mostrar el selector de coordinación en el encabezado y conservarlo al cambiar estado, búsqueda o página en `frontend/src/app/shared/students/students-list.tsx`.
- [ ] T018 [US2] Enviar el filtro por etiqueta visible y consumir las opciones y la coordinación efectivamente seleccionada en `frontend/src/shared/utils/students-api.ts`.

**Punto de validación**: Coordinación abre con su cartera resuelta por correo de sesión; Super admin abre sin filtro; ambos pueden seleccionar otra coordinación.

## Fase 5: Historia de usuario 3 — Consultar la ficha del estudiante (Prioridad: P2)

**Objetivo**: Mostrar los mismos datos confirmados, incluido el apellido, en la ficha de solo lectura.

**Validación independiente**: Abrir la ficha desde una fila con usuario autorizado y confirmar nombre completo y campos acordados; ante fallo CRM se presenta indisponibilidad.

### Pruebas unitarias de US3

- [ ] T019 [P] [US3] Probar nombre completo, campos vacíos y respuesta de error en `frontend/src/app/shared/students/[id]/student-profile.test.tsx`.
- [ ] T020 [P] [US3] Probar el nombre completo que entrega la consulta de perfil y campos CRM vacíos en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [ ] T021 [P] [US3] Verificar que el endpoint devuelve el ID local y el nombre completo sin identificadores CRM en `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs`.

### Implementación de US3

- [ ] T022 [US3] Mostrar el nombre completo y los campos aprobados del DTO de perfil en la ficha de solo lectura en `frontend/src/app/shared/students/[id]/student-profile.tsx`.

**Punto de validación**: La ficha muestra el nombre completo y los campos aprobados, sin controles de edición.

## Fase 6: Revisión final y aspectos transversales

- [ ] T023 Revisar accesibilidad de búsqueda y filtros, etiquetas, foco visible y uso por teclado en `frontend/src/app/shared/students/students-list.tsx` y `frontend/src/app/shared/students/students.module.css`.
- [ ] T024 Validar con HubSpot autorizado ambos roles, owner lookup, estados, asociaciones, errores y pantalla responsiva según `specs/E03-acceso-y-estudiantes/HUB-02/quickstart.md`.

## Dependencias y orden de ejecución

### Dependencias entre fases

- Setup y Foundational reutilizan arquitectura existente y no agregan bloqueos nuevos.
- User Story 1 establece el nombre completo y la búsqueda del conjunto; User Story 2 extiende la misma lista con el filtro de coordinación; User Story 3 agrega apellido a la ficha.
- Polish depende de las historias que se entreguen.

### Dependencias entre historias

- **US1 (P1)**: puede empezar con la base ya implementada.
- **US2 (P1)**: depende del contrato de lista y servicio de US1 para integrar selección, búsqueda, estado y paginación.
- **US3 (P2)**: reutiliza el perfil base y su campo de apellido; puede implementarse tras T005 y validar de forma independiente.

### Oportunidades para trabajo en paralelo

- T001–T004 pueden escribirse en paralelo porque cubren archivos de prueba distintos.
- En US2, T010 y T012 pueden avanzar en paralelo; la integración de servicio y UI se mantiene coordinada porque modifica la lista y su contrato compartidos.
- En US3, las pruebas de backend y frontend pueden escribirse en paralelo.

## Estrategia de implementación

Entregar primero US1 como incremento verificable de lista, nombre completo, búsqueda y estado. Integrar después US2 para el filtro de coordinación por rol y dejar US3 con la ficha completa. La validación manual con CRM autorizado y la revisión accesible se ejecutan al final según `quickstart.md`.
