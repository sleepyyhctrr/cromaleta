# Fuentes empaquetables (Linux y macOS)

Fuentes libres para que Cromaleta no dependa de las fuentes de Microsoft en
Linux y macOS. En Windows se sigue usando Segoe UI / Segoe Fluent Icons por
nombre de familia. Los archivos originales de Segoe no se copian ni se
redistribuyen.

## Selawik (texto)

- Versión: **1.01** (release `1.01`, 8 de diciembre de 2015).
- Origen: <https://github.com/microsoft/Selawik/releases/tag/1.01>
- ZIP: <https://github.com/microsoft/Selawik/releases/download/1.01/Selawik_Release.zip>
  (`sha256 3f62c51e05e3b5a1e6241cf92a371f0be2ea1183aa87b30718bbd40832a8d423`).
- Licencia: **SIL Open Font License 1.1** (con nombre reservado `Selawik`),
  copia en `Selawik-LICENSE.txt` descargada de
  <https://raw.githubusercontent.com/microsoft/Selawik/1.01/LICENSE.txt>
  (`sha256 77b7c2506d4efb22e09c8ccf10159f4956eab3ef7c007fef95de136bcf45300c`).
- Copias sin modificar del ZIP, renombradas para mayor claridad:

| Archivo incluido | Archivo del ZIP | Tamaño | SHA-256 |
|---|---|---:|---|
| `Selawik-Regular.ttf` | `selawk.ttf` | 44 224 | `e9d98518d8ac2817782a9a382430463a2e0793ea68350b695bb727d9a830ee1c` |
| `Selawik-SemiBold.ttf` | `selawksb.ttf` | 44 192 | `0a9e9d0549a10f24bef9b3a29e06fe6e0b5c21e7a784c503b048a307841a7783` |
| `Selawik-Bold.ttf` | `selawkb.ttf` | 44 068 | `f0db5e174a90e0956ad7d2844bdca1d5e6da92ec65b2c04e57ba9b180668c904` |

## CromaletaIcons.ttf (iconos)

- Fuente: **Microsoft Fluent System Icons**, commit
  `acc9fdaa5aa29883ff9acf9b5c944c18d2eb7331` (archivos `main` descargados el
  2026-12-22, versión interna `Version 1.0`).
- Origen:
  - <https://raw.githubusercontent.com/microsoft/fluentui-system-icons/acc9fdaa5aa29883ff9acf9b5c944c18d2eb7331/fonts/FluentSystemIcons-Regular.ttf>
    (`sha256 8a8a6a93c3a41540ff88dfea6e070791f4513a0e26a72753cf55b5275fd7e1da`).
  - <https://raw.githubusercontent.com/microsoft/fluentui-system-icons/acc9fdaa5aa29883ff9acf9b5c944c18d2eb7331/fonts/FluentSystemIcons-Filled.ttf>
    (`sha256 0a3025d4ffe3fd403935ddc82528ba016bd0edcb7acf5288a9c8d49e752b9a8f`).
- Licencia: **MIT** (`Fluent-LICENSE.txt`, copyright 2020 Microsoft Corporation;
  aviso adicional en `Fluent-NOTICE.txt`). SHA-256 de la licencia:
  `69bc45dc42b9acb96a69823adbc6ae538374e3c0bde169b855b32c48eaaef52f`.
- Generado con `build_icons.py` (requiere `fonttools`; probado con 4.69.1).
  El archivo `CromaletaIcons.ttf` tiene 59 glifos útiles más `.notdef`
  (60 glifos), `unitsPerEm=2048`, `ascent=2048`, `descent=0`, `lineGap=0` y
  avance de 1 em (`2048`) en todos los glifos. SHA-256 del resultado:
  `cba4138f04a65e90e76dc6f25ba13d0743b25a1c70a9202ff0cae46bc894ca2f`.
- Las cajas de destino son solo mediciones (xMin, yMin, xMax, yMax) de
  **Segoe Fluent Icons 1.56** (referencia visual local, no redistribuida). El
  script adapta cada contorno de Fluent a esa caja; no copia contornos de
  Segoe.

### Tabla código → glifo Fluent

