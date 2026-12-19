# Verificación local · 1.1.1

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
