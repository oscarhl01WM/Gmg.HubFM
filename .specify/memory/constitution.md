<!--
Sync Impact Report
Version change: 1.0.0 → 2.0.0 (MAJOR: revisa identidad, configuración de secretos y controles de acceso)
Modified principles: I, III y IV
Added decisions: correo sin restricción de dominio y comparación sin mayúsculas; un perfil; activación por enlace; usuarios desactivables; secretos cifrados en base de datos y parámetros por ambiente
Superseded decisions: correo institucional normalizado, gestor corporativo, controles institucionales adicionales y límites de solicitudes
Follow-up TODOs: definir custodia y rotación de llaves, proveedor y modelo de datos; retención de eventos y detalles de despliegue
-->
# Constitución del proyecto — Hub Fundación Monge

**Estado: versión vigente para iniciar el desarrollo.** Aprobada para regir las especificaciones, planes, tareas e implementación del Hub desde el 2026-12-18. El responsable confirmó acceso propio por correo y contraseña, sin control institucional adicional para la API; esto no constituye aprobación de producción, acceso a datos ni cambios en el alcance contratado.

## Core Principles

### I. Alcance y decisiones verificables

- Las especificaciones, planes, tareas e implementación del Hub DEBEN aplicar y mantener trazabilidad con el [alcance funcional final del Hub](../../docs/insumos/alcance-funcional-final-del-hub-fundacion-monge.pdf), el [backlog ajustado](../../docs/insumos/backlog-propuesto-hub-y-buzones-fundacion-monge-ajustado.xlsx), únicamente en lo aplicable al Hub, y el documento de [reglas de negocio y decisiones técnicas](../../docs/insumos/reglas-negocio-y-decisiones-tecnicas.md). El Hub comprende los flujos de rutas/asignaciones y seguimiento, acceso y tres consultas gerenciales. Las reglas inferidas, conflictos y decisiones pendientes allí identificados se analizarán y resolverán con las personas responsables al planificar e implementar cada funcionalidad, antes de implementar el comportamiento afectado; documentar la decisión y su impacto sin bloquear funcionalidades independientes.
- Al interpretar cualquier insumo, se DEBEN ignorar todos los ítems relacionados con la automatización de buzones de correo, incluidos historias, tareas, criterios, integraciones y flujos. Esos elementos pertenecen a otro proyecto y no forman parte de las especificaciones, planes ni implementación de este Hub. Esta exclusión no afecta los correos necesarios para la recuperación de contraseñas del Hub.
- La lectura de notas desde imágenes y cálculo de promedios es una opción fuera del compromiso base; requiere cambio de alcance y reglas, capacidad y destino aprobados. Los datos de muestra no son requisitos de producción por sí mismos.
- Si los insumos discrepan o falta una definición, la especificación DEBE registrar el conflicto, responsable e impacto, y solicitar una decisión. No se deben inferir reglas productivas ni ampliar compromisos contractuales.
- Ante las diferencias del documento de alcance de 11 de diciembre, el responsable confirmó que prevalecen las reglas vigentes recogidas en el documento de reglas y decisiones técnicas y el backlog ajustado: las rutas son plantillas sin período y un contacto puede tener como máximo un negocio activo. Cualquier efecto de este ajuste sobre el alcance contractual se debe gestionar con los responsables.

### II. Datos, identidad y reglas de negocio

- HubSpot es fuente de referencia para identidad y datos CRM. El contacto y el negocio son entidades diferentes; cada fila operativa corresponde a un negocio asociado a un contacto y las rutas, asignaciones y resultados se relacionan con el negocio. Los campos CRM se muestran como solo lectura, salvo una integración expresamente aprobada.
- El [modelo de datos entregado](../../docs/insumos/modelo-datos-borrador.md) es conceptual y provisional: claves, restricciones, correspondencia de coordinación, períodos, estados y mapeos se validarán antes de implementar el esquema o integrar datos reales. No se resolverán identidades mediante nombres no verificados.
- Las rutas asignadas, cambios, retiros y resultados DEBEN preservar versiones e historial. Una asignación retirada no modifica la plantilla ni borra resultados. La elegibilidad, el avance y la aprobación se derivarán de reglas explícitas; un valor faltante no significa aprobado.
- La revisión de asignaciones debe mostrar los elementos que se agregarán y respetar permisos por cada negocio, también en operaciones masivas. El avance de ruta y el estado de seguimiento son cálculos diferentes; sus fórmulas deben quedar verificables y documentadas en las especificaciones.
- Las decisiones de extracción, escala y fórmula de notas de colegio permanecen pendientes y requieren revisión humana. No se usarán ejemplos de demostración como fórmulas productivas.

