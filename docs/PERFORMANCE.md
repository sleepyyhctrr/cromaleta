# Lotes de carpetas · sin publicar · 25-12-2026

|Mediana de 3, por carpeta|Antes (1.4.2)|Ahora|Cambio|
|---|---:|---:|---:|
|Aplicar, historial vacío|46,6 ms|38,2 ms|−18 %|
|Deshacer, historial vacío|26,3 ms|20,8 ms|−21 %|
|Aplicar, con 2.000 registros|68,2 ms|56,9 ms|−17 %|
|Deshacer, con 2.000 registros|43,2 ms|30,4 ms|−30 %|

Pasadas alternas de 40 carpetas temporales en NTFS, con un icono sintético de 60 kB y el motor sin interfaz. `Journal.Save` guardaba el registro y lo olvidaba, y la carpeta siguiente lo volvía a abrir. Ahora lo conserva con la fecha y el tamaño del archivo que acaba de escribir: si alguien lo cambia, se lee de nuevo. Las escrituras seguras a disco no se han tocado.

---

# Cromaleta 1.4.0 · Arranque y memoria · 23 de diciembre de 2026

## 1.4.0 · 24-12-2026

|Medida|Antes|Ahora|
|---|---:|---:|
|Instalador|62,2 MB|48 MB o menos|
|Arranque completo con `--smoke-test`, mediana de 9|662 ms|653 ms|

Una ventana WPF vacía, medida igual, tarda 450 ms. Lo que depende de Cromaleta son unos 190 ms, y la mayor parte es WPF cargando sus propias piezas. Bajar de ahí exige cambiar de tecnología.

Siete parejas alternas en procesos nuevos, con una pasada previa de calentamiento, en el mismo equipo y sin otras compilaciones. `Studio.QA --startup-atelier`, autónomo x64. La 1.3 se compiló desde `1c097ce` como se distribuyó, y la 1.4 con precompilación, como sus paquetes.

|Mediana|1.3|1.4|Cambio|
|---|---:|---:|---:|
|Primer contenido|552,88 ms|521,75 ms|−5,6 %|
|Memoria residente|119,3 MiB|129,3 MiB|+8,4 %|

**No se ha cumplido el objetivo de GÉNESIS**, que pedía menos de la mitad del tiempo y menos memoria. Los iconos de Inicio se dibujan en paralelo, el logo grande se lee después del primer dibujo y los paquetes van precompilados. El resto se reparte entre .NET, WPF y la construcción de la ventana, sin un único culpable.

La memoria no se puede comparar con los 486 MiB del día 0: aquel dato incluía el dispositivo gráfico, y en esta sesión ninguna de las dos versiones lo reservó. No se ha averiguado por qué. Los cambios posteriores a la medición son textos y correcciones menores.

---

# Cromaleta 1.0.0 · Rendimiento · Windows x64 · 18 de diciembre de 2026

**El cambio más visible está en la Biblioteca.** Ocho búsquedas con el trabajo de WPF procesado entre teclas pasaron de 53,11 a 8,71 ms. Seleccionar cinco diseños pasó de 60,71 a 16,71 ms. Procesar la misma secuencia sin vaciar la cola entre teclas pasó de 380,17 a 3,42 ms (111,1×). Ese último factor describe una ráfaga sintética. No mide la velocidad de toda la aplicación.

## Referencia y alcance

