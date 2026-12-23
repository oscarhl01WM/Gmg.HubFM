# Guía de validación de AUTH-02

Esta guía describe cómo comprobar AUTH-02 con cuentas y datos sintéticos. HUB-01 ya proporciona la lista y ficha de estudiantes; AUTH-02 integra y prueba su autorización de lectura. La política de edición se prueba con contextos sintéticos porque las rutas de mutación, el ID propietario local y el proveedor de cobertura AUTH-03 pertenecen a otros features. SC-005 puede validar acceso real a lista/ficha, pero su medición completa de lectura frente a edición espera controles de edición y esos datos.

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

Abrir la ruta local `/admin/users` con una sesión de Super admin. La API es la autoridad; esconder un control en navegador no se considera validación de seguridad.

## Escenarios manuales

1. **Conceder permiso**: seleccionar una cuenta activa de Coordinación, confirmar el diálogo y comprobar que la fila indica permiso transversal habilitado. El endpoint administrativo devuelve éxito y existe un evento con actor, cuenta objetivo, acción y fecha; la decisión de autorización registra su base. El servidor rechaza objetivos inactivos o con otro rol.
2. **Cancelar concesión/retiro**: cancelar el diálogo. La fila y el almacenamiento no cambian y no se envía la solicitud PATCH.
3. **Retirar permiso durante sesión abierta**: retirar el permiso y, con un contexto sintético de mutación, comprobar que la siguiente evaluación consulta el valor vigente y deniega la edición transversal de otra cartera. Cambiar la cuenta fuera de Coordinación también limpia el permiso; volver al rol no lo restituye.
4. **Controles administrativos**: iniciar sesión con Coordinación e intentar consultar/modificar directamente el endpoint de permiso. La API devuelve denegación aunque se construya la solicitud manualmente.
5. **Lista HUB-01**: iniciar sesión como Coordinación activa y consultar `GET /api/v1/students`; confirmar lectura global de estudiantes y que cada identidad se evalúe antes de consultar estados/perfiles de HubSpot. Repetir como Super admin. El permiso transversal no cambia el resultado de lectura.
6. **Ficha HUB-01 y ruta directa**: consultar `GET /api/v1/students/{id}/profile` con ambos roles. Verificar que la identidad de actor procede de la sesión, que la evaluación ocurre antes del perfil CRM y que una solicitud no autorizada no obtiene datos. Lecturas permitidas no generan eventos; denegaciones evaluadas por Business con actor identificable sí.
7. **Cartera propia con datos sintéticos**: permitir edición cuando el `APP_USER.Id` de `BUSINESS` coincide con el ID de la cuenta activa de Coordinación; si el propietario local falta o no resuelve a una cuenta activa, denegar edición propia. HUB-01 no contiene todavía ese ID, por lo que no simular una edición real desde la lista/ficha.
8. **Cobertura**: con el proveedor sintético de cobertura, comprobar autorización en el primer y último día local de Costa Rica, denegación fuera del rango y autorización independiente para dos delegados con coberturas solapadas, también si la cuenta propietaria de la cartera está inactiva. La coordinación cubierta puede gestionar coberturas de su cartera aunque las haya creado Super admin; la persona delegada solo consulta sus coberturas recibidas; Super admin gestiona cualquier cobertura. Después de editar fechas, una nueva evaluación usa el rango nuevo y el evento anterior permanece intacto.
9. **Estados del negocio**: con contextos sintéticos, probar `Activo`, `Egresado`, `Excluido` y `Retiro voluntario`. Solo `Activo` admite edición; los otros tres estados son de solo lectura para cualquier perfil.
10. **Operación masiva**: mediante pruebas unitarias, mezclar negocios propios, ajenos autorizados por cobertura, históricos y sin cartera resuelta. Verificar una decisión por elemento, que los denegados no cambian y que se incluye su motivo.
11. **Solo lectura CRM**: comprobar que AUTH-02 no agrega una ruta de edición CRM ni un adaptador de escritura. Los campos HubSpot siguen siendo de solo lectura en las consultas HUB-01.
12. **Auditoría y retención interina**: confirmar que los cambios de permiso, decisiones de mutación y lecturas denegadas quedan persistidos con objetivo; las decisiones incluyen `AuthorizationBasis`. Una lectura permitida no genera evento. No existe purga automática mientras P-12 siga pendiente.

## Resultado esperado

La matriz coincide con [contracts/autorizacion.md](contracts/autorizacion.md), los campos/relaciones con [data-model.md](data-model.md) y las reglas aprobadas con [spec.md](spec.md). Toda denegación deja cero cambios en ese recurso y las decisiones de un lote no se comparten entre elementos. AUTH-02 consume el ID local propietario; la verificación del mapeo HubSpot corresponde al feature de sincronización.

