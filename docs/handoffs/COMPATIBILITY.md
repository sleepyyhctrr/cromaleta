# Encargo manual · laboratorio Windows

Responsable recomendado de validar el entorno físico. Se trata de trabajo posterior a la compilación local. No requiere acceso a código propietario, credenciales, cuentas de pago ni delegación adicional.

1. En un Windows 11 de laboratorio, usar una cuenta de prueba sin privilegios. Descargar o copiar el ZIP privado y el fichero de hashes. Verificarlo con Get-FileHash. Descomprimir en una carpeta nueva. Ejecutar cromactl.exe verify y comprobar Shell changed y Restored.
2. Conectar un USB vacío y desechable ya formateado. No formatear el dispositivo. Crear un directorio de prueba nuevo con dos subcarpetas y un archivo de contenido de prueba. Registrar tipo de sistema de archivos. Repetir en NTFS y exFAT si hay medios disponibles.
3. Abrir la aplicación. Añadir ambas subcarpetas, fijar un diseño diferente a una de ellas, previsualizar y aplicar. Cerrar la aplicación y comprobar Explorer. Mover temporalmente una carpeta de prueba en el mismo volumen, comprobar el icono relativo y devolverla a su ruta original. Revertir el lote. Comparar hashes y atributos. Si falla la sustitución conservar el diario.
4. Solo con permiso de sincronización explícito y con una cuenta de laboratorio, repetir en un árbol desechable del proveedor. Anotar si los marcadores de nube o puntos de reanálisis son rechazados. El rechazo seguro es un resultado válido de protección y no demuestra compatibilidad de sincronización.
5. Probar 100, 150 y 200 por ciento de escala en dos monitores. Verificar lector de pantalla, teclado, cambio de tema, inicio desde el menú contextual y retirada del acceso. No editar el Registro a mano.
6. Entregar un informe bajo docs/qa con versiones, medio, estados y pasos de reproducción. Omitir nombres y rutas privadas. Sin publicar ni fusionar. Detenerse ante cualquier archivo inesperado.
