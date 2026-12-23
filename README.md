# Hub Fundación Monge

Monorepositorio del Hub con soluciones independientes para frontend y backend. La interfaz usa React/Next.js y la API usa .NET 10. El código y los artefactos permanecen en Azure DevOps.

## Requisitos

- Node.js 24 y npm 11 o compatible.
- .NET SDK 10.
- Acceso al feed NuGet corporativo para restaurar `Gmg.Common.Core` 1.1.6.

Las versiones de herramientas se declaran junto a cada solución: `backend/global.json` fija el SDK de .NET y `frontend/.node-version` indica Node.js.

## Arranque local

En una terminal, entra a `backend/`. Así se aplican el SDK, el feed NuGet y las versiones de paquetes configuradas para esta solución:

```bash
cd backend
dotnet restore Hub.sln
dotnet build Hub.sln --no-restore -m:1
dotnet run --project src/Hub.Api
```

En otra terminal, entra a `frontend/` para instalar dependencias e iniciar Next.js:

```bash
cd frontend
npm ci
npm run dev
```

Abre la interfaz en `https://localhost:3000`. La API abre HTTP en `http://localhost:5200` y HTTPS en `https://localhost:7200`, según `launchSettings.json`; la autenticación utiliza la dirección HTTPS. En Development, Swagger UI está en `/swagger` y el endpoint de salud en `/api/v1/health`.

El primer arranque del frontend utiliza OpenSSL para generar un certificado autofirmado local, sin instalar una autoridad de certificación ni solicitar permisos de administrador. Los certificados y la clave privada se guardan en `frontend/certificates/local/`, carpeta excluida del repositorio. El navegador mostrará una advertencia: comprueba que la dirección sea exactamente `https://localhost:3000` y, si lo deseas, usa la opción avanzada para continuar. Esta excepción se aplica solo a tu entorno local.

La API también usa un certificado de desarrollo. Si el navegador no confía en él, abre primero `https://localhost:7200` en otra pestaña y acepta la advertencia para esa dirección local antes de volver al frontend. También puedes confiar en el certificado de .NET mediante `dotnet dev-certs https --trust`, que puede solicitar permisos del sistema. No uses estos certificados locales en otros ambientes.

Usa dos terminales: una para la API y otra para Next.js. No es necesario abrir soluciones desde una carpeta diferente ni copiar configuraciones entre proyectos.

## Validaciones

Backend, desde `backend/`:

```bash
dotnet test Hub.sln
```

Frontend, desde `frontend/`:

```bash
npm run lint
npm run test
npm run test:dev-https
npm run build
```

## Estructura

- `frontend/src/app`: rutas y composición de Next.js, organizadas en `admin`, `coordination` y `shared`. Usuarios se encuentra en `/admin/users`; inicio de sesión y cambio o recuperación de contraseña están bajo `/shared`. Las URL anteriores redirigen a su nueva ubicación.
- `frontend/src/shared`: componentes y utilidades verdaderamente compartidos.
- `backend/src/Hub.Api`: interfaz HTTP, controladores y configuración de la API.
- `backend/src/Hub.Business`: servicios, casos de uso, lógica, DTOs y contratos de repositorio.
- `backend/src/Hub.Repositories`: repositorios y acceso a datos mediante Entity Framework Core.
- `backend/src/Hub.Models`: modelos y entidades del Hub.
- `specs`: especificaciones, planes y tareas por feature de Spec Kit.
- `docs/insumos`: fuentes funcionales, institucionales y de diseño.

La dirección de dependencias del backend es `Api → Business/Repositories`, `Repositories → Business/Models` y `Business → Models`. `Program.cs` compone y registra las dependencias. El frontend consume contratos HTTP y mantiene sus propios tipos.

## Configuración y límites

El modo de acceso propio por correo válido y contraseña está confirmado, sin restricción de dominio ni control institucional adicional de API. Las funcionalidades incorporan autorización de servidor antes de exponer operaciones protegidas. No incluir secretos en archivos versionados. `frontend/.env.example` contiene solo configuración local no secreta.

Entity Framework Core con el proveedor SQL Server aprobado por TI implementa el esquema de las funcionalidades aprobadas; las conexiones reales y la aplicación en ambientes compartidos requieren validación institucional. El procedimiento de migraciones está en [base-de-datos/README.md](base-de-datos/README.md). Application Insights, Docker y despliegue se incorporarán en una etapa posterior. El backend ya consulta HubSpot para leer perfiles y sincronizar identidades; no se incluye integración de IA.

## Cobertura temporal de cartera

Coordinación puede administrar las coberturas de su cartera y consultar las recibidas en **Cobertura temporal**; Super admin administra todas desde **Usuarios y coberturas**. Las fechas civiles se evalúan en Costa Rica con extremos inclusivos. El sistema informa coberturas programadas, vigentes, vencidas o revocadas y si están suspendidas. Una versión desactualizada o una cobertura ya revocada produce conflicto `409` y requiere revisar la información actual antes de volver a guardar.

Los cambios de cobertura conservan historial y auditoría. Las decisiones de Coordinación usan una única base en orden de cartera propia, permiso transversal y cobertura vigente más reciente. Una decisión autorizada no prueba que se haya realizado un cambio de negocio: la integración de cambios reales depende del propietario local P-06 y de las funciones consumidoras. La retención P-12 sigue pendiente y no se configura purga automática. La migración y el script idempotente de AUTH-03 deben revisarse y aplicarse únicamente en una base autorizada; ver [guía de validación](specs/E03-acceso-y-estudiantes/AUTH-03/quickstart.md).

### Service key de HubSpot en desarrollo local

La API toma la credencial desde la configuración `HubSpot:ServiceKey` y la envía a HubSpot como token Bearer. Para desarrollo local, guárdala en User Secrets desde la raíz del repositorio:

```bash
dotnet user-secrets set "HubSpot:ServiceKey" "<TU_SERVICE_KEY>" --project backend/src/Hub.Api/Hub.Api.csproj
```

Después inicia la API con el perfil `Development` como se indica en «Arranque local». User Secrets guarda el valor fuera del repositorio; no agregues la clave a `appsettings*.json`, al código ni a archivos `.env` versionados. La API usa esa credencial para perfiles y sincronización. El worker no consulta HubSpot ni almacena su credencial; su inicio programado sigue pendiente.

## Trabajo por funcionalidades

Cada funcionalidad debe tener su propio directorio `specs/<id>-<nombre>/` con alcance, plan y tareas. Esta organización de especificaciones no implica crear directorios `src/features` en el frontend. Acordar el contrato HTTP y los permisos antes de repartir implementación entre frontend y backend. Mantener los cambios de `shared/`, contratos transversales, estructura de proyectos y migraciones bajo coordinación por PR para evitar colisiones.

Leer primero [AGENTS.md](AGENTS.md), la [constitución](.specify/memory/constitution.md) y los documentos relevantes de `docs/insumos/`.