- Rama local `feature/v0.4.1-launch`, versión 0.4.1, HEAD `66e9178`. La referencia incluía cambios locales que aún no estaban en el commit. Se copiaron y calcularon hashes de 102 archivos antes de editar. El SHA-256 del inventario original es `B6448345ACBE4CB3EE3ADA5D80687A5A4F1501A37BFFD9BA11DDC6B196593A27`. Se cotejaron los archivos tras el ensayo. Los 80 archivos de compilación, pruebas y QA de la candidata empaquetada para reproducción coincidieron por SHA-256 con el árbol de trabajo. En la copia de referencia solo cambió el punto de entrada de QA para añadir el instrumento, que usa el mismo `Perf.cs` en ambos lados.
- Windows 11 Pro x64 26300, Core Ultra 9 185H de 22 procesadores lógicos, 31,7 GiB de RAM, NTFS local. .NET SDK 10.0.405, runtime de escritorio 10.0.16, Release x64, WPF en modo predeterminado, nivel 2. Ventana nativa de 1340 × 862 fuera del escritorio visible, ES, tema oscuro, sin activar ni iniciar el actualizador. Para las capturas se usó el modo de software de QA. Las preferencias y todos los destinos fueron temporales.
- Cinco parejas en procesos nuevos, orden AB, BA, AB, BA, AB. Dentro de cada proceso se toma la mediana de cinco muestras tras una de calentamiento. Se usan tres para búsqueda con cola procesada, temas e historial nuevo. El primer contenido, la primera entrada en cada vista y los lotes de disco se miden una vez por proceso. El valor publicado es la mediana de las cinco medianas o de los cinco valores individuales. Las reconstrucciones usan tres parejas. Se incluyen las muestras, sin quitar atípicos.
- `Stopwatch` mide tiempo transcurrido. `GC.GetAllocatedBytesForCurrentThread` cuenta asignaciones administradas del hilo del escenario. Las cifras excluyen otras hebras, GPU y búferes nativos. `Process` da CPU total, memoria residente, bytes privados y número de identificadores. El ahorro se calcula como 100 × (1 − después / antes). Una cifra negativa indica un aumento. Sin estimaciones mezcladas con las mediciones.
- La primera tanda se usó para detectar riesgos. Una navegación cronometrada una sola vez tras operaciones de duración muy diferente sugería un retraso importante. Se separó la primera visita y se midieron cinco recorridos iguales antes de los lotes y de las búsquedas. Se guardó la tanda anterior a los ajustes de Windows 10 como `nav-*`. Las cifras publicadas usan solo `final-*` en la raíz de `mediciones`.

## Medidas de interacción, renderizado y disco

