# Verificación local

## 1.5.0 · 29-12-2026

- **Windows:** 681 de 681 pruebas y 17 recorridos de ventana correctos en una sola pasada de `Verify.ps1`.
- **Linux:** motor, 19 de 19; interfaz, 56 correctas y una omitida por falta de GVfs en la sesión de pruebas (Fedora 45).
- **Paquete de Linux:** la AppImage hecha por GitHub abre todas sus páginas (`--page-test`) en Fedora 45. Con `cromactl`, poner y deshacer un icono devolvió los mismos bytes de `.directory` y la misma fecha de la carpeta.
- **Sin probar:** Windows 10 físico, los gestores de archivos de Linux en una sesión de escritorio completa y macOS, que no se publica: sus pruebas fallan en GitHub.

## 1.4.2 · 25-12-2026

- **Pruebas:** 661 de 661 y 17 recorridos de ventana correctos.
- **Letra china (#20):** reproducido. La 1.4.1 mezclaba Yu Gothic y Microsoft JhengHei; ahora se usa Microsoft YaHei UI.
- **Paquetes:** `Test-Package.ps1`, `Test-Update.ps1` y `Test-Msix.ps1`, que ahora exige los iconos sin fondo.
- **Sin probar:** crear una carpeta en la raíz de un disco real, el clic derecho del lienzo con un ratón físico y el icono de la barra de tareas con la edición de la Store instalada.

## 1.4.1 · 24-12-2026

- **Fallo de la 1.4.0 (#18), reproducido con el ZIP publicado:** Ajustes dejaba la ventana en negro por faltar `System.Windows.Controls.Ribbon.dll`.
- **`--page-test`:** con los archivos de la 1.4.0 falla en Mis carpetas (código 101); con los de la 1.4.1 abre las 11 páginas y las 8 herramientas del estudio.
- **Pruebas:** 655 de 655 y 17 recorridos de ventana correctos.
- **Paquetes:** `Test-Package.ps1` y `Test-Update.ps1` correctos (1.4.1 → 1.4.2 → 1.4.1 → 1.4.2). El instalador sustituye la 1.4.0 y la 1.3.0 publicadas conservando los archivos ajenos, y rechaza una carpeta que no sea suya. La 1.3.0 publicada, con su propio actualizador, pasa a la 1.4.1 y abre todas las páginas.

## 1.4.0 · The Material Update · 24-12-2026

Windows 11 x64 26300, SDK 10.0.405 . Todas las pruebas usan carpetas temporales nuevas; no se toca ninguna carpeta personal ni ajuste de Windows.

- **Compilación y pruebas:** `dotnet build -c Release -warnaserror` con 0 avisos y 0 errores; **655 pruebas automatizadas** en `Studio.Tests` (0 fallos, 0 omitidas) y **17 modos de `Studio.QA`** en verde mediante `scripts/Verify.ps1` (`--main-a`, `--main-b`, `--v03`, `--launch100`, `--atelier-a`, `--atelier-b`, `--atelier-c`, `--verify-ui`, `--design-update`, `--verify-accent`, `--zh`, `--matter`, `--time`, `--image`, `--wardrobe`, `--photo`, `--folders`).
- **Mis carpetas y revisión antes → después:** `--folders` comprueba estado vacío, nombres duplicados con carpeta padre, selección tipo Explorador (clic, Ctrl, Shift, Ctrl+A, Supr, flechas, espacio, búsqueda por iniciales y marco), fijar/soltar diseño, menú `…` y menú contextual, revisión antes → después con icono ajeno + ajustes de Internet + bloqueo + Git, aplicación y restauración exacta, virtualización de 300 carpetas (42 baldosas materializadas), claro, oscuro, contraste alto, 960×640, inglés y chino simplificado.
- **13 idiomas:** `TonguesTests` (12/12) valida las 1.465 claves, orden exacto y huecos `{0}`/`{1}`/`{2}` en los 10 archivos `src/Studio.App/Languages/*.txt` (`de`, `fr`, `it`, `pt-BR`, `pl`, `tr`, `ja`, `ko`, `zh-Hant`, `ru`). `Bug` quedó traducido como insecto en todos los idiomas.
- **Paquetes 1.4.0:** `Package.ps1` y `Test-Package.ps1` correctos: instalación aislada, app, CLI, deshacer en modo portable y desinstalación. Instalador, SHA-256 `0b0a2db8021b6530ad22300e11e61c10d1e37e3470fd4c94340c2fb1754fdc9c`; ZIP, `3ea26bb07805788e58844e0281b1aba7301f1962d2afe9608b925f727cb81d1a`.
- **Actualización:** con el instalador y el actualizador publicados de la 1.3.0, 1.3.0 → 1.4.0 → 1.3.0 → 1.4.0 con los datos intactos. `Test-Update.ps1`: 1.4.0 → 1.4.1 → 1.4.0 → 1.4.1 con firma; rechazadas una descarga alterada y otra firmada con una clave ajena.
- **Materias e iconos:** las 9 materias iluminadas funcionan en las 109 formas con 13 tamaños ICO; sin materia iluminada el dibujado clásico y los stickers siguen idénticos a la 1.3.0. `LiveLight` comprobado en `--matter`.
- **Foto:** `--photo` comprueba soltar, pegar, los tres modos, ocho stickers, errores, idiomas y contraste alto con fotos dibujadas por código. El recorte se probó con las imágenes de fondo de Windows: de 11 recortes propuestos quedó solo el correcto. Faltan fotos de personas, mascotas y objetos reales, y el portapapeles real.
- **Stickers:** 128 imágenes idénticas a las de la 1.3.0. Los 4.264 símbolos se dibujan y tienen nombre.
- **Recorte de fotos:** 36 fotos reales con licencia libre: 20 recortes correctos o útiles y ningún paisaje mordido. Sin probar con retratos.
- **Historial entre versiones:** la 1.4.0 deshizo un icono puesto por la 1.3.0.
- **Clic derecho:** 10 carpetas a la vez, historial íntegro. Falta probarlo en el Explorador real, que exige activarlo en el registro del usuario.
- **Vestir todo:** `WardrobeTests`, `OutfitTests` y `--wardrobe`; 51 nombres delicados no usados al desarrollarlo quedaron todos sin dibujo.
- **Máquina del tiempo de carpetas:** `TimeMachineTests` y `--time` comprueban recorrido sin escribir, vuelta a cualquier lote y a «Antes de Cromaleta» con doble confirmación, respeto de cambios hechos por otros programas, orden con reloj atrasado y compatibilidad con registros antiguos.
- **Ideas (Frase, Familia y Anillos):** pruebas unitarias de `Phrase`, `Breeding`, `FolderStory`, `Rings`, `ImagePageTests` y recorrido `--image` en español, inglés, chino simplificado, tema claro, ventana estrecha y contraste alto.
- **Compatibilidad de bibliotecas:** `WorkspacePersistenceTests.LibraryWithRetiredPointerAndWorldPreferencesOpensCleanly` comprueba que una biblioteca guardada con las preferencias retiradas (`Pointers`, `PointerGuests`, `Worlds`) se abre sin error ni pérdida del resto.
- **Sin comprobar todavía:** ratón físico, Narrador/lector de pantalla, contraste alto real de Windows, varias pantallas con escalas distintas del 100 %, Windows 10 físico, unidades FAT/exFAT e instalación/desinstalación de MSIX firmado desde Microsoft Store.

## 1.3.0 · 21-12-2026

Windows 11 x64 26300, SDK 10.0.405, carpetas temporales nuevas. Compilación Release con avisos como errores y 279 pruebas correctas, ninguna omitida.

- **Shell real.** Con un `desktop.ini` marcado de Internet, el icono que devuelve Windows cambia al aplicar y se restauran los bytes y la marca al deshacer. `ExplorerPreviewTests` detectó que conservar la fecha exacta recuperaba la miniatura anterior. Con el ajuste de 10 ms pasó ocho veces seguidas.
- **Historial.** Deshacer tras renombrar la carpeta o la carpeta madre, volver al original, copias, importación de ZIP no válidos, 16 escrituras simultáneas y copia única del historial de Store.
- **Iconos.** 13 resoluciones. A 16 px, los 70 diseños se distinguen del fondo blanco y entre sí según la prueba `LibraryStaysVisibleAndDistinctInExplorer`.
- **Interfaz.** Recorrido general, `--atelier`, `--verify-accent`, `--verify-ui`, `--design-update`, `--upgrade-ui`, `--upgrade-keep`, `--zh`, `--store`, `--motion` y las políticas de Windows 10 17763 y 19045 sobre Windows 11.
- **Paquetes.** `Test-Package.ps1`, `Test-Update.ps1` (1.3.0 → 1.3.1 → 1.3.0 → 1.3.1) y `Test-Msix.ps1` con NSIS 3.13 y MakeAppx. El instalador y el desinstalador se detuvieron con código 4 mientras la app figuraba abierta y funcionaron al cerrarla.
- **Desde la 1.2.0 publicada.** Con el código y el instalador de la etiqueta `v1.2.0`, el ZIP de la 1.3.0 superó 1.2.0 → 1.3.0 → 1.2.0 → 1.3.0 con datos portables intactos.
- **Límites.** La firma de actualizaciones se probó con claves efímeras. No se han probado cortes de corriente, unidades FAT o exFAT, un lector de pantalla, el contraste alto activado en Windows, Windows 10 físico ni el paquete instalado desde Microsoft Store.

## 1.2.0 · 21-12-2026

Windows 11 x64 26300, SDK 10.0.405, copias temporales. Restauración con bloqueo de dependencias, compilación Release con avisos como errores y 208 pruebas correctas, ninguna omitida.

- Con `dotnet run -c Release --no-build --project tools/Studio.QA --` se ejecutaron por separado `--design-update` (también con `en` y `zh`), `--upgrade-ui` y `--upgrade-keep`. Comprobadas las pantallas de Inicio, Estudio y Biblioteca, el aplazamiento del aviso y ambas elecciones. Las pruebas de persistencia incluyen guardado concurrente y conservación del perfil.
- Pasaron el recorrido general, `--atelier`, `--verify-ui`, `--verify-accent`, `--motion`, `--store`, `--zh` y las políticas de Windows 10 de las compilaciones 17763 y 19045 sobre Windows 11. Se revisaron capturas WPF en los tres idiomas en fondos claros y oscuros. Faltan equipos Windows 10 reales, varios DPI, tacto y la matriz USB y sincronización.
- Se alternaron siete pares de procesos después de un calentamiento por modo, con WPF por software fuera de pantalla. Medianas desde la entrada en QA hasta el primer `ContentRendered` y memoria residente tras 300 ms de espera. `--startup-classic` abrió Biblioteca con perfil previo vacío en 936,84 ms y 139,5 MiB. `--startup-atelier` abrió Inicio con perfil nuevo en 613,11 ms y 118,5 MiB. Son dos rutas de la misma versión con contenidos distintos. No representan arranque en frío del ejecutable instalado ni una comparación entre versiones.
- Pasaron `Test-Package.ps1`, `Test-Update.ps1` y `Test-WindowsDesktop.ps1` con el ZIP candidato. Se confirmó el cambio y la restauración en el Shell. Con el instalador publicado y el cliente de prueba de la etiqueta 1.1.1, un canal simulado sirvió el ZIP exacto de 1.2.0. El cliente rechazó una copia alterada, activó la nueva versión, volvió a la anterior y reinstaló la nueva. La desinstalación aislada conservó el archivo de control. El ensayo usa la CLI y el arranque de prueba de la GUI, sin relanzamiento interactivo automático.
- MakeAppx empaquetó y extrajo el MSIX x64. Verificados Nirela.Cromaleta 1.2.0.0, alias de la CLI, binarios, recursos y versión mínima. Prueba estructural local. El flujo de instalación firmado depende de Microsoft Store.

## Inicio y Atelier 02 · 21-12-2026

Windows 11 x64, compilación 26300, SDK 10.0.405. Las pruebas se ejecutaron desde árboles temporales, con objetivos de personalización de prueba. La copia portable 01 se conserva como referencia. Las pruebas siguientes corresponden al estado de 02.

- `dotnet build -c Release -warnaserror -m:2` sin errores ni avisos. `dotnet test -c Release --no-build` con 204 pruebas superadas, sin omisiones. Hay casos sobre geometría, diseños anteriores, serialización, límites, caché de renderizado y operaciones de stickers bloqueados.
- `dotnet run -c Release --project tools/Studio.QA --no-build -- --atelier` recorre Inicio, controles de arranque, navegación, las cuatro distribuciones, modelos destacados y todas las siluetas. Verifica que la imagen central conserva su instancia y posición al cambiar de herramienta. Incluye cancelación de gestos, cambios HSL por punto, teclado en Enfoque, tintas independientes, orden, bloqueo, desplazamiento y deshacer, las siete resoluciones del inspector y las cuatro vistas del simulador. Se revisaron capturas WPF a 1340 × 862 y 980 × 640. Color, Modelo y Sticker caben sin desplazamiento vertical en los casos compactos ensayados con dock flotante.
- Con el mismo ejecutable de QA se probaron `--verify-ui`, `--verify-accent`, `--motion`, `--verify-win10 17763` y `--verify-win10 19045`. Se verificaron 70 diseños, 85 siluetas y 42 pares de tema y acento. El muestreo de movimiento fuera de pantalla registró 120 eventos de renderizado con mediana de 7,06 ms y percentil 95 de 26,13 ms. No mide la frecuencia de presentación del monitor ni demuestra una mejora porcentual.
- Se empaquetó para win-x64 con .NET 10.0.16. Se verificaron el inicio de la interfaz con `--smoke-test` y la secuencia de `cromactl verify` con cambio y restauración en el Shell y cero archivos residuales en la carpeta temporal. Un recorrido adicional en un árbol temporal leyó el JSON de arranque de la copia 02, comprobó Inicio, el paso al estudio, la selección de una sugerencia y deshacer.
- Durante la primera revisión se detectó que el constructor WPF también lanzaba el arranque normal al procesar el primer mensaje de QA. Esto permitía leer el perfil habitual y activar su comprobación de actualizaciones. El modo alojado de pruebas y capturas omite ese arranque. Se añadió una aserción de ventana única y acento correcto y se repitió la verificación con un perfil señuelo separado. El interruptor de inicio activo coincide con el acento rojo `#FF6961`.

Los gestos se prueban mediante eventos WPF y las capturas se renderizan fuera de pantalla. Quedan la prueba manual con ratón, tacto y escalas DPI mixtas, la revisión con lector de pantalla y un equipo Windows 10 real. No se instaló ni distribuyó esta compilación.

## Estudio reversible · 20-12-2026

Pruebas de esta iteración en Windows 11 x64, compilación 26300, SDK 10.0.405. Las capturas proceden de una ventana WPF real renderizada por software fuera de pantalla. El perfil de pruebas y los destinos del motor son temporales.

- `dotnet build -c Release -warnaserror` sin avisos. `dotnet test -c Release --no-build` con 184 pruebas correctas. Se incluye la compatibilidad con bibliotecas anteriores, la persistencia de los cuatro modos y la recuperación segura de un identificador de distribución desconocido.
- `dotnet run -c Release --project tools/Studio.QA --no-build -- --atelier` recorre las cuatro distribuciones y las seis herramientas. Comprueba el filtro y la vista rápida, el atajo F, la edición HSL del extremo de un degradado, la cancelación, el desplazamiento, la rotación, la escala y la reversión de los gestos mediante eventos WPF. Comprueba que Color y Sticker caben a 980 × 640 sin desplazar el inspector en el caso probado. Incluye castellano, inglés, chino simplificado, tema claro y AMOLED.
- `--verify-ui`, `--verify-accent` y `--motion` cubren la interfaz anterior, 70 diseños, 85 siluetas, 42 pares de tema y acento, movimiento reducido y transiciones. No equivalen a probar las 42 combinaciones en cada espacio.
- Copia portable x64 con .NET 10.0.16 y licencias del runtime. El arranque `--smoke-test` crea un perfil temporal vacío. La CLI `verify` generó el ICO y observó el cambio y la restauración del icono del Shell con cero archivos restantes.
- Falta validar con ratón físico el arrastre desde el selector y los tiradores a distintas escalas de pantalla, lectores de pantalla y Windows 10 real. La simulación de políticas de interfaz en Windows 11 no sustituye esas pruebas.

## Acento de la interfaz y editor · 20-12-2026

Pruebas locales de la rama de diseño en Windows 11 x64 (26300), con el SDK 10.0.405. El ejecutable de QA crea un diario temporal independiente. Las capturas son de ventanas WPF renderizadas fuera de pantalla en modo software.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test -c Release --no-build
dotnet run --project tools/Studio.QA -c Release --no-build -- --verify-accent
dotnet run --project tools/Studio.QA -c Release --no-build -- --verify-ui
dotnet run --project tools/Studio.QA -c Release --no-build -- --motion
```

- Las 177 pruebas pasaron sin omisiones. `AppearanceTests` exige 4,5 a 1 para el texto de acento y la acción principal, y 3 a 1 para el control sobre su pista. Comprueba los siete acentos sobre las cinco superficies explícitas. El tema Sistema reutiliza la superficie clara u oscura. `WorkspacePersistenceTests` verifica que se mantienen los identificadores anteriores y que un acento desconocido conserva el resto de la biblioteca.
- `--verify-accent` selecciona las 42 combinaciones en la interfaz, vuelve a leer los ajustes y comprueba los interruptores, el botón de aplicar y las barras y tiradores del Estudio. Prueba también el menú rápido, Pintura rápida, Nueva carpeta, Super Dock y el interruptor de Croma vivo con automatización de Windows. Comprueba que se puede deshacer y rehacer un ajuste HSL conservando el resto del degradado y que al añadir un sticker sobre un recorte se puede recuperar el estado anterior.
- El inspector se prueba a 980 × 640 y en los cambios de densidad a 716 y 812 de alto. Las capturas `accent-*.png` se guardan en `artifacts/qa`. Para reproducir el fallo anterior, elige Coral o Rojo, abre Aurora en el Estudio y cambia la carpeta. Comprueba el color del ángulo, la opacidad, la sombra y la iluminación. Las muestras HEX y los canales HSL representan los colores de la carpeta.
- `--verify-ui` cubre 70 diseños y 85 siluetas. `--verify-win10 17763` y `--verify-win10 19045` comprueban las decisiones de presentación de esas compilaciones en el equipo Windows 11. Quedan pendientes Windows 10 físico y varios monitores con escalas distintas. `--store` captura las vistas en los tres idiomas sin enviar nada a la tienda.

## Resultados de 1.1.1

Windows 11 x64, compilación 26300. SDK 10.0.405. Las operaciones de prueba se realizaron en carpetas temporales nuevas.

- Restauración con `--locked-mode`, compilación Release `-warnaserror` (0 avisos, 0 errores) y **159/159 pruebas** superadas.
- **Corrección issue #6 (19-12-2026):** con la vista previa del contenido ya cacheada por el Shell, el apply escribía `desktop.ini` y el icono, pero la consulta de miniatura seguía devolviendo la vista previa antigua; `SHGetSetFolderCustomSettings` fuerza la relectura y descarta la miniatura cacheada. `Engine` verifica después los bytes exactos de `desktop.ini` y repone atributos de carpeta y archivo si el Shell los tocó. La nueva `ExplorerPreviewTests` (carpeta temporal `FolderType=Videos` con dos imágenes) falla sin el arreglo y pasa con él; en la CI de GitHub Actions (runner sin escritorio) el Shell no genera una vista previa distinta y la prueba se omite dinámicamente con `Assert.SkipUnless`, mientras que en local se ejecuta y pasa. La interfaz no cambia en 1.1.1; no se repitió el recorrido visual WPF completo, no se probó en Windows 10 físico y las rutas de 260 caracteres o más omiten la llamada (queda el respaldo de notificaciones).
- **Paquetes 1.1.1:** `scripts/Package.ps1` generó `Cromaleta-1.1.1-win-x64-Setup.exe` (60.626.498 bytes, SHA-256 `fcee57dd0868e9ab582e3f9c46a3640b36b55508fdf8beffbd20dc33153f0218`) y `Cromaleta-1.1.1-win-x64-Portable.zip` (63.219.552 bytes, SHA-256 `f18a96e00315a84b921e18394e76702c9553ea2c8b65821b9ca7e8cb61b0d2da`). `Test-Package.ps1` verificó hashes, portable, instalación aislada, aplicación, CLI, desinstalación y conservación de un archivo ajeno. `Test-Update.ps1` rechazó una descarga alterada y completó `1.1.1 → v1.1.2 → 1.1.1 → v1.1.2` con GUI, CLI y datos portables intactos, seguido de desinstalación aislada sin residuos.

## Resultados de 1.1.0

- Restauración de dependencias con `--locked-mode`, compilación Release con advertencias tratadas como errores y 158 pruebas superadas. Dos instancias con revisiones diferentes conservaron sus datos al rechazar la escritura obsoleta.
- Interfaz WPF en los tres idiomas. Se comprobaron búsquedas multilingües, persistencia del idioma, temas claro y oscuro, movimiento, aplicación y restauración en el Explorador. El modo `--store` captura la biblioteca en ambos temas, el estudio, la rueda, los símbolos y la comparación de tamaños en cada idioma.
- Pruebas de presentación para las compilaciones 17763 y 19045 sobre Windows 11. Sigue pendiente la validación en Windows 10 físico.
- ZIP e instalador x64 verificados en aislamiento, incluida la conservación de archivos ajenos al desinstalar. La prueba con el cliente de 1.0.0 y el ZIP candidato rechazó la descarga alterada y completó 1.0.0 → 1.1.0 → 1.0.0 → 1.1.0 con los datos portables intactos. Se repitió el ciclo desde 1.1.0 con una versión de prueba 1.1.1.
- MSIX x64 1.1.0.0 creado con MakeAppx. Se comprobaron identidad, idiomas, recursos de WPF y ausencia del marcador del actualizador de GitHub. Quedan pendientes la instalación firmada de Microsoft Store y las comprobaciones físicas de USB, sincronización entre equipos, lector de pantalla y cambios de escala entre monitores.

## Resultados históricos · 1.0.0

**Entorno medido.** Windows 11 x64, compilación 26300, volumen local NTFS, SDK 10.0.405, .NET y Windows Desktop 10.0.16. Solo se utilizaron directorios de prueba nuevos bajo el directorio temporal para personalizar carpetas. Los resultados son locales y no predicen el rendimiento en otro equipo.

## Pruebas ejecutadas

|Área|Evidencia|Resultado|
|---|---|---|
|Compilador y dependencias|Restauración bloqueada y build Release con advertencias tratadas como errores|0 errores, 0 advertencias|
|Pruebas automatizadas|xUnit v3 sobre Microsoft.Testing.Platform|142 correctas, ninguna omitida|
|Metadatos|UTF-8 con y sin BOM, Unicode, UTF-16LE, comentarios y otras secciones, claves heredadas, sección duplicada, NUL, entrada ilegible|Se conservan los datos no relacionados o se rechaza la operación|
|Integridad|Comparación byte a byte, dos aplicaciones sucesivas, conflicto externo con icono e INI, archivo bloqueado y solo lectura, enlaces físicos, junction de un ancestro, rutas largas|Restauración en orden inverso o rechazo seguro|
|Fallo y concurrencia|Registro Pending simulado tras escritura, cambio posterior al plan, cancelación después del primer destino, lote con error parcial|Restauración tras reabrir el diario, omisión del conflicto y conservación de éxitos|
|Renderizado|70 diseños distintos, 355 símbolos buscables, 30 símbolos anteriores conservados para archivos guardados y 85 siluetas únicas a 24 × 24 px con un mínimo de 300 píxeles opacos. Lectura de siete tamaños ICO|Correcto|
|Git|Exclusiones locales sin duplicados. Rechazo de un archivo con varios enlaces, datos binarios, puntero sin referencia recíproca y unión de directorio|Sin cambios en los destinos externos de prueba|
|Importación|PNG, JPEG, SVG estático con degradados locales y transformaciones, ICO, serialización JSON, rechazo de DTD, eventos, imágenes externas, referencias URL externas y tamaños inválidos|Correcto para los casos cubiertos|
|Reglas y árbol|Nombre, expresión regular, ruta, profundidad, extensión, categoría, 14 detectores de proyecto, árbol virtualizado de 1 001 carpetas (13 filas materializadas) y tema global con protección frente a cambios externos|Correcto|
|Interfaz y animaciones|Ventana WPF con Dispatcher real. Rueda cromática, paletas con armonías, biblioteca personal, modelos, árbol, tema global, dos restauraciones consecutivas, simulador Explorer, Quick Paint y selector de animaciones (`--motion`: 5,92 ms mediana en 15 cambios rápidos)|Correcto. Se comprueba que las imágenes visibles estén cargadas|
|Actualizaciones|Rechazo de paquete alterado por SHA-256, ciclo local `1.0.0 → v1.0.1 → 1.0.0 → v1.0.1` con GUI, CLI y preservación de datos portables tras desinstalación aislada (`scripts/Test-Update.ps1`)|Correcto en laboratorio local|
|Shell|SHGetFileInfoW antes y después en un directorio con Unicode. Tras deshacer se volvió a leer el mismo PNG y no quedó ningún archivo en el destino vacío|Correcto. Véanse [las tres imágenes](RESEARCH.md)|
|Distribución|ZIP extraído y setup en modo aislado. Inicio WPF mediante --smoke-test, verificación de CLI, desinstalación y archivo centinela|Correcto en el entorno local|

Las imágenes de aplicación son capturas del contenido real de la ventana renderizada con RenderTargetBitmap. El GIF encadena diez estados del recorrido automatizado. Los marcos del sistema y la interacción física con teclado y ratón no forman parte de estas capturas.

## Validación de 1.0.0

- Con la configuración Release, la compilación se completó sin errores ni advertencias. El recorrido de la interfaz incluyó español e inglés, temas oscuros y claros, filtros, menús y restauración en la ubicación original. El Explorador devolvió el icono correcto al aplicar y deshacer sin esperas artificiales.
- Se aplicó un lote de 50 carpetas en 1 288 ms y se deshizo en 806 ms. El árbol de 1 001 carpetas materializó 13 filas. La mediana de 15 cambios con movimiento fue de 5,92 ms. Son mediciones locales, distintas de la [comparativa pareada](PERFORMANCE.md).
- Las políticas de presentación de las compilaciones 17763 y 19045 se ejecutaron sobre Windows 11. Se revisaron los glifos MDL2, los menús y las ventanas compactas. Para la prueba pendiente en un escritorio Windows 10 x64, usar [Test-WindowsDesktop.ps1](../scripts/Test-WindowsDesktop.ps1) con el ZIP, su SHA-256 y el parámetro `-RequireWindows10`.
- El comprobador de escritorio pasó con el ZIP de la versión candidata en Windows 11. Se comprobaron los binarios 1.0.0.0 y la ausencia de PDB. MakeAppx creó un MSIX x64 sin firmar con versión 1.0.0.0 y mínimo 10.0.17763.0. La certificación de la Store es independiente.

El historial se comprobó en [español](images/history-moved.png) e [inglés](images/history-moved-en.png).

## Correcciones surgidas durante la verificación

- La marca UTF-8 vacía hacía desaparecer los primeros tres bytes de un INI ASCII. Los casos con comentarios y secciones duplicadas reprodujeron el defecto.
- Se sustituyó la escritura de atributos por ruta por una operación mediante handle con verificación de enlaces y contenido.
- El diseño claro podía enseñar tarjetas vacías después de recrear la galería. Las miniaturas en caché se asignan al construir la tarjeta y se comprueba la visibilidad al cargar.
- El promedio de una muestra roja quedaba truncado en vez de redondeado. La prueba de importación y paleta valida el valor correcto.
- El recorrido automatizado instala un contexto de sincronización WPF y comprueba la vuelta al hilo gráfico al terminar cada trabajo asíncrono.

## Verificación externa pendiente

- Medios extraíbles y exFAT, varias versiones de Windows 11 y proveedores de sincronización con archivos locales y bajo demanda. Solo había dos unidades fijas NTFS. No se escribió en carpetas sincronizadas.
- Escala física 150 y 200 por ciento, uso real con lector de pantalla y contraste elevado. Se comprobaron ventanas de 1340 × 862 y 1024 × 690 DIP.
- Integración opcional del menú contextual y registro del instalador en una cuenta descartable. El modo aislado omite las claves y accesos de usuario. No se instalaron servicios ni se reconfiguró la cuenta.
- Denegación por ACL de otro usuario, disco lleno, desconexión de dispositivo y corte real de alimentación. Los conflictos y las interrupciones simuladas no cubren todos esos escenarios.
- Firma de los paquetes directos, instalación del MSIX firmado y pruebas en Windows 10 real.

El [encargo de laboratorio](handoffs/COMPATIBILITY.md) describe cómo ampliar la validación sin exponer carpetas personales.
