# Dirección de producto

Se evaluaron los tres bocetos SVG antes de construir la ventana.

* [Atelier](concepts/atelier.svg) ofrece cuatro columnas y una selección muy legible. La zona de destino y las muestras de acabado tienen el mismo peso. Rescatamos la densidad.
* [Prism](concepts/prism.svg) deja espacio al color, separa las acciones del destino y facilita comparar iconos. Elegimos su fondo tinta, su acento violeta y su inspector fijo. Los códigos de color repetidos y los rótulos técnicos distraen. Se sustituyen por nombres breves en la galería.
* [Linen](concepts/linen.svg) da mucha personalidad a una colección cálida. Su papel crema altera la percepción de blancos y grises y reduce el número de elementos visibles.

Los conceptos son exploraciones estáticas. Sus cifras, rutas de ejemplo y acciones no constituyen experiencias verificadas.

## Sistema

Usar Segoe UI Variable con respaldo Segoe UI, iconos de acción Segoe Fluent Icons del sistema con respaldo Segoe MDL2 Assets en Windows 10 y vectores originales para exportación. Escala de espacio de 4 DIP con interiores de 8, 12, 16 y 24. Texto normal de 13 o 14, encabezados de 18 y 28. Fondo de trabajo mate, más oscuro que el inspector, separadores finos y un único botón violeta prioritario en cada grupo. Selección mediante borde y marca. El foco de teclado conserva su contorno. Cada botón icónico lleva nombre accesible y ayuda. Los paneles laterales quedan fijos, el contenido central se adapta y desplaza verticalmente. Se evita la transparencia del fondo del escritorio para juzgar mejor el color.

## Estudio, temas y movimiento

La interfaz de Cromaleta 1.0 mantiene la identidad de estudio de diseño sobre WPF: lienzo de galería sin bordes repetidos, tarjetas que se elevan ligeramente al pasar el ratón, inspector estable y tipografía compacta. Ofrece **5 temas curados + Sistema** (*Carbón*, *Alabastro*, *Arena Nirela*, *Noche Índigo* y *Bosque*), **Croma vivo** adaptativo que armoniza el halo y el anillo de selección con el color de la carpeta activa manteniendo contraste legible, y selector de animaciones **Sistema / Fluidas / Reducidas** que respeta el movimiento reducido y el alto contraste.

**Studio Floating** (`Ctrl+B`) convierte la ventana en islas redondeadas con una barra de iconos compacta; la barra lateral se expande al pasar el ratón sin desplazar la cuadrícula. El **Super Dock** panorámico opcional se sitúa en la parte inferior central y oculta el inspector derecho. El Inspector permite alternar en vivo el fondo de simulación (*Auto / Exp. Oscuro / Exp. Claro*) y la escala (*256 / 48 / 32 / 16 px*).

La galería y el inspector usan el mismo dibujo que genera el ICO. El símbolo se dibuja a mayor tamaño relativo a 16 y 24 px. Los cambios de diseño no tocan el disco de destino hasta confirmar el resumen.

## Compatibilidad visual

En Windows 11 se usan esquinas redondeadas nativas (`DWMWCP_ROUND`), barra de título oscura con el atributo DWM correspondiente y Segoe UI Variable / Segoe Fluent Icons. En Windows 10 se mantiene el marco estándar, la barra de título oscura compatible (atributo 19 en 1809/1903 y 20 desde 2004), Segoe UI y Segoe MDL2 Assets; el texto del menú contextual se adapta a Windows 10 o a *«Mostrar más opciones»* de Windows 11. Los diálogos auxiliares se ajustan al área de trabajo con desplazamiento vertical para seguir siendo utilizables en ventanas bajas. Las pruebas de presentación para 1809 y 22H2 se ejecutan en Windows 11; la revisión física en un equipo Windows 10 sigue pendiente ([pruebas y límites](QA.md)).