### III. Seguridad, identidad y privacidad

- La aplicación DEBE implementar autenticación propia por correo válido y contraseña, sin restricción de dominio. Super admin crea cuentas y envía un enlace al correo registrado para establecer la primera contraseña. La identidad compara el correo completo sin distinguir mayúsculas de minúsculas; dominios diferentes identifican cuentas diferentes y no se aplica otra normalización o equivalencia entre direcciones.
- Los usuarios DEBEN poder desactivarse y no eliminarse. Una cuenta desactivada no puede iniciar ni mantener acceso. Cada cuenta tiene exactamente un perfil principal: Super admin o Coordinación; el permiso individual de edición transversal y las coberturas temporales son autorizaciones adicionales.
- Los enlaces de establecimiento y recuperación DEBEN ser aleatorios, seguros, de un solo uso y con vencimiento configurable por ambiente en horas, con 24 horas por defecto. Una nueva solicitud invalida el enlace anterior; su consumo también lo invalida. La respuesta de recuperación no revela si existe una cuenta. Por el momento no se aplican límites de solicitudes. Registrar eventos de seguridad sin contraseñas, enlaces, tokens ni credenciales.
- Las contraseñas DEBEN tener entre 15 y 128 caracteres, al menos una mayúscula, una minúscula y un dígito; se permiten espacios y caracteres especiales sin exigirlos. Usar componentes de identidad mantenidos y almacenarlas exclusivamente mediante hash adaptativo con sal y parámetros actuales. Al cambiar o restablecer una contraseña se revocan todas las sesiones abiertas. Proteger sesiones, enlaces y comunicaciones con HTTPS, expiración y revocación, y medidas contra CSRF cuando apliquen.
- Super admin DEBE poder configurar en parámetros generales la dirección remitente, el servicio de correo, sus credenciales y la vigencia del enlace por ambiente. Los secretos que use el Hub y se almacenen en la base de datos DEBEN estar cifrados; no habrá integración con un gestor corporativo de secretos. La custodia, acceso y rotación de las llaves de cifrado se definirán antes de habilitar la configuración real. No incluir secretos en código, repositorio, configuración versionada, respuestas, mensajes ni registros. Validar conectividad del remitente antes de enviar correo real.
- La API DEBE aplicar permisos por acción y registro, incluyendo vigencia, revocación e historial; ocultar controles no sustituye la autorización. Los negocios históricos permanecen en solo lectura conforme a las reglas vigentes.
- Minimizar datos personales, restringir acceso por necesidad y proteger datos en tránsito y reposo según TI. No usar información real en pruebas sin autorización expresa. Los plazos de retención y el tratamiento de información sensible y eventos requieren definición de los responsables, conservando la prohibición de eliminar usuarios.

### IV. Arquitectura y tecnologías

- El backend será una API en **.NET 10** organizada en cuatro proyectos: `Hub.Api` contiene controladores y composición; `Hub.Business` contiene servicios, casos de uso, lógica de negocio, DTOs y contratos de repositorio; `Hub.Repositories` contiene las implementaciones de repositorio y el acceso a datos; `Hub.Models` contiene los modelos y entidades. No se usa un proyecto `Hub.Infrastructure`.
- La dirección de dependencias es `Hub.Api → Hub.Business/Hub.Repositories`, `Hub.Repositories → Hub.Business/Hub.Models` y `Hub.Business → Hub.Models`. `Hub.Models` no depende de los otros proyectos. Los controladores se limitan a HTTP. `Program.cs` es el punto de composición y registra las dependencias y la configuración de la aplicación; no se delega ese registro a un proyecto de infraestructura.
- **Entity Framework Core** es la tecnología definida para el acceso a datos en `Hub.Repositories`. SQL Server es la plataforma de datos objetivo, pero el proveedor concreto, el modelo final, la conexión y las migraciones requieren aprobación de TI y responsables. No crear un `DbContext`, configurar conexiones ni generar migraciones contra el modelo provisional antes de esas decisiones.
- La aplicación frontend principal utiliza **React y Next.js**; por decisión del responsable no utiliza Vite. El frontend consume la API y no se conecta directamente a SQL Server.
- Organizar las páginas y rutas del frontend en `frontend/src/app`; no crear `frontend/src/features`. Usar `frontend/src/shared` solo para elementos con un uso transversal real. Mantener los tipos del frontend propios del contrato HTTP, separados de los modelos internos del backend.
- Mantener el frontend y cada servicio como soluciones independientes, con modelos propios y límites explícitos. Utilizar operaciones asíncronas para E/S y en los contratos que correspondan. Los proyectos .NET usarán `Gmg.Common.Core` 1.1.6; TI confirmó su disponibilidad y compatibilidad con .NET 10. El feed corporativo se configura sin guardar credenciales en el repositorio.
- La API DEBE documentar y versionar sus contratos mediante OpenAPI/Swagger, producir JSON cuando corresponda y proteger sus operaciones con la autenticación y autorización propias del Hub. No habrá un control institucional adicional de acceso a la API. Las respuestas y errores deben ser coherentes y registrar el contexto necesario para diagnóstico, sin exponer trazas internas, secretos ni datos sensibles al cliente. Application Insights se configurará en una etapa posterior, con telemetría mínima y sin secretos ni datos sensibles; también se acordará el acceso a documentación y telemetría.
- El [diagrama de arquitectura](../../docs/insumos/diagrama-arquitectura.png) es una propuesta no aprobada: WAF, Application Gateway, segmentación web/aplicación/datos, Windows Server, conectividad, autenticación SQL y dimensionamiento requieren validación institucional. Docker y el despliegue se configurarán en una etapa posterior conforme a la decisión de TI. La API debe ser el límite de acceso a datos y las integraciones externas deben salir desde componentes autorizados.
- Usar **OpenAI como proveedor para cualquier implementación que utilice inteligencia artificial**. La selección del servicio, modelo, configuración, costos, tratamiento y envío de datos requiere aprobación y controles de privacidad; mantener las credenciales en backend y nunca en el navegador. Las salidas de IA no reemplazan decisiones humanas ni se consideran verificadas automáticamente.

