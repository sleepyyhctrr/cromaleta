# Estado · 2026-12-14

**[Cromaleta 0.3.1](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.1)** solo cambia el logo respecto a [0.3.0](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v0.3.0). La barra usa una versión vectorial de 32 unidades. El ICO incluye diez tamaños de 16 a 256 px. Hasta 40 px usa la marca compacta. Ajustes y los tamaños mayores conservan el dibujo completo. Se mantienen los diseños de las carpetas, el motor, la biblioteca y el actualizador originales. Los ejecutables carecen de firma digital.

## Verificado

- SDK 10.0.405, Windows 11 x64, compilación Release (`-warnaserror`: 0 errores, 0 advertencias). **115 pruebas automatizadas** superadas (0 errores, 0 omitidas).
- Capturas WPF en ambos temas e idiomas. Los píxeles bajo la barra coinciden con 0.3.0 en las siete vistas comparables. Ajustes muestra también el logo completo y la versión. Comprobados los diez tamaños incrustados en ambos ejecutables y el instalador.
- Ventana WPF real en español e inglés, tema claro y oscuro, rueda cromática, paletas, biblioteca personal, modelos, árbol de 1 001 carpetas (13 filas materializadas), tema global, dos restauraciones consecutivas, Quick Paint, simulador Explorer y actualización visual verificada en capturas.
- Paquetes 0.3.1 validados con scripts/Test-Package.ps1 en directorios temporales. Studio.QA de 0.3.0 con un canal simulado y los ZIP reales de ambas versiones rechazó el paquete alterado, completó 0.3.0 → 0.3.1 → 0.3.0 → 0.3.1 y conservó los datos portables. Se probaron el arranque de la ventana y la CLI.
- Guía didáctica interactiva local generada en `artifacts/Cromaleta-por-dentro.html` (no rastreada en Git).

## Para continuar

El actualizador conserva el lanzador original. Al actualizar desde 0.3.0, el acceso directo de Windows puede conservar el icono anterior. Comprobar la versión en Ajustes. Siguen pendientes pruebas físicas externas (USB/exFAT, sincronización y multimonitor 150 %/200 % DPI) y la firma digital de binarios. Ver dirección próxima en [ROADMAP.md](ROADMAP.md).
