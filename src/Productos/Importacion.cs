using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Windows.Forms;

namespace MvpAlmacen
{
    internal static class Importacion
    {
        public static readonly string[] Campos = { "Código", "Producto", "Unidad", "Inicial", "Mínimo", "Costo", "Precio", "Marca", "Categoría", "Subcategoría" };
        public sealed class Fila
        {
            public int Numero;
            public Producto Producto;
            public string Error;
        }

        // La plantilla es un libro estándar. Excel puede guardar sus textos en línea o en una tabla compartida.
        static XmlDocument LeerXml(ZipArchive zip, string ruta)
        {
            var parte = zip.GetEntry(ruta);
            if (parte == null) throw new InvalidDataException("No se encontró la hoja de la plantilla.");
            var doc = new XmlDocument { XmlResolver = null };
            using (var flujo = parte.Open())
            using (var lector = XmlReader.Create(flujo, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 32000000 }))
                doc.Load(lector);
            return doc;
        }

        public static List<Fila> Leer(string archivo, Datos datos)
        {
            var resultado = new List<Fila>();
            using (var flujo = File.OpenRead(archivo))
            using (var zip = new ZipArchive(flujo))
            {
                string[] textos = zip.GetEntry("xl/sharedStrings.xml") == null ? new string[0] :
                    LeerXml(zip,"xl/sharedStrings.xml").GetElementsByTagName("si", "*").Cast<XmlElement>().Select(n => n.InnerText).ToArray();
                var hoja = LeerXml(zip,"xl/worksheets/sheet1.xml");
                bool cabecera = false;
                foreach (XmlElement row in hoja.GetElementsByTagName("row", "*"))
                {
                    var valores = Enumerable.Repeat("", Campos.Length).ToArray();
                    bool formula = false;
                    foreach (var celda in row.ChildNodes.OfType<XmlElement>().Where(c => c.LocalName == "c"))
                    {
                        string columna = new string(celda.GetAttribute("r").TakeWhile(char.IsLetter).ToArray());
                        if (columna.Length != 1) continue;
                        int i = columna[0] - 'A';
                        if (i < 0 || i >= valores.Length) continue;
                        formula |= celda.GetElementsByTagName("f","*").Count > 0;
                        string tipo = celda.GetAttribute("t");
                        string valor = tipo == "inlineStr" ? celda.InnerText :
                            (celda.GetElementsByTagName("v","*").Cast<XmlElement>().Select(e => e.InnerText).FirstOrDefault() ?? "");
                        valores[i] = (tipo == "s" ? textos[int.Parse(valor, CultureInfo.InvariantCulture)] : valor).Trim();
                    }
                    if (valores.All(string.IsNullOrEmpty) && !formula) continue;
                    if (!cabecera)
                    {
                        if (!valores.SequenceEqual(Campos, StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException("Usa la plantilla de Productos y conserva sus encabezados.");
                        cabecera = true;
                        continue;
                    }
                    var p = new Producto { Codigo = valores[0], Nombre = valores[1], Unidad = valores[2],
                        Marca = valores[7], Categoria = valores[8], Subcategoria = valores[9] };
                    var fila = new Fila { Numero = int.Parse(row.GetAttribute("r")), Producto = p };
                    var errores = new List<string>();
                    if (formula) errores.Add("Reemplaza las fórmulas por valores.");
                    if (new[] { p.Codigo, p.Nombre, p.Unidad }.Any(string.IsNullOrWhiteSpace)) errores.Add("Completa código, producto y unidad.");
                    var numeros = new decimal[4];
                    for (int i = 0; i < numeros.Length; i++)
                        if (valores[i+3] != "" && (!decimal.TryParse(valores[i+3], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out numeros[i]) || numeros[i] < 0))
                            errores.Add(Campos[i+3] + " requiere un número positivo o cero.");
                    p.Inicial = numeros[0]; p.Minimo = numeros[1]; p.Costo = numeros[2]; p.Precio = numeros[3];
                    fila.Error = string.Join(" ", errores);
                    resultado.Add(fila);
                }
            }
            var existentes = new HashSet<string>(datos.Productos.Select(p => p.Codigo), StringComparer.OrdinalIgnoreCase);
            foreach (var grupo in resultado.GroupBy(f => f.Producto.Codigo, StringComparer.OrdinalIgnoreCase))
            {
                string mensaje = existentes.Contains(grupo.Key) ? "Código existente en el almacén." : grupo.Count() > 1 ? "Código duplicado en el Excel." : "";
                foreach (var f in grupo) f.Error = (f.Error + " " + mensaje).Trim();
            }
            return resultado;
        }
    }

    partial class Ventana
    {
        void ImportarExcel()
        {
            using (var dialogo = new Form())
            {
                Ui.Tema(dialogo,"Importar productos desde Excel");
                dialogo.ClientSize = new System.Drawing.Size(830,460);
                var tabla = Ui.Tabla("Fila","Código","Producto","Unidad","Saldo inicial","Revisión");
                tabla.Columns["Revisión"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                var acciones = Ui.Fila();
                acciones.Dock = DockStyle.Top;
                var filas = new List<Importacion.Fila>();
                var aplicar = Ui.Boton("Importar", () => dialogo.DialogResult = DialogResult.OK, true);
                aplicar.Enabled = false;
                acciones.Controls.Add(Ui.Boton("Descargar plantilla", () => Ejecutar(() => {
                    using (var d = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Plantilla-productos.xlsx" })
                        if (d.ShowDialog(dialogo) == DialogResult.OK) Excel.Guardar(d.FileName,new Excel.Hoja("Productos", Importacion.Campos));
                })));
                acciones.Controls.Add(Ui.Boton("Revisar archivo", () => Ejecutar(() => {
                    using (var d = new OpenFileDialog { Filter = "Excel|*.xlsx" })
                    {
                        if (d.ShowDialog(dialogo) != DialogResult.OK) return;
                        aplicar.Enabled = false; tabla.Rows.Clear(); filas.Clear();
                        filas = Importacion.Leer(d.FileName, datos);
                        foreach (var f in filas) tabla.Rows.Add(f.Numero,f.Producto.Codigo,f.Producto.Nombre,f.Producto.Unidad,f.Producto.Inicial,f.Error == "" ? "Se creará" : f.Error);
                        aplicar.Enabled = filas.Count > 0 && filas.All(f => f.Error == "");
                        dialogo.Text = "Revisión · " + filas.Count + " filas · " + filas.Count(f => f.Error != "") + " con errores";
                    }
                })));
                acciones.Controls.Add(aplicar);
                dialogo.Controls.Add(tabla); dialogo.Controls.Add(acciones);
                if (dialogo.ShowDialog(this) != DialogResult.OK) return;
                Guardar(() => {
                    datos.Productos.AddRange(filas.Select(f => f.Producto));
                    var usados = new HashSet<string>(datos.Productos.Select(p => p.Codigo), StringComparer.OrdinalIgnoreCase);
                    while (usados.Contains("P-" + datos.SiguienteProducto.ToString("D6"))) datos.SiguienteProducto++;
                }, "Crear " + filas.Count + " productos y registrar sus saldos iniciales.");
                Inventario();
            }
        }
    }
}
