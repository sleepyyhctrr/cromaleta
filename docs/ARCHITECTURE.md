# Arquitectura · Cromaleta

## Plataforma

Windows 11 x64, C# y [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). Se obtuvo el SDK 10.0.405 desde los [metadatos oficiales del canal 10](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json) y se comprobó su SHA-512. Los binarios autónomos incluyen los runtimes 10.0.16. Se verificaron las versiones en los índices de NuGet y mediante restauración y compilación local. Las pruebas utilizan [xUnit v3 4.0.4](https://www.nuget.org/packages/xunit.v3/4.0.4) con Microsoft.Testing.Platform. Se eliminó el adaptador VSTest que daba conflicto con la versión instalada.

|Opción evaluada|Beneficio|Coste para esta aplicación|
|---|---|---|
|WinUI 3 y Windows App SDK|Controles actuales de Microsoft e integración con el escritorio|Añade decisiones de bootstrap, runtime y distribución. La consulta del índice estable de Microsoft.WindowsAppSDK devolvió 2.7.2. No se enlaza|
|WPF modernizado|Dibujo vectorial, WIC, acceso Win32, DPI por monitor y programa autónomo desde un solo SDK|Requiere diseñar las plantillas y comprobar escalado y accesibilidad|
|Tauri 2|Interfaz web expresiva y runtime web compartido|[WebView2](https://v2.tauri.app/reference/webview-versions/) y frontera entre interfaz y operaciones del sistema. Mayor superficie de mantenimiento para un producto exclusivamente Windows|

Se siguió la [guía de Microsoft sobre marcos de escritorio](https://learn.microsoft.com/windows/apps/get-started/windows-developer-faq). La decisión es WPF, con componentes y plantillas propios, sin Electron, WinUI ni SkiaSharp. Se usa renderizado de software por la diferencia de memoria observada en esta máquina. No se presupone que otras GPU den el mismo resultado. No hay un panel web en la aplicación.

## Límites de los módulos

* **Studio.Core** solo conoce rutas, planes, bytes ICO, diario de transacciones y avisos Win32. Carece de referencias a las vistas. Usa archivo nuevo por icono, una entrada JSON por operación y un bloqueo de escritura compartido entre procesos. La inspección del historial es lineal. Si su volumen crece, medir antes de migrar a SQLite.
* **Studio.Art** contiene el catálogo, diseños inmutables, conversión RGB/HSL, dibujante WPF, validación de importaciones y reglas. Se renderiza en STA. Los iconos de aplicación se reutilizan por diseño en un lote. Para cada tamaño se rasteriza el vector a su resolución real. El directorio ICO contiene siete imágenes PNG de 32 bits.
* **Studio.App** usa una vista WPF dividida por secciones y un modelo de presentación observable, Workspace. El estado de edición y las pilas de deshacer son independientes del historial de disco. La selección de destinos es efímera. La aplicación conserva biblioteca y preferencias en JSON local. Los recursos de tema son comunes a las vistas. Las miniaturas se crean al acercarse al área visible. La lista de confirmación virtualiza las filas.
* **Studio.Cli** invoca el mismo núcleo y renderizador. Solo aplica con --yes. **Studio.QA** abre una ventana real fuera del área de trabajo, utiliza eventos de los controles y toma capturas del árbol visual compuesto. No se entrega en la publicación.

## Contrato de escritura

1. Validar rutas locales absolutas y atravesar cada componente por handle con OPEN_REPARSE_POINT. Rechazar alias, raíces, rutas reservadas, puntos de reanálisis, archivos enlazados, directorios del sistema, metadatos de solo lectura y datos ambiguos. Se mantienen abiertos los ancestros durante la operación para evitar su renombrado. No se solicita elevación.
2. Enumerar una sola vez. La profundidad de una raíz explícita es cero. Se puede cancelar entre destinos. Cada revisión incluye identidad del directorio y hash del INI anterior. Si cambia antes de confirmar se omite esa carpeta. Ante dos raíces anidadas prevalece la asignación más específica.
3. Registrar el original, atributos y bytes esperados en estado Pending. Escribir un ICO oculto con nombre único. Combinar la sección de icono sin descartar otras opciones. Usar Unicode UTF-16LE con BOM. El INI anterior se conserva byte a byte en el diario. Usar sustitución en el mismo directorio y comprobar el archivo desplazado antes de retirarlo.
4. Marcar el INI como oculto y de sistema, activar el bit de lectura de la carpeta y notificar el cambio con [SHChangeNotify](https://learn.microsoft.com/en-us/windows/win32/api/shlobj_core/nf-shlobj_core-shchangenotify). Referencia de [Microsoft para Desktop.ini](https://learn.microsoft.com/en-us/windows/win32/shell/how-to-customize-folders-with-desktop-ini). No se reinicia Explorer. La visualización puede retrasarse por el caché de la Shell.
5. Pasar a Applied. En caso de fallo intentar revertir. Para recuperar un registro interrumpido la vista Historial ofrece la operación validada. Restoring se puede reanudar. Se retira únicamente el ICO propio si coincide con su SHA-256. Se conservan las versiones previas para deshacer en orden inverso. Un cambio ajeno detiene la restauración.
6. La unidad de consistencia es una carpeta. Un lote cancelado conserva las escrituras completas anteriores, que pueden revertirse en Historial. Un corte físico puede dejar un archivo lateral .cm-*.tmp o .bak. Revisarlo manualmente junto con el diario antes de intervenir. No se garantiza atomicidad entre volúmenes o ante pérdida de energía.

## Importaciones y privacidad

SVG se interpreta como geometría mediante una lista de elementos y atributos permitidos. Se prohíben DTD, resolutores externos, instrucciones de proceso, eventos, imágenes remotas y scripts. El subconjunto no admite filtros, CSS, transformaciones de grupo ni fuentes incrustadas. Se normalizan PNG, JPEG, ICO y SVG a un PNG local de 512 px. El límite es 4 MB de entrada, 4096 px por eje y 12 MP para bitmaps. Los packs son JSON, sin extracción de archivos y con un máximo de 32 MiB y 256 diseños.

El acceso de Explorer es opcional, solo en HKCU para el usuario actual. La opción de versiones abre explícitamente la página de una cuenta y repositorio configurados por el usuario. No existen comprobaciones de red, descargas automáticas ni procesos persistentes.
