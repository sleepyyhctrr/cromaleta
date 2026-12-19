# Estado · 2026-12-20

## Mantenimiento posterior a 1.1.1 · 20-12-2026

- `Engine.SyncExplorerIcon` mantiene el bloqueo del diario y el lease de la carpeta, y fija `desktop.ini` con un handle adicional mientras el Shell relee la carpeta. Si otro proceso edita el INI durante el refresco, la operación queda en `Pending` para revisión y conserva la edición ajena; las banderas de carpeta e INI se restauran tras la llamada del Shell.
- Verificación: compilación Release `-warnaserror` limpia (0 avisos, 0 errores) y **163/163 pruebas** superadas, incluidas las cuatro nuevas de conflicto durante el refresco (`RefreshHoldsTransactionAndRestoresShellFlags` y `ConcurrentIniEditDuringRefreshIsPreservedForReview`, con éxito y fallo del Shell). `Test-Package.ps1` y `Test-Update.ps1` verificaron portable, instalación aislada, CLI, desinstalación, rechazo de descarga alterada y ciclo de actualización; `Test-Msix.ps1` verificó el MSIX 1.1.1.0 construido desde la etiqueta `v1.1.1`.
- `windows.yml` ejecuta `Test-Package.ps1` y `Test-Update.ps1` en `workflow_dispatch`; `msix.yml` ejecuta `Test-Msix.ps1`; `Test-Checksums.ps1` valida los hashes antes de lanzar ejecutables.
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
- [Solicitud de WinGet](https://github.com/microsoft/winget-pkgs/pull/506485) para 0.4.0 en revisión. La publicación de 1.0.0 en GitHub es independiente de la incorporación al catálogo de WinGet.

## Experimento local de entregas

Se preparó un kit de prensa de prueba en `artifacts/Cromaleta-Prensa-0.3.1.zip` con cuatro carpetas personalizadas desde la CLI portable y una portada HTML bilingüe independiente. En este Windows 11, tras extraer el ZIP local mediante Shell y NanaZip, los cuatro iconos devueltos por Windows coincidieron con los originales. Con `ZipFile.ExtractToDirectory` de .NET se perdió el atributo de solo lectura de las carpetas y Windows mostró los cuatro iconos genéricos. En los tres casos se conservaron los 22 archivos y se comprobaron los 13 destinos relativos. Queda por probar la descarga desde Internet y la recepción en otros equipos. El concepto interactivo en `artifacts/Cromaleta-Entregas.html` es una propuesta para evaluar. La generación de entregas sigue fuera de la aplicación y de la hoja de ruta aprobada.
