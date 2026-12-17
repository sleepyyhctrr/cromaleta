<p align="center"><img src="docs/images/logo.png" width="100" alt="Cromaleta"></p>

# Cromaleta

**Reconoce tus carpetas de Windows 11 de un vistazo.** Elige un diseño, ajústalo y revisa cómo quedará cada destino antes de aplicar el cambio. La personalización permanece al cerrar la aplicación.

[Guía de uso](docs/GUIDE.md) · [Hoja de ruta](docs/ROADMAP.md) · [Arquitectura](docs/ARCHITECTURE.md) · [Pruebas y límites](docs/QA.md) · [Recuperación](SECURITY.md) · [MIT](LICENSE) · [Apoyar en Ko-fi](https://ko-fi.com/sleepyyhctrr)

![Biblioteca de Cromaleta en tema oscuro](docs/images/library.png)

## Instalar

[![Descargar en Microsoft Store](https://get.microsoft.com/images/es-es%20dark.svg)](https://apps.microsoft.com/detail/9P7XBX272WJV)

Versión **0.4.0** para Windows 11 x64 disponible en [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) (firmada por Microsoft, sin avisos de SmartScreen) y [GitHub Releases](https://github.com/sleepyyhctrr/cromaleta/releases).

- **Microsoft Store (recomendado)**. Instala y actualiza automáticamente desde [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) con firma oficial, sin avisos de SmartScreen.

- **Instalador**. Ejecuta `Cromaleta-0.4.0-win-x64-Setup.exe`. Instala para el usuario actual, sin elevación. Cierra la aplicación antes de desinstalar desde Aplicaciones instaladas.
- **Portable**. Extrae `Cromaleta-0.4.0-win-x64-Portable.zip` en una carpeta nueva. Abre `Cromaleta.exe` desde el directorio extraído. Incluye la CLI y el runtime de .NET. Para modo 100 % portable en USB, crea un archivo vacío `portable.flag` junto a `Cromaleta.exe` y los datos se guardarán en `./data`.
- **Actualizaciones integradas**. Cromaleta detecta nuevas versiones en GitHub Releases (desactivable en Ajustes), comprueba el SHA-256 y prueba el arranque en una ranura separada antes de activar la nueva versión, permitiendo volver a la anterior con un clic.
- Comprueba los SHA-256 con `Get-FileHash` y `SHA256SUMS.txt`. Los paquetes directos de GitHub carecen de firma digital; la versión de Microsoft Store sí está firmada por Microsoft. Verifica siempre su procedencia.

## Primer cambio

1. Crea una carpeta vacía de prueba y suéltala en Cromaleta.
2. En **Biblioteca**, elige una de las **110 composiciones** (incluyendo **30 modelos táctiles**, artesanales y materiales elementales) o importa una imagen. También puedes crear una carpeta nueva ya estilizada desde el Explorador (**clic derecho en espacio vacío → Nueva carpeta con Cromaleta**) o con **`Ctrl+N`**.
3. Pulsa **Aplicar cambios**. Revisa los destinos, las excepciones y los avisos de iconos anteriores. Confirma la operación.
4. Abre **Historial** y usa la flecha de restauración para recuperar el estado anterior.

La aplicación guarda un pequeño ICO oculto dentro de cada destino y modifica su desktop.ini. Los archivos de trabajo del directorio quedan fuera de la operación. Mantén la carpeta local de datos para poder deshacer. Si otra herramienta cambia el INI o el ICO, revisa el conflicto y conserva ambas versiones.

## Herramientas

- **364 símbolos buscables** (64 composiciones originales + 300 símbolos MIT de Tabler traducidos al español, con estilo contorno, relleno y ajuste adaptativo en tamaños pequeños), favoritos, presets editables, **Mis iconos** reutilizables y packs `.cromapack`.
- **48 modelos físicos de carpeta y 13 materiales procedimentales**: **30 nuevos modelos táctiles** (*Código · Commits, Archivo · ZIP, Descargas · Paquete, Notas · Espiral, Capturas · Recorte, Cristal · Hojas, Cine · Claqueta, Música · Vinilo, Fotos · Polaroid, Diseño · Muestrario, Audio · Casete, Dibujo · Boceto, Viajes · Billete, Finanzas · Tarjeta, Compras · Cesta, Agenda · Calendario, Planos · Blueprint, Libros · Biblioteca, Terminal · Consola, Hardware · Circuito, Servidores · Rack, Juegos · Cartucho, Privado · Bóveda, Nube · Sincro, Trabajo · Maletín, Correo · Postal, Ciencia · Matraz, Personal · Botánica, Futuro · Cápsula, Arte · Origami*), 8 artesanales y 10 siluetas base, combinables con 13 materiales (Magma, Ártico, Nebulosa, Madera, Cuero, Cepillado, Carbono, Aurora…) y 364 símbolos.
- **UI de estudio de diseño personalizable**: **5 temas curados + Sistema** (*Carbón*, *Alabastro*, *Arena Nirela*, *Noche Índigo*, *Bosque*), **Croma vivo** adaptativo al color de la carpeta activa, **Modo compacto (Studio Floating)** con botón rápido arriba a la derecha (`Ctrl+B`), **barra lateral auto-expandible al pasar el ratón** y **Super Dock flotante** panorámico.
- **Crear carpetas con diseño al instante**: menú contextual opcional en el fondo de cualquier carpeta o del Escritorio (**Nueva carpeta con Cromaleta**, `--new "%V"`), atajo `Ctrl+N` y diálogo rápido con Presets primero, recoloración instantánea y registro automático en Historial.
- **Rueda cromática y paletas con armonías** (Monocromática, Análoga, Complementaria, Triádica y Tetrádica de 2 a 12 tonos), colores HEX/RGB/HSL, degradados, texturas, acabados, capas, **modo Carátula (Cover Art)** y reparto de paletas en lote.
- **Explorador de árbol virtualizado**, **Tema global** reversible para carpetas ya estilizadas, **14 detectores de stack de proyecto** en Reglas inteligentes, **Auto-carátulas** (`Mis carpetas` y `cromactl cover`) y **Quick Paint** (`--quick <carpeta>` o `Ctrl+Q`).
- **Simulador real de Windows 11 Explorer** (claro/oscuro en 16, 24, 48 y 96 px), entrada PNG, JPG, ICO y [SVG estático ampliado](docs/ARCHITECTURE.md) (degradados locales y transformaciones sin scripts ni red), y salida PNG de 512 px e ICO de 7 resoluciones (16–256 px).
- Español, inglés y chino simplificado, bordes redondeados nativos de Windows 11, animaciones **Sistema / Fluidas / Reducidas**, buscador de comandos (`Ctrl+K`), menú contextual opcional por usuario (Estudio + Quick Paint + Nueva carpeta), modo portable `portable.flag` y **actualizador integrado con verificación SHA-256 y rollback**.

Sin cuentas, suscripciones, anuncios, telemetría ni agente residente. Las consultas a GitHub Releases pueden desactivarse en Ajustes y nunca descargan nada sin tu confirmación.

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
![Biblioteca en chino simplificado](docs/images/library-zh.png)
![Rueda cromática y paletas](docs/images/wheel.png)
![Modelos táctiles y físicos](docs/images/models.png)
![Actualizaciones integradas y animaciones](docs/images/updates.png)
![Quick Paint](docs/images/quick.png)

</details>

## Compilar y probar

Usa PowerShell 7 y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) indicado en global.json. En este espacio de trabajo se puede seleccionar el SDK local ya verificado con estas dos líneas.

```powershell
$env:DOTNET_ROOT = (Resolve-Path .tools/dotnet).Path
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
```

Con el SDK disponible en PATH, desde la raíz del proyecto ejecuta lo siguiente.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
dotnet run --project tools/Studio.QA -c Release
dotnet run --project src/Studio.App -c Release
```

La primera restauración requiere acceso a NuGet o una caché completa. El programa publicado funciona sin red. Para compilar los paquetes, consulta [distribución](docs/RELEASE.md).

## Estado

Publicado en abierto en [sleepyyhctrr/cromaleta](https://github.com/sleepyyhctrr/cromaleta) bajo licencia MIT. La validación local cubre NTFS, 115 pruebas automatizadas, microbenchmarks, actualización/rollback aislado y la Shell de Windows. La matriz externa de USB, sincronización, accesibilidad y DPI sigue abierta. El modelado admite hasta ocho formas entre ambos paneles. El proyecto no afirma paridad completa con todas las variantes de editores comerciales.

Si Cromaleta te ahorra tiempo y quieres apoyar el desarrollo (y futuros ports a Linux y macOS), puedes invitarme a un café en Ko-fi:

[![Apoyar en Ko-fi](https://img.shields.io/badge/Ko--fi-Apoyar%20el%20proyecto-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/sleepyyhctrr)

[Investigación independiente](docs/RESEARCH.md) · [Contribuir](CONTRIBUTING.md) · [Créditos](THIRD_PARTY.md) · [Cambios](CHANGELOG.md)