| Operación | Antes ms | Después ms | Ahorro de tiempo | Antes KiB | Después KiB | Ahorro asignado |
|---|---:|---:|---:|---:|---:|---:|
| Primer contenido WPF, proceso nuevo | 1027,650 | 1018,307 | 0,91 % | — | — | — |
| Estudio, primera visita | 58,503 | 60,008 | −2,57 % | 3323,3 | 3231,7 | 2,76 % |
| Siluetas, primera visita | 144,688 | 104,103 | 28,05 % | 6382,1 | 5507,9 | 13,70 % |
| Capas, primera visita | 31,419 | 31,634 | −0,68 % | 1809,4 | 1807,6 | 0,10 % |
| Superficie, primera vuelta | 18,463 | 17,895 | 3,07 % | 1232,0 | 1152,9 | 6,42 % |
| Biblioteca, primera vuelta | 99,996 | 96,590 | 3,41 % | 7850,4 | 6168,0 | 21,43 % |
| Estudio, repetido | 32,751 | 32,363 | 1,18 % | 1965,1 | 1888,6 | 3,89 % |
| Siluetas, repetido | 53,182 | 52,223 | 1,80 % | 4619,3 | 4456,1 | 3,53 % |
| Capas, repetido | 26,819 | 27,357 | −2,00 % | 1782,8 | 1801,2 | −1,03 % |
| Superficie, repetido | 17,413 | 17,703 | −1,67 % | 1233,4 | 1154,0 | 6,43 % |
| Biblioteca, repetido | 85,904 | 67,861 | 21,00 % | 7848,0 | 6157,4 | 21,54 % |
| Seleccionar cinco diseños | 60,706 | 16,710 | 72,47 % | 12100,3 | 1527,0 | 87,38 % |
| Actualizar solo el acento cinco veces | 24,078 | 0,055 | 99,77 % | 8906,5 | 8,4 | 99,91 % |
| Diez ángulos nuevos | 13,478 | 14,440 | −7,14 % | 115,5 | 102,7 | 11,13 % |
| 70 miniaturas en caché | 0,443 | 0,021 | 95,26 % | 117,4 | 2,8 | 97,64 % |
| ICO en caché | 0,017 | 0,010 | 43,35 % | 2,5 | 1,1 | 55,10 % |
| ICO nuevo, siete resoluciones | 7,248 | 7,122 | 1,74 % | 283,8 | 278,0 | 2,02 % |
| Plan recursivo, 101 carpetas | 29,941 | 30,864 | −3,08 % | 502,3 | 502,3 | 0 % |
| Historial nuevo, 1.000 entradas | 33,542 | 35,516 | −5,89 % | 1941,2 | 1949,3 | −0,42 % |
| Historial en caché, 1.000 entradas | 0,712 | 0,760 | −6,84 % | 389,7 | 38,5 | 90,12 % |
| Aplicar a 20 carpetas | 308,445 | 293,524 | 4,84 % | 683,8 | 568,7 | 16,83 % |
| Revertir en 20 carpetas | 163,527 | 169,863 | −3,87 % | 2836,6 | 1261,3 | 55,54 % |
| 12 reglas, 501 archivos | 2,117 | 0,163 | 92,33 % | 1642,9 | 16,5 | 99,00 % |
| Detectar proyectos, 501 entradas | 0,229 | 0,186 | 18,60 % | 204,2 | 39,6 | 80,61 % |
| Dos cambios de tema | 151,795 | 112,700 | 25,76 % | 41674,0 | 18740,4 | 55,03 % |
| Ocho cambios de búsqueda, cola procesada | 53,105 | 8,709 | 83,60 % | 8073,9 | 343,1 | 95,75 % |
| Ocho cambios de búsqueda, ráfaga | 380,165 | 3,421 | 99,10 % | 7589,3 | 197,3 | 97,40 % |

La ráfaga usó `f → fo → fot → fotos → fot → fo → f → vacío`. En ambos casos se fuerza la disposición después de cada entrada. La prueba interactiva también permite al Dispatcher llegar a `ApplicationIdle` antes de la tecla siguiente. Las cinco medianas de la ráfaga quedaron entre 378,76 y 380,66 ms antes, y entre 3,08 y 3,74 ms después. Con procesamiento entre teclas los intervalos fueron 48,72–54,40 y 8,35–10,95 ms.

Los cambios de acento son una microprueba interna. Las selecciones completas incluyen inspector, diseño, previsualización y disposición. El ICO nuevo cambia el ángulo para evitar medir solo caché. El ensayo de reglas coloca 500 JPG y un `package.json`, con once extensiones ausentes y el JPG al final. El caso de coincidencia temprana conserva la salida inmediata.

## Animaciones y CPU

La prueba `--motion` activa **Fluidas** en un perfil temporal, comprueba accesibilidad y transición, y ejecuta 15 clics con esperas de 70 ms. Cinco parejas independientes en modo WPF predeterminado.

| Medida | Antes | Después |
|---|---:|---:|
| Tiempo mediano de gestionar el clic y disponer la interfaz | 15,03 ms | 6,85 ms |
| CPU de proceso acumulada durante los 15 cambios | 844 ms | 500 ms |
| Intervalo mediano entre eventos de renderizado de WPF | 4,16 ms | 4,16 ms |
| Percentil 95 del intervalo de esos eventos | 13,61 ms | 5,12 ms |
| CPU en una espera de dos segundos tras estabilizar | 0 ms | 0 ms |

El tiempo de gestión del clic baja un 54,42 %. Una ronda de referencia registró 42,77 ms de p95 y se mantuvo en el cálculo. Estos eventos fuera de pantalla no son fotogramas presentados por el monitor. La CPU de proceso avanza en saltos de unos 15,6 ms. En reposo dos muestras de la referencia registraron un salto. La mediana cero no demuestra consumo nulo. No se midió latencia física de teclado, ratón o pantalla.

