# Convenciones de desarrollo

Este documento establece las convenciones que se deben consultar y aplicar cada vez que se cree o modifique un artefacto del proyecto.

## Idioma de documentación y código

- Toda documentación, tanto en documentos externos como dentro del código fuente (por ejemplo, comentarios y documentación de API), DEBE estar redactada en español.
- Los identificadores del código fuente, como variables, funciones, clases y métodos, DEBEN estar en inglés.

## Nombres de ramas

- El nombre de cada rama DEBE seguir la estructura `[AUTHOR]_[TICKET]_[DESCRIPTION]`.
- Ejemplo: `MG_ARC-06_Crear-cascaron-proyectos`.

## Artefactos de Spec Kit

- Para cada feature generada con Spec Kit mediante Specify, Plan, Tasks o Analyze, se DEBE crear una carpeta bajo `specs/[epica]/[tarea]/`.
- El plan de la tarea DEBE guardarse en `specs/[epica]/[tarea]/plan.md`.
- Ejemplo: `specs/E02-arquitectura-datos-y-devops/ARC-02/plan.md`.
