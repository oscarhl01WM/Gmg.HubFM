# Features frontend

Crear un directorio por feature de negocio y mantener ahí sus componentes, tipos de vista, validaciones, estado y funciones de acceso a la API que no sean transversales.

```text
src/features/<feature>/
├── components/
├── schemas/
├── services/
├── types.ts
└── *.test.tsx
```

Las páginas y layouts de `src/app` componen estos módulos. Mover algo a `src/shared` solo cuando tenga uso real en varias features. No duplicar los contratos del backend: documentarlos primero en la especificación y consumirlos mediante los tipos propios del frontend.
