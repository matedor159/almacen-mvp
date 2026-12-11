using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    class EditarProducto : Formulario
    {
        public Producto Resultado;
        public EditarProducto(Producto anterior, string codigo) : base(
            anterior == null ? "Nuevo producto" : "Editar producto", 560, 650)
        {
            ClientSize = new Size(930, 771);
            var matriz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
            matriz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            matriz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            Campos.Controls.Add(matriz);
            var identificador = CampoFicha(matriz, "Código", codigo, 0, 0);
            identificador.ReadOnly = true;
            var nombre = CampoFicha(matriz, "Nombre del producto", anterior == null ? "" : anterior.Nombre, 1, 0);
            var marca = CampoFicha(matriz, "Marca", anterior == null ? "" : anterior.Marca, 0, 1);
            var categoria = CampoFicha(matriz, "Categoría", anterior == null ? "" : anterior.Categoria, 0, 2);
            var subcategoria = CampoFicha(matriz, "Subcategoría", anterior == null ? "" : anterior.Subcategoria, 1, 2);
            var descripcion = CampoFicha(matriz, "Descripción", anterior == null ? "" : anterior.Descripcion, 0, 3, true);
            var unidad = CampoFicha(matriz, "Unidad de medida", anterior == null ? "Unidad" : anterior.Unidad, 1, 1);
            matriz.SetColumnSpan(matriz.GetControlFromPosition(0, 3), 2);
            var inicial = CampoFicha(matriz, "Stock inicial", anterior == null ? "0" : anterior.Inicial.ToString(), 0, 4);
            inicial.ReadOnly = anterior != null;
            var minimo = CampoFicha(matriz, "Stock mínimo", anterior == null ? "0" : anterior.Minimo.ToString(), 1, 4);
            var costo = CampoFicha(matriz, "Costo unitario (S/)", anterior == null ? "0" : anterior.Costo.ToString(), 0, 5);
            var precio = CampoFicha(matriz, "Precio de venta (S/)", anterior == null ? "0" : anterior.Precio.ToString(), 1, 5);
            string foto = anterior == null ? null : anterior.Foto;
            var acciones = Ui.Fila();
            var vista = new PictureBox { Size = new Size(112, 72), SizeMode = PictureBoxSizeMode.Zoom, Image = Ui.Imagen(foto) };
            vista.Disposed += delegate { if (vista.Image != null) vista.Image.Dispose(); };
            acciones.Controls.Add(vista);
            acciones.Controls.Add(Ui.Accion("Elegir foto", "\uEB9F", () => Validar(() =>
            {
                var elegida = Ui.ElegirImagen();
                if (elegida == null) return;
                foto = elegida;
                Ui.Foto(vista, Ui.Imagen(foto));
            }), true));
            acciones.Controls.Add(Ui.Peligro("Quitar foto", () => { foto = null; Ui.Foto(vista, null); }));
            Campos.Controls.Add(Ui.Texto("Imagen del producto", 10, true));
            Campos.Controls.Add(acciones);
            var aceptar = Ui.Accion("Guardar producto", "\uE74E", () => Validar(() =>
            {
                if (nombre.Text.Trim().Length == 0 || unidad.Text.Trim().Length == 0)
                    throw new InvalidOperationException("Completa el nombre y la unidad.");
                Resultado = new Producto { Codigo = codigo, Nombre = nombre.Text.Trim(), Unidad = unidad.Text.Trim(),
                    Inicial = Numero(inicial.Text), Minimo = Numero(minimo.Text),
                    Costo = Numero(costo.Text), Precio = Numero(precio.Text), Foto = foto,
                    Marca = marca.Text.Trim(), Categoria = categoria.Text.Trim(),
                    Subcategoria = subcategoria.Text.Trim(), Descripcion = descripcion.Text.Trim() };
                DialogResult = DialogResult.OK;
            }), true);
            var pie = Ui.Fila();
            pie.Controls.Add(aceptar);
            pie.Controls.Add(Ui.Boton("Cancelar", () => { DialogResult = DialogResult.Cancel; }));
            Campos.Controls.Add(pie);
            AcceptButton = aceptar;
            Shown += delegate { nombre.Focus(); };
        }

        static TextBox CampoFicha(TableLayoutPanel matriz, string titulo, string valor, int columna, int fila, bool largo = false)
        {
            var bloque = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = new Padding(0, 0, 12, 9) };
            bloque.Controls.Add(Ui.Texto(titulo, 9, true));
            var editor = Ui.Entrada(titulo);
            editor.Multiline = largo;
            editor.Text = valor ?? "";
            editor.MaxLength = largo ? 1500 : 140;
            var caja = Ui.CampoRedondo(editor, largo ? 65 : 37);
            caja.Dock = DockStyle.Fill;
            bloque.Controls.Add(caja);
            matriz.Controls.Add(bloque, columna, fila);
            return editor;
        }

        public static decimal Numero(string texto)
        {
            decimal valor;
            if (!decimal.TryParse(texto, System.Globalization.NumberStyles.AllowDecimalPoint |
                System.Globalization.NumberStyles.AllowLeadingWhite | System.Globalization.NumberStyles.AllowTrailingWhite,
                System.Globalization.CultureInfo.CurrentCulture, out valor) || valor < 0 || valor > 1000000000)
                throw new InvalidOperationException("Introduce un número entre 0 y 1,000,000,000. Usa punto para los decimales.");
            return valor;
        }
    }
}