## Memoria, inicio y distribución

| Medida | Antes | Después |
|---|---:|---:|
| Primer ContentRendered desde la entrada en QA, proceso nuevo | 1.027,65 ms | 1.018,31 ms |
| Memoria residente en reposo | 572,11 MiB | 573,07 MiB |
| Memoria privada en reposo | 524,84 MiB | 525,47 MiB |
| Memoria administrada al muestrear el reposo | 14,55 MiB | 16,07 MiB |
| Residentes tras aplicar y restaurar | 643,58 MiB | 627,29 MiB |
| Privados tras 48 imágenes de 512 px y GC de prueba | 614,34 MiB | 564,32 MiB |
| Privados al terminar la búsqueda | 636,70 MiB | 579,24 MiB |
| Pico residente del proceso completo | 704,09 MiB | 678,84 MiB |
| Identificadores al terminar | 592 | 592 |
| Reconstrucción Release, sin restaurar dependencias | 2,703 s | 2,754 s |
| ZIP portable | 63.189.158 B | 63.192.396 B |
| NSIS | 60.586.915 B | 60.590.899 B |
| Contenido extraído del ZIP, 269 archivos | 140.260.424 B | 140.266.056 B |

- Procesos recién abiertos con caché del sistema sin controlar. No se reinició Windows ni se vació su caché. El arranque frío de máquina queda sin medir. Los intervalos del primer contenido se solapan. El coste del perfil real con historial largo y comprobaciones de actualización queda fuera de este número.
- La memoria privada al final de la búsqueda baja 57,46 MiB en la secuencia completa. El valor inicial no disminuye. Los contadores son del proceso de QA, incluido WPF. Ni las diferencias entre renderizado por hardware y por software ni una sola sesión permiten atribuir el consumo a un controlador concreto o descartar fugas a largo plazo. El GC explícito se usa solo en la prueba de 48 vistas grandes.
- El ZIP crece 3.238 B y el instalador 3.984 B. No hay ahorro de distribución ni evidencia de builds más rápidas. Se conservó la distribución autónoma. El MSIX local de 62.240.341 B se generó con [MakeAppx del SDK oficial 10.0.26100.3916](https://www.nuget.org/packages/Microsoft.Windows.SDK.BuildTools/10.0.26100.3916). Se validaron la firma NuGet de autor y repositorio y la firma de Microsoft del ejecutable. El MSIX está sin firmar.

## Interpretación de los cambios pequeños

- Diez ediciones con ángulos nuevos pasan de 13,48 a 14,44 ms, un 7,14 % más, con un 11,13 % menos de asignaciones. Se conserva la clave exacta de imagen porque la anterior había dado falsos aciertos por redondeo y por confundir las dos caras. La diferencia es inferior a una décima de milisegundo por edición en ese recorrido. No se midió cada componente de ese desfase por separado.
- Historial y disco no demuestran una mejora de tiempo repetible. En el recorrido de WPF, aplicar a veinte carpetas costó un 4,84 % menos y deshacer un 3,88 % más. Aislando el motor con un ICO idéntico en cinco parejas y cinco lotes de veinte por proceso, las medianas de aplicar fueron 324,43 y 317,92 ms y las de deshacer 86,82 y 85,60 ms. Un proceso de referencia llegó a 592,57 ms de mediana para aplicar. En un segundo control con los mismos mil JSON, abrir un historial nuevo dio 46,56 y 45,97 ms. La mejora fiable es el menor volumen de asignaciones al volver a consultar el historial o al restaurar. La sonda de una carpeta sin Git pasó de diez excepciones de ausencia a cero.
- Se mantuvieron las operaciones de disco que garantizan la recuperación. Antes de reducirlas haría falta medir por separado latencia de vaciado, notificación al Explorador y antivirus, sin modificar la configuración de seguridad.

## De la auditoría a los cambios

El punto de entrada de la aplicación WPF atiende el modo completo, Quick Paint y la creación de carpetas. El espacio de trabajo publica los cambios, la ventana actualiza las vistas y `Studio.Art` produce los mapas de bits con WPF y WIC. La CLI comparte el motor y el renderizador. `Studio.Core` mantiene el diario JSON local, valida rutas y aplica las operaciones. `Studio.Updates` comprueba versiones de forma opcional al abrir y periódicamente mientras la aplicación está abierta. No se encontró un servicio residente adicional que eliminar.

La solución de Windows no necesita un motor web ni un paquete de gráficos externo en producción. La distribución autónoma incorpora el runtime de escritorio. Las pruebas usan xUnit. El código de Linux y sus dependencias se excluyeron del ensayo. No se cambió de lenguaje, runtime, nivel de aceleración ni formato de instalación.

| Prioridad y evidencia | Coste y riesgo | Decisión y control |
|---|---|---|
| Alta. Cada tecla retiraba y volvía a insertar elementos de la galería. | Medio. Podían aparecer huecos, pérdida de foco o resultados reordenados. | Mantener los controles, disponer solo los visibles y actualizar la visibilidad cuando cambia. Comparar etiquetas, coordenadas, orden, desplazamiento y capturas en cuadrícula y lista. |
| Alta. Cambiar el acento invalidaba cuatro recursos globales. Cambiar el acabado reconstruía el inspector. | Medio. Riesgo de dejar colores o selecciones antiguos. | Usar pinceles congelados para las vistas, notificar los controles vivos y renovar solo las pestañas de acabado. Publicar cada paleta completa de una vez. Comprobar el color del deslizador, la selección, los temas y las transiciones. |
| Alta. La primera visita al editor dibujaba las 85 siluetas y construía incluso los menús cerrados. | Medio. Posibles imágenes vacías y coste desplazado al primer clic. | Generar vistas próximas al área visible y crear las filas de cada desplegable al abrirlo. Recorrer las 85 formas, abrir un desplegable y comprobar los ocho resultados de la colección táctil. Abrir por primera vez sigue requiriendo construir esas filas. |
| Alta en lotes. Varias reglas consultaban los mismos archivos. | Bajo con una caché restringida a una evaluación. | Enumerar extensiones y nombres con los mismos límites de 2.000 archivos y 10.000 entradas para proyectos. Reutilizar resultados solo después de un fallo de coincidencia. Mantener prioridad, errores y exclusiones de enlaces y archivos offline. |
| Alta en sesiones largas. Las claves de imagen creaban cadenas redondeadas, confundían frontal y reverso y las imágenes grandes compartían 220 huecos con las miniaturas. | Medio. Una clave incorrecta muestra otro diseño. | Clave de valores exactos, copia de colecciones visuales y referencias débiles de identidad de imagen. Dos límites independientes, 220 vistas hasta 256 px y 4 grandes. Se verificaron cambios de cara, posición, precisión, mutación de matrices y expulsión. Los PNG se siguen tratando como búferes inmutables. Una quinta exportación grande distinta puede exigir recalcular la primera. |
| Media. El historial asignaba una ruta completa por acierto y deshacer creaba varias copias del mismo ICO. | Alto si se omiten controles de integridad. | Evitar construir rutas en aciertos de caché, usar memoria prestada para verificar y comparar, y evitar excepciones normales al buscar `.git` ausente. Conservar relecturas independientes, SHA-256, límites, bloqueos, sincronización a disco, copias, conflictos, restauración y notificaciones de la Shell. |
| Pendiente. Arranque, memoria de WPF en reposo y tamaño. | Alto si se cambia la aceleración o se recorta WPF y reflexión. | No se forzó renderizado por CPU ni se recortó la distribución. Para avanzar conviene medir trazas de arranque con un historial realista y perfiles de GPU por separado. |

La prueba inicial ya pasaba 133 casos. Se ejecutaron pruebas por bloque y el conjunto final incluye cuatro casos más sobre claves de caché y reglas. Se descartó una variante de pincel compartido porque, aunque aceleraba el cambio aislado de acento, empeoraba la navegación a Superficie en los dos ensayos comparables. Los resultados principales corresponden a la implementación conservada.

## Verificación y límites

- Restauración de dependencias bloqueada, Release con advertencias tratadas como errores y 137/137 pruebas, sin omisiones. Los analizadores de la compilación son la comprobación estática del proyecto de Windows. No hay un paso de lint separado en su flujo. Se comprobó también `git diff --check`.
- QA nativa de interfaz, ES/EN, temas y tamaños, selección, filtros, menús, editor, siluetas, reglas, presets, recuperación, icono visto por la Shell y restauración. Se aplicó y revirtió un lote de 50 carpetas y se probó un árbol de 1.001 elementos. La prueba de animaciones comprueba que la transición termina y respeta las preferencias. Se compararon 37 capturas comunes. 30 coincidieron byte por byte y se revisaron las otras siete. Variaban las horas y rutas de los ejemplos, el foco de cerrar en la rueda de color y los dos paneles que ahora admiten desplazamiento. Las capturas con rutas locales se quedan en los temporales.
- Se comprobó el ZIP, el instalador NSIS aislado, la retirada sin borrar un archivo ajeno y el rechazo de una descarga alterada. El ciclo local 0.4.1 → 0.4.2 → 0.4.1 → 0.4.2 usa una versión de prueba y conservó datos portables. No se instaló nada en el perfil habitual.
- La interfaz para Windows 10 x64 usa Segoe UI y Segoe MDL2 Assets explícitamente, la descripción del menú clásico y el marco sin esquinas DWM de Windows 11. Se revisaron 49 códigos privados contra la fuente MDL2 instalada. Se corrigió el fallo de posicionamiento de las dos ventanas auxiliares en escritorios bajos y se probó que los botones siguen accesibles con 360 unidades de altura. Las pruebas de presentación de las compilaciones 17763 y 19045 corrieron sobre Windows 11 26300. La política de presentación es inyectable solo desde el programa de QA.
- La compatibilidad objetivo desde 1809 x64 es distinta de la [matriz de soporte oficial de .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md#windows). El manifiesto declara la compilación 17763. El alias de consola usa [uap5, disponible desde 16299](https://learn.microsoft.com/en-us/uwp/schemas/appxpackage/uapmanifestschema/element-uap5-executionalias). El tratamiento de la barra oscura en Windows 10 es opcional, con marco normal si DWM rechaza el atributo. Véanse [atributos de ventana DWM](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/ne-dwmapi-dwmwindowattribute) y [MDL2](https://learn.microsoft.com/en-us/windows/apps/design/iconography/segoe-ui-symbol-font).
- Falta una sesión nativa en Windows 10, incluido el menú en el Explorador real, así como una instalación firmada de MSIX. La máquina local no ofrecía un invitado de Windows 10. Se validó en Windows 11 el [verificador para Windows PowerShell 5.1](../scripts/Test-WindowsDesktop.ps1), incluida la negativa a certificar Windows 10 en este host. Pasos en [QA.md](QA.md). No se extrapola a otros controladores, discos, USB, servicios de sincronización, accesibilidad o escalados de pantalla.

## Reproducción

Los resultados privados de esta ejecución están en `artifacts/Cromaleta-100X`, fuera de Git. El ZIP de reproducción `Cromaleta-100X-fuentes.zip` conserva dos árboles mínimos de fuentes de Windows con el medidor, ya que el commit por sí solo no contiene la referencia local sin confirmar. Se descomprimió el archivo en otra carpeta temporal, se recompilaron las dos copias con restauración bloqueada y se ejecutó una pareja de control que devolvió 113 campos. Esa pareja verifica el procedimiento y no forma parte de las cinco parejas publicadas. Para repetirlo, descomprimir en una carpeta temporal vacía. Con Windows x64, PowerShell 7 y el SDK de `global.json`, ejecutar desde la raíz extraída.

```powershell
foreach ($tree in 'before','after') {
    Push-Location $tree
    try {
        dotnet restore Cromaleta.slnx --locked-mode
        dotnet build Cromaleta.slnx -c Release --no-restore -warnaserror
        dotnet test --solution Cromaleta.slnx -c Release --no-build
    } finally { Pop-Location }
}
./scripts/Measure-Performance.ps1 -Reference ./before -Candidate ./after -Pairs 5
```

Para recalcular solo las medianas de los datos conservados, pasar `-Results` con la ruta a `mediciones`. Cada `final-*.jsonl` de la raíz contiene una línea por muestra. `benchmarks.csv` agrega además animación, reconstrucción y tamaños. El subdirectorio `ensayos` contiene controles intermedios que se excluyen del informe final. En el repositorio se puede ejecutar por separado cada recorrido.

```powershell
$env:CROMALETA_BENCH_GPU = '1'
dotnet run -c Release --project tools/Studio.QA -- --perf
dotnet run -c Release --project tools/Studio.QA -- --motion
Remove-Item Env:CROMALETA_BENCH_GPU
dotnet run -c Release --project tools/Studio.QA
dotnet run -c Release --project tools/Studio.QA -- --verify-ui
```

El ensayo de archivos aislado usa `ioLab` con el mismo ICO exportado por la CLI. El de historial usa `historyLab` con mil JSON generados una vez. En ambos se compila el pequeño programa y se alterna la DLL Release de Studio.Core en directorios de prueba. Los resultados de estos controles se conservan aparte. Las pruebas de archivos se limitan a directorios temporales nuevos.

## Exportación y dibujo, 1.4.2 frente a 1.5.0 · 29-12-2026

Windows 11 x64 (26300), Core Ultra 9 185H, .NET SDK 10.0.405, Release. Mismo arnés STA con las bibliotecas de `origin/main` (`8c8a6f5`) y de `cromaleta-close` (`2f6b376`). Cuatro procesos nuevos por lado, en orden alternado ABBA y BAAB. Dos calentamientos por proceso y escenario. Las medidas excluyen la preparación de las fotos y el horneado inicial de cristal. Las asignaciones son administradas, de todo el proceso, por operación. En cónica y miniaturas, cada muestra promedia seis operaciones.

|Escenario|Muestras por rama|Base en ms, mediana [mín–máx]|Rama en ms, mediana [mín–máx]|Asignado en MiB, mediana base → rama|
|---|---:|---:|---:|---:|
|H-10 · ICO de 13 tamaños, cuero y sticker de foto nuevo|28|282,02 [246,11–429,37]|311,92 [253,78–443,16]|221,668 → 221,675|
|H-14 · fotograma de cristal a 512 px, escena ya horneada|36|38,72 [33,89–43,25]|43,49 [31,91–82,97]|33,029 → 33,028|
|H-14 · degradado cónico nuevo a 256 px|36|16,00 [14,48–20,26]|16,34 [14,41–19,17]|0,262 → 0,262|
|H-14 · icono del Shell a 256 px, ruta de miniatura y hash|36|2,79 [2,29–4,17]|2,56 [1,88–4,24]|0,503 → 0,503|
|H-14 · recorte de sujeto a 320 px|28|278,07 [257,67–316,40]|291,45 [255,18–374,93]|150,333 → 150,332|

Los dos puntos quedan cerrados como medición, sin parche de rendimiento. Las asignaciones coinciden dentro de la dispersión y los rangos de tiempo se solapan. Cristal, ICO y recorte son los casos más costosos. En los dos primeros, la mediana de la rama fue mayor, con un rango amplio y sin cambios en su código de dibujo. Estas cifras no demuestran una mejora ni aíslan una regresión. Las propuestas de la auditoría siguen siendo hipótesis sin prueba de calidad de imagen ni medición de una implementación alternativa.
