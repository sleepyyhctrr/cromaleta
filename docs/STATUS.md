# Estado · 2026-12-29

## 1.5.1 · 29-12-2026

Correcciones pequeñas. **Windows:** al devolver el icono estándar, la miniatura con el contenido de la carpeta vuelve al momento (#25), y un registro antiguo se lee con la página de códigos con la que se guardó. **Linux:** Dolphin enseña el icono y su deshacer en una ventana ya abierta, y el selector arranca en la carpeta personal.

## 1.5.0 · 29-12-2026

Cromaleta llega a Linux x64 como beta, con el mismo código del estudio dibujado por Avalonia y Skia. En Windows corrige la vuelta atrás. Resultados en [QA](QA.md).

- **Windows.** Deshacer comprueba el icono anterior antes de volver a usarlo y conserva un archivo ajeno que tenga su nombre. La Máquina del tiempo admite iconos de siete tamaños de versiones antiguas. Las rutas UNC largas se abren bien y el historial se lee con la página de códigos con la que se guardó. Con un `desktop.ini` de solo lectura, deshacer avisa antes de tocar nada.
- **Linux.** Motor propio con diario, Mis carpetas, Vestir todo, Foto, Ideas y Máquina del tiempo. Conserva permisos y atributos de los archivos que sustituye, o rehúsa. [Diseño y límites](BEYOND_WINDOWS.md).
- **Linux · comprobación posterior.** El RPM publicado se probó aplicando y deshaciendo desde Atelier en Nautilus, Dolphin, Nemo, Caja y Thunar en Fedora 45 con Xvfb y D-Bus por sesión. Dolphin 26.12 necesitaba recargar la vista. La corrección local cambia el segundo de modificación y se comprobó en la misma vista abierta. El selector arranca en el directorio personal. Thunar mostró el icono con el RPM y su generador de miniaturas. La AppImage sola dejó el icono estándar.
- **macOS.** El código compila, pero no se publica: nadie lo ha visto funcionar en un equipo.
- **NativeAOT.** Aplazado: la CLI de Windows usa WPF (`NETSDK1168`) y el JSON por reflexión da avisos. Se mantiene ReadyToRun.
- **Pendiente.** Windows 10 físico, varias pantallas con distinta escala, lector de pantalla, FAT/exFAT, escritorios Linux completos y Wayland nativo, y el MSIX en Partner Center.

## 1.4.2 · Correcciones pequeñas

Fuente propia para chino y coreano (#20), `Supr`, `Ctrl D` y clic derecho en los stickers, emojis que se pueden mover desde Capas, varios stickers en Obsidian y Orbit, carpeta nueva en la raíz de un disco y aviso en Ideas cuando una carpeta no se puede leer. El MSIX lleva los iconos `altform-unplated` y su `resources.pri` (posible causa del recuadro de la #4, sin confirmar en un equipo con la edición de la Store).

## 1.4.1 · Corrección de los paquetes de la 1.4.0

A los paquetes de la 1.4.0 les faltaba `System.Windows.Controls.Ribbon.dll`: `Directory.Build.targets` la dejaba fuera, pero WPF la abre al leer la plantilla de cualquier deslizador o barra de desplazamiento. Ajustes y Mis carpetas fallaban y la ventana quedaba en negro (#18). Las pruebas no lo veían porque usan la compilación normal, y la del paquete solo abría la primera ventana. Ahora `Cromaleta.exe --page-test` abre todas las páginas y herramientas desde el instalador, el ZIP y el MSIX.

## 1.4.0 · The Material Update

Por decisión del propietario (24-12-2026), Cromaleta es solo de carpetas: se retiraron Punteros, Mundos y todo lo que cambiaba ajustes de Windows (conservado en la rama local `genesis-con-mundos`). Atelier se mantiene como interfaz. Detalle en [decisiones](DECISIONS.md) y comprobaciones en [QA](QA.md).

Hecho y verificado en local (**655 pruebas** en `Studio.Tests`, compilación Release con `-warnaserror` sin avisos, **17 recorridos** de `Studio.QA` en `scripts/Verify.ps1`, instalador y ZIP portable probados con `Test-Package.ps1`):

- **13 idiomas sin conexión (`Tongues.cs`, `Languages/*.txt`):** español, inglés y chino simplificado más alemán, francés, italiano, portugués de Brasil, polaco, turco, japonés, coreano, chino tradicional y ruso (1.465 textos sincronizados con `tools/languages/texts.txt`).
- **Mis carpetas y revisión antes → después (`Folders.cs`, `FolderShelf.cs`, `FolderPictures.cs`, `FolderReview.cs`):** estantería virtualizada con selección tipo Explorador, marca neutra `Field`, fijar/soltar diseño por carpeta, subtítulo de carpeta padre en nombres duplicados, ayuda emergente antes → después, y revisión/resultado/restauración con miniaturas y glifos diferenciados (`⚠`, `🌐`, candado y Git).
- **Materias iluminadas (`Studio.Lumen`, `Relief.cs`):** 9 materias en las 109 formas, luz en directo (`LiveLight.cs`) y CLI (`<id>+<materia>`). Los diseños 1.x sin materia y los stickers se dibujan igual que en la 1.3.0.
- **Foto (`PhotoTool.cs`, `Photo*.cs`):** llenar el frente, asomar o sticker. Recorte local propio sin telemetría ni conexión, lectura HEIC y vista previa a tamaño real de Explorador (32 y 16 px).
- **Vestir todo (`Wardrobe.cs`, `WardrobePage.cs`, `Outfit.cs`):** propuesta por nombre en seis estilos, cambio suelto y vuelta atrás conjunta. Prefiere dejar una carpeta sin dibujo antes que equivocarse.
- **Máquina del tiempo de carpetas (`TimeMachine.cs`, `TimePage.cs`):** sustituye a Historial; línea de momentos de carpetas, volver con confirmación previa y botón **Dejarlo todo como antes…** respetando cambios externos.
- **Ideas (`ImagePage.cs`, `RingPage.cs`):** tres formas locales y sin conexión — **Frase** (`Phrase`), **Familia** (`Breeding`) y **Anillos** (`FolderStory`, `Rings`).
- **Compatibilidad:** las bibliotecas guardadas con las preferencias retiradas (`Pointers`, `PointerGuests`, `Worlds`) se abren sin error ni pérdida del resto.

Tras las comprobaciones anteriores:

- **Tope de la biblioteca (issue #16):** 128 MiB (`Journal.LibraryLimit`) con mensaje propio al abrir y al guardar. Medido con 256 presets de 352 KiB por PNG: 118 MiB, unos 0,45-0,48 s por guardado y 1-1,2 s al abrir. Sin probar en la interfaz real; con esa biblioteca, cada guardado bloquea la ventana mientras dura.

Pendiente:

- `Trailer.cs` y `LaunchTrailerCapture.cs` aún buscan botones del Historial retirado; para capturas, `--trailer-stills`.
- Comprobaciones en entorno real (a cargo del propietario): Windows 10 físico, lector de pantalla, contraste alto real en Windows, varias pantallas con escalas distintas, unidades FAT/exFAT, menú contextual en el Explorador real e instalación/desinstalación desde Microsoft Store.

## 1.3.0 · The Trust Update

Corrige los fallos de la auditoría del 21-12-2026. Detalle en el [registro de cambios](../CHANGELOG.md), motivos en [decisiones](DECISIONS.md) y comprobaciones en [QA](QA.md).

Pendiente del propietario:

- **Firma de actualizaciones.** El código la exige en cuanto se incluya la clave pública en `ReleaseSigning.cs`. Hasta entonces, la autenticidad sigue dependiendo de GitHub. Pasos en [distribución](RELEASE.md).
- **Microsoft Store.** Enviar el MSIX 1.3.0.0 desde Partner Center.

Sin comprobar en equipos reales: Windows 10, lector de pantalla, contraste alto activado en Windows, unidades FAT y exFAT, varias pantallas con escalas distintas e instalación y desinstalación desde Microsoft Store.

## 1.2.0 · The Design Update

Atelier abre Inicio en perfiles nuevos. Al actualizar, la elección de diseño conserva idioma, tema, favoritos, presets y reglas. Las dos opciones del diálogo y el aplazamiento están probados. Para volver a la interfaz anterior basta elegir Clásico en Ajustes. Guardar un diseño nuevo con un editor antiguo puede eliminar stickers adicionales.

Compilación Release y 208 pruebas correctas. La QA local comprobó el instalador, el ZIP, el MSIX desempaquetado y el salto desde la 1.1.1 con reversión. La web pública EN/ES/ZH, las salas de prensa EN/ES, las guías, `llms.txt`, el kit de prensa 1.2.0 y la Discussion #11 se publicaron el 21-12-2026. El envío 4 de Microsoft Store entró en certificación el 21 de diciembre con el paquete 1.2.0.0; la certificación y la publicación efectiva son pasos separados. [Versión en GitHub](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.2.0) y [verificación](QA.md). El CI de etiquetas `v*` ejecuta empaquetado, `Test-Package`, `Test-Update` y MSIX; la etiqueta `v1.2.0` ya publicada no se reejecutó, pero las ejecuciones manuales sobre `main` del 21-12-2026 verificaron paquetes, actualización y MSIX (runs 50845252539 y 50844448964), y `main` queda protegida con el check `verify`. Siguen pendientes Windows 10 físico, DPI mixto y validación táctil en equipo real.

## Atelier e Inicio · copias locales 01 y 02

La copia 02 abre **Inicio** en AMOLED con acento rojo. Muestra el diseño actual, permite crear o escoger carpetas y da acceso a la biblioteca mediante una selección de modelos. Las pestañas para diseños de esta sesión, presets y favoritos solo aparecen cuando hay contenido. El interruptor de inicio se guarda por perfil. Los perfiles anteriores siguen abriendo Biblioteca. Las muestras recientes viven en memoria y se descartan al cerrar. Para conservar un diseño hay que guardarlo como preset.

- **01** mantiene el lienzo y la cuadrícula al alternar las siete herramientas. Incorpora seis modelos destacados, acceso a las 85 siluetas, conservación opcional de colores, eje del degradado lineal, materiales y tamaños. La galería y el modo Enfoque siguen disponibles.
- **02** añade Inicio, selección en el lienzo, hasta ocho stickers en el grupo del símbolo, color por sticker, orden, bloqueo de posición y simulación del Explorador en cuatro vistas. Los diseños viejos se leen sin migración. Un editor anterior puede descartar las capas adicionales si vuelve a guardar un diseño nuevo. Mantener los perfiles separados.
- Cada copia x64 lleva su runtime, licencias y directorio `data`. Conservarlo junto al ejecutable para poder deshacer. No se ha actualizado la aplicación instalada ni publicado una versión. El arranque del banco de pruebas se ha aislado tras detectar un segundo arranque de WPF. Consultar [verificación y límites](QA.md).


## Estudio reversible · 20-12-2026

- Prototipo funcional WPF en la rama local de diseño. Se conservan el motor de Windows, la cuadrícula de 14 unidades, las bibliotecas anteriores y sus preferencias. No se ha publicado ni instalado una actualización.
- En **Ajustes → Interfaz y espacio de trabajo**, Clásico recupera la distribución original. Atelier usa el lienzo central con herramientas debajo, Obsidian amplía la galería y coloca las herramientas a la izquierda, Orbit compacta la galería y los paneles. Los tres comparten el mismo diseño activo y los mismos pasos de deshacer.
- Doble clic abre el estudio. Espacio amplía una ficha, las flechas recorren el filtro y Esc cierra sin seleccionar. F activa el enfoque en el estudio. En Sticker se puede elegir un símbolo, moverlo, girarlo y escalarlo. El dock se puede ocultar sin perder herramientas. Ctrl+B pliega la barra lateral.
- Vista previa local portable x64 con perfil propio. Se entrega con Atelier, AMOLED y rojo. Conserva su directorio `data` si haces cambios en carpetas, pues guarda el historial necesario para deshacer. [Pruebas y límites](QA.md).

## Acento e inspector · trabajo local del 20-12-2026

- En la rama de diseño, `Appearance` separa los colores de interfaz del arte. Los siete acentos se aplican en Ajustes y en el menú rápido. Rojo conserva su propio identificador y Coral sigue disponible. Croma vivo ilumina la vista previa. Los temas mantienen la paleta del icono y las muestras HSL.
- El Estudio muestra cinco tamaños a la vez. El inspector reúne color y acabado, con una pestaña independiente para stickers. HSL se sincroniza al cambiar de diseño y preserva los otros puntos del degradado. Los interruptores responden también al cambio de estado mediante automatización de Windows.
- Codex integró dos revisiones de solo lectura de DeepSeek V4.1 Flash sobre colores de ventanas secundarias y vocabulario chino. Se comprobaron 42 combinaciones, 177 pruebas, la compilación Release sin avisos y el recorrido de aplicación y restauración en temporales. Véase [QA](QA.md).
- Copia de prueba portable local con datos independientes, sin publicación ni actualización de instalaciones. Probada en Windows 11. Quedan Windows 10 físico, escalas mixtas entre pantallas y validación del paquete de distribución final.

## Mantenimiento posterior a 1.1.1 · 20-12-2026

- `Engine.SyncExplorerIcon` mantiene el bloqueo del diario y el lease de la carpeta, y fija `desktop.ini` con un handle adicional mientras el Shell relee la carpeta. Si otro proceso edita el INI durante el refresco, la operación queda en `Pending` para revisión y conserva la edición ajena; las banderas de carpeta e INI se restauran tras la llamada del Shell.
- Verificación: compilación Release `-warnaserror` limpia (0 avisos, 0 errores) y **163/163 pruebas** superadas, incluidas las cuatro nuevas de conflicto durante el refresco (`RefreshHoldsTransactionAndRestoresShellFlags` y `ConcurrentIniEditDuringRefreshIsPreservedForReview`, con éxito y fallo del Shell). `Test-Package.ps1` y `Test-Update.ps1` verificaron portable, instalación aislada, CLI, desinstalación, rechazo de descarga alterada y ciclo de actualización; `Test-Msix.ps1` verificó el MSIX 1.1.1.0 construido desde la etiqueta `v1.1.1`.
- `windows.yml` ejecuta `Test-Package.ps1` y `Test-Update.ps1` en `workflow_dispatch` y en etiquetas `v*`; `msix.yml` ejecuta `Test-Msix.ps1` en `workflow_dispatch` y en etiquetas `v*`; `Test-Checksums.ps1` valida los hashes antes de lanzar ejecutables.
- Documentación aclarada: `portable.flag` debe crearse antes del primer uso, cambiar de modo no migra datos, el historial local se explica en la guía y se detallan actualización desde GitHub, `Ctrl+N` y menú contextual.

## Cromaleta 1.1.1 · corrección de la issue #6 · 19-12-2026

- [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/issues/6) confirmó el fallo en una carpeta nueva con dos vídeos y sin imagen personalizada: una vez que el Explorador mostraba la vista previa del contenido, el estilo aplicado solo se veía en iconos pequeños. El `desktop.ini` original solo tenía `[ViewState]` con `FolderType=Videos` y `Mode`/`Vid` vacíos.
- Reproducido en Windows 11 x64, compilación 26300, con carpetas temporales nuevas: después de generarse la vista previa del contenido, el Shell devuelve el icono aplicado cuando se pide solo el icono, pero mantiene la vista previa amarilla anterior cuando se permite la miniatura. La causa es la caché de Explorador de `desktop.ini`/vista previa; `SHChangeNotify` no la invalida y `[ViewState] FolderType=Videos` no es la causa por sí solo (también ocurre con imágenes y `Pictures`).
- `WindowsShell.ShowCustomIcon` llama a `SHGetSetFolderCustomSettings` (`FCSM_ICONFILE`, `FCS_FORCEWRITE`) después de escribir `desktop.ini` y antes de las notificaciones. `Engine.SyncExplorerIcon` verifica luego que `desktop.ini` y los atributos de carpeta y archivo sigan exactamente como los dejó la transacción y los repone si la llamada del Shell los modificó. Si la llamada falla o la ruta alcanza `MAX_PATH` (260), el apply continúa con las notificaciones anteriores. No se toca `[ViewState]`.
- Verificación: compilación Release `-warnaserror` limpia (0 avisos, 0 errores) y **159/159 pruebas** correctas. La nueva `ExplorerPreviewTests.ApplyReplacesCachedContentPreviewInThumbnailRequests` reproduce la vista previa cacheada en una carpeta `FolderType=Videos`, falla sin la llamada del Shell y comprueba con el arreglo que el icono aplicado sustituye a la miniatura, que `desktop.ini` conserva sus bytes exactos y que los atributos se mantienen y restauran al deshacer; en la CI sin escritorio de GitHub Actions se omite dinámicamente si el Shell no genera una vista previa distinta. `Package.ps1` generó los paquetes 1.1.1; `Test-Package.ps1` y `Test-Update.ps1` superaron instalación aislada, CLI, desinstalación, rechazo de descarga alterada y ciclo `1.1.1 → v1.1.2 → 1.1.1 → v1.1.2` con datos portables intactos. Pendientes: recorrido visual WPF completo de este parche (la interfaz no cambia), Windows 10 físico y rutas de 260 o más caracteres (siguen dependiendo de las notificaciones).
- Publicado como **Cromaleta 1.1.1** el 19-12-2026: `Directory.Build.props`, `CHANGELOG.md`, `README.md`, `README.es.md`, `docs/GUIDE.zh-CN.md`, `docs/RELEASE.md`, locks y este seguimiento actualizados; [nota de parche](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.1.1) con crédito a yaoiyiXu.

## Cromaleta 1.1.0 · mantenimiento

- [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/pull/5) aportó la traducción al chino simplificado y la búsqueda multilingüe. Se adaptaron al catálogo de 1.0.0 y a los nuevos mensajes. [Guía en chino](GUIDE.zh-CN.md).
- Biblioteca y Presets abren la galería con **Packs comunitarios**. Las 24 descargas públicas coincidieron con los archivos del sitio y el lector de Cromaleta validó sus 154 entradas.
- Windows 11 x64, compilación 26300. Compilación Release limpia y 158 pruebas superadas. Se comprobaron los tres idiomas, el cambio de idioma guardado, las búsquedas y los temas claro y oscuro. La prueba de interfaz incluyó un lote de 50 carpetas aplicado y deshecho en un directorio temporal.
- Se redujo el espaciado de la barra estrecha para evitar el recorte de «Reglas inteligentes». Se probaron las propiedades de accesibilidad del botón al 150 %. Las capturas renderizadas al 200 % no cubren cambios de DPI entre monitores, Narrador ni hardware adicional.

Con la 1.1.0 se priorizan correcciones y parches de seguridad. Se verificaron la recuperación tras escrituras en conflicto, el ciclo completo de actualización desde el ZIP público de 1.0.0 y el manifiesto trilingüe del MSIX. La certificación y la disponibilidad en Microsoft Store se comprueban por separado. [Resultados](QA.md).

## Cromaleta 1.0.0 para Windows x64

La primera versión estable reúne las mejoras de las ramas de Windows posteriores a 0.4.0. La interfaz está disponible en español e inglés. [Cambios](../CHANGELOG.md) · [Guía](GUIDE.md) · [Demo](https://sleepyyhctrr.github.io/cromaleta/es/) · [Galería](https://sleepyyhctrr.github.io/cromaleta/packs/es/) · [Descargas](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.0.0).

- La Biblioteca presenta 70 diseños con siluetas distintas. El editor ofrece 85 formas, 13 materiales y 355 símbolos buscables. Los 30 símbolos retirados del selector se conservan para abrir diseños y reglas anteriores.
- La búsqueda recoloca las fichas visibles. Se difieren las miniaturas y los menús, y las reglas reutilizan las enumeraciones dentro de cada evaluación. [Mediciones comparadas](PERFORMANCE.md).
- El historial identifica carpetas movidas o sustituidas. El Explorador recibe las notificaciones síncronas de la carpeta y su directorio padre tras liberar los bloqueos.
- Las exclusiones locales de Git preservan las reglas anteriores. Se validan los componentes de la ruta, los enlaces físicos y la referencia recíproca de los worktrees. Deshacer el icono conserva las reglas del repositorio.

## Verificación

Windows 11 x64, compilación 26300, SDK 10.0.405. Restauración bloqueada, Release con advertencias tratadas como errores y 142 pruebas correctas, sin omisiones. Se ejecutaron el recorrido WPF completo, los filtros en ambos idiomas, las políticas 17763 y 19045, las animaciones y las mediciones de rendimiento. Se comprobaron los 85 modelos en 24 × 24, los siete tamaños del ICO y un lote reversible de 50 carpetas.

El instalador aislado y el ZIP portable pasaron las pruebas de inicio, CLI y restauración. Se rechazó el ZIP alterado. La prueba local de actualización usó una versión 1.0.1 ficticia para verificar la reversión y la conservación de datos portables. Se verificaron los hashes, la versión 1.0.0.0 de los binarios, los avisos de licencia y la ausencia de PDB. [Resultados y límites](QA.md).

## Distribución y pruebas pendientes

- Los binarios directos de GitHub carecen de firma digital. El MSIX 1.0.0.0 generado con MakeAppx es una compilación sin firmar. La certificación y la publicación de la actualización en Microsoft Store se comprueban por separado en Partner Center.
- El manifiesto declara la compilación 17763 como mínimo. Quedan pendientes Windows 10 físico, instalación desde la Store, USB/exFAT, sincronización entre equipos, accesibilidad y varios monitores al 150 % y 200 %.
- El actualizador conserva el lanzador original. Un acceso directo antiguo puede conservar el icono anterior. Comprobar la versión activa en Ajustes.
- [Solicitud de WinGet](https://github.com/microsoft/winget-pkgs/pull/506485) actualizada a 1.1.1 y pendiente de aprobación de un moderador voluntario; validaciones en verde. La 1.2.0 aún no está en WinGet. La publicación en GitHub es independiente de la incorporación al catálogo.

## Experimento local de entregas

Se preparó un kit de prensa de prueba en `artifacts/Cromaleta-Prensa-0.3.1.zip` con cuatro carpetas personalizadas desde la CLI portable y una portada HTML bilingüe independiente. En este Windows 11, tras extraer el ZIP local mediante Shell y NanaZip, los cuatro iconos devueltos por Windows coincidieron con los originales. Con `ZipFile.ExtractToDirectory` de .NET se perdió el atributo de solo lectura de las carpetas y Windows mostró los cuatro iconos genéricos. En los tres casos se conservaron los 22 archivos y se comprobaron los 13 destinos relativos. Queda por probar la descarga desde Internet y la recepción en otros equipos. El concepto interactivo en `artifacts/Cromaleta-Entregas.html` es una propuesta para evaluar. La generación de entregas sigue fuera de la aplicación y de la hoja de ruta aprobada.
