# Beyond Windows · diseño

Objetivo: la misma aplicación en Windows, Linux y macOS. Windows es la referencia y no cambia de tecnología.

## Una sola fuente

|Pieza|Windows|Linux y macOS|
|---|---|---|
|`src/Studio.Core`, `src/Studio.Updates`|`net10.0`, código Win32 existente|`net10.0`, código en `src/Studio.Core/Unix`|
|`src/Studio.Art`|WPF|Los mismos `.cs`, compilados por `beyond/Art` contra `beyond/Compat`|
|`src/Studio.App`|WPF|Los mismos `.cs`, compilados por `beyond/App` contra `beyond/Compat` y Avalonia|
|`src/Studio.Cli`|WPF|Los mismos `.cs`, compilados por `beyond/Cli`|

`beyond/Compat` ofrece los espacios de nombres `System.Windows.*` que usa Cromaleta. La parte gráfica (`Media`) dibuja con SkiaSharp, sin hilo de interfaz ni pantalla, para que la CLI funcione en un servidor. La parte de ventanas adapta Avalonia. Los proyectos de Windows y sus archivos de bloqueo no se tocan.

La paridad se mide: `beyond/Parity` compara los iconos de WPF con los de Skia píxel a píxel en Windows.

## Motor de carpetas en Unix

Mismo contrato público que `Engine` (Plan, PlanManaged, Apply, Reset, Undo, UndoAll, Current, Changes, Locate, Inspect, CreateStyledFolder). Mismas garantías: diario antes de escribir, comparar antes de sustituir, conflicto si algo cambió, restauración exacta.

- **Ranuras.** Un cambio es una lista ordenada de ranuras `(tipo, nombre, antes, después)`. Aplicar escribe en orden; deshacer, en orden inverso, y solo si el contenido actual es `después` (o `antes` si la operación quedó a medias).
- **Linux.** `.cm-<id>.png` (256 px), `.directory` con `Icon=./.cm-<id>.png` para KDE y, si GVfs responde, `metadata::custom-icon` con el nombre relativo para Nautilus, Nemo y Caja. Los tres resuelven rutas relativas a la carpeta (`get_custom_icon_metadata_uri` en su código). Thunar estable no lee metadatos de icono: usa el generador de miniaturas de `beyond/FileManagers`. También recibe `metadata::thunar-custom-icon-name`, que lee su rama de desarrollo.
- **macOS.** Archivo `Icon\r` con recurso `icns` −16455 en `com.apple.ResourceFork` y marca invisible, más el bit `kHasCustomIcon` (0x0400) en `com.apple.FinderInfo` de la carpeta. Se conservan los demás bytes de FinderInfo.
- **Identidad.** Inodo y fecha de nacimiento (`u1-…`). `st_dev` no se usa porque cambia entre montajes. FAT, exFAT y NTFS por FUSE no tienen inodos estables: identidad por ruta (`p1-…`), respaldada por la comparación de contenido.
- **Rutas.** Se canonizan los antecesores y la carpeta final se abre con `O_NOFOLLOW`; toda operación se hace relativa al descriptor de la carpeta. La carpeta elegida no puede ser un enlace.
- **Sesión.** Los metadatos solo existen dentro de una sesión de escritorio. Deshacer desde fuera se detiene antes de escribir. Si un `mv` de terminal los perdió, no cuenta como conflicto.

- **Refresco.** Al terminar se fijan las dos fechas de la carpeta, la de acceso con su mismo valor. Si solo cambia la de modificación, inotify anuncia contenido nuevo y Nautilus, Nemo y Caja esperan dos segundos. En Linux se avanza al menos un segundo, porque Dolphin compara segundos enteros. Deshacer restituye la fecha original si la carpeta no cambió entretanto.

## Dentro de los gestores de archivos

`beyond/FileManagers/cromaleta-extension.c` se compila cuatro veces: Nautilus, Nemo, Caja y Thunar.

- **Menú.** Cromaleta, Quick Paint y Nueva carpeta. Apagado hasta que se añade en Ajustes, como en Windows.
- **Iconos que viajan.** Los metadatos van por ruta y un `mv`, una copia o un USB los pierden. Al mostrar una carpeta cuyo `.directory` nombra un icono de Cromaleta, la extensión los vuelve a escribir. Respeta el icono que el usuario haya quitado y no cambia fechas. No hay procesos en segundo plano.
- **AppImage.** No instala la extensión ni el generador de miniaturas de Thunar. Para ver los iconos en Thunar 4.20, instala el RPM o el DEB. La aplicación repara los metadatos de las carpetas movidas al abrirse.

## Interfaz al píxel