### V. Integraciones y efectos externos controlados

- Las lecturas y escrituras a HubSpot deben identificar objeto, identificador, propiedad, permisos, evento, valores y responsable aprobados. La escritura real permanece deshabilitada hasta contar con el mapeo y autorización correspondientes. Conservar el resultado local ante errores y mostrar estados y excepciones; diseñar reintentos idempotentes y trazables cuando la integración se habilite.
- El guardado parcial no debe escribir en CRM. Los campos locales de actividad no se sincronizan; los campos requeridos para una futura sincronización no impiden guardar el resultado local, pero dejan el envío pendiente cuando faltan.

### VI. Interfaz, marca y accesibilidad

- Las especificaciones, diseños y componentes del frontend DEBEN usar como referencia el [sistema visual del Hub](../../docs/insumos/sistema-visual-hub/README.md), sus [tokens](../../docs/insumos/sistema-visual-hub/tokens-hub.css), la [copia del CSS original del prototipo](../../docs/insumos/sistema-visual-hub/prototipo-v3-original.css) y los [recursos de marca incluidos en ese paquete](../../docs/insumos/sistema-visual-hub/branding/). Adaptar estos insumos a componentes compartidos de React y Next.js, garantizando accesibilidad y experiencia responsiva; mantener las referencias actualizadas según la ubicación de los recursos en el repositorio.

- La interfaz DEBE respetar la estructura, jerarquía visual, interacciones y lenguaje definidos en el sistema visual del Hub, adaptados al producto real. No trasladar controles de rol o restablecimiento de demostración a producción como mecanismos de seguridad.
- Cumplir el manual de marca Fundación Monge y usar los recursos oficiales incluidos en la carpeta de marca del sistema visual: verde `#28B935`, amarillo `#FFEE10`, versiones autorizadas y área de protección del logotipo; no deformarlo ni modificarlo. Gotham es la tipografía principal y Arial/Courier complementarias; verificar licencias y disponibilidad antes de distribuir fuentes.
- La interfaz DEBE responder correctamente en móviles, tabletas y escritorio: navegación utilizable, contenido legible sin recortes, formularios y diálogos ajustados, controles táctiles y tablas adaptadas o con desplazamiento localizado. Evitar desbordamiento horizontal de la página.
- Mantener etiquetas comprensibles, navegación por teclado, foco visible, contraste adecuado y alternativas textuales; no depender solo del color para comunicar estados. Validar con tamaños y zoom representativos, incluyendo pantallas pequeñas.

### VII. Mantenibilidad, documentación y pruebas unitarias

