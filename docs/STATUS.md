# Estado · 2026-12-18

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
