# Guía de validación propuesta: TIP-01

Esta guía describe verificaciones posteriores a la implementación; las rutas y pantallas son contratos propuestos y todavía no existen. Utilizar datos sintéticos y no incluir secretos ni datos personales en los ejemplos o la salida de pruebas.

## Prerrequisitos

- SDK .NET 10, Node y dependencias fijadas en el repositorio.
- Base de pruebas autorizada con migraciones previas aplicadas y acceso configurado fuera del repositorio. No aplicar migraciones a una base compartida sin el procedimiento de TI.
- Cuenta SuperAdmin de prueba y otra sin ese rol para verificar autorización.
- Para prueba real opcional: ambiente HubSpot autorizado, lectura de definiciones de propiedades de negocio y credencial en User Secrets o configuración segura del ambiente, sin imprimirla. La prueba con dobles no requiere conexión real.
- Consultar [contrato](contracts/api.md) y [modelo](data-model.md) para las respuestas y transiciones esperadas.

## Comprobaciones automatizadas

Desde `backend/`:

```sh
dotnet restore Hub.sln
dotnet build Hub.sln --no-restore -m:1
dotnet test Hub.sln --no-restore
```

Desde `frontend/`:

```sh
npm run lint
npm run test
npm run build
```

Cubrir creación y autorización, validación de tipos, duplicados y normalización, opciones ocultas/ausentes/reactivadas, datos incompletos, errores de HubSpot, fallos parciales e idempotencia. Probar concurrencia sobre un repositorio real únicamente cuando exista ambiente autorizado y estrategia aplicable; los dobles unitarios no demuestran la unicidad concurrente de SQL Server.

## Esquema

Seguir [base-de-datos/README.md](../../../base-de-datos/README.md) para generar y revisar migración, designer, snapshot y script idempotente. En una base sintética autorizada, verificar restricciones, FK, JSON y concurrencia; comprobar que aplicar el script de nuevo no modifica el esquema y que migración y script producen el mismo resultado. Confirmar servidor y base antes de aplicar cualquier cambio.

## Recorridos funcionales

1. Como SuperAdmin, buscar una propiedad principal de negocio admitida y crear un tipo; comprobar nombre y tipo de solo lectura, persistencia y ausencia de opciones principales.
   Volver al catálogo, encontrar el tipo en la lista y abrir su detalle; comprobar también el estado de lista vacía y la autorización del listado.
2. Crear una propiedad local `text` o `textarea` sin nombre interno y una vinculada de selección; indicar explícitamente si cada una es requerida u opcional para completar y comprobar opciones, origen y obligatoriedad persistidos. Verificar rechazo de la selección ausente o inválida y que otro rol recibe `403` en la API.
3. Probar propiedad inexistente, tipo no soportado, duplicados equivalentes por mayúsculas y espacios y uso repetido de una propiedad especial remota; comprobar mensajes y ausencia de guardados parciales de creación.
4. Simular opciones añadidas, renombradas, ocultas, ausentes y visibles de nuevo; verificar identidad por valor, estados y resultado.
5. Simular que una propiedad falla y otra se actualiza; verificar que la fallida conserva sus opciones, que ninguna propiedad pierde su configuración de obligatoriedad y que el resumen identifica el fallo. Repetir la ejecución y comprobar que no se duplican opciones.
6. Simular un cambio de tipo y una respuesta incompleta de HubSpot; comprobar que no se destruye la configuración previa. Validar conflicto de nombres tras renombrar.
7. Comprobar pestañas y botones independientes, navegación con teclado, foco visible y presentación en móvil y escritorio. La vista previa y el proceso de estudiantes permanecen restringidos a Development.

Una lectura real opcional debe confirmar también el scope efectivo de metadatos para el ambiente; el éxito previo al consultar negocios no lo garantiza. No realizar escrituras a HubSpot.
