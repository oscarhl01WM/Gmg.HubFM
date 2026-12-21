# Hub Fundación Monge

Monorepositorio del Hub con soluciones independientes para frontend y backend. La interfaz usa React/Next.js y la API usa .NET 10. El código y los artefactos permanecen en Azure DevOps.

## Requisitos

- Node.js 24 y npm 11 o compatible.
- .NET SDK 10.
- Acceso al feed NuGet corporativo para restaurar `Gmg.Common.Core` 1.1.6.

Las versiones del SDK de .NET y Node.js están indicadas en `global.json` y `.node-version`.

## Arranque local

Restaurar y compilar la API:

```bash
dotnet restore backend/Hub.sln
dotnet build backend/Hub.sln --no-restore -m:1
```

Iniciar la API en una terminal:

```bash
dotnet run --project backend/src/Hub.Api
```

Instalar dependencias e iniciar Next.js en otra terminal:

```bash
npm --prefix frontend ci
npm --prefix frontend run dev
```

La interfaz local usa `http://localhost:3000`. La API abre HTTP en `http://localhost:5200` y HTTPS en `https://localhost:7200`, según `launchSettings.json`. En Development, Swagger UI está en `/swagger` y el endpoint de salud en `/api/v1/health`.

Usa dos terminales: una para la API y otra para Next.js. No es necesario abrir soluciones desde una carpeta diferente ni copiar configuraciones entre proyectos.

## Validaciones

```bash
dotnet test backend/Hub.sln
npm --prefix frontend run lint
npm --prefix frontend run test
npm --prefix frontend run build
```

## Estructura

- `frontend/src/app`: rutas y composición de Next.js.
- `frontend/src/features`: módulos de negocio, uno por feature.
- `frontend/src/shared`: componentes y utilidades verdaderamente compartidos.
- `backend/src/Hub.Api`: interfaz HTTP, controladores y configuración de la API.
- `backend/src/Hub.Application`: casos de uso y contratos.
- `backend/src/Hub.Domain`: reglas y tipos del dominio.
- `backend/src/Hub.Infrastructure`: implementaciones de persistencia e integraciones.
- `specs`: especificaciones, planes y tareas por feature de Spec Kit.
- `docs/insumos`: fuentes funcionales, institucionales y de diseño.

La dirección de dependencias del backend es `Api → Application/Infrastructure`, `Infrastructure → Application/Domain` y `Application → Domain`. El frontend consume contratos HTTP y mantiene sus propios tipos.

## Configuración y límites

El modo de acceso propio por correo institucional y contraseña está confirmado. El cascarón no implementa cuentas ni endpoints de negocio; estos se incorporan como features, junto con autorización efectiva antes de exponer operaciones protegidas. No incluir secretos en archivos versionados. `frontend/.env.example` contiene solo configuración local no secreta.

La selección del proveedor de persistencia y el esquema definitivo siguen pendientes de sus responsables. Application Insights, Docker y despliegue se incorporarán en una etapa posterior. No se incluyen integraciones reales a HubSpot ni servicios de IA en la base.

## Trabajo por features

Cada feature debe tener su propio directorio `specs/<id>-<nombre>/` con alcance, plan y tareas. Acordar el contrato HTTP y los permisos antes de repartir implementación entre frontend y backend. Mantener los cambios de `shared/`, contratos transversales, estructura de proyectos y migraciones bajo coordinación por PR para evitar colisiones.

Leer primero [AGENTS.md](AGENTS.md), la [constitución](.specify/memory/constitution.md) y los documentos relevantes de `docs/insumos/`.
