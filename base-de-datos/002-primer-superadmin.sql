-- Ejecutar manualmente por TI, después de aplicar las migraciones.
-- Proveer los valores mediante un cliente SQL seguro; no guardar el script con valores reales.
-- El hash debe generarse previamente con el componente PasswordHasher<UserAccount> del Hub.
-- Nunca introducir una contraseña en claro ni utilizar valores de prueba en producción.
DECLARE @Correo nvarchar(320) = NULL;
DECLARE @HashDeContrasena nvarchar(512) = NULL;

IF @Correo IS NULL OR @HashDeContrasena IS NULL OR LEN(@Correo) = 0 OR LEN(@HashDeContrasena) = 0
    THROW 50001, 'Se requiere correo y hash generado de forma segura.', 1;

SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.APP_USER WHERE [Role] = 1 AND [Status] = 1)
    THROW 50002, 'Ya existe un Super admin activo.', 1;
IF EXISTS (SELECT 1 FROM dbo.APP_USER WHERE Email = @Correo AND [Status] <> 2)
    THROW 50003, 'El correo ya está en uso.', 1;

INSERT INTO dbo.APP_USER (Id, Email, [Role], [Status], PasswordHash, MustChangePassword, CreatedAtUtc, CreatedByUserId)
VALUES (NEWID(), @Correo, 1, 1, @HashDeContrasena, 1, SYSUTCDATETIME(), NULL);
COMMIT TRANSACTION;
