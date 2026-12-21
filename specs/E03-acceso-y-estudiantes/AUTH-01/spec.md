# Especificación: Administrar usuarios y recuperar contraseña

**Rama**: OH_AUTH-01_Administrar-usuarios-recuperar-contrasenia

**Creada**: 2026-12-21 | **Estado**: Borrador

**Entrada**: Backlog AUTH-01, épica E03, y decisiones del responsable del 2026-12-21.

## Escenarios de usuario y pruebas

### Historia 1: Crear y desactivar usuarios (P1)

Como Super admin quiero crear cuentas y desactivarlas para controlar quién accede al Hub.

**Prueba independiente**: Crear una cuenta con un correo válido y un perfil, verificar el envío del enlace inicial y desactivar una cuenta de prueba; una persona sin el perfil Super admin no puede ejecutar estas acciones.

1. **Dado** un Super admin autenticado, **cuando** registra un correo válido y selecciona Super admin o Coordinación, **entonces** se crea la cuenta con exactamente ese perfil y se envía al correo registrado un enlace para establecer su contraseña.
2. **Dado** un correo ya registrado, **cuando** se intenta registrar el mismo correo variando mayúsculas o minúsculas, **entonces** se rechaza por duplicado; un dominio diferente identifica otra cuenta.
3. **Dado** un Super admin autenticado, **cuando** desactiva una cuenta, **entonces** esta no puede iniciar ni mantener sesiones y su registro se conserva.
4. **Dado** una persona sin perfil Super admin, **cuando** intenta crear o desactivar una cuenta directamente, **entonces** la API deniega la operación.

### Historia 2: Establecer, recuperar y cambiar contraseña (P1)

Como usuario quiero establecer mi primera contraseña y recuperarla mediante un enlace enviado a mi correo, o cambiarla desde una sesión activa verificando la contraseña actual.

**Prueba independiente**: Con una cuenta y correo sintéticos configurados, establecer y recuperar la contraseña; con sesión activa, cambiarla verificando la contraseña actual. Confirmar que todas las sesiones se cierran y que los enlaces usados, sustituidos y vencidos se rechazan.

1. **Dado** un enlace inicial válido, **cuando** la persona establece una contraseña válida, **entonces** la cuenta puede autenticarse y el enlace queda consumido.
2. **Dado** un correo existente o inexistente, **cuando** se solicita recuperación, **entonces** la respuesta pública es neutral y equivalente; solo la cuenta existente recibe un enlace en su dirección registrada.
3. **Dado** un enlace vigente, **cuando** se solicita uno nuevo para la misma cuenta, **entonces** el enlace anterior queda invalidado y se genera uno nuevo.
4. **Dado** un enlace válido, **cuando** se establece o cambia una contraseña válida, **entonces** se revocan todas las sesiones abiertas y el enlace queda invalidado.
5. **Dado** un enlace usado, sustituido, vencido, inválido o alterado, **cuando** se intenta usar, **entonces** no se cambia la contraseña.
6. **Dado** un intento con una contraseña fuera de la política, **cuando** se envía, **entonces** se rechaza y se indican los requisitos sin registrar la contraseña.
7. **Dada** una persona autenticada con cuenta activa, **cuando** proporciona su contraseña actual correcta y una nueva que cumple la política, **entonces** se actualiza su propia contraseña, se revocan todas sus sesiones incluida la actual y debe iniciar sesión de nuevo.
8. **Dada** una contraseña actual incorrecta o una nueva que incumple la política, **cuando** se solicita el cambio autenticado, **entonces** se rechaza sin cambiar la credencial ni revocar las sesiones; se indica el error sin registrar contraseñas.
9. **Dada** una solicitud sin sesión válida o con cuenta desactivada, **cuando** se intenta cambiar la contraseña desde una sesión, **entonces** se deniega la operación.

### Historia 3: Configurar correo y vigencia por ambiente (P1)

Como Super admin quiero configurar los parámetros de correo y vigencia para habilitar el envío de enlaces en cada ambiente.

**Prueba independiente**: Guardar parámetros sintéticos en pruebas, verificar persistencia cifrada de credenciales y protección de la pantalla; la configuración de producción conserva sus propios valores.

1. **Dado** un Super admin autenticado, **cuando** configura remitente, servicio, credenciales y vigencia en horas, **entonces** se guardan para ese ambiente; la vigencia predeterminada es 24 horas.
2. **Dado** un usuario sin perfil Super admin, **cuando** consulta o modifica parámetros, **entonces** la API lo rechaza.
3. **Dado** un secreto guardado, **cuando** se vuelven a consultar los parámetros o se revisan los registros, **entonces** no se devuelve ni registra el valor del secreto; el secreto persistido en BD está cifrado.
4. **Dado** un servicio de correo sin configurar o con error, **cuando** se solicita un enlace, **entonces** Super admin puede consultar en parámetros generales un estado operativo por ambiente con el resultado y la fecha, sin destinatarios ni secretos; la respuesta pública de recuperación no revela si existe la cuenta.
5. **Dada** una persona que no es Super admin, **cuando** intenta consultar el estado operativo, **entonces** la API rechaza la operación.

