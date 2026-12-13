# Estado · 2026-12-13

Versión local 0.1.0 de **Cromaleta** en develop. La identidad es provisional por colisión con Folder Studio. El repositorio está en local, sin remoto, lanzamiento público ni firma de código. No fusionar con main sin el propietario.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release. 41 pruebas automatizadas del motor, catálogo, importación y reglas.
- Aplicación y restauración en NTFS temporal con Unicode, rutas largas, junction rechazada, conflicto externo, interrupción simulada, cancelación y resultados parciales. Comparación de la imagen resuelta por Windows.
- Ventana WPF real, español e inglés, modo claro y oscuro, edición de capas, deshacer y rehacer, presets, reglas, aplicación desde la interfaz, historial y restauración. Capturas y demostración reproducibles mediante scripts/Capture.ps1.
- ZIP autónomo, instalación aislada y desinstalación sin borrar un archivo ajeno. Pruebas mediante scripts/Test-Package.ps1.

## Para continuar

Leer [TASKS](TASKS.md), [QA](QA.md), [arquitectura](ARCHITECTURE.md) y [decisiones](DECISIONS.md). Los comandos se ejecutan desde la raíz con PowerShell 7. Si la máquina solo tiene el runtime, usar el SDK privado de .tools/dotnet como indica el README.

Faltan USB/exFAT, sincronización controlada y la matriz física de accesibilidad y DPI. Queda por ensayar el registro opcional del menú y los accesos del instalador normal en una cuenta desechable. Las caras admiten inclinación, cuatro radios, bisel, arrastre y formas superpuestas. No se han comparado todos los parámetros frente al binario comercial. Se recomienda una revisión de identidad antes de publicación. No hay integración automática de actualizaciones. El usuario puede indicar un repositorio de GitHub para consultar versiones manualmente.

El CLI Basic Memory está incompleto en el entorno. Se dejó la nota del proyecto directamente en su almacén local. La rama de Antigravity no contiene cambios que fusionar. Las contribuciones de texto revisadas están en develop.