- **Texto.** `Compat/Ui/PixelText.cs` coloca cada letra con las reglas del modo Display de WPF: avances y altura de línea en píxeles enteros. `widths.json`, `hinted.txt` y `pairs.txt` guardan medidas, no contornos.
- **Peso.** Windows y Skia mezclan los bordes de forma distinta. Cromaleta Sans tiene dos grados, para temas claros y oscuros, que igualan la tinta.
- **Disposición.** `Compat/Ui/Layout.cs` repite el orden de redondeo de WPF en paneles y controles.

## Interfaz 1.4.2

Avalonia compila las páginas de `src/Studio.App`, incluidas Mis carpetas, Foto, Ideas (Frase, Familia y Anillos), Vestir todo y Máquina del tiempo. Comparte las herramientas del estudio, LiveLight, los presets, el catálogo de formas y los 13 idiomas. `App.axaml` adapta las plantillas de WPF al sistema de temas de Avalonia.

- Mis carpetas conserva el reciclado de fichas y la selección por teclado y ratón. Los proveedores de automatización de Avalonia exponen las fichas visibles, su posición y la selección múltiple.
- Las miniaturas de revisión y resultado leen el icono de carpeta local o muestran el icono estándar del port. Vestir todo ordena por nombre con comparación numérica de .NET en Unix y con el comparador del Explorador en Windows.
- Foto admite imágenes desde archivos y usa el portapapeles de Avalonia para imágenes y rutas locales. La lectura HEIC depende de los códecs disponibles en la plataforma.
- La Máquina del tiempo guarda los iconos en el diario incluso después de deshacer, para poder volver más tarde al mismo diseño.

## Límites conocidos

- Linux y macOS ofrecen las acciones del gestor de archivos para abrir Cromaleta, Quick Paint y crear una carpeta. El submenú de favoritos y presets de Explorer y sus argumentos de aplicación y restauración pertenecen a la integración de Windows.
- El selector de exportación en Unix identifica el formato por la extensión que devuelve el diálogo. Los pictogramas de la interfaz usan los equivalentes disponibles en la fuente Fluent del port. Para mostrar chino, japonés y coreano hacen falta fuentes del sistema con esos caracteres.
- El selector de carpetas de Linux parte del directorio personal cuando no se pide otra ubicación.
- La AppImage no añade la extensión: tras un `mv`, el icono vuelve al abrir Cromaleta. En KDE no se pierde.
- Un cambio hecho en Windows se deshace en Windows, y al revés.
- Wayland no comunica la posición del puntero. Quick Paint la averigua con una ventana transparente momentánea y, si no llega en 250 ms, se abre en el centro. Sin probar en un Wayland real.
- macOS: firma ad hoc, sin certificado de desarrollador ni notarización. El primer arranque exige autorizar la aplicación en Ajustes del sistema → Privacidad y seguridad.

## Comprobar

|Qué|Cómo|
|---|---|
|Iconos, WPF frente a Skia (Windows)|`beyond/Parity`: `parity-wpf dump a.bin`, `parity-skia dump b.bin`, `parity-skia compare a.bin b.bin`|
|Pantallas, WPF frente a Avalonia|`dotnet run --project beyond/Shots/Wpf -c Release -- <salida> <tema> <idioma>` en Windows y el mismo comando con `beyond/Shots/Skia` en Fedora. Usa `atelier` o `light` y `Spanish` o `English`.|
|Motor, menús, actualización y ventana|`dotnet test --project beyond/Tests -c Release` en Linux o macOS|
|Paquetes|`beyond/Packaging/build-linux.sh x64`, `test-linux.sh x64`, `build-macos.sh arm64`|

`App.axaml` repite las plantillas de `App.xaml`: hay que cambiar las dos a la vez.

### Verificación local

- Fedora 45 con .NET 10.0.405. Release compiló con cero errores. `--page-test` terminó bajo Xvfb y `beyond/CoreTests` pasó 13 pruebas. `beyond/Tests` pasó 56, con una omisión por falta de GVfs.
- Windows 11 con .NET 10.0.405. `Cromaleta.slnx` compiló en Release con `-warnaserror` y `Studio.Tests` pasó 679 pruebas.
- Capturas de Avalonia y WPF en Atelier oscuro y claro, en castellano e inglés. El recorrido añade seis carpetas temporales, muestra la revisión y el resultado, y comprueba que la Máquina del tiempo restituye su contenido. Las pruebas de Avalonia abren las páginas con tres disposiciones y 13 idiomas y verifican la virtualización, la selección y LiveLight.
- En un escritorio Linux real quedan por comprobar los metadatos de GVfs, el lector de pantalla, el portapapeles nativo y la integración con gestores de archivos. Fedora bajo WSL carece de fuentes CJK y sus rótulos aparecen en blanco. Las pruebas de apertura comprueban los idiomas de la interfaz. Las capturas se revisaron en castellano e inglés.
