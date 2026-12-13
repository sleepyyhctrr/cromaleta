# Investigación de producto · 13 de diciembre de 2026

## Alcance y método

Se consultaron el [anuncio enlazado](https://www.reddit.com/r/SideProject/comments/1yiz4co/built_a_tiny_windows_11_tool_to_customize_folder/), la [ficha de Folder Feather en Microsoft Store para EE. UU.](https://apps.microsoft.com/detail/9P7VK4RWTKBC?hl=en-US&gl=US), sus cinco capturas públicas, publicaciones previas y documentación de Microsoft. Las observaciones de interfaz y los requisitos de comportamiento se separaron de la implementación. No se descargó el paquete de Folder Feather, no se utilizaron recursos de su producto ni se inspeccionó código, almacenamiento privado o licencias. No había una instalación local de prueba identificada. Se descartaron del espacio de trabajo las copias temporales de las capturas consultadas.

El análisis de caja negra se limita a entradas y resultados visibles en demostraciones publicadas. El hilo enlazado anuncia lotes ilimitados, carpetas anidadas, superposiciones y reutilización de diseños. La [demostración de formas del autor](https://www.reddit.com/r/windowsapps/comments/1y7f9b0/just_pushed_the_biggest_update_yet_for_folder/) explica el ajuste de pestañas y frontal, esquinas, inclinación, papeles y recortes. Se pudo consultar la descripción de la demostración. No se midieron su rendimiento, su tráfico ni la fiabilidad del binario.

## Recorridos observables

|Entrada o situación|Resultado que muestra el material público|Decisión de Cromaleta|
|---|---|---|
|Elegir un destino y un estilo|La primera captura muestra una zona de ruta, temas filtrables, un lienzo y controles de acabado|Primero se puede diseñar sin elegir destino. Los cambios se revisan juntos|
|Recuperar un diseño|La segunda captura organiza favoritos por tipo y expone dos colores y dirección|Separar estrellas del catálogo y presets editables|
|Importar gráficos|La tercera muestra biblioteca de imágenes y parámetros de emblema|Normalizar a PNG en memoria. SVG de geometría restringida|
|Ajustar forma|La cuarta agrupa controles de pestaña, frente, luz y formas|Controles de geometría, contorno propio y símbolo recortado|
|Cerrar la utilidad|La quinta muestra el resultado en el Explorador|Usar un ICO relativo y metadatos de carpeta sin proceso residente|

La [publicación del panel de carpetas](https://www.reddit.com/r/windowsapps/comments/1xxilz7/updated_folder_feather_v112_added_a_dashboard_to/) explica el restablecimiento de personalizaciones anteriores y menciona el caché del Explorador. Se ha tratado el cambio externo entre vista previa y escritura como un conflicto. En la discusión sobre formas se solicita asignar iconos distintos por carpeta en un solo lote. Es una señal de necesidad, no prueba de ausencia en la versión actual.

## Modelo comercial y límites

La ficha estadounidense anuncia una descarga gratuita con herramientas básicas y una compra única Pro. Atribuye a Pro catorce temas, recortes e importación PNG, SVG e ICO. El autor [describe el desbloqueo vitalicio](https://www.reddit.com/r/SideProject/comments/1xybdns/i_built_folder_feather_a_100_offline_windows_11/) y en otra publicación explica que se puede experimentar con el editor. No se verificaron precios regionales ni el punto exacto del bloqueo. La afirmación de funcionamiento privado procede de la ficha y del autor.

Cromaleta ofrece las herramientas implementadas bajo MIT. Sus 64 composiciones tienen símbolos vectoriales propios. Entre las diferencias figuran reglas manuales, CLI, JPG, capas reordenables, vista previa confirmada y restauración en orden inverso. Permite arrastrar pestaña y frontal, cambiar esquinas por separado y combinar hasta ocho formas de recorte, unión, relieve o grabado entre ambas caras. Son opciones independientes. No se verificó equivalencia exacta de cada parámetro comercial.

## Identidad

El nombre propuesto coincide con [Folder Studio – Custom Folder Icons](https://apps.microsoft.com/detail/9P35895HCXWG?hl=en-US&gl=US) y con [un repositorio de personalización de iconos](https://github.com/sameerasw/folder-studio). Se descartó para distribución. La búsqueda preliminar de Cromaleta en Microsoft Store, GitHub y web general no mostró coincidencia directa en esta categoría. Se propone el identificador de repositorio cromaleta. La búsqueda no acredita disponibilidad registral. Antes de publicar conviene comprobar las marcas en los territorios previstos y la disponibilidad del identificador en la cuenta elegida.

## Evidencia propia

El programa de verificación lee tres veces la imagen resuelta por Windows a través de [SHGetFileInfoW](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow), sobre una carpeta temporal vacía. La imagen central es el resultado de la operación real. La final se comparó byte a byte con la inicial.

|Antes|Aplicado|Restaurado|
|---|---|---|
|![Antes](images/shell-before.png)|![Aplicado](images/shell-applied.png)|![Restaurado](images/shell-restored.png)|
