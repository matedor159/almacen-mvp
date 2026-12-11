using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana
    {
        void ConteoFisico()
        {
            Pantalla("Conteo físico", "Escribe la cantidad observada. Una celda vacía omite el producto. Cero significa que lo contaste y no había unidades.");
            var barra = Ui.Fila();
            var categoria = new SelectorMvp { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
            Ui.EstiloLista(categoria);
            categoria.Items.Add("Todas las categorías");
            foreach (var c in datos.Productos.Select(p => p.Categoria).Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c))
                categoria.Items.Add(c);
            categoria.SelectedIndex = 0;
            var responsable = Buscar("Responsable");
            responsable.Text = datos.ResponsableBorrador ?? datos.NombrePerfil ?? "Administrador";
            var motivo = Buscar("Motivo del ajuste");
            motivo.Text = datos.MotivoBorrador ?? "";
            barra.Controls.Add(categoria);
            barra.Controls.Add(Ui.Texto("Responsable")); barra.Controls.Add(Ui.CampoRedondo(responsable));
            barra.Controls.Add(Ui.Texto("Motivo")); barra.Controls.Add(Ui.CampoRedondo(motivo));
            Agregar(barra);
            var tabla = Ui.Tabla("Código","Producto","Categoría","Base","Físico","Diferencia");
            tabla.ReadOnly = false;
            foreach (DataGridViewColumn col in tabla.Columns) col.ReadOnly = col.Name != "Físico";
            tabla.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            tabla.EditMode = DataGridViewEditMode.EditOnEnter;
            var pendientes = (datos.Borrador ?? new List<Medicion>()).ToDictionary(l => l.Codigo);
            foreach (var p in Productos(""))
            {
                Medicion previa;
                pendientes.TryGetValue(p.Codigo, out previa);
                int i = tabla.Rows.Add(p.Codigo, p.Nombre, p.Categoria, previa == null ? datos.Stock(p) : previa.Base,
                    previa == null ? null : (object)previa.Fisico, previa == null ? null : (object)(previa.Fisico-previa.Base));
                tabla.Rows[i].Tag = p;
            }
            categoria.SelectedIndexChanged += delegate {
                tabla.EndEdit(); tabla.CurrentCell = null;
                foreach (DataGridViewRow r in tabla.Rows)
                    r.Visible = categoria.SelectedIndex == 0 || ((Producto)r.Tag).Categoria == categoria.Text;
            };
            tabla.CellEndEdit += (s,e) => {
                var r = tabla.Rows[e.RowIndex]; decimal cantidad;
                string valor = Convert.ToString(r.Cells["Físico"].Value);
                r.Cells["Diferencia"].Value = string.IsNullOrWhiteSpace(valor) ? null :
                    decimal.TryParse(valor, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out cantidad) && cantidad >= 0 ?
                    (object)(cantidad - (decimal)r.Cells["Base"].Value) : "Revisar";
            };
            var acciones = Ui.Fila();
            Action<bool> guardar = aplicar => {
                tabla.EndEdit();
                var filas = new List<Medicion>();
                foreach (DataGridViewRow r in tabla.Rows)
                {
                    string valor = Convert.ToString(r.Cells["Físico"].Value).Trim();
                    if (valor.Length == 0) continue;
                    decimal cantidad;
                    if (!decimal.TryParse(valor, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out cantidad) || cantidad < 0)
                        throw new InvalidOperationException("Cantidad inválida para " + ((Producto)r.Tag).Nombre);
                    filas.Add(new Medicion { Codigo = ((Producto)r.Tag).Codigo, Base = (decimal)r.Cells["Base"].Value, Fisico = cantidad });
                }
                string resumen = filas.Count + " productos de todas las categorías, " + filas.Count(l => l.Base != l.Fisico) + " con diferencia.";
                if (aplicar)
                {
                    using (var revision = new Form { Text = "Revisar conteo completo", Width = 850, Height = 520, StartPosition = FormStartPosition.CenterParent })
                    {
                        var detalle = Ui.Tabla("Código", "Producto", "Base", "Físico", "Diferencia");
                        detalle.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                        foreach (var l in filas)
                            detalle.Rows.Add(l.Codigo, datos.Productos.Single(p => p.Codigo == l.Codigo).Nombre, l.Base, l.Fisico, l.Fisico-l.Base);
                        var continuar = Ui.Accion("Continuar a confirmación", "✓", () => revision.DialogResult = DialogResult.OK, true);
                        continuar.Dock = DockStyle.Bottom;
                        revision.Controls.Add(detalle); revision.Controls.Add(continuar);
                        if (revision.ShowDialog(this) != DialogResult.OK) return;
                    }
                }
                Guardar(() => {
                    if (aplicar) datos.AplicarConteo(filas,responsable.Text,motivo.Text);
                    else { datos.Borrador = filas; datos.MotivoBorrador = motivo.Text; datos.ResponsableBorrador = responsable.Text; }
                }, (aplicar ? "Aplicar el conteo al inventario. " : "Guardar el borrador sin ajustar el stock. ") + resumen);
                Inventario();
            };
            acciones.Controls.Add(Ui.Accion("Guardar borrador", "↓", () => Ejecutar(() => guardar(false))));
            acciones.Controls.Add(Ui.Accion("Aplicar conteo", "✓", () => Ejecutar(() => guardar(true)), true));
            acciones.Controls.Add(Ui.Accion("Actualizar base de fila", "↻", () => {
                var r = tabla.CurrentRow; if (r == null) return;
                if (!Ui.ConfirmarDosVeces(this,"Actualizar el saldo base de este producto y vaciar su medición para recontarlo.")) return;
                tabla.EndEdit(); r.Cells["Base"].Value = datos.Stock((Producto)r.Tag);
                r.Cells["Físico"].Value = null; r.Cells["Diferencia"].Value = null;
            }));
            Agregar(acciones); Agregar(tabla,true);
        }

        void Kardex(Producto p)
        {
            Pantalla("Kardex por producto", p.Codigo + " · " + p.Nombre + " · Orden de registro");
            var barra = Ui.Fila();
            barra.Controls.Add(Ui.Accion("Volver a la ficha","←",() => DetalleProducto(p)));
            Agregar(barra);
            var tabla = Ui.Tabla("Fecha","Correlativo","Movimiento","Ingreso","Egreso","Saldo","Responsable","Detalle");
            foreach (DataGridViewColumn columna in tabla.Columns) columna.SortMode = DataGridViewColumnSortMode.NotSortable;
            decimal saldo = p.Inicial;
            tabla.Rows.Add("—","—","Saldo inicial",saldo,0,saldo,"—","");
            var actas = datos.Actas().ToLookup(a => a.MovimientosPrevios);
            for (int i = 0; i <= datos.Movimientos.Count; i++)
            {
                foreach (var a in actas[i])
                foreach (var l in a.Lineas.Where(l => l.Codigo == p.Codigo))
                {
                    decimal diferencia = l.Fisico-l.Base;
                    saldo += diferencia;
                    tabla.Rows.Add(a.Fecha.ToString("g"),a.Id,"Conteo físico",Math.Max(0,diferencia),Math.Max(0,-diferencia),saldo,a.Responsable,a.Motivo);
                }
                if (i == datos.Movimientos.Count) break;
                var m = datos.Movimientos[i];
                foreach (var l in m.Lineas.Where(l => l.Codigo == p.Codigo))
                {
                    saldo += m.Entrada ? l.Cantidad : -l.Cantidad;
                    tabla.Rows.Add(m.Fecha.ToShortDateString(),m.Id,m.Entrada ? "Entrada" : "Salida",
                        m.Entrada ? l.Cantidad : 0,m.Entrada ? 0 : l.Cantidad,saldo,m.Responsable,m.Documento);
                }
            }
            Agregar(tabla,true);
        }
    }
}

