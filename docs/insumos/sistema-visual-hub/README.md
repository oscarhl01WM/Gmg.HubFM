# Sistema visual de referencia — Hub Fundación Monge

Este paquete documenta y conserva la apariencia del prototipo **seguimiento-actividades-v3** junto con los recursos oficiales de marca. Sirve como insumo para diseñar e implementar el Hub en React y Next.js. El prototipo es una referencia de presentación: sus datos, controles de demostración, mocks y cálculos no establecen comportamiento productivo.

## Contenido y orden de uso

1. Este documento describe identidad, composición, componentes, estados y adaptación a pantallas pequeñas.
2. [`tokens-hub.css`](tokens-hub.css) contiene variables CSS con prefijo `--hub-`, sin reglas globales ni dependencias. Los tokens `--hub-proto-*` reflejan el prototipo y los `--hub-brand-*` proceden del manual de marca.
3. [`prototipo-v3-original.css`](prototipo-v3-original.css) es una copia íntegra y sin modificar de la hoja del prototipo, para consultar detalles y selectores. Contiene estilos globales, selectores ligados al HTML y reglas históricas: **no importarla sin revisar como CSS global de la aplicación**. Adaptar los patrones a componentes React y al sistema de estilos del proyecto.
4. [`branding/`](branding/) reúne el manual y los archivos originales de identidad; [`assets-prototipo/`](assets-prototipo/) conserva las imágenes utilizadas por la maqueta. No incluye fuentes tipográficas ni otorga licencias de uso.

La implementación debe combinar fidelidad visual, lineamientos de marca y accesibilidad. El CSS histórico registra tamaños y comportamientos de la maqueta, no una garantía de accesibilidad ni un requerimiento de replicar sus limitaciones. Para componentes nuevos, preferir primitivas compartidas y tokens a duplicar reglas por pantalla.

## 1. Identidad visual y marca

### Colores oficiales

El [manual de marca](branding/AMONG-1353_Mini%20Brandbook%20Fundacion%20Monge%201.pdf) identifica verde **`#28B935`**, amarillo **`#FFEE10`** y negro **`#000000`**. El prototipo utiliza el mismo verde, pero su variable amarilla es **`#FFE400`**. Conservar el amarillo oficial para identidad de marca; registrar `#FFE400` como referencia histórica de la maqueta. Los tonos claros de advertencia y sus textos son semánticos de interfaz, no sustituyen el amarillo del logotipo.

### Logotipos

- Usar los originales de Fundación Monge en [`branding/`](branding/): `Logo FM (nuevo).jpg`, `Logo_FundacionMonge_Final_Fundacion-Monge.png` y `Logo_FundacionMonge_Final.ai`; el logo de Soy Cambio está en `Soy-Cambio.png`. El prototipo usa el JPG en la cabecera y presenta la marca de Soy Cambio en el pie.
- El manual muestra variantes cromáticas sobre blanco, gris, negro y verde. Elegir un recurso autorizado para el fondo y conservar sus proporciones. El área de protección mínima se basa en la medida de la letra «E» del logotipo: seguir el diagrama del manual al aplicarla.
- No deformar, rotar, cambiar colores, agregar efectos, gradientes o elementos, ni obstruir el logo. Usar texto alternativo apropiado y respetar la proporción; no recrear el logotipo con texto o CSS.
- En el prototipo la imagen del encabezado tiene ancho de 112 px en escritorio, 100 px hasta 850 px, 82 px hasta 600 px y 72 px hasta 380 px. La imagen incluye su propio espacio blanco: comprobar que el tamaño aparente y el área de protección sigan siendo adecuados en cada contexto.

### Tipografía

El manual indica **Gotham Ultra, Bold y Regular** como principales; **Courier** y **Arial** con sus variantes son complementarias. La hoja del prototipo declara `"Gotham", Arial, Helvetica, sans-serif` y no contiene `@font-face` ni archivos de Gotham; si no está instalada el navegador usa la alternativa. Antes de distribuir o cargar Gotham, confirmar licencia, archivos de fuente y variantes con la Fundación. Arial es la alternativa visual prevista en ausencia de Gotham.

