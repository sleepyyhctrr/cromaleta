# Hoja de ruta · Cromaleta

Plan evolutivo de **Cromaleta** manteniendo siempre sus principios base: 100 % local y offline por defecto, sin telemetría, licencia MIT, cero elevación y recuperación exacta mediante historial.

---

## v0.2.0 (Actual · Publicada)

- Modo **Carátula (Cover Art)** recortado en el panel frontal con tintado automático por color dominante.
- **Auto-carátulas en lote** en Mis carpetas y CLI (`cromactl cover`), con soporte de portadas e iconos `.exe` de alta resolución.
- **Quick Paint** (`--quick <carpeta>`, `Ctrl+Q` y acceso opcional en Explorer) para aplicar estilos en 1 clic con deshacer inmediato.
- **Simulador real de Windows 11 Explorer** (oscuro y claro en 96, 48, 24 y 16 px).
- **Modo 100 % portable en USB** (`portable.flag` → `./data`) y **comprobador manual de versiones** contra GitHub Releases.

---

## v0.3.0 — Catálogo masivo e inteligencia

- **Cientos de símbolos MIT/ISC integrados** (Lucide / Tabler / Phosphor) buscables en español e inglés con filtrado instantáneo.
- **SVG ampliado en sandbox estático** (gradientes y `transform` manteniendo bloqueo estricto de scripts, DTD y recursos externos).
- **Smart Rules 2.0 por tecnología/proyecto:** detección automática de `package.json`, `Cargo.toml`, `pyproject.toml`, `*.sln`, `Dockerfile`, `.obsidian`, etc.
- **Árbol visual interactivo de carpetas:** explorar ramas enteras viendo qué carpetas tienen icono personalizado y aplicando estilos por rama.
- **Theme Switcher global:** cambiar el estilo visual de todas las carpetas personalizadas en un único lote reversible.

---

## v0.4.0 — Nivel Figma y ecosistema comunitario

- **Editor visual avanzado:** *glassmorphism* real, sombras internas, iluminación direccional y degradados multipunto.
- **Traducciones externas en JSON** para contribuciones comunitarias (FR, DE, PT, JA, ZH) sin recompilar.
- **Web oficial con dominio propio (0 €/mes con GitHub Student Developer Pack):**
  - Dominio gratuito (Namecheap `.me` / Name.com `.dev` o `.app`) apuntando a **GitHub Pages** o **Cloudflare Pages** con HTTPS automático.
  - **Galería comunitaria de packs (`.cromapack`):** repositorio abierto donde los usuarios envían packs por Pull Request o Issue con plantilla; GitHub Actions valida automáticamente esquema JSON, tamaño y licencia, y genera un índice estático + miniaturas PNG consumidas por la web (y opcionalmente explorables desde la app bajo demanda).

---

## v1.0.0 — Integración total de Windows 11 y distribución

- **Menú contextual moderno de primer nivel en Windows 11** (*Sparse MSIX* + `IExplorerCommand`, sin pasar por *«Mostrar más opciones»*).
- **Actualización *in-place* en el instalador NSIS** (actualizar conservando datos sin desinstalar manualmente antes).
- **Publicación en `winget`** (`winget install Cromaleta`) y solicitud de **firma de código open source** (ej. SignPath Foundation) para eliminar avisos de SmartScreen.
- **Matriz completa de QA física:** USB/exFAT, carpetas sincronizadas (OneDrive/Filen/Dropbox), multimonitor 150 %/200 % DPI y accesibilidad con lector de pantalla.

---

## Crecimiento orgánico y comunidad (sin spam)

- **Descubrimiento técnico limpio:** `winget`, GitHub Topics (`windows-11`, `folder-icons`, `wpf`, `customization`), ficha en **AlternativeTo** (como alternativa libre y offline) y **Product Hunt** al llegar a `v0.4`/`v1.0`.
- **Demostraciones visuales breves:** vídeos/GIFs de 15–20 s mostrando el flujo real (Quick Paint, Auto-carátulas y restauración exacta) en la landing web y canales visuales cortos.
- **Packs temáticos iniciales** listos para descargar (Desarrollo, Universidad, Gaming, Minimal, Pastel) que animen a la comunidad a compartir los suyos.
