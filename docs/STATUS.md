# Estado · 2026-12-14

**[Cromaleta 0.3.2](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.2)** optimiza el motor de render, la galería y el empaquetado respecto a [0.3.1](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.1) (GPU por defecto en uso real, caché LRU en `Painter`/`Ico`, búsqueda en galería 52× más rápida, edición 78× más rápida y paquetes sin `.pdb`), e incorpora **8 modelos físicos táctiles** (`Vault`, `Folio`, `Pouch`, `Tray`, `Satchel`, `Clip`, `Buckle`, `Prism`), **8 materiales procedimentales** (`Magma`, `Arctic`, `Nebula`, `Wood`, `Leather`, `Brushed`, `Carbon`, `Aurora`) y 16 diseños artesanales y elementales al inicio de la Biblioteca (80 en total). Los ejecutables carecen de firma digital.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **116 pruebas automatizadas** superadas (0 errores, 0 omitidas).
- Microbenchmarks `Studio.QA --bench`: `Search 8` `7,50 ms` (`184 KiB`), `Edit 20` `0,39 ms` (`51,1 KiB`), `ICO with PNG` `0,01 ms` (`2,5 KiB`), `Grain 20` `0,06 ms` (`37,7 KiB`).
- Capturas WPF en ambos temas e idiomas (`library`, `light`, `models`, `models-en`, `editor`, `layers`, `wheel`, `updates`, `small`) verificando los 18 modelos físicos, los 13 materiales, el aviso inicial refinado (`Aplicar a carpeta` / `Historial`), árbol de 1 001 carpetas, lote de 50 carpetas y restauraciones.
- Paquetes 0.3.2 (`Setup.exe` y `Portable.zip`) validados con `scripts/Test-Package.ps1` y `scripts/Test-Update.ps1` en directorios temporales aislados (rechazo de ZIP alterado, ciclo `0.3.2 → v0.3.3 → 0.3.2 → v0.3.3`, GUI, CLI y conservación de datos portables tras desinstalación).
- Guía didáctica interactiva local generada en `artifacts/Cromaleta-por-dentro.html` (no rastreada en Git).

## Difusión y mantenimiento

La rama `gh-pages` publica la demo interactiva en [español](https://sleepyyhctrr.github.io/cromaleta/es/) e [inglés](https://sleepyyhctrr.github.io/cromaleta/). Se verificaron los 25 recursos públicos y los controles de la demo. Con cada versión estable hay que revisar en ambos idiomas los enlaces del instalador, el ZIP portable, las sumas de comprobación y los metadatos de versión.

Se publicaron el [anuncio](https://github.com/sleepyyhctrr/cromaleta/discussions/2) y el [ejemplo técnico de WPF](https://github.com/dotnet/wpf/discussions/12215). La [solicitud a LiteCatalog](https://github.com/litecatalog/AppsDB/issues/9) está pendiente de revisión.

En `develop` se refinó el aviso inicial de la Biblioteca para nombrar explícitamente los controles visibles (`Aplicar a carpeta` / `Apply to folder` e `Historial` / `History`) y verificar su descarte persistente en `Studio.QA` en ambos idiomas. También se añadieron **8 modelos físicos táctiles** (`Vault`, `Folio`, `Pouch`, `Tray`, `Satchel`, `Clip`, `Buckle`, `Prism`), **8 materiales procedimentales en alta resolución** (`Magma`, `Arctic`, `Nebula`, `Wood`, `Leather`, `Brushed`, `Carbon`, `Aurora`), 16 diseños artesanales y elementales al frente de la Biblioteca (80 diseños únicos en total) y optimizaciones de motor y UI: aceleración GPU por defecto en ejecución real, pinceles y transformaciones congeladas, caché LRU para `Painter.Draw` e `Ico`, `Palette` sin LINQ, `ItemHeight` fijo en galería y eliminación de símbolos de depuración (`.pdb`) en `Package.ps1`. El kit local del primer mes (`artifacts/Mes-01/`, fuera de Git) reúne el kit definitivo de Nirela, los vídeos cortos de 18 s, los borradores de WinGet (`Nirela.Cromaleta`), las notas de firma gratuita, el protocolo de 10 usuarios y los borradores de redes/Reddit.

Piloto local en `artifacts/Contratos-Cromaleta/LEEME.md`, fuera de Git. Comprobó nueve reglas de dependencias y comportamiento con 36 casos de la batería de 115. Detectó dos errores introducidos en una copia temporal del manifiesto. Sin instalación de AEL ni cambios en la aplicación.

## Experimento local de entregas

Se preparó un kit de prensa de prueba en `artifacts/Cromaleta-Prensa-0.3.1.zip` con cuatro carpetas personalizadas desde la CLI portable y una portada HTML bilingüe independiente. En este Windows 11, tras extraer el ZIP local mediante Shell y NanaZip, los cuatro iconos devueltos por Windows coincidieron con los originales. Con `ZipFile.ExtractToDirectory` de .NET se perdió el atributo de solo lectura de las carpetas y Windows mostró los cuatro iconos genéricos. En los tres casos se conservaron los 22 archivos y se comprobaron los 13 destinos relativos. Queda por probar la descarga desde Internet y la recepción en otros equipos. El concepto interactivo en `artifacts/Cromaleta-Entregas.html` es una propuesta para evaluar. La generación de entregas sigue fuera de la aplicación y de la hoja de ruta aprobada.

## Para continuar

El actualizador conserva el lanzador original. Al actualizar desde 0.3.0, el acceso directo de Windows puede conservar el icono anterior. Comprobar la versión en Ajustes. Siguen pendientes pruebas físicas externas (USB/exFAT, sincronización y multimonitor 150 %/200 % DPI) y la firma digital de binarios. Ver dirección próxima en [ROADMAP.md](ROADMAP.md).
