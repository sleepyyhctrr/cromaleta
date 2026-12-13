# Verificación local · 0.3.0

**Entorno medido.** Windows 11 x64, compilación 26300, volumen local NTFS, SDK 10.0.405, .NET y Windows Desktop 10.0.16. Solo se utilizaron directorios de prueba nuevos bajo el directorio temporal para personalizar carpetas. Los resultados son locales y no predicen el rendimiento en otro equipo.

## Pruebas ejecutadas

|Área|Evidencia|Resultado|
|---|---|---|
|Compilador y dependencias|Restauración bloqueada y build Release con advertencias tratadas como errores|0 errores, 0 advertencias|
|Pruebas automatizadas|xUnit v3 sobre Microsoft.Testing.Platform|115 correctas, ninguna omitida|
|Metadatos|UTF-8 con y sin BOM, Unicode, UTF-16LE, comentarios y otras secciones, claves heredadas, sección duplicada, NUL, entrada ilegible|Se conservan los datos no relacionados o se rechaza la operación|
|Integridad|Comparación byte a byte, dos aplicaciones sucesivas, conflicto externo con icono e INI, archivo bloqueado y solo lectura, enlaces físicos, junction de un ancestro, rutas largas|Restauración en orden inverso o rechazo seguro|
|Fallo y concurrencia|Registro Pending simulado tras escritura, cambio posterior al plan, cancelación después del primer destino, lote con error parcial|Restauración tras reabrir el diario, omisión del conflicto y conservación de éxitos|
|Renderizado|364 símbolos (64 propios + 300 Tabler MIT), 10 siluetas (incl. Windows 11), 64 hashes de miniatura distintos y lectura de los siete cuadros ICO con WIC. Paneles con cuatro modos geométricos, acabados y texturas|Correcto|
|Importación|PNG, JPEG, SVG estático con degradados locales y transformaciones, ICO, serialización JSON, rechazo de DTD, eventos, imágenes externas, referencias URL externas y tamaños inválidos|Correcto para los casos cubiertos|
|Reglas y árbol|Nombre, expresión regular, ruta, profundidad, extensión, categoría, 14 detectores de proyecto, árbol virtualizado de 1 001 carpetas (13 filas materializadas) y tema global con protección frente a cambios externos|Correcto|
|Interfaz y animaciones|Ventana WPF con Dispatcher real. Rueda cromática, paletas con armonías, biblioteca personal, modelos, árbol, tema global, dos restauraciones consecutivas, simulador Explorer, Quick Paint y selector de animaciones (`--motion`: 10,89 ms mediana en 15 cambios rápidos)|Correcto. Se comprueba que las imágenes visibles estén cargadas|
|Actualizaciones|Rechazo de paquete alterado por SHA-256, ciclo local `0.3.0 → v0.3.1 → 0.3.0 → v0.3.1` con GUI, CLI y preservación de datos portables tras desinstalación aislada (`scripts/Test-Update.ps1`)|Correcto en laboratorio local|
|Shell|SHGetFileInfoW antes y después en un directorio con Unicode. Tras deshacer se volvió a leer el mismo PNG y no quedó ningún archivo en el destino vacío|Correcto. Véanse [las tres imágenes](RESEARCH.md)|
|Distribución|ZIP extraído y setup en modo aislado. Inicio WPF mediante --smoke-test, verificación de CLI, desinstalación y archivo centinela|Correcto en el entorno local|

Las imágenes de aplicación son capturas del contenido real de la ventana renderizada con RenderTargetBitmap. El GIF encadena diez estados del recorrido automatizado. Los marcos del sistema y la interacción física con teclado y ratón no forman parte de estas capturas.

## Rendimiento observado

En tres recorridos sucesivos de desarrollo con los mismos 50 destinos recién creados y un ICO precalculado, la aplicación duró 817, 876 y 908 ms (845 ms tras las optimizaciones). La restauración duró 261, 226 y 213 ms respectivamente (279 ms tras las optimizaciones). Se incluyeron el diario, escrituras, comprobaciones y envío de notificaciones. No se esperó el repintado de las 50 carpetas en Explorer. La prueba se puede repetir con el proyecto Studio.QA.

