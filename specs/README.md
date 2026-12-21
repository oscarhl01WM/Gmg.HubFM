# Features

Spec Kit mantiene una carpeta por feature: `specs/<id>-<nombre>/`. Cada carpeta contiene su `spec.md`, `plan.md`, `tasks.md` y los artefactos que requiera la feature.

Antes de repartir una feature entre frontend y backend, el plan debe fijar el contrato HTTP, permisos, errores, propiedad de archivos compartidos, dependencias y decisiones pendientes. Las tareas paralelizables deben usar rutas concretas y evitar que dos tareas modifiquen el mismo contrato o archivo transversal a la vez.

La estrategia de implementación y los gates de revisión están en `.specify/workflows/speckit/workflow.yml`; las reglas superiores están en `.specify/memory/constitution.md`.
