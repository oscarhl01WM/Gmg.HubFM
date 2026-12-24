# Guía de validación propuesta: TIP-01

Esta guía describe verificaciones posteriores a la implementación. Utilizar datos sintéticos y no incluir secretos ni datos personales en los ejemplos o la salida de pruebas.

## Prerrequisitos

- SDK .NET 10, Node y dependencias fijadas en el repositorio.
- Base de pruebas autorizada con migraciones previas aplicadas y acceso configurado fuera del repositorio. No aplicar migraciones a una base compartida sin el procedimiento de TI.
- Cuenta SuperAdmin de prueba y otra sin ese rol para verificar autorización.
- Para prueba real opcional: ambiente HubSpot autorizado, lectura de definiciones de propiedades de negocio y credencial en User Secrets o configuración segura del ambiente, sin imprimirla. La prueba con dobles no requiere conexión real.
- Consultar [contrato](contracts/api.md) y [modelo](data-model.md) para las respuestas y transiciones esperadas.

## Configuración y operación previstas

- La API existente lee `HubSpot:ServiceKey` desde su configuración de servidor. Para desarrollo local se usa User Secrets del proyecto `backend/src/Hub.Api/Hub.Api.csproj`, según la sección «Service key de HubSpot en desarrollo local» del [README principal](../../../README.md). Los ambientes de pruebas y producción usan parámetros separados y el mecanismo seguro acordado con TI; nunca registrar el valor real ni enviarlo al navegador.
- Marco Gamboa confirmó que verificó manualmente el acceso a metadatos para T048. No indicó qué ambientes, credencial o scopes revisó ni si hubo confirmación de TI; no se infiere con esta declaración la autorización institucional de todos los ambientes.
- Por decisión de Marco Gamboa, la lectura de metadatos no requiere un interruptor adicional del Hub: el cliente utiliza la credencial configurada para el ambiente y HubSpot determina sus permisos. Las condiciones institucionales aplicables por ambiente permanecen vigentes.
- Cuando la funcionalidad esté terminada, Super admin iniciará manualmente la sincronización de tipos por separado de la sincronización de estudiantes. El proceso responde con conteos y errores por propiedad; no asegura continuar ni devolver un resumen después de una desconexión. Las actualizaciones ya confirmadas se conservan y el proceso puede ejecutarse de nuevo.
- Un fallo de lectura no debe tratarse como propiedad inexistente ni como una lista vacía. Una respuesta inválida o con opciones externas o de origen no identificado conserva las opciones anteriores y muestra el error. En una lista explícita válida, se copia `hidden` y las opciones ausentes se conservan con `hidden: true`, aunque no exista una garantía general de completitud. Los detalles técnicos, credenciales y respuestas crudas del proveedor no se muestran al usuario.

## Comprobaciones automatizadas

### Resultados de implementación

Durante el desarrollo se verificaron las unidades disponibles usando dobles, sin realizar consultas reales a HubSpot desde estas pruebas:

