# Lineamientos de la wiki de Grupo Monge

**Propósito:** insumo de referencia para el desarrollo del Hub de Fundación Monge y sus especificaciones en Spec Kit.  
**Fuente:** [wiki del proyecto GMG-Portafolio (Safe)](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/12/WikiDocs).  
**Cobertura:** páginas visibles del árbol de esa wiki, incluyendo sus secciones BI y Servicios NetCore. La wiki presenta estos materiales y ejemplos como documentación a utilizar por quienes desarrollan para Grupo Monge.

Este documento resume y organiza el contenido de la wiki; no es una transcripción literal ni sustituye sus páginas originales. **Obligación en la wiki** indica una formulación explícita como «deberá»; **recomendación o ejemplo** distingue propuestas, explicaciones y código ilustrativo. Las indicaciones de proyecto y medidas de seguridad añadidas para el Hub se identifican como **Aplicación al Hub**. La vigencia y compatibilidad de las guías —publicadas principalmente en 2019— deben validarse con TI antes de adoptar sus implementaciones o versiones.

## 1. Alcance y principios generales

### Uso de la documentación

- **Obligación en la wiki:** la página principal indica que la documentación y los ejemplos se deben utilizar en desarrollos realizados para Grupo Monge. [Fuente](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/12/WikiDocs).
- **Aplicación al Hub:** leer este archivo junto con `constitution.md` y las decisiones vigentes del proyecto. Los ítems de automatización de buzones que aparezcan en otros insumos pertenecen a otro proyecto y no forman parte del Hub; sí se conserva el correo para recuperación de contraseña.
- **Observación de la interfaz:** el proyecto muestra el aviso «Cada solicitud debe tener su proyecto de Arqui Empresarial». La pantalla no explica su procedimiento ni alcance; confirmar con el área correspondiente antes de convertirlo en una tarea o requisito del proyecto.

### Plataforma y estilo de servicio

- **Recomendación o ejemplo:** la wiki favorece .NET Core por su portabilidad y capacidad de contenerización. Presenta Web API con JSON, documentación Swagger y versionado como alternativa a WCF para las necesidades internas descritas; menciona WCF para escenarios específicos como canales de transmisión bidireccionales. [Fuente](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/13/Servicios-NetCore).
- **Aplicación al Hub:** el backend será una API .NET 10, tal como establece la constitución. La referencia de 2019 no autoriza usar versiones o componentes sin soporte.

## 2. Soluciones, proyectos y dependencias

**Fuente:** [Estructura de la solución](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/18/Estructura-de-la-soluci%C3%B3n).

- **Obligación en la wiki:** cada servicio y frontend deben ser soluciones independientes y no compartir proyectos entre soluciones; la finalidad declarada es mantener la independencia de los microservicios.
- **Convención ilustrada:** combinar el identificador de la compañía y el nombre técnico de la solución. Confirmar con TI la convención vigente y el nombre propio del Hub.
- **Obligación en la wiki:** los proyectos de la solución deben referenciar la versión más reciente del paquete corporativo `Gmg.Common.Core` del repositorio NuGet de Grupo Monge. La wiki identifica el repositorio `https://gmgnuget.azurewebsites.net/nuget`. **Aplicación al Hub:** el responsable confirmó el uso de `Gmg.Common.Core` 1.1.6 y su compatibilidad con .NET 10. La versión queda centralizada en `backend/Directory.Packages.props`; no se guardan credenciales del feed en el repositorio.
- **Estructura prescrita por la guía para el ejemplo:**

| Proyecto de ejemplo | Responsabilidad y relaciones descritas |
| --- | --- |
| Modelos | Clases de modelos asociados al servicio. |
| Contratos de acceso a datos | Contratos de operaciones de acceso a datos; referencia el proyecto de modelos. Incluye el contrato `IConnectionManager` para gestionar conexiones. |
| Implementación de acceso a datos | Implementaciones de acceso a datos. El ejemplo usa Dapper y un `ConnectionManager` que recibe por inyección un `ApiKeyItem` con información del cliente, incluido país. |
| Contratos de lógica de negocio | Contratos de lógica de negocio; referencia el proyecto de modelos. |
| Implementación de lógica de negocio | Implementaciones de lógica de negocio; el ejemplo referencia modelos, sus contratos y los contratos de acceso a datos. |
| API del servicio | Controladores y configuración para exponer, documentar y versionar el servicio; el ejemplo referencia los demás proyectos salvo docker-compose. |

