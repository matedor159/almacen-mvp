using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana
    {
        void Registro(bool entrada)
        {
            Pantalla(entrada ? "Registrar entrada" : "Registrar salida",
                "Correlativo " + datos.Siguiente(entrada) + " · Agrega las líneas y guarda el movimiento.");
            var cabecera = Ui.Fila();
            var fecha = new FechaCampo();
            var documento = Buscar("Documento");
            var responsable = Buscar("Responsable");
            var beneficiario = Buscar("Beneficiario");
            var area = Buscar("Área");
            var observacion = Buscar("Observación");
            CampoRegistro(cabecera, "Fecha", fecha, 150);
            CampoRegistro(cabecera, "Documento", documento, 150);
            CampoRegistro(cabecera, "Responsable", responsable, 160);
            if (!entrada)
            {
                CampoRegistro(cabecera, "Beneficiario", beneficiario, 160);
                CampoRegistro(cabecera, "Área", area, 140);
            }
            CampoRegistro(cabecera, "Observación", observacion, 220);
            Agregar(cabecera);

            var editor = Ui.Fila();
            var busqueda = Buscar("Buscar producto por código o nombre");
            Ui.Sugerencia(busqueda, "Código o nombre");
            var productos = new SelectorMvp { Width = 233, DropDownStyle = ComboBoxStyle.DropDownList,
                AccessibleName = "Producto", BackColor = Ui.Panel, ForeColor = Ui.Blanco };
            Ui.EstiloLista(productos);
            var cantidad = Buscar("Cantidad");
            var costo = Buscar("Costo unitario");
            var existencias = Ui.Texto("");
            var imagen = new PictureBox { Size = new Size(50, 42), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(2, 16, 8, 0) };
            var pendientes = new List<Linea>();
            var tabla = Ui.Tabla("Código", "Producto", "Unidad", "Cantidad", "Costo unitario", "Total");
            tabla.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            tabla.Columns["Producto"].MinimumWidth = 160;
            var total = Ui.Texto("");
            total.ForeColor = Ui.Oro;

            Func<Producto> seleccion = () =>
            {
                var opcion = productos.SelectedItem as OpcionProducto;
                return opcion == null ? null : opcion.Producto;
            };
            Action mostrarStock = () =>
            {
                var p = seleccion();
                decimal numero;
                decimal prevista = decimal.TryParse(cantidad.Text, out numero) &&
                    numero >= 0 && numero <= 1000000000 ? numero : 0;
                decimal cambio = p == null ? 0 : pendientes.Where(l => l.Codigo == p.Codigo).Sum(l => l.Cantidad) + prevista;
                existencias.Text = p == null ? "Selecciona un producto" :
                    "Stock: " + datos.Stock(p) + " → " + (datos.Stock(p) + (entrada ? cambio : -cambio)) +
                    "   ·   Último costo: " + Ui.Moneda(p.Costo);
            };
            Action recargarProductos = () =>
            {
                productos.BeginUpdate();
                productos.Items.Clear();
                foreach (var p in Productos(busqueda.Text)) productos.Items.Add(new OpcionProducto(p));
                productos.SelectedIndex = productos.Items.Count > 0 ? 0 : -1;
                productos.EndUpdate();
                mostrarStock();
            };
            Action refrescar = () =>
            {
                tabla.Rows.Clear();
                foreach (var linea in pendientes)
                {
                    int i = tabla.Rows.Add(linea.Codigo, linea.Nombre, linea.Unidad, linea.Cantidad,
                        Ui.Moneda(linea.Costo), Ui.Moneda(linea.Costo * linea.Cantidad));
                    tabla.Rows[i].Tag = linea;
                }
                total.Text = pendientes.Count + " línea(s)   ·   Total " +
                    Ui.Moneda(pendientes.Sum(l => l.Costo * l.Cantidad));
                mostrarStock();
            };
            busqueda.TextChanged += delegate { recargarProductos(); };
            cantidad.TextChanged += delegate { mostrarStock(); };
            productos.SelectedIndexChanged += delegate
            {
                var p = seleccion();
                costo.Text = p == null ? "" : p.Costo.ToString();
                Ui.Foto(imagen, p == null ? null : Ui.Imagen(p.Foto));
                mostrarStock();
            };
            imagen.Disposed += delegate { if (imagen.Image != null) imagen.Image.Dispose(); };
            CampoRegistro(editor, "Buscar producto", busqueda, 163);
            CampoRegistro(editor, "Producto", productos, 238);
            CampoRegistro(editor, "Cantidad", cantidad, 90);
            if (entrada) CampoRegistro(editor, "Costo (S/)", costo, 100);
            editor.Controls.Add(imagen);
            var agregarLinea = Ui.Accion("Agregar línea", "\uE710", () => Ejecutar(() =>
            {
                var p = seleccion();
                if (p == null) throw new InvalidOperationException("Selecciona un producto del inventario.");
                decimal n = EditarProducto.Numero(cantidad.Text);
                if (n == 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");
                if (!entrada && n + pendientes.Where(l => l.Codigo == p.Codigo).Sum(l => l.Cantidad) > datos.Stock(p))
                    throw new InvalidOperationException("La cantidad supera el stock disponible.");
                pendientes.Add(new Linea { Codigo = p.Codigo, Nombre = p.Nombre, Unidad = p.Unidad,
                    Cantidad = n, Costo = entrada ? EditarProducto.Numero(costo.Text) : p.Costo });
                cantidad.Clear();
                refrescar();
                busqueda.Focus();
            }), true);
            agregarLinea.Margin = new Padding(0, 17, 0, 3);
            editor.Controls.Add(agregarLinea);
            Agregar(editor);
            Agregar(existencias);
            var datosTabla = Ui.Tarjeta();
            datosTabla.Padding = new Padding(11);
            datosTabla.Controls.Add(tabla);
            Agregar(datosTabla, true);
            Agregar(total);

            var acciones = Ui.Fila();
            acciones.Controls.Add(Ui.Accion(entrada ? "Guardar entrada" : "Guardar salida", "\uE74E", () => Ejecutar(() =>
            {
                if (responsable.Text.Trim().Length == 0) throw new InvalidOperationException("Completa el responsable.");
                if (!entrada && (beneficiario.Text.Trim().Length == 0 || area.Text.Trim().Length == 0))
                    throw new InvalidOperationException("Completa el beneficiario y el área.");
                var m = new Movimiento { Entrada = entrada, Fecha = fecha.Value.Date,
                    Documento = documento.Text.Trim(), Responsable = responsable.Text.Trim(),
                    Beneficiario = beneficiario.Text.Trim(), Area = area.Text.Trim(), Observacion = observacion.Text.Trim(),
                    Lineas = new List<Linea>(pendientes) };
                Guardar(() => datos.Registrar(m), "Registrar " + (entrada ? "la entrada" : "la salida") + " de " + pendientes.Count + " línea(s).");
                Registro(entrada);
                MessageBox.Show(this, m.Id + " guardado correctamente.", "Almacén MVP");
            }), true));
            acciones.Controls.Add(Ui.Peligro("Quitar línea", () =>
            {
                if (tabla.CurrentRow == null || !Ui.ConfirmarDosVeces(this, "Quitar la línea del borrador.")) return;
                pendientes.Remove((Linea)tabla.CurrentRow.Tag);
                refrescar();
            }));
            acciones.Controls.Add(Ui.Peligro("Limpiar", () =>
            {
                if (pendientes.Count == 0 || Ui.ConfirmarDosVeces(this, "Descartar las líneas pendientes.")) Registro(entrada);
            }));
            acciones.Controls.Add(Ui.Accion("Ver historial", "\uE81C", () => Historial(entrada)));
            Agregar(acciones);

            var ultimos = datos.Movimientos.Where(m => m.Entrada == entrada).Reverse().Take(3)
                .Select(m => m.Id + " · " + m.Fecha.ToString("dd/MM") + " · " + m.Lineas.Count + " línea(s)");
            Agregar(Ui.Texto("Últimos registros   " + string.Join("   |   ", ultimos)));
            recargarProductos();
            refrescar();
        }

        static void CampoRegistro(FlowLayoutPanel padre, string etiqueta, Control control, int ancho)
        {
            var grupo = new TableLayoutPanel { ColumnCount = 1, Width = ancho, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(ancho, 0), Margin = new Padding(0, 0, 8, 0) };
            grupo.Controls.Add(Ui.Texto(etiqueta));
            control.Width = ancho - 8;
            control.Margin = new Padding(0, 0, 0, 4);
            var editor = control as TextBox;
            grupo.Controls.Add(editor == null ? control : Ui.CampoRedondo(editor));
            padre.Controls.Add(grupo);
        }

        sealed class OpcionProducto
        {
            public readonly Producto Producto;
            public OpcionProducto(Producto p) { Producto = p; }
            public override string ToString() { return Producto.Codigo + " · " + Producto.Nombre; }
        }

    }
}
