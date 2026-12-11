# 📖 Guía de Almacén MVP

[← Instalación y presentación](../README.md) · [Descargar la plantilla](Plantilla-productos.xlsx)

## 1. Prepara tu cuenta

Al abrir la aplicación por primera vez, elige una contraseña propia y repítela. En las siguientes sesiones entra con el usuario **admin** y esa contraseña. Si actualizas una instalación, crea antes un respaldo y conserva tus credenciales.

![Creación de contraseña en el primer inicio](imagenes/primer-acceso.png)

![Pantalla de inicio de sesión](imagenes/sesion.png)

En **Configuración**, escribe el nombre de tu empresa, elige el logo y revisa los cambios antes de confirmarlos. También puedes personalizar el perfil. El modo claro viene activo inicialmente. Cambia el tema desde la barra superior para conservar tu elección en los siguientes inicios.

![Ejemplo de la interfaz en modo oscuro](imagenes/06-tema-oscuro.webp)

## 2. Crea tu catálogo

Para un solo artículo, entra en **Productos → Nuevo producto**. Prueba con un cuaderno, unidad **Unidad**, cantidad inicial **12**, mínimo **5**, costo **S/ 4** y precio **S/ 6**. Confirma y abre la ficha pulsando su fila.

Para varios artículos, abre una copia de la [plantilla de Excel](Plantilla-productos.xlsx). Mantén los diez encabezados en su orden original y escribe un producto por fila desde la segunda fila. Este ejemplo es una alternativa al registro manual.

| Código | Producto | Unidad | Inicial | Mínimo | Costo | Precio | Marca | Categoría | Subcategoría |
|---|---|---|---:|---:|---:|---:|---|---|---|
| CU-001 | Cuaderno A5 | Unidad | 12 | 5 | 4 | 6 | Andina | Papelería | Cuadernos |

Guarda el archivo como **.xlsx**. En **Productos → Importar Excel**, selecciónalo y revisa la validación antes de confirmar. Si hay errores, corrige los códigos repetidos o ya registrados y verifica que cantidades e importes sean números sin signos de moneda. Para aumentar el stock de un producto existente, registra una entrada.

## 3. Registra lo que llega

En **Registrar entrada**, revisa la fecha y completa los datos del documento y del responsable. Busca el cuaderno, introduce **8** unidades a **S/ 4** y pulsa **Agregar línea**. Comprueba el total de S/ 32 y guarda la entrada. El saldo pasa de 12 a **20**.

![Formulario para registrar mercadería recibida](imagenes/02-entrada.webp)

## 4. Entrega productos y conserva el vale

En **Registrar salida**, identifica al destinatario, busca el cuaderno y agrega **3** unidades. Revisa la cantidad antes de guardar. En **Historial de salidas y vales**, localiza el correlativo y abre el vale para imprimirlo.

![Registro de salida de productos](imagenes/03-salida.webp)

![Consulta de movimientos registrados](imagenes/04-historial.webp)

![Vale de salida con artículos y cantidades](imagenes/05-vale.webp)

## 5. Comprueba el resultado

En **Productos**, busca el cuaderno. Deben quedar **17 unidades**. A S/ 4 de último costo, representan **S/ 68** de inventario. El precio de venta de S/ 6 se usa por separado. En **Resumen**, el período filtra los movimientos y las existencias muestran el saldo actual.

## 6. Exporta o recupera tu información

- **Para analizar** · En Productos, pulsa **Exportar todo a Excel** y guarda el libro. Revisa las hojas de productos, entradas y salidas.
- **Para cambiar de PC** · Crea un respaldo en Configuración, cópialo a una unidad segura e instala la aplicación en el nuevo equipo. Abre Configuración y restaura la copia. Conserva la contraseña que usabas al crearla.
- **Antes de restaurar** · Guarda otra copia del estado actual. La restauración reemplaza los datos. Revisa el archivo seleccionado y confirma solo si corresponde al almacén correcto.
- **Para desinstalar** · Cierra el programa y busca Almacén MVP en las aplicaciones instaladas de Windows. Elige Desinstalar. Marca la eliminación de datos únicamente si deseas borrarlos y ya comprobaste tu copia externa.

Las capturas ilustran una empresa de ejemplo. Los nombres, las cifras y algunos controles pueden variar según la versión.

¿Tienes problemas al instalar, importar o restaurar? Consulta las [soluciones frecuentes](SOLUCIONES.md).

## 7. Conteo físico y Kardex

Desde Productos abre **Conteo físico**. Puedes filtrar por categoría. Escribe solamente las cantidades observadas. Deja en blanco los productos pendientes y escribe 0 si no queda ninguna unidad. **Guardar borrador** conserva las cantidades al cerrar sin modificar el stock. Vuelve al mismo panel para continuar.

Completa el responsable y el motivo de las diferencias. Pulsa **Aplicar conteo**, revisa las filas de todas las categorías y confirma. Si cambió el saldo durante un borrador, selecciona esa fila, pulsa **Actualizar base de fila** y vuelve a contar el producto. Cada acta confirmada recibe un número AJU y queda incluida en la hoja Conteos del Excel.

Ejemplo: con saldo 20 y conteo físico 18, el ajuste es −2. Abre la fila del producto y pulsa **Kardex** para ver el correlativo, responsable, motivo y saldo 18. El Kardex sigue el orden de registro, incluso si después ingresas un documento con fecha anterior. Los ajustes físicos no se suman a las compras ni a los vales de salida.