- **Obligación en la wiki:** los métodos de las interfaces de acceso a datos y lógica de negocio deben devolver `Task` para permitir implementaciones asíncronas.
- **Aplicación al Hub:** los ejemplos de proyectos y Dapper de la wiki son referencias históricas, no la arquitectura objetivo del Hub. Por decisión posterior expresa del responsable, la arquitectura del Hub es `Hub.Api`, `Hub.Business`, `Hub.Repositories` y `Hub.Models`, con el registro de dependencias en `Program.cs`; Entity Framework Core es la tecnología de acceso a datos. Esta decisión prevalece sobre la estructura ilustrada en la wiki y el diagrama. El proveedor, el modelo final, la conexión y las migraciones aún requieren aprobación de TI y responsables.

### Dependencias mencionadas en el ejemplo de 2019

La página enumera `Gmg.Common.Core` 1.1.6, `Gmg.ControlHub.Core.VentaColaborador` 1.0.1, `Microsoft.ApplicationInsights.AspNetCore` 2.5.1, `Microsoft.AspNetCore.App`, `Microsoft.AspNetCore.Authentication.AzureAD.UI` 2.1.1, `Microsoft.AspNetCore.Mvc.Versioning` 2.3.0, `Microsoft.AspNetCore.Razor.Design` 2.1.2, `Microsoft.IdentityModel.Clients.ActiveDirectory` 4.4.1, `Newtonsoft.Json` 12.0.1 y `Swashbuckle.AspNetCore.SwaggerGen`/`SwaggerUI` 3.0.0. Son el inventario de una solución de muestra, **no una selección aprobada ni versiones para instalar**; un paquete específico del ejemplo no implica que sea necesario para el Hub. Verificar vigencia, compatibilidad y alternativas con TI.

## 3. Configuración y arranque

**Fuentes:** [Archivos de configuración](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/23/Archivos-de-configuraci%C3%B3n) y [Configurando el servicio](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/22/Configurando-el-servicio).

- **Recomendación o ejemplo:** gestionar configuraciones diferentes para Desarrollo, Calidad, UAT y Producción; la wiki usa JSON, `appsettings.json` y archivos con el nombre del ambiente, por ejemplo `appsettings.Development.json`, `appsettings.UAT.json` y `appsettings.Produccion.json`.
- **Ejemplo de implementación:** cargar `appsettings.{env.EnvironmentName}.json`, asociar secciones JSON a clases de configuración y cargar la configuración de dependencias. Los nombres reales de ambiente y las fuentes de configuración deben acordarse para el despliegue.
- **Ejemplo de implementación:** registrar los servicios y dependencias de la aplicación en la fase de configuración de servicios y configurar la canalización de middleware en la fase de configuración del servicio. La wiki usa `Startup.cs`, `ConfigureServices` y `Configure`, correspondientes al ejemplo de aquella época.
- **Aplicación al Hub:** usar mecanismos equivalentes compatibles con .NET 10. Configurar por ambiente parámetros de la aplicación y remitente de correo; obtener contraseñas, cadenas y demás secretos de un gestor aprobado. No copiar valores secretos a archivos versionados, documentación, telemetría ni frontend.

## 4. Telemetría y observabilidad

**Fuente:** [Configurando el servicio](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/22/Configurando-el-servicio).

