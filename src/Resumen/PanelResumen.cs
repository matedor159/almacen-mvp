using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana
    {
        int diasResumen = 7;

        void Resumen()
        {
            while (contenido.Controls.Count > 0) contenido.Controls[0].Dispose();
            foreach (var item in navegacion)
            {
                item.Value.Seleccionado = item.Key == "Resumen";
                item.Value.Invalidate();
            }

            DateTime hasta = DateTime.Today;
            DateTime desde = hasta.AddDays(1 - diasResumen);
            var periodo = datos.Movimientos.Where(m => m.Fecha.Date >= desde && m.Fecha.Date <= hasta).ToList();
            var productos = datos.Productos;
            var estados = new[] { "Normal", "Reponer", "Sin stock" };
            var colores = new[] { Ui.Verde, Ui.Oro, Color.FromArgb(229, 119, 120) };
            Func<bool, decimal> unidades = entrada => periodo.Where(m => m.Entrada == entrada).SelectMany(m => m.Lineas).Sum(l => l.Cantidad);
            Func<string, int> contar = estado => productos.Count(p => datos.Estado(p) == estado);

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Ui.Fondo };
            var cuerpo = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1,
                Padding = new Padding(32, 28, 32, 24), Margin = new Padding(0) };
            cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            scroll.Controls.Add(cuerpo);
            contenido.Controls.Add(scroll);

            var encabezado = Columnas(46, 54);
            var textos = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, Margin = new Padding(0) };
            var etiqueta = Ui.Texto(datos.Empresa.ToUpper() + " · PANEL DE GESTIÓN", 9, true);
            etiqueta.ForeColor = Ui.Oro;
            etiqueta.Margin = new Padding(0, 0, 0, 6);
            etiqueta.MaximumSize = new Size(445, 0);
            textos.Controls.Add(etiqueta);
            var titulo = Ui.Texto("Bienvenido, " + (string.IsNullOrWhiteSpace(datos.NombrePerfil) ? "Admin" : datos.NombrePerfil), 29, true);
            titulo.Margin = new Padding(0, 0, 0, 3);
            textos.Controls.Add(titulo);
            var rango = Ui.Texto("Resumen del " + desde.ToString("dd/MM/yyyy") + " al " + hasta.ToString("dd/MM/yyyy"), 10);
            rango.ForeColor = Ui.Suave;
            textos.Controls.Add(rango);
            encabezado.Controls.Add(textos, 0, 0);

            var filtro = Ui.Fila();
            filtro.Dock = DockStyle.Fill;
            filtro.FlowDirection = FlowDirection.RightToLeft;
            filtro.Margin = new Padding(0, 26, 0, 0);
            var plazos = new[] { 365, 180, 90, 30, 15, 7, 1 };
            string[] nombres = { "1 año", "180 días", "90 días", "30 días", "15 días", "7 días", "1 día" };
            for (int i = 0; i < plazos.Length; i++)
            {
                int plazo = plazos[i];
                var boton = (BotonMvp)Ui.Boton(nombres[i], () => { diasResumen = plazo; Resumen(); });
                boton.AutoSize = false;
                boton.MinimumSize = Size.Empty;
                boton.Size = new Size(60, 36);
                boton.MargenTexto = 4;
                boton.Font = new Font("Segoe UI Semibold", 8);
                boton.Margin = new Padding(2, 2, 1, 2);
                boton.Seleccionado = plazo == diasResumen;
                filtro.Controls.Add(boton);
            }
            encabezado.Controls.Add(filtro, 1, 0);
            FilaResumen(cuerpo, encabezado, 118);

            var tarjetas = Columnas(20, 20, 20, 20, 20);
            Indicador(tarjetas, 0, "Valor de existencias", Ui.Moneda(productos.Sum(p => datos.Stock(p) * p.Costo)),
                "Stock a último costo", "", Ui.Oro);
            Indicador(tarjetas, 1, "Stock disponible", productos.Sum(p => datos.Stock(p)).ToString("0.##"),
                "Unidades en inventario", "", Ui.Verde);
            Indicador(tarjetas, 2, "Entradas", unidades(true).ToString("0.##"), "Unidades del período", "", Ui.Oro);
            Indicador(tarjetas, 3, "Salidas", unidades(false).ToString("0.##"), "Unidades del período", "", colores[2]);
            Indicador(tarjetas, 4, "Productos", productos.Count.ToString(), "Referencias en catálogo", "", Ui.Verde);
            FilaResumen(cuerpo, tarjetas, 152);

            var chips = Ui.Fila();
            for (int i = 0; i < estados.Length; i++)
            {
                string estado = estados[i];
                var chip = (BotonMvp)Ui.Accion(contar(estado) + "  " + estado + "    ›", "",
                    () => MostrarInventario(estado));
                chip.Radio = 20;
                chip.ForeColor = colores[i];
                chip.Margin = new Padding(0, 3, 10, 3);
                chips.Controls.Add(chip);
            }
            FilaResumen(cuerpo, chips, 55);

            var graficos = Columnas(63, 37);
            var evolucion = Ui.Tarjeta();
            var estadoStock = Ui.Tarjeta();
            evolucion.Margin = new Padding(0, 0, 19, 0);
            estadoStock.Margin = new Padding(0);
            evolucion.Paint += (s, e) => DibujarEvolucion(e.Graphics, evolucion.ClientSize, desde, hasta, periodo);
            estadoStock.Paint += (s, e) => DibujarDistribucion(e.Graphics, estadoStock.ClientSize,
                estados, colores, estados.Select(contar).ToArray());
            graficos.Controls.Add(evolucion, 0, 0);
            graficos.Controls.Add(estadoStock, 1, 0);
            FilaResumen(cuerpo, graficos, 364);

            var tabla = Ui.Tabla("Código", "Producto", "Estado", "Disponible", "Mínimo", "Valorizado");
            tabla.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            tabla.Columns["Código"].MinimumWidth = 95;
            foreach (var p in productos.OrderBy(p => datos.Stock(p) - p.Minimo).Take(10))
            {
                string estado = datos.Estado(p);
                decimal stock = datos.Stock(p);
                int fila = tabla.Rows.Add(p.Codigo, p.Nombre, estado, stock, p.Minimo, Ui.Moneda(stock * p.Costo));
                tabla.Rows[fila].Cells["Estado"].Style.ForeColor = colores[Array.IndexOf(estados, estado)];
            }
            if (tabla.Rows.Count > 0) tabla.ClearSelection();

            var recientes = Ui.Tabla("Fecha", "Código", "Tipo");
            recientes.Columns["Tipo"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            recientes.Columns["Código"].MinimumWidth = 106;
            foreach (var m in datos.Movimientos.OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id).Take(6))
                recientes.Rows.Add(m.Fecha.ToString("dd/MM"), m.Id, m.Entrada ? "Entrada" : "Salida");
            if (recientes.Rows.Count > 0) recientes.ClearSelection();
            var detalle = Columnas(63, 37);
            var stockPanel = PanelResumen("Productos cerca del mínimo", "Estado actual del inventario", tabla, Inventario);
            stockPanel.Margin = new Padding(0, 0, 19, 0);
            detalle.Controls.Add(stockPanel, 0, 0);
            detalle.Controls.Add(PanelResumen("Últimos movimientos", "Entradas y salidas recientes", recientes, null), 1, 0);
            FilaResumen(cuerpo, detalle, 333);

            var rapidos = Ui.Fila();
            rapidos.BackColor = Ui.Panel;
            rapidos.Controls.Add(Ui.Accion("Nueva entrada", "", () => Registro(true), true));
            rapidos.Controls.Add(Ui.Accion("Nueva salida", "", () => Registro(false)));
            rapidos.Controls.Add(Ui.Accion("Inventario", "", Inventario));
            rapidos.Controls.Add(Ui.Accion("Exportar todo a Excel", "\uE896", () => Ejecutar(ExportarExcel)));
            rapidos.Controls.Add(Ui.Accion("Exportar resumen", "", () => Ejecutar(() =>
            {
                var informe = new List<string> { rango.Text, "Entradas: " + unidades(true), "Salidas: " + unidades(false), "" };
                informe.AddRange(LineasTabla(tabla));
                MostrarReporte("Resumen de inventario", informe);
            })));
            FilaResumen(cuerpo, PanelResumen("Accesos rápidos", "", rapidos, null), 105);
        }

        static TableLayoutPanel Columnas(params float[] proporciones)
        {
            var fila = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = proporciones.Length,
                RowCount = 1, Margin = new Padding(0) };
            fila.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (float ancho in proporciones) fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, ancho));
            return fila;
        }

        static void FilaResumen(TableLayoutPanel cuerpo, Control control, int alto)
        {
            int fila = cuerpo.RowCount++;
            cuerpo.RowStyles.Add(new RowStyle(SizeType.Absolute, alto + 19));
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 0, 0, 19);
            cuerpo.Controls.Add(control, 0, fila);
        }

        static Panel PanelResumen(string titulo, string subtitulo, Control contenidoPanel, Action ver)
        {
            var panel = Ui.Tarjeta();
            panel.Margin = new Padding(0);
            var cabecera = new Panel { BackColor = Ui.Panel, Dock = DockStyle.Top,
                Height = string.IsNullOrEmpty(subtitulo) ? 31 : 52 };
            var nombre = Ui.Texto(titulo, 12, true);
            nombre.Location = new Point(0, 0);
            cabecera.Controls.Add(nombre);
            if (!string.IsNullOrEmpty(subtitulo))
            {
                var detalle = Ui.Texto(subtitulo, 9);
                detalle.ForeColor = Ui.Suave;
                detalle.Location = new Point(0, 22);
                cabecera.Controls.Add(detalle);
            }
            if (ver != null)
            {
                var enlace = Ui.Boton("Ver todos   ›", ver);
                enlace.Dock = DockStyle.Right;
                enlace.ForeColor = Color.FromArgb(132, 176, 250);
                cabecera.Controls.Add(enlace);
            }
            contenidoPanel.Dock = DockStyle.Fill;
            panel.Controls.Add(contenidoPanel);
            panel.Controls.Add(cabecera);
            return panel;
        }

        static void Indicador(TableLayoutPanel fila, int columna, string titulo, string valor, string detalle, string icono, Color color)
        {
            var tarjeta = Ui.Tarjeta();
            tarjeta.Margin = new Padding(0, 0, columna == 4 ? 0 : 17, 0);
            var insignia = Ui.Texto(icono, 13);
            insignia.Font = new Font("Segoe MDL2 Assets", 13);
            insignia.TextAlign = ContentAlignment.MiddleCenter;
            insignia.AutoSize = false;
            insignia.Bounds = new Rectangle(14, 19, 39, 42);
            insignia.ForeColor = color;
            insignia.BackColor = Ui.CampoFondo;
            var etiqueta = Ui.Texto(titulo, 10, true);
            etiqueta.ForeColor = Ui.Suave;
            etiqueta.Location = new Point(64, 21);
            var cifra = Ui.Texto(valor, 18, true);
            cifra.Location = new Point(63, 51);
            var nota = Ui.Texto(detalle, 9);
            nota.ForeColor = Ui.Suave;
            nota.Location = new Point(64, 90);
            tarjeta.Resize += delegate
            {
                bool compacto = tarjeta.ClientSize.Width < 183;
                int izquierda = compacto ? 13 : 64;
                int ancho = Math.Max(35, tarjeta.ClientSize.Width - izquierda - 9);
                etiqueta.Location = new Point(izquierda, compacto ? 54 : 21);
                cifra.Location = new Point(izquierda, compacto ? 77 : 51);
                nota.Location = new Point(izquierda, compacto ? 108 : 90);
                etiqueta.MaximumSize = new Size(ancho, 0);
                nota.MaximumSize = new Size(ancho, 0);
                insignia.Bounds = compacto ? new Rectangle(13, 13, 32, 32) : new Rectangle(14, 19, 39, 42);
            };
            tarjeta.Controls.AddRange(new Control[] { insignia, etiqueta, cifra, nota });
            foreach (var texto in new[] { etiqueta, cifra, nota }) texto.BackColor = Ui.Panel;
            fila.Controls.Add(tarjeta, columna, 0);
        }

        void DibujarDistribucion(Graphics g, Size tam, string[] estados, Color[] colores, int[] cantidades)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var titulo = new Font("Segoe UI", 12, FontStyle.Bold))
            using (var grande = new Font("Segoe UI", 26, FontStyle.Bold))
            using (var claro = new SolidBrush(Ui.Blanco))
            using (var leve = new SolidBrush(Ui.Suave))
            using (var centro = new SolidBrush(Ui.Panel))
            {
                g.DrawString("Estado del stock", titulo, claro, 17, 17);
                g.DrawString("Existencias actuales por producto", Font, leve, 18, 43);
                int d = Math.Max(32, Math.Min(207, tam.Width - 47));
                int x = (tam.Width - d) / 2;
                int y = 78;
                int total = cantidades.Sum();
                float angulo = -90;
                using (var baseAnillo = new SolidBrush(Ui.Borde)) g.FillEllipse(baseAnillo, x, y, d, d);
                for (int i = 0; i < estados.Length; i++)
                {
                    float sector = total == 0 ? 0 : 360f * cantidades[i] / total;
                    using (var pincel = new SolidBrush(colores[i]))
                    {
                        if (sector > 0) g.FillPie(pincel, x, y, d, d, angulo, sector);
                        float leyenda = 15 + i * (tam.Width - 24) / 3f;
                        g.FillEllipse(pincel, leyenda, y + d + 22, 7, 7);
                        g.DrawString(estados[i] + "  " + cantidades[i], Font, leve, leyenda + 11, y + d + 18);
                    }
                    angulo += sector;
                }
                int margen = d / 7;
                g.FillEllipse(centro, x + margen, y + margen, d - 2 * margen, d - 2 * margen);
                using (var centroTexto = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString(total.ToString(), grande, claro, new PointF(tam.Width / 2f, y + d / 2f - 28), centroTexto);
                    g.DrawString("Total", Font, leve, new PointF(tam.Width / 2f, y + d / 2f + 16), centroTexto);
                }
            }
        }

        void DibujarEvolucion(Graphics g, Size tam, DateTime desde, DateTime hasta, List<Movimiento> periodo)
        {
            int dias = Math.Max(1, (hasta - desde).Days + 1);
            int tramos = Math.Min(7, dias);
            var entradas = new decimal[tramos];
            var salidas = new decimal[tramos];
            foreach (var m in periodo)
            {
                int tramo = Math.Min(tramos - 1, (int)((long)(m.Fecha.Date - desde).Days * tramos / dias));
                (m.Entrada ? entradas : salidas)[tramo] += m.Lineas.Sum(l => l.Cantidad);
            }
            decimal max = Math.Max(1, Math.Max(entradas.Max(), salidas.Max()));
            using (var titulo = new Font("Segoe UI", 12, FontStyle.Bold))
            using (var claro = new SolidBrush(Ui.Blanco))
            using (var leve = new SolidBrush(Ui.Suave))
            using (var oro = new SolidBrush(Ui.Oro))
            using (var salidasColor = new SolidBrush(Color.FromArgb(139, 174, 233)))
            using (var guia = new Pen(Ui.Borde) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            {
                g.DrawString("Evolución del período", titulo, claro, 17, 17);
                g.DrawString("Unidades registradas por fecha", Font, leve, 18, 43);
                g.DrawString("■ Entradas", Font, oro, 18, 75);
                g.DrawString("■ Salidas", Font, salidasColor, 108, 75);
                float alto = 165;
                float baseY = 293;
                float tramoX = Math.Max(1, (tam.Width - 79) / (float)tramos);
                for (int i = 0; i <= 4; i++)
                {
                    float y = baseY - alto * i / 4;
                    g.DrawLine(guia, 52, y, tam.Width - 20, y);
                    g.DrawString((max * i / 4).ToString("0.#"), Font, leve, 13, y - 8);
                }
                for (int i = 0; i < tramos; i++)
                {
                    float ancho = Math.Min(24, tramoX / 5);
                    float x = 53 + tramoX * i + tramoX / 2 - ancho;
                    float e = (float)(entradas[i] / max) * alto;
                    float s = (float)(salidas[i] / max) * alto;
                    g.FillRectangle(oro, x, baseY - e, ancho, e);
                    g.FillRectangle(salidasColor, x + ancho + 3, baseY - s, ancho, s);
                    g.DrawString(desde.AddDays((int)Math.Ceiling((double)i * dias / tramos)).ToString("dd/MM"), Font, leve, x - 2, baseY + 10);
                }
            }
        }

    }
}
