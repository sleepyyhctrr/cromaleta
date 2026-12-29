# Registro compartido

|Entrega|Responsable|Depende de|Aceptación y estado|
|---|---|---|---|
|0 · Entorno, referencia, colisión de nombre|Codex|Material público|Consultadas ficha, cinco imágenes, publicaciones y alternativas de stack. Sin prueba del binario ajeno|
|0 · Direcciones de producto|Antigravity y Codex|Brief limpio|Tres SVG revisados y documentados. Elegida Prism|
|1 · Metadatos y protección|Codex|Win32|ICO real reconocido por Shell y restauración exacta en temporales. Revisado por Antigravity|
|1 · Pruebas INI|Copilot, integración Codex|Contrato WithIcon|Casos adaptados y ejecutados. Corregido el fallo de BOM|
|2 · Ventana, navegación y temas|Codex|Conceptos y motor|Recorrido automatizado de la ventana y capturas reales en dos tamaños|
|3 · Catálogo y editor|Codex|Vectores y WIC|64 miniaturas distintas por hash, 7 niveles ICO, 4 formatos de entrada, capas y packs. Caras y esquinas independientes, ocho formas. Sin comprobación exhaustiva frente al binario comercial|
|4 · Reglas y CLI|Codex|Plan confirmado|Seis tipos de regla, previsualización, historial y restauración comprobados|
|4 · Menú y versiones|Codex|HKCU y destino de publicación|Controles implementados. Pendiente ensayo del menú en cuenta desechable y repositorio oficial|
|5 · QA local y optimización|Codex y Antigravity|Release x64|42 pruebas superadas, microbenchmarks en Studio.QA --bench y verificación del recorrido en NTFS. Ver QA.md|
|5 · QA externa|Laboratorio sin asignar|Medios de prueba y permiso de sincronización|Pendiente. Criterios en handoffs/COMPATIBILITY.md|
|6 · Distribución privada|Codex|Pruebas|Instalador y ZIP con hashes. Prueba aislada del ciclo de instalación y retirada|
|6 · Publicación|Propietario y Antigravity|Autorización confirmada|Repositorio público `sleepyyhctrr/cromaleta`, CI en GitHub Actions y release v0.1.0 publicada|
|7 · v0.2.0 Visual Power|Antigravity|v0.1.0 en main|Cover Art, Auto-carátulas (+ CLI), Quick Paint, Simulador Explorer, modo portable `portable.flag` y comprobador manual de Releases. 45/45 pruebas + QA + paquetes|
|8 · v0.3.0 Issue #1 + Catálogo + Actualizador|Codex y Antigravity|v0.2.0 en main|300 iconos Tabler MIT, 10 siluetas (Windows 11), rueda cromática y paletas, Mis iconos, SVG ampliado, árbol virtualizado, tema global, 14 stacks, animaciones configurables y `Studio.Updates` con rollback. 115/115 pruebas, `--bench`, `--motion`, `Test-Package` y `Test-Update` superados en `feature/v0.3.0`. Publicada en GitHub|
|9 · v0.3.1 Logo|Codex con arte aportado por el proyecto|v0.3.0 y canal estable|Marca compacta y completa, paquete comprobado desde la versión anterior en una copia aislada. 115/115 pruebas. Ver STATUS.md.|
|10 · v0.3.2 Optimización y modelos táctiles|Antigravity|v0.3.1 en main|GPU por defecto, caché LRU en Painter/ICO, galería 52× más rápida al filtrar, 8 modelos físicos táctiles, 8 materiales procedimentales, 80 diseños en Biblioteca y aviso inicial refinado. 116/116 pruebas, `--bench`, QA, paquetes y actualización aislada.|
|11 · v0.4.0 Rediseño UI + 30 modelos táctiles + Nueva carpeta|Antigravity|v0.3.2 en main|Rediseño UI de estudio, 5 temas + Sistema, Croma vivo, Studio Floating + hover sidebar + Super Dock configurables, 30 nuevos modelos táctiles (48 modelos / 110 diseños), Nueva carpeta con diseño (`--new`, `Ctrl+N`, menú contextual en fondo). 118/118 pruebas, `--bench` (`Search 8` 6,39 ms, `Edit 20` 0,40 ms), `--motion`, QA, paquetes y actualización aislada.|
|12 · Preparación de 1.0.0|OpenCode|v0.4.0|Primer ensayo de paquetes y regresión del refresco de Explorer antes de la integración del catálogo.|
|13 · Integración de 1.0.0|Equipo de Cromaleta|12 y biblioteca táctil|70 diseños, 355 símbolos buscables y 85 siluetas. Interfaz, rendimiento, historial, protección de Git, ayuda, Windows 10 y MSIX integrados. 142/142 pruebas correctas. [Resultados](QA.md) y [seguimiento](STATUS.md).|
|14 · 1.1.0|yaoiyiXu y equipo de Cromaleta|13|Chino simplificado, búsqueda multilingüe, acceso a packs y recuperación ante conflictos de guardado. [Pruebas](QA.md) y [mantenimiento](ROADMAP.md).|
|15 · 1.1.1|Equipo de Cromaleta|14|Corrección de la vista previa cacheada del Explorador (issue #6, informe de yaoiyiXu), 159/159 pruebas, paquetes y actualización aislada verificados. [Resultados](QA.md) y [estado](STATUS.md).|
|16 · Mantenimiento de refresco y empaquetado|OpenCode y Codex|15|Refresco del Explorador con bloqueo y pin de `desktop.ini`, conflicto ajeno preservado, 163/163 pruebas, validación de checksums/MSIX y scripts de empaquetado en CI. [Estado](STATUS.md).|
|17 · Acento de interfaz e inspector|Codex con dos revisiones de DeepSeek V4.1 Flash|16 y rama local de diseño|Color estable al editar, selector compartido, 42 combinaciones verificadas, inspector compacto, 177 pruebas y [recorrido de QA](QA.md). Pendientes Windows 10 físico y varios factores de escala.|
|18 · Estudio y biblioteca reversibles|Codex con DeepSeek V4.1 Flash en traducción y diseño de pruebas|17 y cuadrícula recuperada|Tres distribuciones WPF, selección clásica, HSL por punto de color, edición directa y atajos. Validación con [QA](QA.md). Pendientes el arrastre físico entre paneles, DPI mixto y Windows 10 físico.|
|19 · Atelier 01|Codex con DeepSeek V4.1 Flash para geometría y pruebas|18|Lienzo estable, modelos, muestras, tamaños, degradado y deshacer validados. Copia portable separada y parche reversible.|
|20 · Inicio y Atelier 02|Codex con DeepSeek V4.1 Flash para operaciones de stickers y pruebas|19|Inicio configurable, stickers múltiples, bloqueo de posición, simulación y aislamiento de QA. Ver [QA](QA.md) para el estado y las limitaciones.|
|21 · The Design Update 1.2.0|Codex con DeepSeek V4.1 Flash en traducción y revisión de QA|20 y PR 8|Bienvenida, perfil previo, distribución y reversión comprobados. Ver [QA](QA.md) y [estado](STATUS.md).|
|22 · The Trust Update 1.3.0|Atlas, con Vulcano y Forge en implementación y Sentinel en revisión|21|Icono visible, deshacer tras renombrar, fecha, copias, desinstalación, actualizador, accesibilidad y web. Ver [QA](QA.md) y [estado](STATUS.md).|
|23 · 1.4.0 · The Material Update|Equipo de Cromaleta|22|Nueve materias iluminadas (`Studio.Lumen`), luz en directo, Máquina del tiempo de carpetas (`TimeMachine`, `TimePage`) y página **Ideas** (Frase, Familia y Anillos) sobre Atelier. Retirados Punteros, Mundos y cambios de Windows (conservados en `genesis-con-mundos`). 655 pruebas y 17 recorridos de QA en verde.|
|23 · Beyond Windows|Atlas, con Forge y auditoría de Sentinel|1.3.0|Linux completo con la misma fuente, motor transaccional propio, menús, paquetes y CI preparado. Pendiente ejecutar en un Mac. [Estado](STATUS.md).|
|24 · 1.5.0|Equipo de Cromaleta|23|Linux x64 en beta, correcciones de la vuelta atrás y mensajes en 13 idiomas. [Estado](STATUS.md)|
