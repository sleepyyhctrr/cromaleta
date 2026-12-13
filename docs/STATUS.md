# Estado · 2026-12-13

Versión **0.3.0** de **Cromaleta** lista en la rama local `feature/v0.3.0` (pendiente de revisión y publicación por el propietario; `main` y GitHub siguen en `v0.2.0`). Incluye todas las mejoras del Issue #1 y los hitos de `v0.3.0`: 364 símbolos (64 propios + 300 Tabler MIT), 10 siluetas (incl. Windows 11 nativa), rueda cromática y paletas con armonías, biblioteca personal de iconos importados, SVG ampliado, árbol virtualizado, tema global reversible, 14 detectores de proyecto, animaciones configurables y actualizador integrado con verificación SHA-256 y rollback. Los ejecutables carecen de firma digital.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **115 pruebas automatizadas** superadas (0 errores, 0 omitidas).
- Microbenchmarks reproducibles (`tools/Studio.QA --bench`) y medición de animaciones (`--motion`: mediana de 10,89 ms en 15 cambios rápidos con «Fluidas» activado): todas las optimizaciones de memoria y latencia se mantienen intactas.
- Ventana WPF real en español e inglés, tema claro y oscuro, rueda cromática, paletas, biblioteca personal, modelos, árbol de 1 001 carpetas (13 filas materializadas), tema global, dos restauraciones consecutivas, Quick Paint, simulador Explorer y actualización visual verificada en capturas.
- Paquetes finales `0.3.0` (`Setup.exe` y `Portable.zip`) generados y validados con `scripts/Test-Package.ps1` y `scripts/Test-Update.ps1` (rechazo de paquete alterado, ciclo `0.3.0 → v0.3.1 → 0.3.0 → v0.3.1`, GUI/CLI y preservación de datos portables tras desinstalación aislada).
- Guía didáctica interactiva local generada en `artifacts/Cromaleta-por-dentro.html` (no rastreada en Git).

## Para continuar

Revisar y autorizar la fusión de `feature/v0.3.0` en `develop`/`main` y la publicación de la Release `v0.3.0` en GitHub. Siguen pendientes pruebas físicas externas (USB/exFAT, sincronización y multimonitor 150 %/200 % DPI) y la firma digital de binarios. Ver dirección próxima en [ROADMAP.md](ROADMAP.md).