| Código | Significado en Segoe | Glifo en Fluent System Icons |
|---|---|---|
| `U+E70D` | ChevronDown | `ic_fluent_chevron_down_20_regular` |
| `U+E70E` | ChevronUp | `ic_fluent_chevron_up_20_regular` |
| `U+E70F` | Edit | `ic_fluent_edit_20_regular` |
| `U+E710` | Add | `ic_fluent_add_20_regular` |
| `U+E711` | Cancel | `ic_fluent_dismiss_20_regular` |
| `U+E712` | More | `ic_fluent_more_horizontal_20_regular` |
| `U+E713` | Settings | `ic_fluent_settings_20_regular` |
| `U+E718` | Pin | `ic_fluent_pin_20_regular` |
| `U+E721` | Search | `ic_fluent_search_20_regular` |
| `U+E72A` | Forward | `ic_fluent_arrow_right_20_regular` |
| `U+E72C` | Refresh | `ic_fluent_arrow_clockwise_20_regular` |
| `U+E72E` | Lock | `ic_fluent_lock_closed_20_regular` |
| `U+E734` | FavoriteStar | `ic_fluent_star_20_regular` |
| `U+E738` | Remove | `ic_fluent_subtract_20_regular` |
| `U+E73E` | CheckMark | `ic_fluent_checkmark_20_regular` |
| `U+E740` | FullScreen | `ic_fluent_arrow_maximize_20_regular` |
| `U+E74D` | Delete | `ic_fluent_delete_20_regular` |
| `U+E74E` | Save | `ic_fluent_save_20_regular` |
| `U+E762` | MultiSelect | `ic_fluent_task_list_ltr_20_regular` |
| `U+E76B` | ChevronLeft | `ic_fluent_chevron_left_20_regular` |
| `U+E76C` | ChevronRight | `ic_fluent_chevron_right_20_regular` |
| `U+E774` | Globe | `ic_fluent_globe_20_regular` |
| `U+E777` | UpdateRestore | `ic_fluent_arrow_counterclockwise_20_regular` |
| `U+E77A` | Unpin | `ic_fluent_pin_off_20_regular` |
| `U+E785` | Unlock | `ic_fluent_lock_open_20_regular` |
| `U+E790` | Color | `ic_fluent_color_20_regular` |
| `U+E793` | Light (núcleo medio relleno) | `ic_fluent_brightness_high_20_filled` (Filled) |
| `U+E7A6` | Redo | `ic_fluent_arrow_redo_20_regular` |
| `U+E7A7` | Undo | `ic_fluent_arrow_undo_20_regular` |
| `U+E7B3` | RedEye | `ic_fluent_eye_20_regular` |
| `U+E7BA` | Warning | `ic_fluent_warning_20_regular` |
| `U+E7F4` | TVMonitor | `ic_fluent_desktop_20_regular` |
| `U+E80A` | rejilla 3×3 | `ic_fluent_table_20_regular` |
| `U+E80F` | Home | `ic_fluent_home_20_regular` |
| `U+E81C` | History | `ic_fluent_history_20_regular` |
| `U+E890` | View | `ic_fluent_eye_20_regular` |
| `U+E894` | Clear | `ic_fluent_dismiss_20_regular` |
| `U+E898` | Upload | `ic_fluent_arrow_upload_20_regular` |
| `U+E8A7` | OpenInNewWindow | `ic_fluent_open_20_regular` |
| `U+E8AB` | Switch | `ic_fluent_arrow_swap_20_regular` |
| `U+E8B5` | Import | `ic_fluent_arrow_import_20_regular` |
| `U+E8B7` | Folder | `ic_fluent_folder_20_regular` |
| `U+E8BB` | ChromeClose | dibujo propio con líneas simples |
| `U+E8C8` | Copy | `ic_fluent_copy_20_regular` |
| `U+E8E5` | OpenFile | `ic_fluent_document_arrow_up_20_regular` |
| `U+E8F1` | Library | `ic_fluent_library_20_regular` |
| `U+E8F4` | NewFolder | `ic_fluent_folder_add_20_regular` |
| `U+E8FD` | BulletedList | `ic_fluent_text_bullet_list_ltr_20_regular` |
| `U+E91B` | Photo | `ic_fluent_image_20_regular` |
| `U+E921` | ChromeMinimize | dibujo propio con líneas simples |
| `U+E922` | ChromeMaximize | dibujo propio con líneas simples |
| `U+E923` | ChromeRestore | dibujo propio con líneas simples |
| `U+E945` | LightningBolt | `ic_fluent_flash_20_regular` |
| `U+E9E9` | Equalizer | `ic_fluent_options_20_regular` |
| `U+EA37` | List | `ic_fluent_list_20_regular` |
| `U+EA80` | Lightbulb | `ic_fluent_lightbulb_20_regular` |
| `U+EB51` | Heart | `ic_fluent_heart_20_regular` |
| `U+EB52` | HeartFill | `ic_fluent_heart_20_filled` (Filled) |
| `U+EBE8` | Bug | `ic_fluent_bug_20_regular` |

