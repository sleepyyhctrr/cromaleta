# Guía de uso

## Idioma y búsqueda

En **Ajustes → Idioma** puedes elegir español, inglés o chino simplificado (**简体中文**). Cromaleta conserva el idioma que ya tenías guardado. Si aún no hay una preferencia y Windows está en chino simplificado, la aplicación se abre en ese idioma.

Puedes buscar diseños y símbolos por su nombre en los tres idiomas sin cambiar la interfaz. Prueba a escribir `场记板` en la Biblioteca para encontrar la claqueta o `相机` en el selector de símbolos para encontrar la cámara. Los nombres que elijas para tus diseños se mantienen al cambiar de idioma.

## Diseñar

La biblioteca también filtra por identificador de símbolo, colección y valor hexadecimal. Incluye 64 composiciones originales, **300 símbolos MIT de Tabler** y la pestaña **Mis iconos** para reutilizar imágenes importadas sin depender del archivo original. Pasa el puntero por una miniatura para marcarla con el corazón. El botón de lápiz abre el estudio. La flecha diagonal compara el resultado con el icono que devuelve Windows para la primera carpeta elegida.

En **Superficie**, abre una muestra de color o pulsa **Rueda y paletas** para usar la rueda cromática interactiva (arrastrable o con flechas de teclado), HEX, RGB y HSL, generar paletas automáticas por armonía (*Monocromática, Análoga, Complementaria, Triádica, Tetrádica*, de 2 a 12 tonos), editar muestras individualmente, guardar paletas propias y repartirlas entre varias carpetas. Activa el punto intermedio para crear una transición de tres colores. La paleta extraída de una imagen utiliza sus tonos predominantes con opacidad suficiente. Los acabados y texturas afectan al frente. Para un color sin reflejos selecciona Mate.

En **Silueta**, elige entre **10 modelos** (incluyendo **Windows 11**, *Archivador*, *Sobre*, *Cuaderno*, *Mínima*, *Clásica*, *Suave*, *Biselada*, *Tarjeta* y *Personalizada*), usa **Base limpia de un color** para una estética nativa sin adornos, y ajusta pestaña y hoja. El contorno personalizado se expresa en comandos geométricos de ruta sobre un espacio de 256 × 256. Por ejemplo, `M10 80 H246 V204 Q246 226 224 226 H32 Q10 226 10 204 Z`. El efecto de recorte abre la forma del símbolo en el panel frontal.

Arrastra la pestaña en horizontal o el frente en vertical en el lienzo central. En Geometría por panel elige Frontal o Posterior. Puedes ajustar su inclinación, las cuatro esquinas por separado y el bisel. Un contorno personalizado se rige por su propia ruta. Usa Añadir forma para incorporar hasta ocho figuras repartidas entre ambos paneles. Elige la operación de recorte, unión, relieve o grabado y modifica posición, tamaño y giro. Si una forma trasera queda oculta, muévela hacia la pestaña o desactiva la hoja interior.

En **Capas**, el primer elemento de la lista se pinta encima. Elige uno y arrástralo sobre el lienzo. Puedes ocultar un elemento con el ojo o ajustar posición, giro, tamaño y opacidad. Para un monograma, oculta el símbolo y escribe hasta diez unidades de texto en la capa Texto. Confirma con Intro. La apariencia de los emojis depende de las fuentes locales. Importar una imagen oculta el símbolo para evitar solapamientos. **Carátula en el frente** recorta la imagen dentro del panel frontal manteniendo el acabado y el tintado automático de la pestaña; **Reemplazar carpeta** usa la imagen completa como icono.

En **Mis carpetas**, usa **Explorar árbol** para seleccionar o descartar subcarpetas de una rama visualmente (virtualizado para miles de carpetas), **Tema global** para actualizar el estilo de carpetas ya personalizadas en un único lote reversible (omitiendo automáticamente las modificadas fuera de Cromaleta), y **Auto-carátulas** para detectar automáticamente imágenes de portada (`cover`, `poster`, `folder`, etc.) o iconos de ejecutables por carpeta antes de confirmar el lote. Pulsa `Ctrl Q` (o ejecuta `Cromaleta.exe --quick <carpeta>`) para abrir **Quick Paint**, una paleta compacta de 1 clic con deshacer inmediato. Pulsa `Ctrl P` para abrir el **simulador de Windows 11 Explorer** en modo claro y oscuro.

En **Ajustes**, puedes elegir el modo de animaciones (**Sistema**, **Fluidas** o **Reducidas**), activar el acceso al Explorador y gestionar las **Actualizaciones integradas** (comprobación automática al abrir y cada 12 h desactivable, instalación verificada con SHA-256 y prueba de arranque en ranura separada, y botón para volver a la versión anterior).

