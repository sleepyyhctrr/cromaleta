# Guía de uso

## Idioma y búsqueda

Desde **Ajustes → Idioma** puedes elegir español, inglés o chino simplificado (**简体中文**) —y, en **1.4.0**, también alemán, francés, italiano, portugués de Brasil, polaco, turco, japonés, coreano, chino tradicional y ruso (**13 idiomas sin conexión**)—. Se respeta el idioma guardado. En una instalación nueva se elige el del sistema si está disponible. Busca **相机** en los símbolos o **计算器** en la Biblioteca sin cambiar la interfaz. Los nombres de tus presets se conservan.

![Biblioteca en chino simplificado](images/library-zh.png)

Desde **Biblioteca** o **Presets**, puedes pulsar **Packs comunitarios** para descargar diseños o proponer los tuyos. La [galería](https://sleepyyhctrr.github.io/cromaleta/packs/es/) comprueba el archivo en el navegador y abre un borrador de GitHub que tú revisas y envías.

## Diseñar

La biblioteca filtra por nombre en cualquiera de los tres idiomas, identificador de símbolo, colección, modelo táctil, material y valor hexadecimal. Reúne **94 diseños curados con siluetas distintas**: todos usan un modelo físico y ocultan el símbolo plano por defecto, sin duplicados de silueta ni variantes de color repetidas. En el editor están disponibles **109 formas** —**10 siluetas base** y **75 modelos físicos** (**37 objetos táctiles**, **30 táctiles clásicos** y **8 artesanales**)—, **13 materiales** (Lisa, Grano, Rayas, Puntos, Malla, Magma volcánico, Hielo ártico, Nebulosa estelar, Madera, Cuero, Metal cepillado, Fibra de carbono y Aurora boreal) y **más de 4.200 símbolos** (55 propios y el resto de Tabler, con licencia MIT) y **todos los emojis de Windows a color**, que se pegan como stickers recortados, además de la pestaña **Mis iconos** para reutilizar imágenes importadas sin depender del archivo original. Pasa el puntero por una miniatura para marcarla con el corazón. El botón de lápiz abre el estudio. La flecha diagonal compara el resultado con el icono que devuelve Windows para la primera carpeta elegida.

Al filtrar con el buscador, las fichas coincidentes se recolocan desde arriba a la izquierda y las miniaturas pendientes se cargan cuando vuelven a ser visibles. La búsqueda y la selección son más fluidas: ocho cambios de búsqueda con la cola de WPF procesada entre teclas bajaron de 53,1 a 8,7 ms en la comparativa local; la ráfaga sintética de filtrado alcanzó 111,1×, pero no representa la velocidad de toda la aplicación. Consulta [rendimiento y límites](PERFORMANCE.md) para las cifras, la metodología y sus límites.

En **Superficie**, abre una muestra de color o pulsa **Rueda y paletas** para usar la rueda cromática interactiva (arrastrable o con flechas de teclado), HEX, RGB y HSL, generar paletas automáticas por armonía (*Monocromática, Análoga, Complementaria, Triádica, Tetrádica*, de 2 a 12 tonos), editar muestras individualmente, guardar paletas propias y repartirlas entre varias carpetas. Activa el punto intermedio para crear una transición de tres colores. La paleta extraída de una imagen utiliza sus tonos predominantes con opacidad suficiente. Los acabados y los 13 materiales clásicos afectan al frente. Para un color sin reflejos selecciona Mate. En la versión **1.4.0 (en desarrollo)**, después de los controles de siempre aparece **Material con luz**, con **9 materias iluminadas** (*Satén, Cristal, Acero, Cuero, Magma, Cera, Madera, Porcelana* y *Papel*) para las 85 formas y luz en directo en el estudio; los diseños 1.x sin materia elegida y los stickers se pintan igual que en la 1.3.

En **Silueta**, elige entre **10 siluetas base** (incluyendo **Windows 11**, *Archivador*, *Sobre*, *Cuaderno*, *Mínima*, *Clásica*, *Suave*, *Biselada*, *Tarjeta* y *Personalizada*) o cualquiera de los **75 modelos físicos** (**37 objetos táctiles**, **30 táctiles clásicos** y **8 artesanales**). Usa **Base limpia de un color** para una estética nativa sin adornos, y ajusta pestaña y hoja. El contorno personalizado se expresa en comandos geométricos de ruta sobre un espacio de 256 × 256. Por ejemplo, `M10 80 H246 V204 Q246 226 224 226 H32 Q10 226 10 204 Z`. El efecto de recorte abre la forma del símbolo en el panel frontal.

Arrastra la pestaña en horizontal o el frente en vertical en el lienzo central. En Geometría por panel elige Frontal o Posterior. Puedes ajustar su inclinación, las cuatro esquinas por separado y el bisel. Un contorno personalizado se rige por su propia ruta. Usa Añadir forma para incorporar hasta ocho figuras repartidas entre ambos paneles. Elige la operación de recorte, unión, relieve o grabado y modifica posición, tamaño y giro. Si una forma trasera queda oculta, muévela hacia la pestaña o desactiva la hoja interior.

En **Capas**, el primer elemento de la lista se pinta encima. Elige uno y arrástralo sobre el lienzo. Puedes ocultar un elemento con el ojo o ajustar posición, giro, tamaño y opacidad. Para un monograma, oculta el símbolo y escribe hasta diez unidades de texto en la capa Texto. Confirma con Intro. La apariencia de los emojis depende de las fuentes locales. Importar una imagen oculta el símbolo para evitar solapamientos. **Carátula en el frente** recorta la imagen dentro del panel frontal manteniendo el acabado y el tintado automático de la pestaña; **Reemplazar carpeta** usa la imagen completa como icono.

En **Mis carpetas**, usa **Explorar árbol** para seleccionar o descartar subcarpetas de una rama visualmente (virtualizado para miles de carpetas), **Tema global** para actualizar el estilo de carpetas ya personalizadas en un único lote reversible (omitiendo automáticamente las modificadas fuera de Cromaleta), y **Auto-carátulas** para detectar automáticamente imágenes de portada (`cover`, `poster`, `folder`, etc.) o iconos de ejecutables por carpeta antes de confirmar el lote. Pulsa `Ctrl Q` (o ejecuta `Cromaleta.exe --quick <carpeta>`) para abrir **Quick Paint**, una paleta compacta de 1 clic con deshacer inmediato. Pulsa `Ctrl P` para abrir el **simulador del Explorador de Windows** en modo claro y oscuro.

En **Ajustes**, puedes elegir el modo de animaciones (**Sistema**, **Fluidas** o **Reducidas**), activar el acceso al Explorador y gestionar las **Actualizaciones integradas** en las ediciones instalada y portable (comprobación automática al abrir y cada 12 h desactivable, instalación verificada con SHA-256 y prueba de arranque en ranura separada, y botón para volver a la versión anterior). La edición de Microsoft Store está firmada por Microsoft, se actualiza desde la Store y muestra un aviso: Windows no permite registrar el menú contextual clásico en el paquete MSIX, así que crea carpetas con diseño desde **Mis carpetas** o con `Ctrl+N`. En **Ayuda y comentarios**, los botones abren GitHub con un borrador revisable que solo incluye versión, canal y compilación de Windows, o la ficha de valoración de la Store si usas la edición empaquetada; Cromaleta no envía datos hasta que tú publicas el texto.

Con el acceso al Explorador activado, el clic derecho sobre una carpeta muestra el submenú **Cromaleta** (en Windows 11, bajo «Mostrar más opciones»): hasta ocho favoritos y presets que se aplican sin abrir la aplicación, con historial y deshacer, **Volver al icono de Windows**, **Abrir en Cromaleta** y **Quick Paint**; si la carpeta tiene un icono ajeno, ajustes de Internet o cambios de otro programa, no se toca y un aviso ofrece abrirla en la aplicación.

Guarda una copia con Ctrl S. En Presets usa el menú de tres puntos para duplicar, exportar o quitar un diseño. El formato .cromapack es JSON e incorpora los gráficos importados como PNG. Importa hasta 256 diseños en una biblioteca de 128 MiB. Explora la [galería pública de packs](https://sleepyyhctrr.github.io/cromaleta/packs/) ([español](https://sleepyyhctrr.github.io/cromaleta/packs/es/)). No compartas arte que no tengas derecho a distribuir.

## Novedades de 1.4.0 · The Material Update

Cromaleta sigue centrada exclusivamente en carpetas y mantiene Atelier como interfaz:

- **Foto (en el Estudio):** arrastra, pega o elige una imagen. Puede **llenar** el frente, **asomar** por encima de la carpeta o convertirse en un **sticker**, dentro del límite de ocho. Si el fondo es liso, se quita solo; si no, la foto va entera, con borde. Todo se hace en tu equipo.
- **Mis carpetas y revisión antes → después:** estantería virtualizada con selección tipo Explorador (clic, `Ctrl`, `Shift`, `Ctrl+A`, `Supr`, flechas, espacio y marco de arrastre), diseños fijados por carpeta, subtítulo de carpeta padre cuando hay nombres repetidos y vista previa antes → después al pasar el ratón, al revisar cambios, en el resultado y al volver al icono de Windows. Las funciones menos frecuentes (**Explorar árbol**, **Repartir colores**, **Auto-carátulas**, **Comparar**, **Reglas**, **Cambiar tema global**, **Vaciar**) quedan en el menú `…` o en el clic derecho.
- **Emojis:** en **Más símbolos**, abre **Emojis** o pega cualquiera en el buscador.
- **Vestir todo (en Mis carpetas):** elige una carpeta y Cromaleta propone un diseño para cada una de las que contiene, según su nombre. Las que no reconoce y las de nombre delicado se quedan sin dibujo. Puedes cambiar de estilo todo el conjunto, corregir una carpeta suelta y quitarlo todo de una vez. No toca las carpetas personalizadas con otro programa ni las que tienen ajustes descargados de Internet.
- **Máquina del tiempo (desde Historial):** recorre en una línea temporal todos los lotes de carpetas aplicados. Permite mirar cualquier momento sin escribir nada, volver a un lote anterior o usar **Dejarlo todo como antes** para devolver todas las carpetas a su estado original, siempre con confirmación previa y respetando las carpetas cambiadas por otros programas.
- **Ideas:** reúne tres formas locales y sin conexión de crear un diseño de carpeta — **Frase** (describe tu carpeta en español, inglés o chino simplificado y ajusta cada parte entendida), **Familia** (elige las crías que te gusten para guiar generaciones nuevas y lleva el resultado al Estudio) y **Anillos** (dibuja anillos de crecimiento a partir de las fechas de modificación de los archivos de una carpeta, solo bajo petición y sin sustituir una imagen existente ni tocar iconos que no se sepan rehacer).

## Aplicar a varias carpetas

Añade directorios con Ctrl O o arrastrándolos a la ventana. Selecciona un diseño en Biblioteca, vuelve a Mis carpetas y fija el diseño a una fila con el pin. Elige un segundo diseño para las filas sin fijar. Las subcarpetas heredan el diseño de la raíz seleccionada más cercana. El límite de planificación recursiva es de 10 000 directorios.

La vista previa indica INI cuando existe configuración y señala ICO si ya hay una clave de icono. Comprueba los destinos antes de confirmar. Las omisiones se muestran junto a sus motivos. Escape interrumpe el trabajo entre carpetas. Los cambios completados aparecen en Historial. Para restaurar una carpeta personalizada varias veces, revierte primero el cambio más reciente.

El icono tiene ruta relativa. El historial de recuperación utiliza también ubicación e identidad del directorio. Al aplicar y al deshacer, Cromaleta libera el diario y los handles de la carpeta antes de enviar notificaciones síncronas al Explorador (`SHCNE_UPDATEDIR` y `SHCNE_UPDATEITEM` sobre la carpeta, y `SHCNE_UPDATEDIR` sobre el padre), por lo que el icono se refleja sin reaplicar ni reiniciar Explorer; si una ventana concreta sigue mostrando el icono anterior, actualízala con F5.

Si renombras o mueves una carpeta dentro de la misma unidad, Historial la encuentra y puedes deshacer allí donde esté. Si se eliminó o su unidad no está conectada, verás **«Carpeta no encontrada»** y Cromaleta no tocará ninguna otra. **Volver al original** deshace de una vez todos los cambios de una carpeta. La fecha de la carpeta se conserva.

Para quitar un icono sin historial, por ejemplo en una carpeta copiada o personalizada por otro programa, márcala en **Mis carpetas** y pulsa **Volver al icono de Windows**. También se puede deshacer.

**[WEB]** en la revisión indica que los ajustes de la carpeta se descargaron de Internet. Windows los ignora desde junio de 2026. Al confirmar, Cromaleta los sustituye por un archivo limpio con el icono; al deshacer, vuelven los originales.

**Incluir subcarpetas** omite las carpetas ocultas, las que empiezan por punto y las generadas por herramientas, como `node_modules`. Puedes añadir cualquiera de ellas a mano.

En **Ajustes → Datos y copias locales**, **Restaurar copia** añade el historial y los elementos de la biblioteca que falten. No sustituye los que ya tienes.

En repositorios Git locales, Cromaleta intenta añadir `desktop.ini` y `cm-*.ico` a `.git/info/exclude` de forma idempotente y conservando el contenido existente (también en worktrees enlazados). No modifica `.gitignore` ni ejecuta Git, para que los archivos del icono no ensucien `git status`.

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
|Ctrl N|Nueva carpeta con diseño|
|Ctrl B|Modo compacto (Studio Floating)|
|Ctrl O|Abrir carpetas|
|Ctrl I|Importar imagen|
|Ctrl S|Guardar preset|
|Ctrl Z, Ctrl Y|Deshacer y rehacer la edición|
|Supr|Quitar el sticker seleccionado en el estudio|
|Ctrl D|Duplicar el sticker seleccionado (también con clic derecho en el lienzo)|
|Ctrl P|Vista previa y simulador del Explorador|
|Ctrl Q|Abrir Quick Paint sobre la carpeta seleccionada|
|Ctrl Intro|Revisar el lote antes de aplicar|
|Escape|Cerrar diálogo o cancelar entre destinos|

## Windows 10 y Windows 11

Cromaleta apunta a Windows 10 x64 (1809 o posterior) y Windows 11 x64. En Windows 11 usa esquinas redondeadas nativas DWM, barra de título oscura y las fuentes Segoe UI Variable y Segoe Fluent Icons; en Windows 10 mantiene el marco estándar, la barra de título oscura compatible (atributo 19 en 1809/1903 y 20 desde 2004), Segoe UI y Segoe MDL2 Assets, y adapta el texto del menú contextual a Windows 10 o a *«Mostrar más opciones»* de Windows 11. La validación funcional y las pruebas de política de presentación para 1809 y 22H2 se ejecutaron en Windows 11; la prueba física en un equipo Windows 10 sigue pendiente (ver [QA.md](QA.md)).

## CLI

Ejecuta estos ejemplos desde el directorio portable extraído, en PowerShell 7. Los destinos se crean expresamente bajo la carpeta temporal.

```powershell
$demo = [IO.Directory]::CreateTempSubdirectory("Cromaleta-demo-").FullName
./cromactl.exe list
./cromactl.exe export camera (Join-Path $demo 'sample.ico')
./cromactl.exe plan $demo
./cromactl.exe apply camera $demo
./cromactl.exe apply camera $demo --yes
./cromactl.exe apply camera+leather $demo --yes
./cromactl.exe cover $demo --recursive --yes
./cromactl.exe history
```

En `apply` y `export` puedes añadir `+<materia>` al identificador del diseño (por ejemplo, `camera+leather` o `camera+glass`) con cualquiera de las nueve materias: `satin`, `glass`, `steel`, `leather`, `magma`, `wax`, `wood`, `porcelain` o `paper`.

`--json` devuelve un único documento en `list`, `symbols`, `history`, `plan`, `apply` y `cover`. `--dry-run` muestra la propuesta sin escribir. Las carpetas marcadas `WEB` tienen ajustes de Internet que Windows ignora: añade `--replace-untrusted` para sustituirlos. Una opción desconocida termina con código 1.

El primer apply solo muestra la propuesta. Con --yes se modifica el destino y aparece el identificador de operación. Para deshacer, usa `./cromactl.exe undo GUID --yes` sustituyendo GUID por ese identificador. Se admite --recursive con plan o apply y más de una ruta absoluta. Si la planificación emite errores, la CLI no inicia el lote. `undo` sigue a las carpetas renombradas o movidas en la misma unidad y rechaza las sustituidas sin tocar otra carpeta y explica el motivo. El código de salida 0 indica éxito, 1 un error general y 2 incidencias de planificación, errores parciales o cancelación de la escritura.

Para probar sin biblioteca persistente, `./cromactl.exe verify` utiliza un directorio temporal exclusivo. Guarda allí el icono y las imágenes de antes, después y restauración. El argumento `--new "%V"` de `Cromaleta.exe` abre el diálogo de nueva carpeta con diseño en el fondo indicado, y `--quick <carpeta>` abre Quick Paint.

### Dónde está mi historial

El ZIP usa `%LOCALAPPDATA%\Cromaleta` por defecto. La edición de Microsoft Store guarda su historial en `%USERPROFILE%\.cromaleta` para que sobreviva a una desinstalación. Si prefieres llevar tus ajustes e historial en USB con el ZIP portable, crea un archivo vacío `portable.flag` junto a `Cromaleta.exe` **antes del primer uso** de la aplicación o de la CLI. Comprueba que Windows no haya añadido la extensión `.txt`. Con el marcador se usa la carpeta `data` del directorio extraído. Dentro de esa carpeta raíz viven `history\` e `icons\` con los registros e iconos necesarios para Historial y la Máquina del tiempo.

Si el historial parece vacío tras cambiar de modo, cierra la aplicación y vuelve al modo que utilizaste para aplicar los iconos. Después abre Historial. Añadir o quitar el marcador no copia ni fusiona los datos. Conserva ambos directorios mientras necesites recuperar iconos anteriores.
