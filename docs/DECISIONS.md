# Registro de decisiones

|Fecha|Acuerdo|Motivo y consecuencia|
|---|---|---|
|2026-12-13|Cromaleta, nombre de trabajo|El nombre propuesto coincide con productos existentes. Revisar identidad antes de publicación|
|2026-12-13|.NET 10 LTS y WPF|Los mismos vectores alimentan vista previa y exportación. La publicación x64 incluye el runtime|
|2026-12-13|Prism y variante clara|Inspector estable, controles compactos, superficie neutra para evaluar color y símbolo|
|2026-12-13|Rutas relativas y diario local por GUID|El icono viaja con la carpeta. La recuperación exige conservar el diario y la ubicación original|
|2026-12-13|Rechazar ambigüedad y repetir validación|Un INI ilegible, modificado desde la vista previa o con secciones duplicadas se debe revisar manualmente|
|2026-12-13|Conservar iconos previos|Un icono propio anterior sigue respaldando el siguiente paso de deshacer. No se limpia mientras siga referenciado|
|2026-12-13|Confirmación antes de cada lote|La cancelación se atiende entre carpetas y no revierte automáticamente los éxitos anteriores|
|2026-12-13|Software WPF y carga diferida|La primera prueba gráfica ocupó unos 550 MiB. El modo software redujo esa cifra a unos 153 MiB en el mismo equipo|
|2026-12-13|NSIS por usuario y ZIP autónomo|Instalación sin administrador, eliminación con lista de archivos, sin tareas programadas. Actualizar el runtime al reconstruir|
|2026-12-13|Optimizar sobre .NET 10 / WPF sin migrar a Rust|Los cuellos de botella medidos eran asignaciones puntuales y reconstrucción de vistas; corregirlos redujo asignaciones hasta un 99 % conservando seguridad, pruebas y empaquetado|
|2026-12-13|Publicación pública autorizada en `sleepyyhctrr/cromaleta`|El propietario autorizó repositorio público y lanzamientos sin firma digital, manteniendo documentados los límites de QA externa|
|2026-12-13|v0.2.0: Cover Art, Quick Paint, portátil `portable.flag` y actualizaciones manuales|Comprobar versiones y aplicar carátulas siempre requieren acción explícita del usuario; `Studio.Core` permanece sin red|
|2026-12-13|v0.3.0: actualizador integrado con SHA-256, ranuras aisladas y rollback (`Studio.Updates`)|Sustituye el campo manual de repositorio por comprobación opcional al abrir/12h, prueba de arranque antes de activar y vuelta a la versión previa con un clic|
|2026-12-13|v0.3.0: 300 iconos Tabler MIT, rueda cromática, silueta Windows 11 y animaciones configurables|Responde al Issue #1 y al hito 0.3 preservando licencia MIT (`THIRD_PARTY.md`), rendimiento y preferencias de movimiento reducido|
|2026-12-14|v0.4 (en `develop`): rediseño UI propio + 30 modelos táctiles + Studio Floating + Super Dock + 5 temas|Sustituye el aspecto de bordes repetidos por una UI de estudio de diseño sin dependencias externas: Croma vivo, barra lateral auto-expandible al pasar el ratón, Super Dock configurable y 48 modelos físicos procedurales manteniendo `Search 8` en 6,4 ms y `Edit 20` en 0,4 ms|
|2026-12-18|v1.0.0: primera versión estable con edición de Microsoft Store y refresco síncrono de Explorer|Consolida el salto de 0.4.0 como 1.0, corrige la falta de refresco de iconos en ventanas abiertas mediante notificaciones `SHCNE_UPDATEDIR`/`SHCNE_UPDATEITEM` con `SHCNF_FLUSH` emitidas tras liberar los locks, y actualiza la web pública a los enlaces y datos de 1.0.0|
|2026-12-18|Unificar los cambios de Windows en 1.0.0|70 siluetas distintas en Biblioteca y 85 en el editor. Los 30 símbolos retirados se siguen interpretando al abrir ajustes antiguos. La galería pública se sirve en el mismo sitio que la demo.|
|2026-12-18|Exclusiones locales de Git|Añadir las reglas solo cuando se puede verificar el destino. Evitar enlaces o punteros arbitrarios. Las reglas se comparten entre carpetas y se conservan al restaurar un icono.|