Guarda una copia con Ctrl S. En Presets usa el menú de tres puntos para duplicar, exportar o quitar un diseño. El formato .cromapack es JSON e incorpora los gráficos importados como PNG. Importa hasta 256 diseños en una biblioteca de 32 MiB. No compartas arte que no tengas derecho a distribuir.

## Aplicar a varias carpetas

Añade directorios con Ctrl O o arrastrándolos a la ventana. Selecciona un diseño en Biblioteca, vuelve a Mis carpetas y fija el diseño a una fila con el pin. Elige un segundo diseño para las filas sin fijar. Las subcarpetas heredan el diseño de la raíz seleccionada más cercana. El límite de planificación recursiva es de 10 000 directorios.

La vista previa indica INI cuando existe configuración y señala ICO si ya hay una clave de icono. Comprueba los destinos antes de confirmar. Las omisiones se muestran junto a sus motivos. Escape interrumpe el trabajo entre carpetas. Los cambios completados aparecen en Historial. Para restaurar una carpeta personalizada varias veces, revierte primero el cambio más reciente.

El icono tiene ruta relativa. El historial de recuperación utiliza también ubicación e identidad del directorio. Tras un traslado, devuelve la carpeta a su ruta original para deshacer. Evita moverla durante una operación. Si el Explorador tarda en mostrar el resultado, actualiza la vista con F5. No es necesario reiniciarlo.

## Reglas

Selecciona las carpetas en Mis carpetas y activa recursión si corresponde. Elige un diseño y crea una regla. El primer acierto tiene prioridad y la ejecución siempre es manual.

|Criterio|Ejemplo|Interpretación|
|---|---|---|
|Nombre exacto|Projects|Ignora mayúsculas y minúsculas|
|Expresión regular|^Facturas-[0-9]{4}$|Motor sin retroceso y tiempo limitado a 100 ms|
|Ubicación|Ruta absoluta de la carpeta de proyectos|Incluye la propia carpeta y sus descendientes|
|Profundidad|1|Hijos directos de la raíz elegida|
|Extensión|jpg|Algún archivo del nivel actual con esa extensión|
|Categoría|git|Repositorio con directorio .git|

También se admiten `photos`, `docs`, `music`, `finance`, `code`, `other` y 14 detectores automáticos de stack de proyecto por marcadores de primer nivel (como `Cargo.toml`, `package.json`, `pyproject.toml`, `*.sln`, `Dockerfile`, `.obsidian`, etc.). La categoría se infiere por el nombre y las extensiones más frecuentes en los primeros 2000 archivos del nivel. Se excluyen marcadores sin conexión y enlaces. Las reglas conservan una instantánea del diseño elegido al crearlas.

## Atajos

|Atajo|Acción|
|---|---|
|Ctrl K|Comandos|
|Ctrl F|Buscar en Biblioteca|
|Ctrl O|Abrir carpetas|
|Ctrl I|Importar imagen|
|Ctrl S|Guardar preset|
|Ctrl Z, Ctrl Y|Deshacer y rehacer la edición|
|Ctrl P|Vista previa y simulador de Windows 11 Explorer|
|Ctrl Q|Abrir Quick Paint sobre la carpeta seleccionada|
|Ctrl Intro|Revisar el lote antes de aplicar|
|Escape|Cerrar diálogo o cancelar entre destinos|

## CLI

Ejecuta estos ejemplos desde el directorio portable extraído, en PowerShell 7. Los destinos se crean expresamente bajo la carpeta temporal.

```powershell
$demo = [IO.Directory]::CreateTempSubdirectory("Cromaleta-demo-").FullName
./cromactl.exe list
./cromactl.exe export camera (Join-Path $demo 'sample.ico')
./cromactl.exe plan $demo
./cromactl.exe apply camera $demo
./cromactl.exe apply camera $demo --yes
./cromactl.exe cover $demo --recursive --yes
./cromactl.exe history
```

El primer apply solo muestra la propuesta. Con --yes se modifica el destino y aparece el identificador de operación. Para deshacer, usa `./cromactl.exe undo GUID --yes` sustituyendo GUID por ese identificador. Se admite --recursive con plan o apply y más de una ruta absoluta. Si la planificación emite errores, la CLI no inicia el lote. El código de salida 0 indica éxito, 1 un error general y 2 incidencias de planificación, errores parciales o cancelación de la escritura.

Para probar sin biblioteca persistente, `./cromactl.exe verify` utiliza un directorio temporal exclusivo. Guarda allí el icono y las imágenes de antes, después y restauración. Los ajustes y diarios ordinarios se guardan bajo `%LOCALAPPDATA%\Cromaleta` (o en `./data` junto al ejecutable si existe un archivo vacío `portable.flag`). No borres ese directorio mientras necesites recuperar iconos anteriores.