- El código DEBE ser legible y modular, con nombres claros y comentarios claros, descriptivos y concisos que expliquen intención, reglas de negocio y decisiones no evidentes para facilitar la transferencia. Mantener los comentarios actualizados; no duplicar mecánicamente lo que el código ya expresa.
- Cada método del código fuente DEBE contar con pruebas unitarias atómicas apropiadas para su comportamiento y sus casos relevantes, incluyendo condiciones límite y errores; aislar dependencias externas y evitar pruebas que solo reproduzcan la implementación.
- Usar un framework adecuado y mantenido para cada tecnología: por ejemplo, xUnit para .NET y Jest con herramientas de pruebas de React para unidades frontend; fijar versiones compatibles con Next.js en el proyecto. Las pruebas deben ejecutarse de forma determinista en desarrollo y en CI.
- La herramienta y estrategia de pruebas de integración y de extremo a extremo están por definirse; no seleccionar herramientas ni implementar suites para esos apartados hasta recibir la definición. Esta exclusión no sustituye las validaciones funcionales y de seguridad que exijan los responsables antes de producción.
- Entregar documentación actualizada de arquitectura, configuración por ambiente, gestión de secretos, arranque, operación, recuperación de errores, integraciones y decisiones pendientes para el equipo receptor.

## Additional Constraints and Source Documents

Insumos: [alcance funcional final del Hub](../../docs/insumos/alcance-funcional-final-del-hub-fundacion-monge.pdf); [backlog ajustado](../../docs/insumos/backlog-propuesto-hub-y-buzones-fundacion-monge-ajustado.xlsx), únicamente en lo aplicable al Hub; [reglas de negocio y decisiones técnicas](../../docs/insumos/reglas-negocio-y-decisiones-tecnicas.md); [modelo de datos borrador](../../docs/insumos/modelo-datos-borrador.md); [diagrama de arquitectura propuesto](../../docs/insumos/diagrama-arquitectura.png); [sistema visual del Hub](../../docs/insumos/sistema-visual-hub/README.md); y [lineamientos extraídos de la wiki institucional](../../docs/insumos/lineamientos-wiki-grupo-monge.md). Las decisiones y fechas del backlog son propuestas y no modifican el contrato por sí solas.

Las convenciones de desarrollo están definidas en [convenciones-de-desarrollo.md](../../docs/insumos/convenciones-de-desarrollo.md) y aplican a todos los artefactos nuevos y modificados del proyecto.

## Development Workflow

- Las [convenciones de desarrollo](../../docs/insumos/convenciones-de-desarrollo.md) DEBEN consultarse y aplicarse siempre que se cree o modifique un artefacto del proyecto. Incluyen el idioma de documentación y código, el formato de nombres de ramas y la ubicación de artefactos generados con Spec Kit.
- El código y los artefactos del proyecto se alojarán en **Azure DevOps**. Usar repositorios, ramas, revisiones por pull request y pipelines conforme a los lineamientos institucionales; el proceso de publicación a UAT y producción requiere validación de TI y responsables del producto.
- Cada especificación y plan de Spec Kit DEBE incluir una comprobación de esta constitución: alcance y conflictos, permisos, privacidad, límites CRM/IA, diseño responsivo, pruebas unitarias, documentación y decisiones pendientes. Los conflictos no resueltos bloquean la implementación del comportamiento afectado.
- Los responsables de negocio y TI deberán confirmar alcance, seguridad, integración y arquitectura antes de habilitar datos o efectos externos reales. El historial de decisiones debe distinguir lo aprobado de propuestas y ejemplos.
- Aplicar los [lineamientos de la wiki de Grupo Monge](../../docs/insumos/lineamientos-wiki-grupo-monge.md) compatibles con estas decisiones en configuración, observabilidad, seguridad, versiones y documentación de API. La arquitectura y el acceso propios definidos aquí prevalecen sobre las guías institucionales incompatibles. Validar la vigencia de las demás guías y componentes de 2019 antes de adoptarlos. Se confirma `Gmg.Common.Core` 1.1.6 compatible con .NET 10. Habrá ambientes de pruebas y producción con parámetros independientes; Application Insights, Docker y despliegue quedan para una etapa posterior.

## Governance

Esta constitución gobierna las especificaciones, planes, tareas e implementación del Hub desde su aprobación para iniciar el desarrollo. Enmiendas registran motivo, impacto y aprobación; usar versión semántica (MAJOR para cambios incompatibles, MINOR para nuevos principios o ampliaciones y PATCH para aclaraciones) y actualizar artefactos dependientes. Una instrucción explícita posterior del responsable del proyecto se documenta junto con su impacto.

Las revisiones de especificaciones, planes, tareas e implementación deben comprobar conformidad con los principios y controles aplicables. Las decisiones pendientes de negocio, seguridad, arquitectura o integración se resuelven con las personas responsables antes de implementar el comportamiento afectado o habilitar datos y efectos externos reales. Las excepciones se registran con su justificación, alcance, responsable e impacto.

**Versión:** 2.0.0 | **Ratificación:** 2026-12-18 | **Última modificación:** 2026-12-21
