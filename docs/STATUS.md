# Estado · 2026-12-13

Versión **0.1.0** de **Cromaleta** optimizada y preparada para publicación pública autorizada en `sleepyyhctrr/cromaleta` (ramas `main` y `develop`). La identidad sigue siendo de trabajo por colisión previa con Folder Studio. Los ejecutables carecen de firma digital.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **42 pruebas automatizadas** del motor, caché de diario, catálogo, importación y reglas.
- Microbenchmarks reproducibles (`tools/Studio.QA --bench`): planificación de 101 carpetas reducida de 54,5 MiB a 403 KiB (-99,3%), listado de 1 000 entradas de historial de 49,7 ms / 7,9 MiB a 1,3 ms / 343 KiB (38× más rápido), edición continua de 20 pasos de 204,9 ms / 21,0 MiB a 33,9 ms / 411 KiB (6× más rápido), ICO con PNG de 15,5 ms a 7,5 ms y 20 renders con grano de 145,6 ms / 67,0 MiB a 40,1 ms / 381 KiB (-99,4% asignaciones).
- Aplicación y restauración en NTFS temporal con Unicode, rutas largas, junction rechazada, conflicto externo, interrupción simulada, cancelación y resultados parciales. Comparación de la imagen resuelta por Windows.
- Ventana WPF real, español e inglés, modo claro y oscuro, edición de capas, deshacer y rehacer, presets, reglas, aplicación desde la interfaz, historial y restauración. Capturas y demostración reproducibles mediante scripts/Capture.ps1.
- ZIP autónomo, instalación aislada y desinstalación sin borrar un archivo ajeno. Pruebas mediante scripts/Test-Package.ps1.

## Para continuar

Leer [TASKS](TASKS.md), [QA](QA.md), [arquitectura](ARCHITECTURE.md) y [decisiones](DECISIONS.md). Los comandos se ejecutan desde la raíz con PowerShell 7. Si la máquina solo tiene el runtime, usar el SDK privado de .tools/dotnet como indica el README.

Faltan USB/exFAT, sincronización controlada y la matriz física de accesibilidad y DPI. Queda por ensayar el registro opcional del menú y los accesos del instalador normal en una cuenta desechable. Las caras admiten inclinación, cuatro radios, bisel, arrastre y formas superpuestas. No se han comparado todos los parámetros frente al binario comercial. Se recomienda una revisión de identidad antes de una 1.0 estable. No hay comprobación automática de actualizaciones; el usuario puede indicar `sleepyyhctrr/cromaleta` en Ajustes para abrir Releases manualmente.

El CLI Basic Memory está incompleto en el entorno. Se dejó la nota del proyecto directamente en su almacén local. La rama de Antigravity no contiene cambios que fusionar. Las contribuciones revisadas están integradas.