### Notas de emparejamiento

- Solo se usa **Filled** donde el original es relleno: `U+EB52` (corazón
  sólido) y `U+E793` (sol con mitad del disco rellena; el `regular` de Fluent
  la deja vacía y no coincide).
- `U+E921`, `U+E922`, `U+E923` y `U+E8BB` se dibujan con líneas simples y
  grosor 205/2048 (redondeos incluidos) porque los glifos `subtract`, `square`,
  `square_multiple` y `dismiss` de Fluent, ajustados a la misma caja, quedaban
  entre un 15 % y un 38 % más finos que los botones de ventana originales.
- Emparejamientos dudosos o aproximados: `U+E8E5` (la flecha original es
  diagonal ↗ dentro del círculo; Fluent solo tiene `document_arrow_up/right`,
  se eligió `up`); `U+E80A` (la app lo usa como rejilla; `grid` de Fluent tiene
  2×2 bloques y `table` es la rejilla 3×3 que coincide con el dibujo original);
  `U+E7B3` y `U+E890` (en Segoe 1.56 son el mismo ojo sin barra; ambos usan
  `eye`); `U+E711` y `U+E894` (misma X en el original; ambos usan `dismiss`);
  `U+E740` (`arrow_maximize` tiene la diagonal de doble punta del original);
  `U+E72A` (`arrow_right` en lugar de `arrow_forward`, que es curva);
  `U+E762` (`task_list_ltr`); `U+E7F4` (`desktop`).
- `E8BB` también comparte `dismiss` conceptualmente, pero se dibuja a mano
  para conservar el grosor del botón de cerrar.

### Reproducción

Los ZIP/TTF de origen se descargan aparte, en un directorio temporal fuera del
repositorio; no se versionan. Por ejemplo:

```powershell
python -m venv C:\temp\cromaleta-fonts-venv
C:\temp\cromaleta-fonts-venv\Scripts\python.exe -m pip install fonttools==4.69.1
# descargar los dos TTF de Fluent (URLs y hashes de arriba) y el ZIP de Selawik
C:\temp\cromaleta-fonts-venv\Scripts\python.exe beyond\Assets\Fonts\build_icons.py `
  --regular  C:\temp\FluentSystemIcons-Regular.ttf `
  --filled   C:\temp\FluentSystemIcons-Filled.ttf `
  --app-root src\Studio.App `
  --output   beyond\Assets\Fonts\CromaletaIcons.ttf
```

El script escanea `\uXXXX` en `src/Studio.App/**/*.cs` y `&#xXXXX;` en
`src/Studio.App/**/*.xaml`, falla si aparece un punto de código sin mapear o
sobra una entrada, y verifica al final que todos los códigos usados existen en
el `cmap`, que el avance es 1 em y que cada dibujo ocupa la caja esperada.

## Cromaleta Sans

`build_text.py` deriva los tres pesos de Selawik. Cambia las métricas de línea, para que coincidan con las de Segoe UI (2210 y −514 sobre 2048), el grosor y el nombre, porque la OFL reserva «Selawik».

Hay dos grados: `CromaletaSans-*` para temas claros (+3 unidades) y `CromaletaSansDark-*` para temas oscuros (−19). Igualan la tinta que Windows deja en pantalla; las letras avanzan lo mismo en ambos.

`widths.json`, `hinted.txt` y `pairs.txt` contienen anchos y ajustes entre pares medidos en Windows con las herramientas de `measure/`. Son números, no contornos de Segoe. Los originales se conservan aquí como fuente; la aplicación solo incluye los archivos `Cromaleta*.ttf`.
