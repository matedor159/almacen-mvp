# Soluciones frecuentes de Almacén MVP

[Volver a la guía de uso](GUIA.md)

## Windows bloquea el instalador

La edición 1.1.0 se distribuye sin firma digital de confianza. Descarga la versión desde [Releases](https://github.com/matedor159/almacen-mvp/releases), conserva el texto del aviso y consulta al administrador si el equipo tiene una política de control de aplicaciones.

## Comprobar la descarga

Abre PowerShell en la carpeta descargada y ejecuta `Get-FileHash -Algorithm SHA256 -LiteralPath .\Instalar-Almacen-MVP.exe`. Compara el resultado completo con la línea del mismo archivo en `SHA256SUMS.txt` de esa versión. Si difiere, descarga ambos archivos de nuevo antes de abrir el instalador.

## El asistente no pide crear contraseña

La contraseña inicial se crea al abrir un almacén nuevo. Si conservaste los datos al reinstalar, entra con `admin` y la contraseña de ese almacén. Después de restaurar una copia, usa la contraseña vigente cuando se creó.

## No se puede abrir el almacén

Comprueba si hay otra ventana de Almacén MVP en la barra de tareas. Guarda el movimiento que estés preparando y cierra esa ventana antes de volver a abrir la aplicación. El programa bloquea el archivo de sesión para impedir escrituras simultáneas.

## Excel rechaza los encabezados

Descarga la [plantilla de productos](Plantilla-productos.xlsx). Conserva la primera fila y el orden de sus diez columnas. Pega los artículos desde la segunda fila y guarda en formato `.xlsx`. El libro de reporte lleva indicadores y tiene otra estructura.

## La hoja contiene fórmulas

Trabaja sobre una copia del libro. En Excel, copia las celdas calculadas y elige **Pegado especial → Valores** sobre la selección. Guarda la copia y vuelve a validarla en **Productos → Importar Excel**.

## Aparece un código duplicado

Busca el código en dos sitios: en la columna Código de la plantilla y en Productos. Si dos filas describen artículos distintos, asigna un código único a cada uno. Si el artículo ya existe y acaba de llegar más mercadería, registra una entrada con su código existente.

## Una fila tiene datos incompletos

Verifica código, producto y unidad. En los campos numéricos escribe cantidades e importes positivos o cero. Por ejemplo, introduce `4` como costo y `12` como cantidad inicial. Deja el símbolo de moneda fuera de la celda.

## El stock no coincide con las entradas de la semana

El stock actual incorpora el saldo inicial y los movimientos anteriores. Si había 12 unidades, recibiste 8 y entregaste 3, el saldo es 17. Al revisar el resumen semanal, compara entradas y salidas con las fechas de sus historiales.

## El valor del inventario difiere del precio de venta

El panel usa el último costo. Con 17 unidades a S/ 4 de costo, el valor del stock del producto es S/ 68, aunque su precio de venta sea S/ 6. Revisa el último costo registrado antes de investigar una diferencia.

## Comprobar un respaldo antes de cambiar de PC

Anota el código y saldo de un artículo y el correlativo de un movimiento. Restaura la copia en el equipo de destino, entra con la contraseña asociada y comprueba esos datos en Productos e Historial. Conserva el equipo de origen y la copia externa hasta terminar la revisión.

## Consultar las descargas de una versión

En los [datos públicos de la versión 1.1.0](https://api.github.com/repos/matedor159/almacen-mvp/releases/tags/v1.1.0), localiza cada archivo por `name` y lee su `download_count`. El EXE y el ZIP contienen el instalador. El archivo SHA256SUMS contiene las huellas de verificación. Una misma persona puede descargar varias veces.
