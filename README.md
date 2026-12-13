<p align="center"><img src="docs/images/logo.png" width="100" alt="Cromaleta"></p>

# Cromaleta

**Reconoce tus carpetas de Windows 11 de un vistazo.** Elige un diseño, ajústalo y revisa cómo quedará cada destino antes de aplicar el cambio. La personalización permanece al cerrar la aplicación.

[Guía de uso](docs/GUIDE.md) · [Hoja de ruta](docs/ROADMAP.md) · [Arquitectura](docs/ARCHITECTURE.md) · [Pruebas y límites](docs/QA.md) · [Recuperación](SECURITY.md) · [MIT](LICENSE)

![Biblioteca de Cromaleta en tema oscuro](docs/images/library.png)

## Instalar

Versión **0.2.0** para Windows 11 x64 disponible en [GitHub Releases](https://github.com/sleepyyhctrr/cromaleta/releases) (y compilable en local en **artifacts**).

- **Instalador**. Ejecuta `Cromaleta-0.2.0-win-x64-Setup.exe`. Instala para el usuario actual, sin elevación. Cierra la aplicación antes de desinstalar desde Aplicaciones instaladas.
- **Portable**. Extrae `Cromaleta-0.2.0-win-x64-Portable.zip` en una carpeta nueva. Abre `Cromaleta.exe` desde el directorio extraído. Incluye la CLI y el runtime de .NET. Para modo 100 % portable en USB, crea un archivo vacío `portable.flag` junto a `Cromaleta.exe` y los datos se guardarán en `./data`.
- Comprueba los SHA-256 con `Get-FileHash` y `SHA256SUMS.txt`. Los paquetes actuales carecen de firma digital. Verifica siempre su procedencia.

## Primer cambio

1. Crea una carpeta vacía de prueba y suéltala en Cromaleta.
2. En **Biblioteca**, elige una de las 64 composiciones o importa una imagen. Pulsa **Estudio de diseño** para editar sus capas.
3. Pulsa **Aplicar cambios**. Revisa los destinos, las excepciones y los avisos de iconos anteriores. Confirma la operación.
4. Abre **Historial** y usa la flecha de restauración para recuperar el estado anterior.

La aplicación guarda un pequeño ICO oculto dentro de cada destino y modifica su desktop.ini. Los archivos de trabajo del directorio quedan fuera de la operación. Mantén la carpeta local de datos para poder deshacer. Si otra herramienta cambia el INI o el ICO, revisa el conflicto y conserva ambas versiones.

## Herramientas

- Colecciones, favoritos, presets editables y packs locales. Las composiciones usan símbolos vectoriales propios.
- Colores HEX, RGB y HSL, gradientes de dos o tres puntos, texturas, acabados, luces, sombras y formas. Símbolos, texto, emojis, insignias, imágenes en capas y **modo Carátula (Cover Art)** recortado en el panel frontal con tintado automático.
- **Auto-carátulas en lote** (detecta `cover`/`poster`/`folder` o el icono de `.exe` por subcarpeta, en la app y vía `cromactl cover`) y **Quick Paint** (`--quick <carpeta>` o `Ctrl+Q`) para aplicar favoritos en 1 clic.
- **Simulador real de Windows 11 Explorer** (claro/oscuro en 16, 24, 48 y 96 px), entrada PNG, JPG, ICO y [SVG restringido](docs/ARCHITECTURE.md), y salida PNG de 512 px e ICO de 7 resoluciones (16–256 px).
- Selección múltiple, recursión opcional, diseños fijados por carpeta y reglas bajo demanda. Copias de metadatos y restauración en orden inverso.
- Español e inglés, tema claro, oscuro o de sistema, buscador de comandos, menú contextual opcional (Estudio + Quick Paint), modo portable `portable.flag` y comprobador manual de versiones en Ajustes.

Sin cuentas, suscripciones, anuncios, telemetría ni agente residente. La única salida a la web se inicia expresamente desde Ajustes al pulsar Comprobar versión o Releases.

![Recorrido de la interfaz real](docs/images/demo.gif)

<details><summary>Más capturas de la ventana</summary>

![Tema claro](docs/images/light.png)
![Editor](docs/images/editor.png)
![Capas](docs/images/layers.png)
![Escala compacta en inglés](docs/images/small.png)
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

Publicado en abierto en [sleepyyhctrr/cromaleta](https://github.com/sleepyyhctrr/cromaleta) bajo licencia MIT. La validación local cubre NTFS, 45 pruebas automatizadas, microbenchmarks y la Shell de Windows. La matriz externa de USB, sincronización, accesibilidad y DPI sigue abierta. El modelado admite hasta ocho formas entre ambos paneles. El proyecto no afirma paridad completa con todas las variantes de editores comerciales.

[Investigación independiente](docs/RESEARCH.md) · [Contribuir](CONTRIBUTING.md) · [Créditos](THIRD_PARTY.md) · [Cambios](CHANGELOG.md)
