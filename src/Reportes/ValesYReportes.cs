using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana
    {
        void ExportarExcel()
        {
            using (var elegir = new SaveFileDialog { Filter = "Libro de Excel (*.xlsx)|*.xlsx",
                FileName = "Almacen-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx" })
                if (elegir.ShowDialog(this) == DialogResult.OK) Excel.Guardar(elegir.FileName, Excel.DelAlmacen(datos));
        }

        static string[] Valores(DataGridViewRow fila)
        {
            return fila.Cells.Cast<DataGridViewCell>().Select(c => Convert.ToString(c.Value) ?? "").ToArray();
        }

        static IEnumerable<string> LineasTabla(DataGridView tabla)
        {
            foreach (DataGridViewRow fila in tabla.Rows)
            {
                var valores = Valores(fila);
                yield return string.Join("  |  ", valores.Take(4));
                yield return string.Join("    ", valores.Skip(4).Select((v, i) =>
                    v.Trim().Length == 0 ? "" : tabla.Columns[i + 4].HeaderText + ": " + v).Where(v => v.Length > 0));
                yield return "";
            }
            if (tabla.Rows.Count == 0) yield return "Sin registros.";
        }

        void ExportarTabla(string titulo, DataGridView tabla)
        {
            var opciones = new ContextMenuStrip();
            opciones.Items.Add("Vista previa, PDF e impresión", null, (s, e) =>
                Ejecutar(() => MostrarReporte(titulo, LineasTabla(tabla).ToList())));
            opciones.Items.Add("Exportar todo a Excel (.xlsx)", null, (s, e) => Ejecutar(ExportarExcel));
            opciones.Items.Add("Guardar CSV de esta vista", null, (s, e) => Ejecutar(() =>
            {
                using (var d = new SaveFileDialog { Filter = "CSV|*.csv", FileName = titulo + ".csv" })
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    var filas = new List<string> { string.Join(";", tabla.Columns.Cast<DataGridViewColumn>()
                        .Select(c => CeldaCsv(c.HeaderText))) };
                    filas.AddRange(tabla.Rows.Cast<DataGridViewRow>().Select(f => string.Join(";", Valores(f).Select(CeldaCsv))));
                    File.WriteAllLines(d.FileName, filas, new UTF8Encoding(true));
                }
            }));
            opciones.Closed += delegate { opciones.Dispose(); };
            opciones.Show(Cursor.Position);
        }

        static string CeldaCsv(string valor)
        {
            string inicio = valor.TrimStart();
            if (inicio.Length > 0 && "=+-@\t\r\n".IndexOf(inicio[0]) >= 0) valor = "'" + valor;
            return "\"" + valor.Replace("\"", "\"\"") + "\"";
        }

        void Vale(Movimiento m)
        {
            var lineas = new List<string>
            {
                datos.Empresa,
                "",
                "Fecha: " + m.Fecha.ToString("dd/MM/yyyy") + "    Documento: " + m.Documento,
                "Beneficiario: " + m.Beneficiario + "    Área: " + m.Area,
                "Responsable: " + m.Responsable,
                "Observación: " + m.Observacion,
                "",
                "N°   Código   /   Producto   /   Unidad   /   Cantidad",
                "--------------------------------------------------------------------------"
            };
            lineas.AddRange(m.Lineas.Select((l, i) => (i + 1) + ".   " + l.Codigo + "   /   " + l.Nombre +
                "   /   " + l.Unidad + "   /   " + l.Cantidad));
            lineas.Add("");
            lineas.Add("Total de líneas: " + m.Lineas.Count);
            lineas.Add("");
            lineas.Add("__________________________        __________________________");
            lineas.Add("Firma de quien entrega                     Firma de quien recibe");
            MostrarReporte("Vale de salida de almacén " + m.Id, lineas, m);
        }

        void MostrarReporte(string titulo, List<string> lineas, Movimiento vale = null)
        {
            using (var vista = new Form())
            {
                Ui.Tema(vista, titulo);
                vista.ClientSize = new Size(950, 690);
                vista.Padding = new Padding(20);
                var barra = Ui.Fila();
                barra.Dock = DockStyle.Top;
                var papel = new RichTextBox { ReadOnly = true, BackColor = Color.White, ForeColor = Color.Black,
                    Dock = DockStyle.Fill, Font = new Font("Consolas", 10), Text = titulo + "\n\n" + string.Join("\n", lineas) };
                vista.Controls.Add(vale == null ? (Control)papel : CuerpoVale(vale));
                if (vale != null) papel.Dispose();
                vista.Controls.Add(barra);
                barra.Controls.Add(Ui.Accion("Guardar PDF", "\uE74E", () => Ejecutar(() =>
                {
                    using (var d = new SaveFileDialog { Filter = "Documento PDF|*.pdf", FileName = titulo + ".pdf" })
                        if (d.ShowDialog(vista) == DialogResult.OK) Pdf.Guardar(d.FileName, titulo, lineas);
                }), true));
                barra.Controls.Add(Ui.Accion("Imprimir", "\uE749", () => Ejecutar(() =>
                {
                    var paginas = Pdf.Paginas(lineas);
                    int paginaActual = 0;
                    using (var documento = new PrintDocument { DocumentName = titulo })
                    using (var d = new PrintDialog { Document = documento, UseEXDialog = true })
                    using (var tituloFuente = new Font("Segoe UI", 14, FontStyle.Bold))
                    using (var cuerpo = new Font("Consolas", 9))
                    {
                        documento.PrintPage += (s, e) =>
                        {
                            float x = e.MarginBounds.Left;
                            float y = e.MarginBounds.Top;
                            e.Graphics.DrawString(titulo, tituloFuente, Brushes.Black, x, y);
                            y += 38;
                            foreach (var linea in paginas[paginaActual])
                            {
                                e.Graphics.DrawString(linea, cuerpo, Brushes.Black, x, y);
                                y += 13;
                            }
                            e.HasMorePages = ++paginaActual < paginas.Count;
                        };
                        if (d.ShowDialog(vista) == DialogResult.OK) documento.Print();
                    }
                })));
                if (vale != null) barra.Controls.Add(Ui.Accion("Guardar Excel", "\uE896", () => Ejecutar(() =>
                {
                    using (var d = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = vale.Id + ".xlsx" })
                        if (d.ShowDialog(vista) == DialogResult.OK) Excel.Guardar(d.FileName, Excel.Movimientos("Vale", new[] { vale }));
                })));
                vista.ShowDialog(this);
            }
        }
        Control CuerpoVale(Movimiento m)
        {
            var fondo = Ui.Tarjeta();
            var secciones = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                BackColor = Ui.Panel, Padding = new Padding(5) };
            secciones.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            secciones.RowStyles.Add(new RowStyle(SizeType.Absolute, 133));
            secciones.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            secciones.RowStyles.Add(new RowStyle(SizeType.Absolute, 75));
            var cabecera = Ui.Fila();
            var logo = new PictureBox { Size = new Size(143, 56), SizeMode = PictureBoxSizeMode.Zoom,
                Image = Ui.Imagen(datos.Logo) ?? Ui.Marca(), Margin = new Padding(0, 0, 20, 0) };
            logo.Disposed += delegate { if (logo.Image != null) logo.Image.Dispose(); };
            cabecera.Controls.Add(logo);
            cabecera.Controls.Add(Ui.Texto("Vale de salida de almacén\n" + m.Id + "  ·  " + datos.Empresa, 15, true));
            secciones.Controls.Add(cabecera, 0, 0);
            var columnas = Columnas(50, 50);
            var izquierda = Ui.Texto("Fecha: " + m.Fecha.ToString("dd/MM/yyyy") + "\n\nDocumento: " +
                (string.IsNullOrWhiteSpace(m.Documento) ? "—" : m.Documento) + "\n\nResponsable: " + m.Responsable);
            var derecha = Ui.Texto("Beneficiario: " + m.Beneficiario + "\n\nÁrea: " + m.Area + "\n\nObservación: " +
                (string.IsNullOrWhiteSpace(m.Observacion) ? "—" : m.Observacion));
            derecha.Dock = DockStyle.Fill;
            columnas.Controls.Add(izquierda, 0, 0);
            columnas.Controls.Add(derecha, 1, 0);
            secciones.Controls.Add(columnas, 0, 1);
            var tabla = Ui.Tabla("N°", "Código", "Producto", "Unidad", "Cantidad");
            tabla.Columns["Producto"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            for (int i = 0; i < m.Lineas.Count; i++)
            {
                var l = m.Lineas[i];
                tabla.Rows.Add(i + 1, l.Codigo, l.Nombre, l.Unidad, l.Cantidad);
            }
            tabla.ClearSelection();
            secciones.Controls.Add(tabla, 0, 2);
            var firmas = Columnas(50, 50);
            firmas.Controls.Add(Ui.Texto("___________________________\nEntrega · " + m.Responsable), 0, 0);
            firmas.Controls.Add(Ui.Texto("___________________________\nRecibe · " + m.Beneficiario), 1, 0);
            secciones.Controls.Add(firmas, 0, 3);
            fondo.Controls.Add(secciones);
            return fondo;
        }

    }

    static class Pdf
    {
        static readonly Encoding Latin = Encoding.GetEncoding(1252);

        public static List<List<string>> Paginas(IEnumerable<string> texto)
        {
            const int ancho = 88, alto = 47;
            var lineas = new List<string>();
            foreach (string campo in texto)
            {
                string linea = campo.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
                while (linea.Length > ancho)
                {
                    int corte = linea.LastIndexOf(' ', ancho);
                    if (corte <= 0) corte = ancho;
                    lineas.Add(linea.Substring(0, corte));
                    linea = linea.Substring(corte).TrimStart();
                }
                lineas.Add(linea);
            }
            if (lineas.Count == 0) lineas.Add("");
            return lineas.Select((l, i) => new { l, i }).GroupBy(x => x.i / alto)
                .Select(g => g.Select(x => x.l).ToList()).ToList();
        }

        static string Literal(string texto)
        {
            return texto.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        public static void Guardar(string archivo, string titulo, IEnumerable<string> texto)
        {
            var paginas = Paginas(texto);
            var objetos = new List<string>
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Count " + paginas.Count + " /Kids [" +
                    string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (4 + i * 2) + " 0 R")) + "] >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>"
            };

            // Los offsets y tamaños se calculan con los bytes que realmente se escribirán en el PDF.
            for (int i = 0; i < paginas.Count; i++)
            {
                objetos.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents " +
                    (5 + i * 2) + " 0 R >>");
                var cuerpo = new StringBuilder("BT /F1 13 Tf 44 790 Td (").Append(Literal(titulo))
                    .Append(") Tj /F1 9 Tf 0 -29 Td 14 TL ");
                foreach (var linea in paginas[i]) cuerpo.Append("(").Append(Literal(linea)).Append(") Tj T*\n");
                cuerpo.Append("ET\nBT /F1 8 Tf 44 42 Td (MVP LABS   |   ")
                    .Append(i + 1).Append(" / ").Append(paginas.Count).Append(") Tj ET\n");
                string stream = cuerpo.ToString();
                objetos.Add("<< /Length " + Latin.GetByteCount(stream) + " >>\nstream\n" + stream + "endstream");
            }

            using (var salida = File.Create(archivo))
            {
                Escribir(salida, "%PDF-1.4\n");
                var posiciones = new List<long>();
                for (int i = 0; i < objetos.Count; i++)
                {
                    posiciones.Add(salida.Position);
                    Escribir(salida, (i + 1) + " 0 obj\n" + objetos[i] + "\nendobj\n");
                }
                long indice = salida.Position;
                Escribir(salida, "xref\n0 " + (objetos.Count + 1) + "\n0000000000 65535 f \n");
                foreach (long posicion in posiciones) Escribir(salida, posicion.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                Escribir(salida, "trailer\n<< /Size " + (objetos.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + indice + "\n%%EOF\n");
            }
        }

        static void Escribir(Stream destino, string texto)
        {
            byte[] bytes = Latin.GetBytes(texto);
            destino.Write(bytes, 0, bytes.Length);
        }
    }
}