### Casos límite

- Las solicitudes simultáneas de alta con el mismo correo ignorando mayúsculas crean como máximo una cuenta.
- La cuenta desactivada no inicia sesión, no conserva acceso y no obtiene acceso mediante enlaces.
- La solicitud de un nuevo enlace invalida el anterior aun si el envío posterior falla; se puede solicitar otro.
- Al usar simultáneamente un enlace, solo un consumo cambia la contraseña.
- Sin configuración de correo funcional, no se informa al usuario administrador que el envío tuvo éxito; el alta y el error de entrega deben quedar identificados sin exponer secretos.
- Las configuraciones y secretos de pruebas y producción son independientes.

## Requisitos

### Requisitos funcionales

- **FR-001**: Solo Super admin autenticado crea y desactiva usuarios y administra parámetros generales; la API aplica autorización efectiva.
- **FR-002**: El alta requiere correo válido sin restricción de dominio y exactamente un perfil principal: Super admin o Coordinación. El permiso individual de edición no es un perfil.
- **FR-003**: El correo completo es único sin distinguir mayúsculas/minúsculas; no se aplican otras equivalencias ni normalización de dominios. Correos con dominios distintos corresponden a cuentas distintas.
- **FR-004**: Crear una cuenta envía al correo registrado un enlace para establecer su primera contraseña. No existe registro público.
- **FR-005**: Super admin puede desactivar una cuenta; no se ofrece eliminación. Desactivar impide iniciar sesión y revoca sus sesiones y enlaces vigentes.
- **FR-006**: Una solicitud de recuperación responde de forma neutral equivalente para cuentas existentes e inexistentes; solo se envía al correo registrado de una cuenta activa.
- **FR-007**: Los enlaces iniciales y de recuperación son aleatorios, seguros, de un uso, con vencimiento configurable en horas por ambiente, por defecto 24; una nueva solicitud invalida el enlace anterior de la misma cuenta.
- **FR-008**: El establecimiento inicial o restablecimiento mediante enlace requiere un enlace válido y vigente; su consumo y la actualización de la contraseña deben impedir usos concurrentes posteriores. El cambio con sesión activa se rige por FR-016.
- **FR-009**: Por el momento no se aplica límite de solicitudes de acceso ni de recuperación.
- **FR-010**: La contraseña tiene entre 15 y 128 caracteres, al menos una mayúscula, una minúscula y un dígito; se admiten espacios y caracteres especiales sin exigirlos. Se conserva mediante hash adaptativo con sal y parámetros actuales.
- **FR-011**: Al cambiar o restablecer la contraseña se revocan todas las sesiones abiertas de esa cuenta.
- **FR-012**: Los parámetros generales permiten a Super admin configurar por ambiente remitente, servicio de correo, credenciales y vigencia de enlace. Existen ambientes de pruebas y producción con parámetros independientes.
- **FR-013**: Los secretos usados por el Hub y almacenados en BD se cifran; no se integrará un gestor de secretos corporativo. Nunca se exponen en respuestas posteriores, mensajes, registros, código o configuración versionada.
- **FR-014**: Registrar eventos de administración y seguridad sin contraseñas, enlaces, tokens ni credenciales. Usar HTTPS y protección CSRF cuando corresponda.
- **FR-015**: La API usa autenticación y autorización propias del Hub, sin control institucional adicional.
- **FR-016**: Una persona con sesión válida y cuenta activa puede cambiar únicamente su propia contraseña proporcionando la actual y una nueva que cumpla FR-010. Si la contraseña actual es incorrecta o la nueva es inválida, no se cambia la credencial ni se revocan sesiones; si tiene éxito, se aplica FR-011, incluida la sesión actual.
- **FR-017**: Super admin puede consultar en parámetros generales el resultado y fecha del estado operativo de envío del ambiente, incluidos fallos y falta de configuración, sin exponer destinatarios, contraseñas, enlaces, tokens ni credenciales; la respuesta pública de recuperación permanece neutral.

### Entidades clave

- **Cuenta**: correo registrado, estado, un perfil principal y credencial protegida.
- **Enlace**: autorización temporal de un uso para una cuenta, con vencimiento y estado de consumo o invalidación.
- **Parámetros de ambiente**: remitente, servicio, secreto cifrado y vigencia en horas.
- **Evento de seguridad**: actor cuando corresponda, acción, fecha y resultado sin secretos.
- **Estado operativo de correo**: resultado y fecha del estado de envío de un ambiente; consultable solo por Super admin, sin datos de destinatarios ni secretos.

## Chequeo de constitución

**Versión revisada**: 2.0.0.

