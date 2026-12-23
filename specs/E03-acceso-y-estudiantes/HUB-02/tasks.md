# Tareas: HUB-02 — Lista y perfil de estudiantes de solo lectura

**Estado:** implementación terminada por decisión del responsable. T024 sigue pendiente de validación real; el 503 observado al regresar de una ficha requiere diagnóstico. La posible caché de lista con refresco cada hora se deja para una etapa posterior.

**Entrada**: Artefactos de diseño en `specs/E03-acceso-y-estudiantes/HUB-02/`

**Prerrequisitos**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/students-list.md`, `quickstart.md`

**Pruebas unitarias**: Agregar pruebas para la lógica nueva y casos relevantes de éxito, error y límites, conforme a la constitución. No se seleccionan herramientas de integración o E2E.

## Estado de la base

La autenticación por rol, lectura base de estado y perfil, lista paginada, búsqueda global, cartera inicial por rol y nombre completo ya están implementados. Las tareas nuevas reemplazan la búsqueda global por filtros independientes y agregan limpieza, especialidad prioritaria, contacto de la ficha y su composición visual.

## Fase 1: Preparación

Se reutilizan las soluciones, proyectos, autenticación y configuración existentes. No se crean proyectos ni tablas para HUB-02.

## Fase 2: Fundamentos

No hay prerrequisitos técnicos nuevos fuera de los contratos documentados en `contracts/students-list.md`; el trabajo se organiza por historia.

## Fase 3: Historia de usuario 1 — Consultar y buscar en el directorio (Prioridad: P1)

**Objetivo**: Mostrar los datos aprobados, nombre completo, filtro de estado separado y búsqueda en todas las columnas visibles antes de paginar.

**Validación independiente**: Como Super admin, abrir la lista, confirmar nombre completo y columnas, buscar por valores de cada columna (incluidos los que estén fuera de la página visible) y cambiar estado; las coincidencias deben aparecer con paginación correcta.

### Pruebas unitarias de US1

- [X] T001 [P] [US1] Probar lectura de `contact.lastname` y propiedad ausente en `backend/tests/Hub.UnitTests/Students/HubSpotProfileClientTests.cs`.
- [X] T002 [P] [US1] Probar nombre completo con nombre, apellido y valores vacíos en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [X] T003 [US1] Probar búsqueda por nombre, apellido, cédula, especialidad y coordinación a través de páginas en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [X] T004 [P] [US1] Probar envío de texto de búsqueda, reinicio de página y control de estado separado en `frontend/src/app/shared/students/students-list.test.tsx` y `frontend/src/shared/utils/students-api/students-api.test.ts`.

### Implementación de US1

- [X] T005 [US1] Leer `contact.lastname` en el adaptador CRM y agregarlo al contrato de perfil en `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` y `backend/src/Hub.Business/Students/StudentContracts.cs`.
- [X] T006 [US1] Formar el nombre completo del DTO de directorio y aplicar búsqueda global sobre valores de columnas visibles junto con estado antes de paginar en `backend/src/Hub.Business/Students/StudentDirectoryService.cs`.
- [X] T007 [US1] Aceptar los parámetros de búsqueda y estado del contrato en `backend/src/Hub.Api/Controllers/StudentsController.cs`.
- [X] T008 [US1] Mostrar el nombre completo y agregar búsqueda libre a la lista, reiniciando la página al cambiar texto en `frontend/src/app/shared/students/students-list.tsx`.
- [X] T009 [US1] Enviar los parámetros de búsqueda global, estado y página mediante los tipos y funciones de `frontend/src/shared/utils/students-api/students-api.ts`.

**Punto de validación**: La lista permite buscar en todos sus valores visibles antes de paginar y mantiene el filtro de estado fuera de la tabla.

## Fase 4: Historia de usuario 2 — Consultar y cambiar la coordinación (Prioridad: P1)

**Objetivo**: Ubicar el filtro de coordinación en el encabezado, aplicar la cartera de sesión por defecto a Coordinación y dejar a Super admin sin filtro inicial.

**Validación independiente**: Consultar la lista con una sesión de Coordinación y otra de Super admin; comprobar el filtro inicial según rol, seleccionar otra coordinación y verificar los resultados sin exponer IDs CRM.

### Pruebas unitarias de US2

- [X] T010 [P] [US2] Probar owner lookup por correo, resultado ausente/ambiguo, error CRM y lectura del campo `id` en `backend/tests/Hub.UnitTests/Students/HubSpotOwnerLookupClientTests.cs`.
- [X] T011 [P] [US2] Probar filtro inicial de Coordinación, lista inicial sin filtro para Super admin y selección explícita de otra coordinación en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`; probar correo autenticado y error sanitizado cuando no puede resolverse en `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs`.
- [X] T012 [P] [US2] Probar que el encabezado refleja `selectedCoordination` al cargar y conserva la selección al paginar en `frontend/src/app/shared/students/students-list.test.tsx`.

