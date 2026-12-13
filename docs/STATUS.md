# Estado · 2026-12-13

Versión **0.2.0** de **Cromaleta** publicada en abierto en `sleepyyhctrr/cromaleta` (ramas `main` y `develop`). Incluye modo Carátula (Cover Art), auto-carátulas en lote + CLI, Quick Paint, simulador de Windows 11 Explorer, modo 100 % portable (`portable.flag`) y comprobador manual de versiones en GitHub Releases. Los ejecutables carecen de firma digital.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **45 pruebas automatizadas** del motor, modo portable, caché de diario, catálogo, carátulas, importación y reglas.
- Microbenchmarks reproducibles (`tools/Studio.QA --bench`): planificación de 101 carpetas reducida de 54,5 MiB a 403 KiB (-99,3%), listado de 1 000 entradas de historial de 49,7 ms / 7,9 MiB a 1,3 ms / 343 KiB (38× más rápido), edición continua de 20 pasos de 204,9 ms / 21,0 MiB a 33,9 ms / 411 KiB (6× más rápido), ICO con PNG de 15,5 ms a 7,5 ms y 20 renders con grano de 145,6 ms / 67,0 MiB a 40,1 ms / 381 KiB (-99,4% asignaciones).
- Aplicación y restauración en NTFS temporal con Unicode, rutas largas, junction rechazada, conflicto externo, interrupción simulada, cancelación y resultados parciales. Comparación de la imagen resuelta por Windows.
- Ventana WPF real + Quick Paint + Simulador de Windows 11 Explorer + validación offline de `UpdateChecker`: español e inglés, modo claro y oscuro, edición de capas, deshacer y rehacer, presets, reglas, aplicación desde la interfaz, historial y restauración. Lote de 50 carpetas en 768 ms / restauración en 204 ms.
- ZIP autónomo, instalación aislada y desinstalación sin borrar un archivo ajeno. Pruebas mediante scripts/Test-Package.ps1.

## Para continuar

Próximos hitos propuestos para `v0.3.0` / `v1.0.0`: catálogo ampliado con iconos MIT (Lucide/Tabler), Smart Rules 2.0 por stack de proyecto (`package.json`, `Cargo.toml`, `pyproject.toml`, `*.sln`, etc.), árbol visual interactivo, Theme Switcher global, menú contextual nativo moderno de Windows 11 (*Sparse MSIX* / `IExplorerCommand`), manifiesto en `winget` y pruebas físicas en USB/exFAT, sincronización controlada y multimonitor 150 %/200 % DPI.