- **Obligación en la wiki:** todo servicio o aplicación web desarrollado por o para Grupo Monge debe incluir configuración de Application Insights para registrar telemetría. La guía ilustra el paquete `Microsoft.ApplicationInsights.AspNetCore`.
- **Aplicación al Hub:** Application Insights se configurará en una etapa posterior. Al incorporarlo, acordar con TI recursos, acceso, retención, costos, instrumentación compatible con .NET 10 y tratamiento de datos. La exigencia de telemetría debe conciliarse con la minimización de datos y no incluir contraseñas, tokens, credenciales ni datos personales innecesarios.

## 5. API: rutas, versión, documentación y autorización

**Fuentes:** [Servicios NetCore](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/13/Servicios-NetCore), [Configurar versiones, seguridad y Swagger](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/19/Configurar-versiones-seguridad-y-Swagger) y [Consumiendo servicios API desde Swagger](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/21/Consumiendo-servicios-API-desde-Swagger).

- **Objetivo descrito:** permitir que versiones de una API convivan para introducir cambios sin interrumpir clientes existentes; publicar documentación de las operaciones y ejemplos de consumo mediante Swagger.
- **Obligación en la wiki:** cada controlador del ejemplo debe incluir los atributos que definen ruta (`Route`), versión (`ApiVersion`), agrupación de la documentación (`ApiExplorerSettings`/`GroupName`), formato de salida (`Produces`, JSON) y acceso autenticado (`Authorize`). El texto de la página escribe `ApiExploreSettings`; se conserva aquí el nombre habitual del atributo como interpretación técnica, sujeto a la API y biblioteca elegidas.
- **Ejemplo de implementación:** ruta con número de versión, versión predeterminada 1.0 cuando no se indique otra, información de versiones soportadas y documentos Swagger separados para v1 y v2. La configuración ejemplificada agrupa por método HTTP, omite elementos obsoletos e incorpora comentarios XML de la API.
- **Ejemplo de seguridad:** aplicar una política global para requerir usuario autenticado, con tokens bearer OAuth/OpenID y configuración de Azure AD. Los ejemplos ilustran registro de autenticación, middleware y definición de seguridad para Swagger.
- **Recomendación o ejemplo:** Swagger permite seleccionar versión, ver operaciones y parámetros, obtener o aportar un bearer token, ejecutar una operación y revisar el request generado y la respuesta.
- **Aplicación al Hub:** proteger los endpoints por defecto y definir explícitamente las excepciones indispensables de acceso público para iniciar sesión o recuperar contraseña, además de autorización por rol y registro. La documentación interactiva también requiere controles de acceso adecuados. Los mecanismos exactos y la compatibilidad con la seguridad institucional se acuerdan con TI.

## 6. Registro de aplicación e identidad de servicios

**Fuente:** [Configurando la aplicación en Azure Active Directory](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/24/Configurando-la-aplicaci%C3%B3n-en-Azure-Active-Directory).

- **Procedimiento ilustrado:** registrar una aplicación en el directorio de Azure, asignarle nombre y obtener identificadores de aplicación/cliente y tenant. La página menciona la interfaz histórica «App Registration (Preview)»; los nombres y pantallas actuales pueden diferir.
- **Ejemplo de configuración:** la sección `AzureAd` identifica dominio, `TenantId` y `ClientId` para la autenticación de la API.
- **Aplicación al Hub:** está confirmado utilizar usuario y contraseña propios del Hub con recuperación por correo. TI aún debe confirmar los controles institucionales aplicables al acceso de la API y cómo interactúan con las sesiones/tokens y permisos del Hub; el login local no reemplaza automáticamente controles de servicio que apliquen.

## 7. Consumo de servicios desde clientes

**Fuente:** [Consumiendo servicios API desde un cliente](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/25/Consumiendo-servicios-API-desde-un-cliente).