- Backend: `dotnet restore Hub.sln`, `dotnet build Hub.sln --no-restore -m:1` y `dotnet test Hub.sln --no-restore`, desde `backend/`: 483 pruebas aprobadas. La compilación terminó sin errores.
- Frontend: `npm run test -- --runInBand`, desde `frontend/`: 113 pruebas aprobadas; `npm run lint`, `npm run build` y `npx tsc --noEmit --incremental false` también finalizaron sin errores.
- Se generaron la migración y el script SQL idempotente; se revisó que ambos expresen las mismas tablas, restricciones e índices y EF no reporta diferencias pendientes con el snapshot. Marco Gamboa confirmó que realizó la verificación manual de T046, sin detallar instancia, datos ni resultados individuales. La validación HTTP completa no está cubierta por las pruebas unitarias; la estrategia de integración continúa por definir.
- El servicio de creación está probado con dobles para la propiedad principal y propiedades especiales locales y vinculadas: vuelve a consultar metadatos y prepara las reservas necesarias. El repositorio prepara el guardado conjunto y las restricciones de unicidad; la confirmación manual de T046 proviene de Marco Gamboa y no de una ejecución independiente por el equipo de desarrollo.
- Los endpoints de búsqueda, creación, catálogo y detalle exigen Super admin y proyectan contratos propios. Sus pruebas de unidad no sustituyen la comprobación del recorrido HTTP completo ni de la autorización en ejecución.
- El adaptador de metadatos está probado con dobles: admite los tipos acordados, compara el nombre interno sin distinguir mayúsculas, copia `hidden` en listas explícitas no externas, distingue errores y aplica reintentos acotados. Rechaza opciones externas o de origen no identificado.
- La sincronización está implementada con resultados por referencia y reintentos ante conflictos, y sus pruebas usan dobles. Marco Gamboa comunicó las verificaciones manuales de T046 y T048 sin detallar los ambientes ni resultados individuales.
- El catálogo presenta una tabla y abre la creación en un diálogo; las pruebas unitarias comprueban apertura, cierre, retorno de foco y actualización de la lista. La navegación marca la página activa y las pestañas de sincronización conservan navegación por teclado. La revisión visual en el navegador fue bloqueada por la política administrada de acceso a `https://localhost:3000`. Posteriormente Marco Gamboa indicó que la revisión manual de T047 no hace falta para cerrar TIP-01: queda eximida para esta feature y no se aportó evidencia de una revisión completa. Las pruebas unitarias no acreditan accesibilidad ni presentación responsiva completas.
- La deserialización del indicador de obligatoriedad y el filtro MVC ante errores se verificaron con contextos sintéticos; el guardado para ambos orígenes se comprobó con dobles. Esto no prueba el recorrido HTTP completo.

Las declaraciones de Marco Gamboa cierran administrativamente T046 y T048 para TIP-01; T047 queda eximida, sin revisión manual completa. Estos registros no aportan detalles adicionales de ambientes ni una aprobación institucional de despliegue.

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

Cubrir creación y autorización, validación de tipos, duplicados y normalización, `hidden` recibido y opciones ausentes, respuestas inválidas, errores de HubSpot, fallos parciales e idempotencia. Probar concurrencia sobre un repositorio real únicamente cuando exista ambiente autorizado y estrategia aplicable; los dobles unitarios no demuestran la unicidad concurrente de SQL Server.

## Esquema

Seguir [base-de-datos/README.md](../../../base-de-datos/README.md) para generar y revisar migración, designer, snapshot y script idempotente. En una base sintética autorizada, verificar restricciones, FK, JSON y concurrencia; comprobar que aplicar el script de nuevo no modifica el esquema y que migración y script producen el mismo resultado. Confirmar servidor y base antes de aplicar cualquier cambio.

## Recorridos funcionales

1. Como SuperAdmin, buscar una propiedad principal de negocio admitida y crear un tipo; comprobar nombre y tipo de solo lectura, persistencia y ausencia de opciones principales.
   Volver al catálogo, encontrar el tipo en la lista y abrir su detalle; comprobar también el estado de lista vacía y la autorización del listado.
2. Crear una propiedad local `text` o `textarea` sin nombre interno y una vinculada de selección; indicar explícitamente si cada una es requerida u opcional para completar y comprobar opciones, origen y obligatoriedad persistidos. Verificar rechazo de la selección ausente o inválida y que otro rol recibe `403` en la API.
3. Probar propiedad inexistente, tipo no soportado, duplicados equivalentes por mayúsculas y espacios y uso repetido de una propiedad especial remota; comprobar mensajes y ausencia de guardados parciales de creación.
4. Simular opciones añadidas, renombradas, ocultas, ausentes y visibles de nuevo; verificar identidad por valor, `hidden` recibido, `hidden: true` para ausentes y resultado.
5. Simular que una propiedad falla y otra se actualiza; verificar que la fallida conserva sus opciones, que ninguna propiedad pierde su configuración de obligatoriedad y que el resumen identifica el fallo. Repetir la ejecución y comprobar que no se duplican opciones.
6. Simular un cambio de tipo y una respuesta estructuralmente inválida de HubSpot; comprobar que no se destruye la configuración previa. Validar conflicto de nombres tras renombrar.
7. Comprobar pestañas y botones independientes, navegación con teclado, foco visible y presentación en móvil y escritorio. La vista previa y el proceso de estudiantes permanecen restringidos a Development.

Una lectura real opcional debe confirmar también el scope efectivo de metadatos para el ambiente; el éxito previo al consultar negocios no lo garantiza. No realizar escrituras a HubSpot.