### Implementación de US2

- [X] T013 [US2] Definir el contrato interno de consulta de owners por correo de sesión en `backend/src/Hub.Business/Students/StudentContracts.cs`.
- [X] T014 [US2] Implementar y registrar la lectura de owners de HubSpot por correo autenticado, mapear IDs a etiquetas visibles dentro del servidor y registrar el cliente en `backend/src/Hub.Api/Students/HubSpotOwnerLookupClient.cs` y `backend/src/Hub.Api/Program.cs`.
- [X] T015 [US2] Aplicar el owner inicial de Coordinación, filtro explícito por etiqueta, opciones visibles y filtrado antes de paginar en `backend/src/Hub.Business/Students/StudentDirectoryService.cs`.
- [X] T016 [US2] Obtener el correo únicamente de la identidad autenticada, aceptar el filtro por coordinación y responder errores sanitizados en `backend/src/Hub.Api/Controllers/StudentsController.cs`.
- [X] T017 [US2] Mostrar el selector de coordinación en el encabezado y conservarlo al cambiar estado, búsqueda o página en `frontend/src/app/shared/students/students-list.tsx`.
- [X] T018 [US2] Enviar el filtro por etiqueta visible y consumir las opciones y la coordinación efectivamente seleccionada en `frontend/src/shared/utils/students-api/students-api.ts`.

**Punto de validación**: Coordinación abre con su cartera resuelta por correo de sesión; Super admin abre sin filtro; ambos pueden seleccionar otra coordinación.

## Fase 5: Historia de usuario 3 — Consultar la ficha del estudiante (Prioridad: P2)

**Objetivo**: Mostrar los mismos datos confirmados, incluido el apellido, en la ficha de solo lectura.

**Validación independiente**: Abrir la ficha desde una fila con usuario autorizado y confirmar nombre completo y campos acordados; ante fallo CRM se presenta indisponibilidad.

### Pruebas unitarias de US3

- [X] T019 [P] [US3] Probar nombre completo, campos vacíos y respuesta de error en `frontend/src/app/shared/students/[id]/student-profile.test.tsx`.
- [X] T020 [P] [US3] Probar el nombre completo que entrega la consulta de perfil y campos CRM vacíos en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [X] T021 [P] [US3] Verificar que el endpoint devuelve el ID local y el nombre completo sin identificadores CRM en `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs`.

### Implementación de US3

- [X] T022 [US3] Mostrar el nombre completo y los campos aprobados del DTO de perfil en la ficha de solo lectura en `frontend/src/app/shared/students/[id]/student-profile.tsx`.

**Punto de validación**: La ficha muestra el nombre completo y los campos aprobados, sin controles de edición.

## Fase 6: Revisión final y aspectos transversales

- [X] T023 Revisar accesibilidad de búsqueda y filtros, etiquetas, foco visible y uso por teclado en `frontend/src/app/shared/students/students-list.tsx` y `frontend/src/app/shared/students/students.module.css`.
- [ ] T024 Validar con HubSpot autorizado ambos roles, owner lookup, estados, asociaciones, filtros de columna, especialidad con fallback, datos de contacto, errores y pantalla responsiva según `specs/E03-acceso-y-estudiantes/HUB-02/quickstart.md`.

## Fase 7: Ajustes confirmados de filtros y ficha

### Artefactos y pruebas