- **Ejemplo:** `Gmg.Common.Core` incluye un constructor para solicitudes HTTP. El ejemplo configura destino, método y bearer token, ejecuta una solicitud asíncrona y procesa la respuesta según el código HTTP.
- **Ejemplo:** se definen parámetros por servicio remoto como nombre, URL, identificador de cliente, identificador del recurso y credencial; una extensión obtiene un token de Azure AD usando credenciales de cliente. La muestra utiliza una biblioteca y un patrón históricos, incluido un bloqueo síncrono sobre una operación asíncrona: no copiarlos sin validar su vigencia y seguridad.
- **Hallazgo de seguridad:** la página incluye un valor con apariencia de secreto de cliente dentro de su ejemplo. No se reproduce aquí. El equipo de TI debe verificar si corresponde a una credencial real o vigente y proceder según su política de gestión de incidentes y rotación.
- **Aplicación al Hub:** las credenciales de integración deben mantenerse en componentes y almacenes autorizados, no en el navegador ni en archivos versionados. Documentar errores y permisos sin exponer secretos.

## 8. Docker y creación del servicio

**Fuentes:** [Docker](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/17/Docker) y [Creando un Servicio Net Core](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/16/Creando-un-Servicio-Net-Core).

- **Orientación de la wiki:** Docker se presenta como herramienta para crear, desplegar y ejecutar aplicaciones en contenedores. Una imagen empaqueta la aplicación y sus dependencias; la guía describe generar una imagen y publicarla en un repositorio de imágenes para desplegarla.
- **Recomendación en el tutorial:** al crear el servicio en Visual Studio, habilitar la compatibilidad con Docker si se desea ejecutarlo posteriormente en Linux como aplicación contenerizada. El tutorial comienza la plantilla sin autenticación y la configura en pasos posteriores; esto no significa que el servicio final deba permanecer abierto.
- **Aplicación al Hub:** Docker y despliegue se incorporarán en una etapa posterior. El diagrama propone Windows Server y una segmentación aún no aprobada; confirmar con TI contenedores, sistema operativo, registro de imágenes, pipeline y destino antes de configurarlos. Las descripciones de 2019 sobre hipervisores, imágenes y tamaños son explicaciones históricas, no especificaciones de infraestructura del proyecto.

## 9. BI y Linked Server

Las páginas [BI](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/40/BI) y [Linked Server](https://gmgts.visualstudio.com/GMG-Portafolio%20%28Safe%29/_wiki/wikis/GMG-Portafolio%20%28Safe%29.wiki/42/Linked-Server) estaban accesibles, pero no mostraron contenido de guía en el cuerpo de la página durante la revisión. No se infieren reglas de base de datos ni se exige utilizar Linked Server por la existencia del título.

## 10. Inventario y límites de la revisión

Se revisaron la página principal `WikiDocs`, `BI`, `Linked Server`, `Servicios NetCore` y sus nueve páginas hijas visibles: Docker, creación del servicio, estructura de solución, archivos de configuración, configuración del servicio, versiones/seguridad/Swagger, registro en Azure AD, consumo desde cliente y consumo desde Swagger. El selector solo mostró la wiki de proyecto `GMG-Portafolio (Safe).wiki`.

Las páginas incluyen imágenes y ejemplos; se resumieron las explicaciones y los fragmentos legibles en la interfaz. Las credenciales, configuraciones y dependencias históricas no deben trasladarse directamente al proyecto. Los enlaces externos citados por la wiki se tratan como lecturas adicionales, no como parte de este inventario. No se verificó si existen otros estándares corporativos fuera de esta wiki o páginas inaccesibles para la cuenta.

### Decisiones a confirmar con TI

1. Vigencia de estas normas, estructura de soluciones y excepciones aplicables. Revisar con TI los avisos de vulnerabilidad transitivos detectados al restaurar `Gmg.Common.Core` 1.1.6 y acordar actualización o mitigación antes de producción.
2. Seguridad de la API con Azure AD/Entra y su relación con la autenticación propia del Hub y la recuperación de contraseña solicitadas.
3. Configuración y protección de Application Insights, retención y datos admitidos.
4. Herramientas actuales de versionado/OpenAPI, política de acceso a Swagger y mecanismo de consumo entre servicios.
5. Acceso a SQL Server, elección de acceso a datos, ambientes e infraestructura; necesidad o no de contenedores.
6. Revisión del valor con apariencia de credencial incluido en el ejemplo de consumo y tratamiento que corresponda.
