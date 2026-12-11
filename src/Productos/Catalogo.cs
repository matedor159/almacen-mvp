using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana
    {
        IEnumerable<Producto> Productos(string filtro)
        {
            return datos.Productos.Where(p => new[] { p.Codigo, p.Nombre, p.Marca, p.Categoria, p.Subcategoria }
                .Any(texto => Coincide(texto, filtro))).OrderBy(p => p.Codigo);
        }

        void Editar(Producto anterior)
        {
            string codigo = anterior == null ? "P-" + datos.SiguienteProducto.ToString("D6") : anterior.Codigo;
            using (var d = new EditarProducto(anterior, codigo))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                Guardar(() =>
                {
                    if (anterior == null) { datos.Productos.Add(d.Resultado); do { datos.SiguienteProducto++; } while (datos.Productos.Any(p => string.Equals(p.Codigo, "P-" + datos.SiguienteProducto.ToString("D6"), StringComparison.OrdinalIgnoreCase))); }
                    else datos.Productos[datos.Productos.FindIndex(p => p.Codigo == codigo)] = d.Resultado;
                }, anterior == null ? "Crear " + d.Resultado.Nombre + "." : "Actualizar " + anterior.Nombre + ".");
                DetalleProducto(d.Resultado);
            }
        }

        Button BotonExcel(string texto, string icono, Action accion, Color fondo, Color tinta)
        {
            var boton = (BotonMvp)Ui.Accion(texto, icono, () => Ejecutar(accion));
            boton.AutoSize = false;
            boton.Size = new Size(195, 42);
            boton.CentrarContenido = true;
            boton.BackColor = fondo;
            boton.ForeColor = tinta;
            boton.FlatAppearance.BorderColor = fondo;
            return boton;
        }

        void Inventario() { MostrarInventario("Todos"); }

        void MostrarInventario(string estado)
        {
            Pantalla("Productos", "Busca por código, nombre, marca o categoría. Haz clic en una fila para abrir su ficha.");
            var acciones = Ui.Fila();
            var buscar = Buscar("Código o nombre");
            buscar.Width = 295;
            Ui.Sugerencia(buscar, "Buscar producto o código interno");
            var estados = new SelectorMvp { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135,
                Margin = new Padding(0, 13, 10, 7), AccessibleName = "Estado de stock" };
            Ui.EstiloLista(estados);
            estados.Items.AddRange(new object[] { "Todos", "Normal", "Reponer", "Sin stock" });
            estados.SelectedItem = estado;
            var tabla = Ui.Tabla("Código", "Producto", "Marca", "Categoría", "Subcategoría", "Disponible", "Estado", "Precio");
            tabla.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            tabla.Columns["Producto"].MinimumWidth = 175;
            tabla.Columns["Código"].MinimumWidth = 89;
            tabla.RowTemplate.Height = 56;
            tabla.Cursor = Cursors.Hand;
            tabla.Columns.Add(new DataGridViewImageColumn { Name = "Imagen", HeaderText = "Imagen", Width = 90,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ImageLayout = DataGridViewImageCellLayout.Zoom });
            tabla.Columns["Imagen"].DefaultCellStyle.NullValue = null;
            var miniaturas = new List<Image>();
            Action liberar = () => { foreach (var imagen in miniaturas) imagen.Dispose(); miniaturas.Clear(); };
            tabla.Disposed += delegate { liberar(); };

            acciones.Controls.Add(Ui.CampoRedondo(buscar));
            acciones.Controls.Add(estados);
            acciones.Controls.Add(Ui.Accion("Nuevo producto", "", () => Ejecutar(() => Editar(null)), true));
            var grupoExcel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            grupoExcel.Controls.Add(BotonExcel("Importar Excel", "\uE8B5", ImportarExcel, Color.FromArgb(33, 91, 164), Color.White));
            grupoExcel.Controls.Add(BotonExcel("Exportar todo a Excel", "\uE896", ExportarExcel, Color.FromArgb(207, 166, 61), Color.FromArgb(32, 28, 17)));
            acciones.Controls.Add(grupoExcel);
            Agregar(acciones);
            var herramientas = Ui.Fila();
            herramientas.Controls.Add(Ui.Accion("Conteo físico", "✓", () => Ejecutar(ConteoFisico)));
            herramientas.Controls.Add(Ui.Accion("Registrar entrada", "\uE896", () => Registro(true)));
            herramientas.Controls.Add(Ui.Accion("Registrar salida", "\uE898", () => Registro(false)));
            herramientas.Controls.Add(Ui.Accion("Imprimir inventario", "\uE749", () => Ejecutar(() =>
            {
                // El informe respeta los filtros activos y conserva los códigos tal como se muestran.
                var lineas = tabla.Rows.Cast<DataGridViewRow>().SelectMany(fila =>
                {
                    var producto = (Producto)fila.Tag;
                    return new[] { producto.Codigo + "   " + producto.Nombre,
                        "Disponible: " + datos.Stock(producto) + " " + producto.Unidad + "    Precio: " + Ui.Moneda(producto.Precio),
                        "Estado: " + datos.Estado(producto), "" };
                }).ToList();
                if (lineas.Count == 0) lineas.Add("Sin productos para los filtros seleccionados.");
                MostrarReporte("Inventario", lineas);
            })));
            Agregar(herramientas);
            var tarjeta = Ui.Tarjeta();
            tarjeta.Padding = new Padding(13);
            tarjeta.Controls.Add(tabla);
            Agregar(tarjeta, true);
            Action cargar = () =>
            {
                tabla.Rows.Clear();
                liberar();
                foreach (var p in Productos(buscar.Text).Where(p => estados.SelectedIndex == 0 || datos.Estado(p) == estados.Text))
                {
                    Image miniatura = null;
                    using (var original = Ui.Imagen(p.Foto))
                    {
                        if (original != null)
                        {
                            double escala = Math.Min(63d / original.Width, 47d / original.Height);
                            miniatura = new Bitmap(original, Math.Max(1, (int)(original.Width * escala)),
                                Math.Max(1, (int)(original.Height * escala)));
                            miniaturas.Add(miniatura);
                        }
                    }
                    int fila = tabla.Rows.Add(p.Codigo, p.Nombre, p.Marca, p.Categoria, p.Subcategoria,
                        datos.Stock(p), datos.Estado(p), Ui.Moneda(p.Precio), miniatura);
                    tabla.Rows[fila].Tag = p;
                    tabla.Rows[fila].Cells["Estado"].Style.ForeColor = datos.Stock(p) == 0 ? Ui.Rojo :
                        datos.Estado(p) == "Reponer" ? Ui.Oro : Ui.Verde;
                }
                tabla.ClearSelection();
            };
            buscar.TextChanged += delegate { cargar(); };
            estados.SelectedIndexChanged += delegate { cargar(); };
            tabla.CellClick += (s, e) => { if (e.RowIndex >= 0) DetalleProducto((Producto)tabla.Rows[e.RowIndex].Tag); };
            tabla.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter || tabla.CurrentRow == null) return;
                e.SuppressKeyPress = true;
                DetalleProducto((Producto)tabla.CurrentRow.Tag);
            };
            cargar();
        }

        void DetalleProducto(Producto p)
        {
            Pantalla("Detalle del producto", "Productos  /  " + p.Codigo);
            var barra = Ui.Fila();
            barra.Controls.Add(Ui.Accion("Kardex", "≡", () => Ejecutar(() => Kardex(p))));
            barra.Controls.Add(Ui.Accion("Editar producto", "", () => Ejecutar(() => Editar(p))));
            barra.Controls.Add(Ui.Accion("Volver a productos", "", Inventario));
            Agregar(barra);
            var columnas = Columnas(35, 65);
            var izquierda = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                Margin = new Padding(0, 0, 16, 0) };
            izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
            izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
            var foto = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = Ui.Imagen(p.Foto) };
            foto.Disposed += delegate { if (foto.Image != null) foto.Image.Dispose(); };
            var fotoPanel = PanelResumen("Imagen del producto", foto.Image == null ? "Sin foto registrada" : "", foto, null);
            fotoPanel.Margin = new Padding(0, 0, 0, 13);
            izquierda.Controls.Add(fotoPanel, 0, 0);
            var general = Ui.Tabla("Campo", "Información");
            general.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            general.RowTemplate.Height = 31;
            general.Rows.Add("Código", p.Codigo);
            general.Rows.Add("Marca", p.Marca ?? "—");
            general.Rows.Add("Categoría", p.Categoria ?? "—");
            general.Rows.Add("Subcategoría", p.Subcategoria ?? "—");
            general.Rows.Add("Precio", Ui.Moneda(p.Precio));
            izquierda.Controls.Add(PanelResumen("Información general", "", general, null), 0, 1);
            var derecha = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            derecha.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
            derecha.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
            var descripcion = new RichTextBox { ReadOnly = true, BorderStyle = BorderStyle.None,
                BackColor = Ui.Panel, ForeColor = Ui.Blanco, Text = string.IsNullOrWhiteSpace(p.Descripcion) ?
                    "Sin descripción registrada." : p.Descripcion, TabStop = false };
            var tarjeta = PanelResumen(p.Nombre, "Descripción", descripcion, null);
            tarjeta.Margin = new Padding(0, 0, 0, 13);
            derecha.Controls.Add(tarjeta, 0, 0);
            var existencias = Ui.Tabla("Disponible", "Unidad", "Stock mínimo", "Entradas", "Salidas", "Valorizado");
            existencias.Columns["Unidad"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            decimal stock = datos.Stock(p);
            existencias.Rows.Add(stock, p.Unidad, p.Minimo, datos.Cantidad(p, true), datos.Cantidad(p, false), Ui.Moneda(stock * p.Costo));
            derecha.Controls.Add(PanelResumen("Existencias", "Estado actual · " + datos.Estado(p), existencias, null), 0, 1);
            columnas.Controls.Add(izquierda, 0, 0);
            columnas.Controls.Add(derecha, 1, 0);
            Agregar(columnas, true);
        }


    }
}