- [X] T025 Actualizar spec, modelo de datos, contrato, plan, investigación y quickstart para filtros independientes, limpieza, fallback de especialidad y nuevos campos de ficha.
- [X] T026 Agregar pruebas unitarias para filtros combinados, valores vacíos, claves no visibles y paginación en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs`.
- [X] T027 Agregar pruebas para persistencia al paginar, filtros por columna y restablecimiento de valores iniciales al limpiar en `frontend/src/app/shared/students/students-list.test.tsx` y `frontend/src/shared/utils/students-api/students-api.test.ts`.
- [X] T028 Agregar pruebas para prioridad/fallback de especialidad, correo y teléfono en `backend/tests/Hub.UnitTests/Students/HubSpotProfileClientTests.cs`.
- [X] T029 Agregar pruebas del DTO de ficha con correo y teléfono, y de su ausencia en los elementos de la lista, en `backend/tests/Hub.UnitTests/Students/StudentDirectoryServiceTests.cs` y `backend/tests/Hub.UnitTests/Students/StudentsControllerTests.cs`.
- [X] T030 Agregar pruebas de título, etiquetas de correo/teléfono y contenido de solo lectura de la ficha en `frontend/src/app/shared/students/[id]/student-profile.test.tsx` y `frontend/src/app/shared/students/[id]/page.test.tsx`.

### Implementación

- [X] T031 Reemplazar la búsqueda global por un mapa de filtros textuales por columna en el contrato HTTP y filtrar cada columna visible con coincidencias parciales combinadas antes de paginar en `backend/src/Hub.Api/Controllers/StudentsController.cs` y `backend/src/Hub.Business/Students/StudentDirectoryService.cs`.
- [X] T032 Mantener el estado de cada filtro al paginar y agregar «Limpiar filtros», que restablece filtros textuales, estado `Activo`, coordinación inicial según rol y página `1`, en `frontend/src/app/shared/students/students-list.tsx` y `frontend/src/shared/utils/students-api/students-api.ts`.
- [X] T033 Leer `deal.especialidad_tecnico` y usar `deal.especialidad` como fallback; leer `contact.correo` y `contact.telefono_celular` en `backend/src/Hub.Api/Students/HubSpotProfileClient.cs` y `backend/src/Hub.Business/Students/StudentContracts.cs`.
- [X] T034 Separar el DTO de ficha del DTO de lista para exponer correo y teléfono únicamente en `GET /api/v1/students/{studentId}/profile`, en `backend/src/Hub.Business/Students/StudentDirectoryService.cs` y `backend/src/Hub.Api/Controllers/StudentsController.cs`.
- [X] T035 Presentar la etiqueta «Ficha de estudiante», el nombre junto a las iniciales dentro de la tarjeta y coordinación en la cuadrícula de datos, con enlace de regreso y sin textos adicionales de solo lectura, en `frontend/src/app/shared/students/[id]/page.tsx` y `frontend/src/app/shared/students/[id]/student-profile.tsx`.
- [X] T036 Revisar etiquetas, foco visible, teclado y disposición responsiva de los nuevos filtros y la ficha en `frontend/src/app/shared/students/students-list.tsx`, `frontend/src/app/shared/students/students.module.css` y `frontend/src/app/shared/students/[id]/student-profile.module.css`.

## Dependencias y orden de ejecución

### Dependencias entre fases

- Setup y Foundational reutilizan arquitectura existente y no agregan bloqueos nuevos.
- User Story 1 establece el nombre completo y la búsqueda del conjunto; User Story 2 extiende la misma lista con el filtro de coordinación; User Story 3 agrega apellido a la ficha.
- Polish depende de las historias que se entreguen.

### Dependencias entre historias

- **US1 (P1)**: puede empezar con la base ya implementada; filtros de columna reemplazan la búsqueda global.
- **US2 (P1)**: depende del contrato de lista y servicio de US1 para integrar selección, búsqueda, estado y paginación.
- **US3 (P2)**: reutiliza el perfil base y sus campos de contacto; la ficha mantiene lectura solamente.

### Oportunidades para trabajo en paralelo

- T001–T004 pueden escribirse en paralelo porque cubren archivos de prueba distintos.
- En US2, T010 y T012 pueden avanzar en paralelo; la integración de servicio y UI se mantiene coordinada porque modifica la lista y su contrato compartidos.
- En US3, las pruebas de backend y frontend pueden escribirse en paralelo.

## Estrategia de implementación

Las historias previas ya están implementadas. Entregar los filtros por columna y su limpieza, ampliar la lectura CRM y DTO de ficha, y actualizar la vista con el alcance visual confirmado. La validación manual con CRM autorizado y la revisión accesible se ejecutan al final según `quickstart.md`.
