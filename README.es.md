<p align="center">
  <img src="docs/images/banner-es.png" width="100%" alt="Cromaleta — Tus carpetas, a tu manera.">
</p>

<p align="center">
  <a href="README.md">English</a> · <strong>Español</strong> · <a href="docs/GUIDE.zh-CN.md">简体中文</a>
</p>

**Reconoce tus carpetas de Windows 10 y 11 de un vistazo.** Elige un diseño, ajústalo y revisa cómo quedará cada destino antes de aplicar el cambio. La personalización permanece al cerrar la aplicación.

[Guía de uso](docs/GUIDE.md) · [Hoja de ruta](docs/ROADMAP.md) · [Arquitectura](docs/ARCHITECTURE.md) · [Pruebas y límites](docs/QA.md) · [Rendimiento](docs/PERFORMANCE.md) · [Recuperación](SECURITY.md) · [MIT](LICENSE) · [Apoyar en Ko-fi](https://ko-fi.com/sleepyyhctrr)

![Edición de stickers sobre una carpeta en Atelier](docs/images/1.2-atelier-stickers.png)

[Probar la demo](https://sleepyyhctrr.github.io/cromaleta/es/) · [Galería de packs](https://sleepyyhctrr.github.io/cromaleta/packs/es/) · [Descargas y sumas de comprobación](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.2.0)

## 1.2.0 · The Design Update

Abre el estudio desde Inicio, ajusta el degradado sobre la carpeta y combina hasta ocho stickers. Pulsa `F` en el estudio para concentrarte en el diseño o `Espacio` sobre una ficha de la biblioteca para ampliarla. Antes de aplicar, comprueba el resultado en cuatro vistas simuladas del Explorador.

Al actualizar puedes **Explorar Atelier** o **Mantener mi interfaz**. Puedes volver a Clásico desde Ajustes. Guarda tus diseños como presets para conservarlos entre sesiones. Haz una copia de seguridad antes de volver a una versión anterior, porque al guardar con el editor antiguo puedes perder stickers adicionales.

## Comunidad e idiomas

Puedes abrir **Packs comunitarios** desde Biblioteca o Presets. [Descarga un pack o comparte el tuyo](https://sleepyyhctrr.github.io/cromaleta/packs/es/) mediante una propuesta en GitHub. Para importar uno, elige **Presets → Importar pack** y revisa los diseños.

Gracias a [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/pull/5) por la traducción al chino simplificado y la búsqueda en tres idiomas. Prueba **Ajustes → Idioma → 简体中文**. Busca «Música», «Music» o «音乐» sin cambiar de idioma.

**Parche 1.1.1.** corrige que el Explorador siguiera mostrando la vista previa antigua de la carpeta en iconos medianos y grandes después de aplicar un diseño ([#6](https://github.com/sleepyyhctrr/cromaleta/issues/6)). Gracias a [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/issues/6) por el informe y la reproducción.

**Guías y prensa** · [Cómo cambiar el icono de una carpeta en Windows 11](https://sleepyyhctrr.github.io/cromaleta/es/guias/cambiar-icono-carpeta-windows-11/) · [Sala de prensa](https://sleepyyhctrr.github.io/cromaleta/es/prensa/) · [简体中文官网](https://sleepyyhctrr.github.io/cromaleta/zh/)

## Instalar

[![Descargar en Microsoft Store](https://get.microsoft.com/images/es-es%20dark.svg)](https://apps.microsoft.com/detail/9P7XBX272WJV)

**Cromaleta 1.2.0** está disponible para Windows 10 x64 (1809 o posterior) y Windows 11 x64. Los paquetes del instalador y del ZIP portable se publican en [GitHub Releases](https://github.com/sleepyyhctrr/cromaleta/releases) sin firma digital. La edición de [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) es un paquete MSIX independiente firmado por Microsoft. La ficha puede tardar en reflejar la versión de GitHub.

- **Microsoft Store (recomendado)**. Instala y actualiza automáticamente desde [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) con firma oficial de Microsoft. En la edición de Store las actualizaciones las gestiona la Store y Windows no permite registrar el menú contextual clásico del Explorador, así que crea carpetas con diseño desde **Mis carpetas** o con `Ctrl+N`.
- **Instalador**. Ejecuta `Cromaleta-1.2.0-win-x64-Setup.exe` sin permisos de administrador. Si ya tienes la edición instalada desde GitHub, actualiza desde la aplicación. Para volver a usar el instalador, cierra Cromaleta y desinstala primero la versión anterior desde Aplicaciones instaladas. Se conserva el historial local.
- **Portable**. Extrae `Cromaleta-1.2.0-win-x64-Portable.zip` en una carpeta nueva. Para guardar el historial y los ajustes en `data` junto a la aplicación, crea un archivo vacío llamado `portable.flag` junto a `Cromaleta.exe` **antes de abrirlo por primera vez**. Sin el marcador, se usa `%LOCALAPPDATA%\Cromaleta`. Cambiar de modo no traslada los datos existentes.
- **Actualizaciones integradas**. En las ediciones instalada y portable, Cromaleta detecta nuevas versiones en GitHub Releases (desactivable en Ajustes), comprueba el SHA-256 y prueba el arranque en una ranura separada antes de activar la nueva versión, permitiendo volver a la anterior con un clic.
- Comprueba los SHA-256 con `Get-FileHash` y `SHA256SUMS.txt`. Los paquetes directos de GitHub carecen de firma digital; la edición de Microsoft Store está firmada por Microsoft. Verifica siempre su procedencia.

**Compatibilidad y alcance de la validación.** El objetivo de plataforma es Windows 10 x64 (1809 o posterior) y Windows 11 x64. La validación funcional, de Shell, paquetes y rendimiento se realizó en Windows 11; las pruebas de política de presentación para las compilaciones 17763 (Windows 10 1809) y 19045 (22H2) se ejecutaron también en Windows 11. La prueba física en un equipo Windows 10 sigue pendiente. Consulta [pruebas y límites](docs/QA.md).

## Primer cambio

1. Crea una carpeta vacía de prueba y suéltala en Cromaleta.
2. En **Biblioteca**, elige uno de los **70 diseños con siluetas distintas** o importa una imagen. El editor ofrece **85 formas** (75 modelos físicos y 10 siluetas base), **13 materiales** y **355 símbolos**.
3. Pulsa **Aplicar cambios**. Revisa los destinos, las excepciones y los avisos de iconos anteriores. Confirma la operación.
4. Abre **Historial** y usa la flecha de restauración para recuperar el estado anterior.

Para crear una carpeta con diseño, pulsa `Ctrl+N`. En las ediciones de GitHub puedes activar **Ajustes → Explorador de Windows → Añadir acceso**. Después haz clic derecho en un espacio vacío del Explorador y elige **Nueva carpeta con Cromaleta**. En Windows 11 está en **Mostrar más opciones**.

La aplicación guarda un pequeño ICO oculto dentro de cada destino y modifica su desktop.ini. Los archivos de trabajo del directorio quedan fuera de la operación. Mantén la carpeta local de datos para poder deshacer. Si otra herramienta cambia el INI o el ICO, revisa el conflicto y conserva ambas versiones.

Al aplicar y al deshacer, Cromaleta libera primero el diario y los handles de la carpeta y envía después notificaciones síncronas al Explorador (`SHCNE_UPDATEDIR` y `SHCNE_UPDATEITEM` con `SHCNF_FLUSH` sobre la carpeta, y `SHCNE_UPDATEDIR` sobre el padre). Al aplicar, además, pide al Shell que relea la carpeta (`SHGetSetFolderCustomSettings`) para que las vistas medianas y grandes descarten una vista previa cacheada; así el icono se actualiza sin reaplicar ni reiniciar Explorer. En rutas de 260 caracteres o más se omite esa llamada y queda el refresco estándar por notificaciones. Si la carpeta original de una entrada de Historial se ha movido, su volumen no coincide o otra carpeta ocupa ahora su ruta, la fila aparece en gris con el estado **«Carpeta movida · restaurar a mano»** / **«Folder moved · restore manually»** y sin botón de restaurar; devuelve la carpeta original a su ruta primitiva conservando su identidad para desbloquear el deshacer exacto. Deshacer nunca escribe en una carpeta distinta.

En un repositorio Git local, Cromaleta intenta añadir `desktop.ini` y `cm-*.ico` a `.git/info/exclude` (de forma idempotente y conservando el contenido existente, también en worktrees enlazados). Las reglas locales se conservan al deshacer. Cromaleta omite los metadatos ambiguos o enlazados, respeta `.gitignore` y nunca ejecuta Git.

## Herramientas

- **355 símbolos buscables** (55 composiciones originales + 300 símbolos MIT de Tabler traducidos al español, con estilo contorno, relleno y ajuste adaptativo en tamaños pequeños), favoritos, presets editables, **Mis iconos** reutilizables y packs `.cromapack`. Explora la [galería pública de packs](https://sleepyyhctrr.github.io/cromaleta/packs/) ([español](https://sleepyyhctrr.github.io/cromaleta/packs/es/)).
- **Biblioteca curada y editor profundo**: **70 diseños con siluetas distintas**, todos con modelo físico, sin duplicados de silueta ni variantes de color repetidas y sin símbolo plano superpuesto por defecto. El editor reúne **85 formas**: **10 siluetas base** y **75 modelos físicos** (**37 objetos táctiles**, **30 táctiles clásicos** y **8 artesanales**), además de **13 materiales** (Lisa, Grano, Rayas, Puntos, Malla, Magma volcánico, Hielo ártico, Nebulosa estelar, Madera, Cuero, Metal cepillado, Fibra de carbono y Aurora boreal), acabados y los 355 símbolos. La revisión elimina iconos de taza e incluye rediseños como **Finanzas** (sobre con billete), **Facturas** (carpeta de facturas con sello), **Referencias** (muestrario de color) y **Ahorro** (hucha de cerámica). El editor también incluye la paleta de pintor y el cañón de confeti.
- **UI de estudio de diseño personalizable**: **5 temas curados + Sistema** (*Carbón*, *Alabastro*, *Arena Nirela*, *Noche Índigo*, *Bosque*), **Croma vivo** adaptativo al color de la carpeta activa, **Modo compacto (Studio Floating)** con botón rápido arriba a la derecha (`Ctrl+B`), **barra lateral auto-expandible al pasar el ratón** y **Super Dock flotante** panorámico. El Inspector permite alternar en vivo el fondo de simulación (*Auto / Exp. Oscuro / Exp. Claro*) y la escala (*256 / 48 / 32 / 16 px*).
- **Crear carpetas con diseño al instante**: menú contextual opcional en el fondo de cualquier carpeta o del Escritorio (**Nueva carpeta con Cromaleta**, `--new "%V"`), atajo `Ctrl+N` y diálogo rápido con Presets primero, recoloración instantánea, validación estricta del nombre, creación atómica sin sobrescribir y registro automático en Historial.
- **Rueda cromática y paletas con armonías** (Monocromática, Análoga, Complementaria, Triádica y Tetrádica de 2 a 12 tonos), colores HEX/RGB/HSL, degradados, texturas, acabados, capas, **modo Carátula (Cover Art)** y reparto de paletas en lote.
- **Explorador de árbol virtualizado**, **Tema global** reversible para carpetas ya estilizadas, **14 detectores de stack de proyecto** en Reglas inteligentes, **Auto-carátulas** (`Mis carpetas` y `cromactl cover`) y **Quick Paint** (`--quick <carpeta>` o `Ctrl+Q`).
- **Simulador de Explorador de Windows** (claro/oscuro en 16, 24, 48 y 96 px), entrada PNG, JPG, ICO y [SVG estático ampliado](docs/ARCHITECTURE.md) (degradados locales y transformaciones sin scripts ni red), y salida PNG de 512 px e ICO de 7 resoluciones (16–256 px).
- **Integración nativa y ayuda**: español, inglés y chino simplificado (con búsqueda multilingüe), compatibilidad con Windows 10 y 11 (esquinas redondeadas DWM solo en Windows 11, barra de título oscura compatible e iconos Segoe MDL2 en Windows 10; Segoe UI Variable y Fluent Icons con respaldo en Windows 11), animaciones **Sistema / Fluidas / Reducidas**, buscador de comandos (`Ctrl+K`), menú contextual opcional por usuario (Estudio + Quick Paint + Nueva carpeta), modo portable `portable.flag` y **actualizador integrado con verificación SHA-256 y rollback**. En **Ajustes → Ayuda y comentarios** puedes reportar un problema con un borrador revisable que solo incluye versión, canal y compilación de Windows, proponer una idea o valorar la edición de Store; no se envía nada hasta que tú lo publicas.

Sin cuentas, suscripciones, anuncios, telemetría ni agente residente. Las funciones de la aplicación son locales y funcionan sin conexión; las consultas a GitHub Releases pueden desactivarse en Ajustes y nunca descargan nada sin tu confirmación.

![Recorrido de la interfaz real](docs/images/demo.gif)

<details><summary>Más capturas de la ventana</summary>

![Studio Floating con Croma vivo](docs/images/floating.png)
![Super Dock flotante panorámico](docs/images/superdock.png)
![Tema claro Alabastro](docs/images/light.png)
![Tema Arena Nirela](docs/images/arena.png)
![Nueva carpeta con diseño](docs/images/new-folder.png)
![Editor](docs/images/editor.png)
![Capas](docs/images/layers.png)
![Escala compacta en inglés](docs/images/small.png)
![Rueda cromática y paletas](docs/images/wheel.png)
![Modelos táctiles y físicos](docs/images/models.png)
![Actualizaciones integradas y animaciones](docs/images/updates.png)
![Quick Paint](docs/images/quick.png)
![Historial y carpetas movidas](docs/images/history-moved.png)

</details>

## Compilar y probar

Usa PowerShell 7 y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) indicado en `global.json` (se verificó con el SDK 10.0.405). Con el SDK disponible en `PATH`, desde la raíz del proyecto ejecuta lo siguiente.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
dotnet run --project tools/Studio.QA -c Release
dotnet run --project src/Studio.App -c Release
```

La primera restauración requiere acceso a NuGet o una caché completa. El programa publicado funciona sin red. Para compilar los paquetes y el MSIX, consulta [distribución](docs/RELEASE.md).

## Estado

Publicado en abierto en [sleepyyhctrr/cromaleta](https://github.com/sleepyyhctrr/cromaleta) bajo licencia MIT. La validación local en Windows 11 cubre NTFS, **159 pruebas automatizadas**, [comparativa de rendimiento](docs/PERFORMANCE.md), actualización/rollback aislado, la Shell de Windows y la generación de ZIP, instalador y MSIX. Las pruebas de política de presentación para Windows 10 1809 y 22H2 se ejecutaron en Windows 11; quedan pendientes la prueba física en Windows 10, los medios USB/exFAT, las carpetas sincronizadas, la accesibilidad, los escalados de pantalla, la aprobación de `winget` y la firma digital de los paquetes directos de GitHub. El modelado admite hasta ocho formas entre ambos paneles. El proyecto no afirma paridad completa con todas las variantes de editores comerciales.

La [comparativa de rendimiento](docs/PERFORMANCE.md) documenta tanto las mejoras como sus límites: ocho cambios de búsqueda con la cola de WPF procesada entre teclas bajaron de 53,1 a 8,7 ms; seleccionar cinco diseños pasó de 60,7 a 16,7 ms; el clic con animación se redujo de 15,03 a 6,85 ms. La ráfaga sintética de filtrado alcanzó 111,1×, pero no mide la velocidad de toda la aplicación. No se demostró ahorro de memoria en reposo ni de tamaño de distribución, y las pruebas de Windows 10 se limitaron a políticas de presentación ejecutadas en Windows 11.

Si Cromaleta te ahorra tiempo y quieres apoyar el desarrollo, puedes invitarme a un café en Ko-fi:

[![Apoyar en Ko-fi](https://img.shields.io/badge/Ko--fi-Apoyar%20el%20proyecto-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/sleepyyhctrr)

[Investigación independiente](docs/RESEARCH.md) · [Contribuir](CONTRIBUTING.md) · [Créditos](THIRD_PARTY.md) · [Cambios](CHANGELOG.md)