### Microbenchmarks reproducibles (`Studio.QA --bench`)

Mediana de 5 iteraciones tras calentamiento en la misma máquina Windows 11 x64 antes y después de la ronda de optimización en .NET 10 / WPF:

|Escenario|Antes|Después|Cambio observado|
|---|---|---|---|
|Plan 101 carpetas|29,30 ms · 54 476,9 KiB|24,84 ms · 411,9 KiB|-99,2 % asignaciones (132× menos)|
|History 1000 entradas|49,71 ms · 7 927,0 KiB|1,37 ms · 342,8 KiB|36× más rápido · -95,7 % asignaciones|
|Search 8 pulsaciones|516,21 ms · 14 786,1 KiB|93,10 ms · 1 848,7 KiB|5,5× más rápido · -87,5 % asignaciones|
|Edit 20 cambios en estudio|204,87 ms · 20 987,7 KiB|50,89 ms · 324,9 KiB|4× más rápido · -98,5 % asignaciones|
|ICO con imagen PNG|15,54 ms · 320,2 KiB|9,54 ms · 227,8 KiB|1,6× más rápido · -28,9 % asignaciones|
|Grain 20 renders (256 px)|145,59 ms · 67 021,7 KiB|45,80 ms · 330,8 KiB|3,2× más rápido · -99,5 % asignaciones|

\* En `Search 8`, el filtrado y layout de la galería cayó a ~25 ms combinados (~1–3 ms por pulsación sin recrear tarjetas); el tiempo restante al asignar `TextBox.Text` corresponde a notificaciones sincronizadas del control WPF en este escritorio.

El primer renderizado de icono de siete cuadros en la prueba aislada de CLI tardó 171 ms en frío y ocupó 40 940 bytes. En el recorrido de ventana con miniaturas diferidas, el working set al cabo del intervalo de estabilización fue de 550,4 MiB con la selección gráfica predeterminada de WPF y 153,4 MiB con software. Esta observación motivó el cambio a software. La medición incluye proceso de QA y ventana, no representa la memoria del programa en reposo a largo plazo. Se puede repetir la comparación ejecutando Studio.QA con la variable CROMALETA_BENCH_GPU en 1 y luego sin ella.

## Correcciones surgidas durante la verificación

- La marca UTF-8 vacía hacía desaparecer los primeros tres bytes de un INI ASCII. Los casos con comentarios y secciones duplicadas reprodujeron el defecto.
- Se sustituyó la escritura de atributos por ruta por una operación mediante handle con verificación de enlaces y contenido.
- El diseño claro podía enseñar tarjetas vacías después de recrear la galería. Las miniaturas en caché se asignan al construir la tarjeta y se comprueba la visibilidad al cargar.
- El promedio de una muestra roja quedaba truncado en vez de redondeado. La prueba de importación y paleta valida el valor correcto.
- El recorrido automatizado instala un contexto de sincronización WPF y comprueba la vuelta al hilo gráfico al terminar cada trabajo asíncrono.

## Pendiente antes de una publicación estable

- Medios extraíbles y exFAT, varias versiones de Windows 11 y proveedores de sincronización con archivos locales y bajo demanda. Solo había dos unidades fijas NTFS. No se escribió en carpetas sincronizadas.
- Escala física 150 y 200 por ciento, uso real con lector de pantalla y contraste elevado. Se comprobaron ventanas de 1340 × 862 y 1024 × 690 DIP.
- Integración opcional del menú contextual y registro del instalador en una cuenta descartable. El modo aislado omite las claves y accesos de usuario. No se instalaron servicios ni se reconfiguró la cuenta.
- Denegación por ACL de otro usuario, disco lleno, desconexión de dispositivo y corte real de alimentación. Los conflictos y las interrupciones simuladas no cubren todos esos escenarios.
- Firma de binarios, revisión de identidad y ejecución remota de GitHub Actions. Se ha preparado el flujo, pero no se ha enviado código al servicio.

El [encargo de laboratorio](handoffs/COMPATIBILITY.md) describe cómo ampliar la validación sin exponer carpetas personales.
