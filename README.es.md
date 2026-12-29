<p align="center">
  <img src="docs/images/banner-es.png" width="100%" alt="Cromaleta — Tus carpetas, a tu manera.">
</p>

<p align="center">
  <a href="README.md">English</a> · <strong>Español</strong> · <a href="docs/GUIDE.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <a href="#consigue-cromaleta"><strong>Descargar para Windows</strong></a> ·
  <a href="https://sleepyyhctrr.github.io/cromaleta/es/">Probar la demo</a> ·
  <a href="#packs-comunitarios">Packs comunitarios</a> ·
  <a href="#compilar-y-contribuir">Compilar desde el código</a>
</p>

![Edición de stickers sobre una carpeta en Atelier](docs/images/1.2-atelier-stickers.png)

Cromaleta es un editor gratuito y de código abierto de iconos de carpeta para Windows. Diseña iconos sin conexión, míralos al tamaño real y deshaz los cambios desde la **Máquina del tiempo**. Tus iconos siguen visibles al cerrar la aplicación. Sin cuenta, telemetría ni servicio en segundo plano.

## Novedades de la 1.4.0 · The Material Update

Cromaleta sigue dedicada únicamente a iconos de carpeta, con Atelier como interfaz; los diseños y stickers de la 1.x se dibujan igual salvo que elijas una materia iluminada.

- **Nueve materias iluminadas** para las carpetas (satén, cristal, acero, cuero, magma, cera, madera, porcelana y papel) en las 109 formas, calculadas en local en CPU con luz en directo y disponibles en `cromactl` como `<id>+<materia>`.
- **Tus fotos**: suelta una imagen en el Estudio para llenar el frente de la carpeta, asomar por encima recortada o ser uno de sus ocho stickers. Todo se hace en tu equipo.
- **Más de 4.200 stickers y todos los emojis**: busca en tu idioma y pega hasta ocho en una carpeta, sin conexión.
- **13 idiomas sin conexión**: español, inglés, chino simplificado y tradicional, alemán, francés, italiano, portugués de Brasil, polaco, turco, japonés, coreano y ruso.
- **Estantería «Mis carpetas» y revisión antes → después**: selecciona cientos de carpetas como en el Explorador, fija diseños propios por carpeta y revisa miniaturas antes → después con avisos claros antes de escribir nada.
- **Vestir todo**: elige una carpeta y recibe un diseño a juego para cada una de las que contiene, en seis estilos. Lo revisas antes, cambias la que quieras y lo quitas todo de una vez.
- **Máquina del tiempo** para carpetas: recorre en una línea temporal todos los lotes aplicados sin escribir nada, vuelve a cualquier momento o usa **Dejarlo todo como antes**, siempre con confirmación previa y respetando las carpetas cambiadas por otros programas.
- **Ideas**: tres formas locales y sin conexión de crear un diseño de carpeta — una **Frase** en español, inglés o chino simplificado, una **Familia** de variaciones que evoluciona con lo que eliges, y **Anillos** dibujados bajo petición a partir de las fechas de modificación de los archivos de una carpeta.
- **Sin comprobar todavía**: Windows 10 físico, lector de pantalla, contraste alto activado en Windows, varias pantallas con escalas distintas, unidades FAT/exFAT e instalación/desinstalación desde Microsoft Store. Consulta [QA.md](docs/QA.md).

## Consigue Cromaleta