Referencia del prototipo: base de 14 px, título principal `clamp(24px, 3vw, 30px)` con interlínea 1.2, títulos de panel 15 px, subtítulo 13 px, métricas 26 px y texto de controles 11–12 px. La maqueta también usa textos secundarios de 8–10 px. **Para producción, aumentar los textos pequeños y los controles cuando sea necesario para lectura, contraste, zoom y uso táctil**, preservando la jerarquía general; no convertir esos tamaños mínimos en una exigencia de diseño.

## 2. Paleta de interfaz del prototipo

| Función | Color |
| --- | --- |
| Verde principal / progreso | `#28B935` |
| Verde oscuro para acciones y texto | `#167B26` |
| Fondo verde suave | `#EAF7EB` |
| Amarillo de maqueta / fondo claro | `#FFE400` / `#FFF9C2` |
| Naranja / fondo claro | `#E88B3A` / `#FFF0E2` |
| Rojo / fondo claro | `#D85D5D` / `#FDEAEA` |
| Texto principal / secundario / tenue | `#1D2820` / `#657268` / `#87938A` |
| Borde / superficie / fondo de página | `#E1E8E2` / `#FFFFFF` / `#F5F7F5` |

Estados con texto y fondo específicos: verde `#27733A` sobre `#E9F6EB`; amarillo `#8C6B05` sobre `#FFF7D5`; naranja `#A35B18` sobre `#FFF0E1`; rojo `#A83B3B` sobre `#FDEAEA`; neutro `#637066` sobre `#EEF1EE`. Los colores expresan estado junto con una etiqueta y, cuando convenga, icono; no depender del color solamente. Las reglas de negocio definen los rangos y significados, no la paleta.

Como verificación inicial de contraste para texto normal: blanco sobre verde oscuro da aproximadamente **5.39:1**, pero blanco sobre `#28B935` da **2.60:1**, y el texto tenue `#87938A` sobre blanco da **3.20:1**. Por ello, no utilizar estas dos últimas combinaciones para texto normal esencial sin ajuste; validar cada combinación real con su tamaño y estado. La transparencia y los elementos deshabilitados requieren comprobación particular.

## 3. Estructura de pantalla

- **Escritorio:** fondo gris verdoso suave, barra superior blanca fija de **82 px**, navegación lateral blanca de **248 px** y área principal de hasta **1480 px**, centrada, con separación de 30 px arriba y 34 px laterales. La barra incluye marca, separador, nombre del Hub y datos de sesión. La navegación usa texto con icono y selección en verde oscuro sobre verde suave.
- **Hasta 1120 px:** barra lateral de **210 px**, menor espaciado horizontal del contenido y ajustes en filas densas.
- **Hasta 850 px:** la estructura se vuelve de una columna; la navegación pasa a una fila horizontal desplazable, la barra superior baja a **72 px**, las métricas pasan de cuatro a dos columnas, las tarjetas de rutas a una y los paneles de asignación se apilan.
- **Hasta 700 px:** filtros, detalles y secciones de formularios concretos se apilan; los controles de informes y diálogos se reacomodan. **Hasta 600 px:** contenido con 13 px laterales, encabezados y barras de herramientas en columna, buscador a ancho completo, formularios de una columna y selección múltiple que puede envolver. **Hasta 380 px:** cabecera más compacta.
- La maqueta oculta algunos detalles y una nota de permisos en pantallas pequeñas. En el Hub, conservar el acceso a información y avisos necesarios mediante reorganización, detalle desplegable u otro patrón accesible. Verificar navegación a 320 px, tamaños intermedios y zoom, sin desbordamiento horizontal de toda la página.

## 4. Componentes y tratamientos

### Navegación y encabezados

