# Base de datos del Hub

## Archivos y responsabilidades

- `Migraciones/` contiene las migraciones de EF Core, sus archivos `.Designer.cs` y el snapshot del modelo. Estos archivos se versionan y son la fuente de las migraciones.
- Los scripts SQL de migración, como `001-auth-01.sql`, se generan desde EF Core, se versionan y se entregan para revisión y aplicación controlada.
- `002-primer-superadmin.sql` es un procedimiento manual de aprovisionamiento inicial; no es una migración de EF y no se ejecuta como parte de la secuencia de scripts de esquema.

## Flujo para cambios de esquema

Cada cambio de esquema debe incluir en el mismo PR los cambios del modelo, la migración EF y su SQL generado:

1. Actualizar las entidades y la configuración de `HubDbContext`.
2. Generar la migración en `Migraciones/` con un nombre descriptivo. Versionar el archivo principal, el `.Designer.cs` y el snapshot actualizado.
3. Generar un script SQL idempotente para el intervalo entre la migración anterior y la nueva. Guardarlo en la raíz de `base-de-datos/` con un nombre consecutivo y descriptivo; no sobrescribir archivos existentes. El número `002` ya corresponde al aprovisionamiento inicial.
4. Revisar la migración y el SQL para confirmar que reflejan el mismo cambio, incluidas restricciones, índices y posibles pérdidas de datos. Ejecutar las pruebas unitarias y, cuando haya una base de pruebas autorizada, validar el esquema anterior y el nuevo con datos sintéticos.
5. Incluir los archivos en el mismo PR y registrar cómo se verificaron. Para ambientes compartidos, TI revisa y aplica el script conforme al procedimiento autorizado.

No modificar migraciones ni scripts ya aplicados en ambientes compartidos: crear una nueva migración y su script para cualquier corrección. La API no aplica migraciones al arrancar.

### Comandos de ejemplo

Desde la raíz del repositorio, con el SDK .NET 10 y `dotnet-ef` compatible con la versión de EF Core fijada en `backend/Directory.Packages.props`. Verificar con `dotnet ef --version`; los paquetes se restauran usando `backend/NuGet.Config` sin versionar credenciales.

Para listar migraciones conocidas sin conectarse a una base:

```powershell
dotnet ef migrations list --no-connect `
  --project base-de-datos/Hub.Migrations.csproj `
  --startup-project base-de-datos/Hub.Migrations.csproj
```

Tras cambiar el modelo, este ejemplo crea una migración llamada `AddExampleField`:

```powershell
dotnet ef migrations add AddExampleField `
  --project base-de-datos/Hub.Migrations.csproj `
  --startup-project base-de-datos/Hub.Migrations.csproj `
  --output-dir Migraciones
```

Después, este ejemplo genera el SQL desde `Auth01Initial` hasta `AddExampleField`. Sustituir esos nombres por la migración anterior y la nueva, y elegir una ruta que no exista:

```powershell
dotnet ef migrations script Auth01Initial AddExampleField `
  --idempotent `
  --project base-de-datos/Hub.Migrations.csproj `
  --startup-project base-de-datos/Hub.Migrations.csproj `
  --output base-de-datos/003-add-example-field.sql
```

El script generado incluye únicamente el intervalo indicado. Su comprobación de `__EFMigrationsHistory` omite migraciones ya registradas dentro de ese intervalo; no aplica ni verifica automáticamente los prerrequisitos anteriores ni repara diferencias manuales de esquema. Para una base nueva, aplicar en orden todos los scripts de migración requeridos o generar y revisar uno acumulado desde `0`.

Al integrar AUTH-03 y TIP-01 se conservaron ambas migraciones: `20261223143746_Auth03Coverages` y después `20261223210731_Tip01ActivityTypes`. Sus archivos designer conservan los modelos históricos de las ramas en que se generaron; el snapshot actual reúne ambos modelos. Los scripts correspondientes son `006-auth-03-coberturas.sql` y `007-tip-01-tipos-actividad.sql`. El script de TIP-01 se renombró desde `006-tip-01-tipos-actividad.sql` sin modificar su contenido; EF identifica su aplicación por el ID de migración, no por el nombre del archivo. Si un ambiente recibió TIP-01 antes de AUTH-03, revisar su historial y aplicar únicamente las migraciones faltantes mediante el procedimiento autorizado.

### Aplicación y conexión

La migración inicial fue aplicada a la base local de desarrollo `HubFM` en `.\SQLEXPRESS`. La fábrica de diseño `HubDbContextFactory` usa otra conexión, a `HubDesignTime` en `(local)`, para que EF construya el modelo: no asumir que apunta a la base de la aplicación.

Generar migraciones y scripts no aplica cambios a una base. Antes de ejecutar `dotnet ef database update` o un script, comprobar expresamente servidor, base y ambiente. Para una base local autorizada, `dotnet ef database update` admite `--connection` para seleccionar el destino; las conexiones reales y la aplicación en ambientes compartidos requieren validación institucional. No guardar contraseñas ni secretos en comandos versionados o archivos del repositorio.

## Primera cuenta administrativa

`002-primer-superadmin.sql` es el procedimiento manual controlado por TI para la primera cuenta; no incluye valores reales. Requiere un hash compatible generado fuera del script y un correo válido. `UtilidadHash/` genera el hash con el mismo componente del Hub y solicita la contraseña sin mostrarla en una consola interactiva. Desde la raíz, restaurar con `dotnet restore base-de-datos/UtilidadHash/UtilidadHash.csproj --configfile backend/NuGet.Config` y ejecutar `dotnet run --no-restore --project base-de-datos/UtilidadHash`. El hash también es sensible: no redirigir ni grabar la consola, no guardar el script con valores reales y limpiar la sesión de trabajo conforme a las prácticas de TI. La cuenta debe cambiar la contraseña al iniciar sesión. La entrega segura de la contraseña, la revisión del script y los controles de ejecución deben acordarse antes de usarlo en un ambiente real.

## Identidad y configuración

El índice filtrado limita el correo entre cuentas no desactivadas y usa una intercalación sensible a acentos y sin distinción de mayúsculas. SQL Server puede tener diferencias lingüísticas frente a otras comparaciones Unicode; las direcciones admitidas y las pruebas de igualdad deben validarse contra la instancia real.

La configuración de desarrollo local usa autenticación de Windows para `.\SQLEXPRESS` y `HubFM`; no contiene contraseñas. Para otros ambientes configurar `ConnectionStrings:Hub` y `Cors:AllowedOrigins` de forma apropiada, sin guardar secretos ni archivos de configuración sensibles en el repositorio.
