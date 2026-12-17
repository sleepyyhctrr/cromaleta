# Estado · 2026-12-14

**[Cromaleta 0.4.0](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.4.0)** presenta un rediseño completo de la interfaz de estudio, **30 nuevos modelos táctiles** (48 modelos físicos y 110 diseños totales en Biblioteca), **5 temas curados + Sistema** con **Croma vivo**, **Studio Floating** con barra auto-expandible al pasar el ratón, **Super Dock flotante** y **creación instantánea de carpetas con diseño** (`--new "%V"`, `Ctrl+N` y menú contextual del fondo de carpetas/Escritorio). Los ejecutables carecen de firma digital.

## Chino simplificado

La compilación Release terminó sin advertencias y pasaron las 118 pruebas automatizadas y la ejecución completa de Studio.QA. Para repetir las comprobaciones de idioma, ejecuta `dotnet run --project tools/Studio.QA -c Release -- --zh` en Windows. Se comprueban las preferencias anteriores, el cambio de idioma, los nombres del catálogo y la búsqueda en chino. Las capturas `library-zh` y `dark-zh` muestran la interfaz en los temas claro y oscuro. Queda pendiente revisar el escalado alto y el uso con lector de pantalla.

## Distribución mediante WinGet

- Pull Request oficial abierta en [microsoft/winget-pkgs#506485](https://github.com/microsoft/winget-pkgs/pull/506485) desde el [fork de WinGet](https://github.com/sleepyyhctrr/winget-pkgs) (`new-package/nirela-cromaleta-0.4.0`). Los 4 manifiestos de `Nirela.Cromaleta 0.4.0` pasaron `winget validate` (`v1.30.320`) y el SHA-256 coincide con el instalador oficial publicado.
- En el ensayo temporal en `windows-2025`, WinGet descargó, verificó el SHA-256 y lanzó `Cromaleta-0.4.0-win-x64-Setup.exe /S` correctamente, quedando pausado por el diálogo de SmartScreen (binario sin firmar). La rama temporal `verify/nirela-cromaleta-0.4.0` ya se eliminó del fork.
- **Acción humana pendiente:** revisar los comentarios del bot de **Microsoft CLA** en la PR #506485 y completar la firma personal del CLA si lo solicita. Una vez aprobada, comprobar con `winget show --id Nirela.Cromaleta --exact --source winget`.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **118 pruebas automatizadas** superadas (0 errores, 0 omitidas), incluyendo unicidad y cobertura a 24×24 px + ICO de 7 tamaños para los **48 modelos físicos** (10 base + 8 artesanales + **30 nuevos modelos táctiles** en `TactileModels.cs`, **110 diseños** totales en Biblioteca) y creación segura de carpetas con diseño (`Engine.CreateStyledFolder`, validación de nombres, no sobrescritura y deshacer).
- Rediseño UI v0.4 en `develop` (identidad propia de app de diseño sobre WPF): logotipo oficial 3D conservado, lienzo sin fatiga de bordes, **5 temas curados + Sistema** (*Carbón*, *Alabastro*, *Arena Nirela*, *Noche Índigo*, *Bosque*), **Croma vivo** adaptativo, botón compacto en la esquina superior derecha para **Modo compacto (Studio Floating)**, **barra lateral auto-expandible al pasar el ratón** sin desplazar la cuadrícula, **Super Dock flotante** configurable, popover rápido de UI, selector en vivo de fondo (*Auto / Exp. Oscuro / Exp. Claro*) y escala (*256 / 48 / 32 / 16 px*) en el Inspector, y **Nueva carpeta con diseño** (`--new "%V"`, clic derecho en fondo de carpeta/Escritorio vía `HKCU\Software\Classes\Directory\Background\shell\CromaletaNew`, `Ctrl+N` y botón en *Mis carpetas*).
- Microbenchmarks `Studio.QA --bench`: `Search 8` `6,39 ms` (`190,2 KiB`), `Edit 20` `0,40 ms` (`51,4 KiB`), `ICO with PNG` `0,01 ms` (`2,5 KiB`), `Grain 20` `0,06 ms` (`37,7 KiB`).
- Capturas WPF verificadas en varios temas e idiomas (`library`, `light`, `arena`, `floating`, `superdock`, `models`, `models-en`, `editor`, `layers`, `wheel`, `updates`, `small`, `motion-settings`) verificando los 48 modelos físicos, los 13 materiales, memoria privada (`115,1 MiB`), árbol de 1 001 carpetas (`311 ms`), lote de 50 carpetas (`797 ms` aplicar / `219 ms` revertir) y restauraciones exactas.
- Paquetes 0.4.0 (`Setup.exe` y `Portable.zip`) validados con `scripts/Test-Package.ps1` y `scripts/Test-Update.ps1` en directorios temporales aislados (rechazo de ZIP alterado, ciclo `0.4.0 → v0.4.1 → 0.4.0 → v0.4.1`, GUI, CLI y conservación de datos portables tras desinstalación).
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
