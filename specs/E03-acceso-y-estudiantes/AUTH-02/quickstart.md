# Guía de validación de AUTH-02

Esta guía describe cómo comprobar AUTH-02 cuando se implemente. Solo deben usarse cuentas y datos sintéticos. Actualmente no hay rutas de estudiantes/negocios ni proveedor de coberturas en el repositorio; los escenarios correspondientes requieren que esas dependencias estén conectadas. AUTH-02 no valida la experiencia de lista/ficha ni mide SC-005: esa medición requiere HUB-02. No se ejecutaron pruebas en esta fase de planificación.

## Prerrequisitos

- SDK .NET 10, Node.js 24–26 y npm.
- Base local autorizada con esquema actualizado desde migraciones revisadas. No ejecutar un script contra ambiente compartido sin la revisión de TI.
- Valores de configuración locales sin secretos versionados y origen frontend incluido en `Cors:AllowedOrigins`.
- Cuentas sintéticas: Super admin activo y dos Coordinaciones activas con correos diferentes. Ningún correo ni dato real de CRM.
- Para escenarios completos: negocios sintéticos con su `APP_USER.Id` propietario local y un proveedor de coberturas compatible con AUTH-03. El campo CRM y la sincronización se verifican en el feature que pueble `BUSINESS`.

## Arranque local

Desde `backend/`:

```powershell
dotnet run --project src/Hub.Api
```

Desde `frontend/`:

```powershell
npm run dev
```

Abrir la ruta local `/users` con una sesión de Super admin. La API es la autoridad; esconder un control en navegador no se considera validación de seguridad.

## Escenarios manuales

1. **Conceder permiso**: seleccionar una cuenta activa de Coordinación, confirmar el diálogo y comprobar que la fila indica permiso transversal habilitado. El endpoint administrativo devuelve éxito y existe un evento con actor, cuenta objetivo, acción y fecha; la decisión de autorización registra su base. El servidor rechaza objetivos inactivos o con otro rol.
2. **Cancelar concesión/retiro**: cancelar el diálogo. La fila y el almacenamiento no cambian y no se envía la solicitud PATCH.
3. **Retirar permiso durante sesión abierta**: retirar el permiso y, en la siguiente operación protegida, comprobar que el servidor usa el valor vigente y deniega edición transversal de otra cartera. Cambiar la cuenta fuera de Coordinación también limpia el permiso; volver al rol no lo restituye.
4. **Controles administrativos**: iniciar sesión con Coordinación e intentar consultar/modificar directamente el endpoint de permiso. La API devuelve denegación aunque se construya la solicitud manualmente.
5. **Cartera propia con datos sintéticos**: permitir edición cuando el `APP_USER.Id` de `BUSINESS` coincide con el ID de la cuenta activa de Coordinación; si el propietario local falta o no resuelve a una cuenta activa, denegar edición propia.
6. **Cobertura**: comprobar autorización en el primer y último día local de Costa Rica, denegación fuera del rango y autorización independiente para dos delegados con coberturas solapadas, también si la cuenta propietaria de la cartera está inactiva. La coordinación cubierta puede gestionar coberturas de su cartera aunque las haya creado Super admin; la persona delegada solo consulta sus coberturas recibidas; Super admin gestiona cualquier cobertura. Después de editar fechas, una nueva operación usa el rango nuevo y el evento anterior permanece intacto.
7. **Estados del negocio**: probar `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`. Solo `Activo` admite edición; los otros tres estados son de solo lectura para cualquier perfil.
8. **Operación masiva**: mezclar negocios propios, ajenos autorizados por cobertura, históricos y sin cartera resuelta. Verificar una decisión por elemento, que los denegados no cambian y que se incluye su motivo.
9. **Solo lectura CRM**: intentar modificar mediante un flujo de edición local un campo originado en HubSpot. El servidor lo rechaza y no emite escritura externa.
10. **Auditoría y retención interina**: confirmar que los cambios de permiso, decisiones de mutación y lecturas denegadas quedan persistidos con objetivo; las decisiones incluyen `AuthorizationBasis`. Una lectura permitida no genera evento. No existe purga automática mientras P-12 siga pendiente.

## Resultado esperado

La matriz coincide con [contracts/autorizacion.md](contracts/autorizacion.md), los campos/relaciones con [data-model.md](data-model.md) y las reglas aprobadas con [spec.md](spec.md). Toda denegación deja cero cambios en ese recurso y las decisiones de un lote no se comparten entre elementos. AUTH-02 consume el ID local propietario; la verificación del mapeo HubSpot corresponde al feature de sincronización.