[![Descargar en Microsoft Store](https://get.microsoft.com/images/es-es%20dark.svg)](https://apps.microsoft.com/detail/9P7XBX272WJV)

[**Versión 1.5.0**](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.5.0) · Windows 11 x64 y Windows 10 x64 (1809 o posterior) · 13 idiomas

**The Trust Update** mantiene reversibles todos los cambios. Deshacer sigue a las carpetas que renombras o mueves en la misma unidad, se conserva el orden por fecha y puedes devolver cualquier carpeta al icono normal de Windows. También puedes restaurar una copia de tu historial.

**Atelier** es donde diseñas. Abre **Inicio**, ajusta un degradado directamente sobre la carpeta y apila hasta ocho stickers. Trabaja con el lienzo AMOLED y elige entre siete acentos de interfaz. Pulsa `F` en el estudio para Enfoque o `Espacio` sobre un diseño de la biblioteca para la Vista rápida. Compara el resultado en cuatro vistas simuladas del Explorador antes de aplicarlo.

Guarda tus diseños como presets para conservarlos entre sesiones. Haz una copia de los diseños nuevos antes de volver a una versión anterior, porque los editores antiguos pueden descartar stickers adicionales al guardar. [Ver los cambios](CHANGELOG.md).

**Guías y prensa** · [Cómo cambiar el icono de una carpeta en Windows 11](https://sleepyyhctrr.github.io/cromaleta/es/guias/cambiar-icono-carpeta-windows-11/) · [Sala de prensa y kit de medios](https://sleepyyhctrr.github.io/cromaleta/es/prensa/) · [简体中文官网](https://sleepyyhctrr.github.io/cromaleta/zh/)

- **[Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV)** · Microsoft firma y actualiza esta edición. Comprueba la versión y los requisitos en la ficha de Store antes de instalar. Usa **Mis carpetas** o `Ctrl+N` para crear una carpeta con diseño. El menú contextual clásico del Explorador no está disponible en esta edición.
- **[Instalador](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-win-x64-Setup.exe)** · Instala para tu cuenta de Windows sin permisos de administrador. ¿Ya usas la edición del instalador de GitHub? Actualiza desde la aplicación. Si tienes la 1.4.0, ejecuta este instalador: cierra antes Cromaleta y él mismo sustituye la versión anterior. Se conservan tu biblioteca y el historial.
- **[ZIP portable](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-win-x64-Portable.zip)** · Extrae en una carpeta nueva. Para guardar los ajustes y el historial en la carpeta `data` contigua, crea un archivo vacío `portable.flag` junto a `Cromaleta.exe` **antes del primer inicio**. Si no, Cromaleta usa `%LOCALAPPDATA%\Cromaleta`. Cambiar de modo no traslada los datos existentes.
- **Linux x64 (beta)** · [AppImage](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.AppImage), [.deb](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.deb), [.rpm](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.rpm) o [.tar.gz](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.tar.gz) · El mismo estudio y la Máquina del tiempo para las carpetas de GNOME, KDE, Cinnamon, MATE y Xfce. Pruébala antes con una carpeta que no te importe. [Qué funciona en cada escritorio](docs/BEYOND_WINDOWS.md).

> [!IMPORTANT]
> **Las descargas de GitHub no están firmadas.** Antes de ejecutar cualquiera, compara su hash SHA-256 obtenido con `Get-FileHash` de PowerShell con [SHA256SUMS.txt](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/SHA256SUMS.txt).

<details>
<summary>Actualizaciones y compatibilidad con Windows</summary>

Los dos paquetes de GitHub incluyen .NET y la herramienta de línea de comandos `cromactl`. Puedes desactivar la comprobación de actualizaciones en **Ajustes**. Las descargas requieren tu aprobación. Cromaleta verifica el hash y prueba la nueva versión en una carpeta aparte antes de activarla. Puedes volver a la versión anterior.

Las pruebas se hicieron en Windows 11. Las comprobaciones de presentación de Windows 10 se ejecutaron en ese mismo equipo. La prueba en un equipo Windows 10 físico sigue pendiente. Consulta [resultados y límites](docs/QA.md).

</details>

## Pruébalo en una carpeta

1. Arrastra a Cromaleta una carpeta local nueva y vacía.
2. Elige un diseño en **Biblioteca**. Pulsa `Ctrl+P` para verlo en las vistas clara y oscura del Explorador.
3. Selecciona **Aplicar cambios**, revisa el destino y los avisos, y confirma.
4. Abre la **Máquina del tiempo**, elige el momento anterior al cambio y pulsa **Volver aquí** para recuperar el icono original.

<p align="center">
  <img src="docs/images/shell-before.png" alt="Carpeta amarilla original">
  &nbsp; → &nbsp;
  <img src="docs/images/shell-applied.png" alt="Carpeta violeta personalizada con un destello">
  &nbsp; → &nbsp;
  <img src="docs/images/shell-restored.png" alt="Carpeta amarilla restaurada">
  <br>
  <em>Una carpeta en el Explorador: del icono original a un diseño propio y de vuelta.</em>
</p>

Cromaleta hace una copia de seguridad de los metadatos de la carpeta, guarda un archivo ICO oculto y actualiza `desktop.ini`. **Conserva el historial local para deshacer los cambios.** Si la carpeta se mueve o otra aplicación edita sus archivos de icono, sigue la [guía de recuperación](SECURITY.md#recovery).

<details>
<summary>Cancelación por lotes, copias y repositorios Git</summary>

- Usa carpetas locales propias y ejecuta Cromaleta sin permisos de administrador. Pulsa `Esc` para detenerte entre carpetas. Los cambios completados permanecen en la **Máquina del tiempo**. Restaura primero el último cambio de cada carpeta.
- La restauración automática sigue a las carpetas renombradas o movidas en la misma unidad mediante su identidad de archivo. Si la carpeta se borró, su unidad está desconectada o el icono o `desktop.ini` cambiaron desde fuera, deshacer se detiene sin tocar otra carpeta para que puedas comparar ambas versiones en privado.
- Las copias de seguridad contienen rutas sin cifrar. Mantenlas en privado y conserva copias independientes de tus archivos.
- En repositorios Git, Cromaleta puede añadir `desktop.ini` y `cm-*.ico` a `.git/info/exclude`. Conserva las entradas existentes y no toca `.gitignore`. Esas reglas locales permanecen después de deshacer.

</details>

## Crea un conjunto propio

- **Empieza por una silueta.** Los 94 diseños de la biblioteca tienen una forma distinta. El editor ofrece **109 formas**, **13 texturas**, **9 materiales con luz** y **más de 4.200 símbolos buscables**.
- **Combina una colección.** Toma colores de una foto, reparte una paleta entre carpetas o usa la portada de un álbum como carátula. Importa PNG, JPEG, ICO o SVG estático y exporta PNG o ICO multirresolución.
- **Trabaja en Atelier.** Ajusta degradados sobre la carpeta y apila hasta ocho stickers con color, tamaño, giro, orden y bloqueo de posición. Comprueba el icono en varios tamaños y cuatro vistas simuladas del Explorador, o cambia entre Atelier, Obsidian y Orbit.
- **Estiliza un árbol de proyecto.** Previsualiza reglas basadas en nombres, tipos de archivo o marcadores como `package.json` y `Cargo.toml`. Revisa el lote antes de aplicarlo.
- **Sáltate el editor completo.** Abre Quick Paint con `Ctrl+Q`, crea una carpeta con diseño con `Ctrl+N` o usa la [línea de comandos](docs/GUIDE.md#cli).

<details>
<summary>Ver el recorrido y explorar el estudio</summary>

![Recorrido animado de Cromaleta](docs/images/demo.gif)

[Editor](docs/images/editor.png) · [Capas](docs/images/layers.png) · [Rueda cromática](docs/images/wheel.png) · [Formas](docs/images/models.png) · [Quick Paint](docs/images/quick.png) · [Nueva carpeta](docs/images/new-folder.png)

[Modo compacto](docs/images/floating.png) · [Super Dock](docs/images/superdock.png) · [Tema Nirela Sand](docs/images/arena.png) · [Actualizaciones](docs/images/updates.png) · [Historial](docs/images/history-moved.png)

</details>

## Packs comunitarios

<p align="center">
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/estudio-esencial/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/estudio-esencial/preview/02.png" alt="Studio Essentials — cámara"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/dia-a-dia/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dia-a-dia/preview/07.png" alt="Día a día — bloc de dibujo"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/hogar-y-bienestar/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/hogar-y-bienestar/preview/01.png" alt="Hogar y bienestar — planta"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/dev-stack/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dev-stack/preview/05.png" alt="Dev Stack — plano"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/pixel-vinilo/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/pixel-vinilo/preview/01.png" alt="Píxel y vinilo — cartucho de juego"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/es/packs/fiestas/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/fiestas/preview/03.png" alt="Fiestas — tarta de cumpleaños"></a>
</p>

**Usa un pack.** Selecciona un icono de arriba o [explora la galería pública](https://sleepyyhctrr.github.io/cromaleta/packs/es/). Descarga un `.cromapack` de confianza y elige **Presets → Importar pack** y revisa los diseños.

**[Comparte un pack](https://sleepyyhctrr.github.io/cromaleta/packs/#share).** Guarda tus diseños con `Ctrl+S` y expórtalos desde **Presets**. La galería comprueba el archivo en tu navegador y prepara una propuesta en GitHub. Adjunta tu pack y envía la propuesta para que la revisen los responsables. Incluye solo diseños que tengas permiso para publicar.

Abre la galería desde **Biblioteca** o **Presets** con **Packs comunitarios**.

## Compilar y contribuir

<details>
<summary>Compilar, probar y ejecutar en Windows 11 x64</summary>

Usa PowerShell 7 y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) indicado en [global.json](global.json). Ejecuta estos comandos desde la raíz del repositorio. La primera restauración necesita acceso a NuGet o una caché completa.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
dotnet run --project tools/Studio.QA -c Release
dotnet run --project src/Studio.App -c Release
```

[Arquitectura](docs/ARCHITECTURE.md) · [Rendimiento](docs/PERFORMANCE.md) · [Empaquetado](docs/RELEASE.md) · [Investigación](docs/RESEARCH.md)

</details>

[Contribuir](CONTRIBUTING.md) · [Informar de un fallo](https://github.com/sleepyyhctrr/cromaleta/issues) · [Hoja de ruta](docs/ROADMAP.md) · [Cambios](CHANGELOG.md) · [Todas las versiones](https://github.com/sleepyyhctrr/cromaleta/releases) · [Pruebas y límites](docs/QA.md)

Gracias a [@yaoiyiXu](https://github.com/yaoiyiXu) por la [interfaz en chino simplificado y la búsqueda multilingüe en el PR #5](https://github.com/sleepyyhctrr/cromaleta/pull/5) y por el [informe del fallo de la vista previa del Explorador](https://github.com/sleepyyhctrr/cromaleta/issues/6).

Cromaleta se publica bajo la [licencia MIT](LICENSE). La biblioteca de símbolos incluye [Tabler Icons](https://github.com/tabler/tabler-icons) de Paweł Kuna. Consulta los [avisos de terceros](THIRD_PARTY.md).

[![Apoyar Cromaleta en Ko-fi](https://img.shields.io/badge/Ko--fi-Apoyar%20Cromaleta-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/sleepyyhctrr)
