# Dirección de producto

Se evaluaron los tres bocetos SVG antes de construir la ventana.

* [Atelier](concepts/atelier.svg) ofrece cuatro columnas y una selección muy legible. La zona de destino y las muestras de acabado tienen el mismo peso. Rescatamos la densidad.
* [Prism](concepts/prism.svg) deja espacio al color, separa las acciones del destino y facilita comparar iconos. Elegimos su fondo tinta, su acento violeta y su inspector fijo. Los códigos de color repetidos y los rótulos técnicos distraen. Se sustituyen por nombres breves en la galería.
* [Linen](concepts/linen.svg) da mucha personalidad a una colección cálida. Su papel crema altera la percepción de blancos y grises y reduce el número de elementos visibles.

Los conceptos son exploraciones estáticas. Sus cifras, rutas de ejemplo y acciones no constituyen experiencias verificadas.

## Sistema

Usar Segoe UI Variable, iconos de acción Segoe Fluent Icons del sistema y vectores originales para exportación. Escala de espacio de 4 DIP con interiores de 8, 12, 16 y 24. Texto normal de 13 o 14, encabezados de 18 y 28. Fondo de trabajo mate, más oscuro que el inspector, separadores finos y un único botón violeta prioritario en cada grupo. Selección mediante borde y marca. El foco de teclado conserva su contorno. Cada botón icónico lleva nombre accesible y ayuda. Los paneles laterales quedan fijos, el contenido central se adapta y desplaza verticalmente. Se evita la transparencia del fondo del escritorio para juzgar mejor el color.

La galería y el inspector usan el mismo dibujo que genera el ICO. El símbolo se dibuja a mayor tamaño relativo a 16 y 24 px. Los cambios de diseño no tocan el disco de destino hasta confirmar el resumen.
