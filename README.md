<p align="center"><img src="docs/images/logo.png" width="100" alt="Cromaleta"></p>

# Cromaleta

**Reconoce tus carpetas de Windows 11 de un vistazo.** Elige un diseño, ajústalo y revisa cómo quedará cada destino antes de aplicar el cambio. La personalización permanece al cerrar la aplicación.

[Guía de uso](docs/GUIDE.md) · [Hoja de ruta](docs/ROADMAP.md) · [Arquitectura](docs/ARCHITECTURE.md) · [Pruebas y límites](docs/QA.md) · [Recuperación](SECURITY.md) · [MIT](LICENSE)

![Biblioteca de Cromaleta en tema oscuro](docs/images/library.png)

## Instalar

Versión **0.3.2** para Windows 11 x64 disponible en [GitHub Releases](https://github.com/sleepyyhctrr/cromaleta/releases) (y compilable en local en **artifacts**).

- **Instalador**. Ejecuta `Cromaleta-0.3.2-win-x64-Setup.exe`. Instala para el usuario actual, sin elevación. Cierra la aplicación antes de desinstalar desde Aplicaciones instaladas.
- **Portable**. Extrae `Cromaleta-0.3.2-win-x64-Portable.zip` en una carpeta nueva. Abre `Cromaleta.exe` desde el directorio extraído. Incluye la CLI y el runtime de .NET. Para modo 100 % portable en USB, crea un archivo vacío `portable.flag` junto a `Cromaleta.exe` y los datos se guardarán en `./data`.
- **Actualizaciones integradas**. Cromaleta detecta nuevas versiones en GitHub Releases (desactivable en Ajustes), comprueba el SHA-256 y prueba el arranque en una ranura separada antes de activar la nueva versión, permitiendo volver a la anterior con un clic.
- Comprueba los SHA-256 con `Get-FileHash` y `SHA256SUMS.txt`. Los paquetes actuales carecen de firma digital. Verifica siempre su procedencia.

## Primer cambio

1. Crea una carpeta vacía de prueba y suéltala en Cromaleta.
2. En **Biblioteca**, elige una de las 80 composiciones (incluyendo los modelos físicos artesanales y materiales elementales) o importa una imagen. Pulsa **Estudio de diseño** para editar sus capas.
3. Pulsa **Aplicar cambios**. Revisa los destinos, las excepciones y los avisos de iconos anteriores. Confirma la operación.
4. Abre **Historial** y usa la flecha de restauración para recuperar el estado anterior.

La aplicación guarda un pequeño ICO oculto dentro de cada destino y modifica su desktop.ini. Los archivos de trabajo del directorio quedan fuera de la operación. Mantén la carpeta local de datos para poder deshacer. Si otra herramienta cambia el INI o el ICO, revisa el conflicto y conserva ambas versiones.

## Herramientas

- **364 símbolos buscables** (64 composiciones originales + 300 símbolos MIT de Tabler traducidos al español, con estilo contorno, relleno y ajuste adaptativo en tamaños pequeños), favoritos, presets editables, **Mis iconos** reutilizables y packs `.cromapack`.
- **18 modelos físicos de carpeta y 13 materiales procedimentales** (Estuche, Portafolio, Cartera, Archivo, Maletín, Pinza, Hebilla, Prisma, Windows 11, Archivador, Sobre, Cuaderno, Mínima, Clásica, Suave, Biselada, Tarjeta y ruta SVG personalizada; además de Magma volcánico, Hielo ártico, Nebulosa, Madera, Cuero, Metal cepillado, Fibra de carbono y Aurora boreal).
- **Rueda cromática y paletas con armonías** (Monocromática, Análoga, Complementaria, Triádica y Tetrádica de 2 a 12 tonos), colores HEX/RGB/HSL, degradados, texturas, acabados, capas, **modo Carátula (Cover Art)** y reparto de paletas en lote.
- **Explorador de árbol virtualizado**, **Tema global** reversible para carpetas ya estilizadas, **14 detectores de stack de proyecto** en Reglas inteligentes, **Auto-carátulas** (`Mis carpetas` y `cromactl cover`) y **Quick Paint** (`--quick <carpeta>` o `Ctrl+Q`).
- **Simulador real de Windows 11 Explorer** (claro/oscuro en 16, 24, 48 y 96 px), entrada PNG, JPG, ICO y [SVG estático ampliado](docs/ARCHITECTURE.md) (degradados locales y transformaciones sin scripts ni red), y salida PNG de 512 px e ICO de 7 resoluciones (16–256 px).
- Español e inglés, tema claro/oscuro/sistema, bordes redondeados nativos de Windows 11, animaciones **Sistema / Fluidas / Reducidas**, buscador de comandos, menú contextual opcional (Estudio + Quick Paint), modo portable `portable.flag` y **actualizador integrado con verificación SHA-256 y rollback**.

Sin cuentas, suscripciones, anuncios, telemetría ni agente residente. Las consultas a GitHub Releases pueden desactivarse en Ajustes y nunca descargan nada sin tu confirmación.

![Recorrido de la interfaz real](docs/images/demo.gif)

<details><summary>Más capturas de la ventana</summary>

![Tema claro](docs/images/light.png)
![Editor](docs/images/editor.png)
![Capas](docs/images/layers.png)
![Escala compacta en inglés](docs/images/small.png)
![Rueda cromática y paletas](docs/images/wheel.png)
![Modelos de carpeta y Windows 11](docs/images/models.png)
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

[Investigación independiente](docs/RESEARCH.md) · [Contribuir](CONTRIBUTING.md) · [Créditos](THIRD_PARTY.md) · [Cambios](CHANGELOG.md)