- Los elementos `.nav-item` se muestran como filas compactas con radio de 10 px, icono de 20 px, texto alineado a la izquierda y `gap` de 12 px. El estado activo usa `#167B26` sobre `#EAF7EB`; el hover, un fondo verde grisáceo muy claro. Identificar la sección activa también de forma semántica, por ejemplo con `aria-current`.
- El encabezado de página combina una ceja en mayúsculas verde oscura, un título prominente, subtítulo gris y acciones a la derecha. En móvil se ordena verticalmente con acciones que pueden envolver.
- Los iconos del prototipo son caracteres tipográficos. Usar iconos coherentes y accesibles en la aplicación final, sin depender de que un glifo tenga la misma apariencia en todos los sistemas. Los iconos decorativos se ocultan a tecnologías de asistencia; las acciones con solo icono necesitan nombre accesible.

### Botones

- Base `.button`: altura mínima 38 px, radio 9 px, relleno horizontal 14 px, texto negrita, icono y etiqueta alineados; la variante pequeña usa 31 px y radio 8 px en la maqueta.
- Primario: fondo `#167B26`, texto blanco y sombra suave; hover `#116720`. Secundario: fondo `#EAF7EB`, texto verde oscuro y borde verde pálido. Neutro: fondo blanco, borde gris claro y texto gris verdoso. Destructivo: fondo `#BB4545`, texto blanco y hover `#A93737`.
- Reproducir estados normal, hover, foco visible, presionado, deshabilitado y carga según corresponda. La maqueta reduce opacidad a 0.55 en deshabilitados. Aumentar área táctil en móvil y evitar que una acción importante quede identificada solo por su color.

### Paneles, métricas y tarjetas

- `.panel`: blanco, borde `#E1E8E2`, radio **14 px**, sombra `0 10px 30px rgba(31,51,36,.06)`. Cabecera con título, descripción y acción; cuerpo separado visualmente mediante líneas muy suaves.
- Métricas: cuatro tarjetas en escritorio con separación de 13 px, borde y radio de 13 px; etiqueta discreta, icono en recuadro verde claro, valor grande y descripción secundaria. Pasan a dos columnas en la maqueta; permitir una columna cuando el contenido lo requiera.
- Rutas: cuadrícula de dos columnas, tarjeta con icono, nombre y descripción, estado, metadatos, chips de actividades y acciones; una columna en pantallas menores. No confundir una tarjeta clicable con botones internos; definir áreas interactivas claras.

### Tablas, búsqueda y selección

- Tablas en superficie blanca con encabezados claros, divisores finos, hover sutil, checkboxes verdes, celdas de identidad con avatar e información secundaria, indicadores de estado y barra de progreso.
- La tabla general del prototipo tiene ancho mínimo de **920 px**, la de seguimiento **1220 px** y la consulta **760 px**. Encerrarlas en un contenedor con desplazamiento horizontal local y asegurar que el contenedor y sus controles funcionen con teclado y táctil; considerar presentación alternativa cuando mejore la lectura móvil.
- Búsqueda con borde fino, radio 9 px, altura aproximada 37 px y señal de foco; filtros con etiquetas explícitas. La maqueta usa barra de selección masiva en verde tenue y pie con conteo, controles de paginación y tamaño de página cuando aplique. Mantener contexto de selección y acciones claras.
- Indicadores de estado: píldora redondeada con punto y texto, o equivalente accesible. El avance combina porcentaje y barra horizontal verde sobre gris verdoso; nunca comunicar el valor solo visualmente.

### Formularios, pestañas y selección

- Formularios centrados de hasta **900 px**, panel blanco, secciones separadas con línea fina, títulos claros, instrucciones breves y acciones alineadas al final. Campo `.field-control`: altura mínima 39 px, borde `#DCE5DD`, radio 8 px, superficie blanca y foco con borde verde más halo.
- Etiquetas visibles y asociadas, ayuda y mensajes de error junto al campo, validaciones comprensibles y agrupación mediante `fieldset`/`legend` cuando corresponda. En móvil, campos y acciones se apilan sin truncamiento.
- Las pestañas de perfil y asignación usan un contenedor gris verdoso `#EDF2EE`, radio 10 px y pestaña activa blanca con texto verde oscuro y sombra tenue. Implementar roles, selección y navegación por teclado adecuados.
- La asignación combina búsqueda de ruta o actividad, filtros, tabla de selección, resumen y revisión previa en un diálogo. Conservar la selección y explicar qué se agregará conforme a la especificación funcional, no mediante datos simulados.