| Tema | Aplicación y referencias |
|------|--------------------------|
| Alcance y trazabilidad | AUTH-01 y criterios AC01–AC04; las decisiones posteriores del responsable sustituyen correo institucional y dependencia GOB-03. Buzones fuera del Hub. |
| Datos y reglas | SEC-01–SEC-03; correo sin distinción de mayúsculas, un perfil y desactivación. El modelo anterior de roles y la eliminación de cuentas no prevalecen. |
| Seguridad y privacidad | FR-001–FR-017; sesiones revocadas en el cambio autenticado y restablecimiento, enlace único, secretos cifrados y respuesta neutral. Sin límites de solicitudes por decisión expresa. |
| Arquitectura y límites | Frontend Next.js consume API .NET; EF Core y SQL Server objetivo. API con autenticación propia; proveedor y modelo físico requieren validación. |
| HubSpot, IA y efectos externos | Sin integración HubSpot ni IA; enviar enlaces al correo registrado es el efecto externo. El servicio y remitente se configuran por ambiente. |
| Interfaz y accesibilidad | Formularios accesibles y responsivos según sistema visual; parámetros accesibles solo a Super admin, sin mostrar valores secretos guardados. |
| Pruebas y documentación | Unidades para roles, unicidad, desactivación, enlaces, sesiones, configuración, cifrado y errores; documentar custodia de llaves y operación. Integración/E2E sigue sin herramienta seleccionada. |

## Decisiones pendientes y resueltas

| ID y fuente | Decisión | Responsable | Impacto y estado |
|-------------|----------|-------------|------------------|
| P-11 | Acceso propio sin control institucional adicional. | Responsable del proyecto | Resuelto el 2026-12-21; el mecanismo concreto de sesiones y API se define en diseño. |
| AUTH-01-P01 | El alta envía enlace de primera contraseña al correo registrado. | Responsable del proyecto | Resuelto el 2026-12-21. |
| AUTH-01-P02 | Cualquier dominio; comparación sin mayúsculas, sin equivalencias adicionales. | Responsable del proyecto | Resuelto el 2026-12-21. |
| AUTH-01-P03 | Exactamente un perfil por cuenta; permiso individual separado. | Responsable del proyecto | Resuelto el 2026-12-21. |
| GOB-03 | No guarda relación con AUTH-01. | Responsable del proyecto | Resuelto el 2026-12-21; no es dependencia. |
| D-08 | Remitente, servicio y credenciales configurables por Super admin y ambiente. | Responsable del proyecto | Resuelto funcionalmente; faltan valores reales y validar conectividad antes del envío real. |
| P-12 | Desactivar usuarios, no eliminarlos. | Responsable del proyecto; Fundación Monge y TI para retención | Resuelto para cuentas. Pendientes plazos de retención de eventos y otros datos. |
| P-15 | Pruebas y producción, secretos cifrados en BD, sin gestor corporativo. | Responsable del proyecto; TI para llaves y despliegue | Resuelto funcionalmente. Pendientes custodia, acceso, rotación y recuperación de llaves, topología y despliegue antes de secretos reales. |
| AUTH-01-P04 | Política de contraseña definida: 15–128 caracteres, mayúscula, minúscula y dígito. | Responsable del proyecto | Definida por recomendación solicitada; los requisitos de composición discrepan de NIST SP 800-63B-4. |
| AUTH-01-P05 | Se incluye el cambio de contraseña desde sesión activa, verificando la contraseña actual. | Responsable del proyecto | Resuelto en esta conversación; FR-016 exige revocar todas las sesiones tras el cambio exitoso. |

## Criterios de éxito

- **SC-001**: En todos los casos de alta, solo se crea una cuenta por correo comparado sin mayúsculas; cada cuenta tiene exactamente un perfil.
- **SC-002**: Todos los enlaces usados, sustituidos, vencidos o inválidos se rechazan; uno vigente se consume una vez.
- **SC-003**: Para cuentas existentes e inexistentes, las respuestas públicas de recuperación son equivalentes y los enlaces solo se envían al correo registrado.
- **SC-004**: Todos los intentos de administración por perfiles no autorizados se deniegan; cuentas desactivadas no acceden y los cambios de contraseña cierran todas sus sesiones.
- **SC-005**: En cada ambiente los parámetros son independientes y ningún secreto guardado aparece en respuestas ni registros.
- **SC-006**: En todos los escenarios de cambio autenticado con contraseña actual incorrecta o nueva inválida, no se modifica la credencial ni se revocan sesiones; tras un cambio válido, ninguna sesión anterior permite acceso.
- **SC-007**: Los errores o falta de configuración del correo quedan visibles en el estado del ambiente para Super admin, sin destinatarios ni secretos y sin revelar cuentas en las respuestas públicas.

## Supuestos

- Super admin es el rol administrador de parámetros generales.
- No se exige carácter especial en la contraseña.
- El proveedor y valores concretos se configuran por ambiente y requieren conectividad operativa.