### Diálogos, avisos y mensajes

- Diálogo de confirmación: hasta **430 px** o ancho de pantalla menos 30 px, radio 14 px, sombra amplia, fondo oscuro translúcido con desenfoque; icono de alerta sobre amarillo claro, título, explicación y botones de cancelar/confirmar.
- Diálogo de revisión: hasta **650 px**, altura máxima `min(90vh, 760px)`, contenido con scroll, listas de elementos y advertencias legibles. En móvil, reducir relleno y permitir que las acciones se ajusten.
- Los avisos tipo toast son blancos, con borde lateral verde, amarillo o rojo, radio 10 px y sombra; se ubican en la parte superior derecha en la maqueta. Presentar mensajes breves, visibles, sin obstruir tareas ni perderse en móviles; usar regiones de estado accesibles y no depender solo del color.
- Gestionar foco inicial, encierro de foco cuando corresponda, cierre y retorno al elemento que abrió el diálogo. El foco debe permanecer visible y perceptible frente a los fondos reales. Respetar `prefers-reduced-motion` al adaptar transiciones; el original no declara una alternativa de movimiento reducido.

## 5. Aplicación al Hub en React y Next.js

1. Incorporar los tokens aprobados en la capa global de tema, manteniendo distinción entre marca, texto, superficies y estados. Utilizar `tokens-hub.css` como punto de partida; los nombres tienen prefijo para evitar colisiones.
2. Crear componentes reutilizables para estructura de aplicación, navegación, encabezado, botón, campo, panel, tarjeta de métrica, tabla, etiqueta de estado, progreso, pestañas, diálogo y notificación. Adaptar selectores y estados de `prototipo-v3-original.css`, que no es una librería de componentes lista para producción.
3. Usar imágenes de marca autorizadas y comprobar fuentes/licencias. En el repositorio destino, incluir o referenciar los archivos que el despliegue necesite; mantener juntos la guía y sus recursos, ajustando rutas si cambia la ubicación.
4. Aplicar la identidad a Estudiantes, Seguimiento de actividades, Rutas, Actividades, Tipos de actividad, Asignaciones, Consultas y pantallas de acceso/cobertura según permisos. Login y recuperación deben heredar la identidad, aunque no haya pantallas equivalentes completas en esta maqueta.
5. Conservar estados de foco, hover, error, deshabilitado, vacío, carga y confirmación; validar permisos y datos en el backend. No trasladar selectores de rol demo, restablecimiento demo, datos ficticios ni integraciones simuladas como si fueran mecanismos de producción.
6. Comparar visualmente cada pantalla pertinente con las especificaciones y recursos de este sistema visual en escritorio y móvil; validar lectura y contraste, navegación por teclado, nombres accesibles, zoom y uso táctil. La adaptación responsiva puede diferir de la maqueta cuando sea necesaria para cumplir la constitución.

## 6. Fuentes y trazabilidad

- La hoja [`prototipo-v3-original.css`](prototipo-v3-original.css) conserva los estilos históricos como referencia. La aplicación funcional utilizada para extraerlos no se distribuye en este repositorio.
- Manual y recursos de marca: [`branding/`](branding/), incluidos junto a esta guía.
- Las imágenes de `assets-prototipo/` son copias de los tres recursos usados por la maqueta. No se han incluido el JavaScript, sus datos de muestra ni lógica de negocio.
- La constitución determina precedencia, alcance, seguridad y requisitos del producto. Las reglas de negocio, umbrales y permisos deben consultarse en los insumos funcionales vigentes.
