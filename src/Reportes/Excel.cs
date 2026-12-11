using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace MvpAlmacen
{
    // Un libro OOXML se puede abrir en Excel sin automatización de Office ni software adicional.
    static class Excel
    {
        const string HojaNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string Relaciones = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string Paquete = "http://schemas.openxmlformats.org/package/2006/relationships";
        const string Dibujo = "http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing";
        const string Arte = "http://schemas.openxmlformats.org/drawingml/2006/main";
        const string Tipos = "http://schemas.openxmlformats.org/package/2006/content-types";

        public sealed class Hoja
        {
            public readonly string Nombre;
            public readonly List<object[]> Filas = new List<object[]>();
            public readonly Dictionary<int, string> Fotos = new Dictionary<int, string>();
            public object[] Indicadores;
            public string Empresa;
            public int Desplazamiento { get { return Indicadores == null ? 0 : 8; } }
            public Hoja(string nombre, params object[] titulos) { Nombre = nombre; Filas.Add(titulos); }
        }

        public static Hoja[] DelAlmacen(Datos datos)
        {
            var productos = new Hoja("Productos", "Código", "Producto", "Marca", "Categoría", "Subcategoría",
                "Unidad", "Inicial", "Mínimo", "Entradas", "Salidas", "Disponible",
                "Estado", "Costo (S/)", "Precio (S/)", "Valorización del stock (S/)", "Imagen");
            foreach (var p in datos.Productos.OrderBy(p => p.Codigo))
            {
                decimal stock = datos.Stock(p);
                if (!string.IsNullOrEmpty(p.Foto)) productos.Fotos.Add(productos.Filas.Count, p.Foto);
                productos.Filas.Add(new object[] { p.Codigo, p.Nombre, p.Marca, p.Categoria, p.Subcategoria,
                    p.Unidad, p.Inicial, p.Minimo, datos.Cantidad(p, true), datos.Cantidad(p, false), stock,
                    datos.Estado(p), p.Costo, p.Precio, stock * p.Costo, "" });
            }
            var ajustes = new Hoja("Conteos", "Correlativo", "Fecha", "Responsable", "Motivo", "Código", "Base", "Físico", "Diferencia");
            foreach (var a in datos.Actas())
                foreach (var l in a.Lineas)
                    ajustes.Filas.Add(new object[] { a.Id, a.Fecha, a.Responsable, a.Motivo, l.Codigo, l.Base, l.Fisico, l.Fisico-l.Base });
            var hojas = new[] { productos, Movimientos("Entradas", datos.Movimientos.Where(m => m.Entrada)),
                Movimientos("Salidas", datos.Movimientos.Where(m => !m.Entrada)), ajustes };
            var indicadores = new object[] { datos.Productos.Count, datos.Productos.Sum(p => datos.Stock(p)),
                datos.Movimientos.Where(m => m.Entrada).SelectMany(m => m.Lineas).Sum(l => l.Cantidad),
                datos.Movimientos.Where(m => !m.Entrada).SelectMany(m => m.Lineas).Sum(l => l.Cantidad),
                datos.Productos.Sum(p => datos.Stock(p) * p.Costo),
                datos.Productos.Count(p => datos.Estado(p) != "Normal") };
            foreach (var hoja in hojas)
            {
                hoja.Empresa = datos.Empresa;
                hoja.Indicadores = indicadores;
                // La clave -1 identifica la marca de cabecera. Las claves positivas son filas del catálogo.
                hoja.Fotos.Add(-1, datos.Logo);
                for (int k = 0; k < indicadores.Length; k++) hoja.Fotos.Add(-2 - k, null);
            }
            return hojas;
        }

        public static Hoja Movimientos(string nombre, IEnumerable<Movimiento> movimientos)
        {
            var hoja = new Hoja(nombre, "Correlativo", "Fecha", "Documento", "Responsable", "Beneficiario", "Área",
                "Observación", "Código", "Producto", "Unidad", "Cantidad", "Costo (S/)", "Total (S/)");
            foreach (var movimiento in movimientos.OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id))
                foreach (var linea in movimiento.Lineas)
                    hoja.Filas.Add(new object[] { movimiento.Id, movimiento.Fecha, movimiento.Documento,
                        movimiento.Responsable, movimiento.Beneficiario, movimiento.Area, movimiento.Observacion,
                        linea.Codigo, linea.Nombre, linea.Unidad, linea.Cantidad, linea.Costo, linea.Costo * linea.Cantidad });
            return hoja;
        }

        public static void Guardar(string archivo, params Hoja[] hojas)
        {
            // Se escribe primero al lado del destino para no dañar un Excel existente si falla la exportación.
            string temporal = archivo + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var flujo = new FileStream(temporal, FileMode.CreateNew))
                using (var zip = new ZipArchive(flujo, ZipArchiveMode.Create))
                {
                    Xml(zip, "[Content_Types].xml", w =>
                    {
                        w.WriteStartElement("Types", Tipos);
                        Vacio(w, "Default", Tipos, "Extension", "rels", "ContentType", "application/vnd.openxmlformats-package.relationships+xml");
                        Vacio(w, "Default", Tipos, "Extension", "xml", "ContentType", "application/xml");
                        Vacio(w, "Override", Tipos, "PartName", "/xl/workbook.xml", "ContentType",
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
                        Vacio(w, "Override", Tipos, "PartName", "/xl/styles.xml", "ContentType",
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
                        if (hojas.Any(h => h.Fotos.Count > 0))
                            Vacio(w, "Default", Tipos, "Extension", "png", "ContentType", "image/png");
                        for (int i = 1; i <= hojas.Length; i++)
                        {
                            if (hojas[i - 1].Fotos.Count > 0)
                                Vacio(w, "Override", Tipos, "PartName", "/xl/drawings/drawing" + i + ".xml",
                                    "ContentType", "application/vnd.openxmlformats-officedocument.drawing+xml");
                            Vacio(w, "Override", Tipos, "PartName", "/xl/worksheets/sheet" + i + ".xml", "ContentType",
                                "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                        }
                        w.WriteEndElement();
                    });
                    Xml(zip, "_rels/.rels", w =>
                    {
                        w.WriteStartElement("Relationships", Paquete);
                        Relacion(w, "rId1", "officeDocument", "xl/workbook.xml");
                        w.WriteEndElement();
                    });
                    Xml(zip, "xl/_rels/workbook.xml.rels", w =>
                    {
                        w.WriteStartElement("Relationships", Paquete);
                        for (int i = 1; i <= hojas.Length; i++)
                            Relacion(w, "rId" + i, "worksheet", "worksheets/sheet" + i + ".xml");
                        Relacion(w, "rId" + (hojas.Length + 1), "styles", "styles.xml");
                        w.WriteEndElement();
                    });
                    Xml(zip, "xl/workbook.xml", w =>
                    {
                        w.WriteStartElement("workbook", HojaNs);
                        w.WriteStartElement("sheets", HojaNs);
                        for (int i = 0; i < hojas.Length; i++)
                        {
                            w.WriteStartElement("sheet", HojaNs);
                            w.WriteAttributeString("name", hojas[i].Nombre);
                            w.WriteAttributeString("sheetId", (i + 1).ToString(CultureInfo.InvariantCulture));
                            w.WriteAttributeString("r", "id", Relaciones, "rId" + (i + 1));
                            w.WriteEndElement();
                        }
                        w.WriteEndElement();
                        w.WriteEndElement();
                    });
                    Estilos(zip);
                    for (int i = 0; i < hojas.Length; i++)
                    {
                        EscribirHoja(zip, i + 1, hojas[i]);
                        if (hojas[i].Fotos.Count > 0) EscribirFotos(zip, i + 1, hojas[i]);
                    }
                }
                if (File.Exists(archivo)) File.Replace(temporal, archivo, null);
                else File.Move(temporal, archivo);
            }
            finally { if (File.Exists(temporal)) File.Delete(temporal); }
        }

        static void Estilos(ZipArchive zip)
        {
            Xml(zip, "xl/styles.xml", w =>
            {
                w.WriteStartElement("styleSheet", HojaNs);
                w.WriteRaw("<numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"&quot;S/ &quot;#,##0.00\"/></numFmts><fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><color rgb=\"FFFFFFFF\"/><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><color rgb=\"FF213247\"/><sz val=\"21\"/><name val=\"Calibri\"/></font></fonts>" +
                    "<fills count=\"4\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF20314B\"/><bgColor indexed=\"64\"/></patternFill></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFF6F2E7\"/><bgColor indexed=\"64\"/></patternFill></fill></fills>" +
                    "<borders count=\"2\"><border><left/><right/><top/><bottom/><diagonal/></border><border><left style=\"thin\"><color rgb=\"FFD3DAE2\"/></left><right style=\"thin\"><color rgb=\"FFD3DAE2\"/></right><top style=\"thin\"><color rgb=\"FFD3DAE2\"/></top><bottom style=\"thin\"><color rgb=\"FFD3DAE2\"/></bottom><diagonal/></border></borders>" +
                    "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                    "<cellXfs count=\"9\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/><xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/><xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\" indent=\"1\"/></xf><xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\" indent=\"4\"/></xf><xf numFmtId=\"0\" fontId=\"2\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\" indent=\"1\"/></xf><xf numFmtId=\"164\" fontId=\"2\" fillId=\"3\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\" indent=\"1\"/></xf><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\" wrapText=\"1\"/></xf><xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyFont=\"1\" applyFill=\"1\"/></cellXfs>" +
                    "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>");
                w.WriteEndElement();
            });
        }

        static int AnchoColumna(Hoja hoja, int columna)
        {
            int largo = hoja.Filas.Max(f => columna < f.Length ?
                (Convert.ToString(f[columna], CultureInfo.CurrentCulture) ?? "").Length : 0);
            int minimo = 8;
            // El logo utiliza A y B juntas. Reservamos el ancho restante sin ensanchar la columna de códigos.
            if (hoja.Indicadores != null && columna == 1)
                minimo = Math.Max(minimo, 54 - AnchoColumna(hoja, 0));
            // Las tarjetas ocupan pares de columnas. Sólo reservamos el espacio que necesita su título.
            if (hoja.Indicadores != null && columna >= 2 && columna <= 7)
                minimo = columna == 4 || columna == 5 ? 21 : 15;
            return Math.Min(80, Math.Max(minimo, largo + 3));
        }

        static void EscribirHoja(ZipArchive zip, int indice, Hoja hoja)
        {
            Xml(zip, "xl/worksheets/sheet" + indice + ".xml", w =>
            {
                w.WriteStartElement("worksheet", HojaNs);
                w.WriteStartElement("sheetViews", HojaNs);
                w.WriteStartElement("sheetView", HojaNs);
                w.WriteAttributeString("workbookViewId", "0");
                if (hoja.Indicadores != null) w.WriteAttributeString("showGridLines", "0");
                int inicio = hoja.Desplazamiento + 1;
                Vacio(w, "pane", HojaNs, "ySplit", inicio.ToString(), "topLeftCell", "A" + (inicio + 1), "activePane", "bottomLeft", "state", "frozen");
                w.WriteEndElement();
                w.WriteEndElement();
                w.WriteStartElement("cols", HojaNs);
                for (int c = 0; c < Math.Max(hoja.Filas[0].Length, hoja.Indicadores == null ? 0 : 8); c++)
                {
                    string n = (c + 1).ToString(CultureInfo.InvariantCulture);
                    Vacio(w, "col", HojaNs, "min", n, "max", n, "width",
                        AnchoColumna(hoja, c).ToString(CultureInfo.InvariantCulture), "customWidth", "1");
                }
                w.WriteEndElement();
                w.WriteStartElement("sheetData", HojaNs);
                if (hoja.Indicadores != null)
                {
                    var etiquetas = new[] { "Productos registrados", "Stock disponible", "Unidades recibidas",
                        "Unidades entregadas", "Valorización total de todo el stock", "Productos en alerta" };
                    for (int fila = 1; fila <= 8; fila++)
                    {
                        w.WriteStartElement("row", HojaNs);
                        w.WriteAttributeString("r", fila.ToString());
                        bool titulo = fila == 3 || fila == 6;
                        bool valor = fila == 4 || fila == 7;
                        w.WriteAttributeString("ht", titulo ? "36" : valor ? "32" : "9");
                        w.WriteAttributeString("customHeight", "1");
                        if (fila == 6) Celda(w, "A6", hoja.Empresa, false, 3);
                        if (titulo || valor)
                            for (int col = 0; col < 3; col++)
                            {
                                int k = col + (fila >= 6 ? 3 : 0);
                                Celda(w, Columna(2 + col * 2) + fila, titulo ? etiquetas[k] : hoja.Indicadores[k], false,
                                    titulo ? 4 : k == 4 ? 6 : 5);
                            }
                        w.WriteEndElement();
                    }
                }
                for (int r = 0; r < hoja.Filas.Count; r++)
                {
                    w.WriteStartElement("row", HojaNs);
                    w.WriteAttributeString("r", (r + inicio).ToString(CultureInfo.InvariantCulture));
                    if (hoja.Fotos.ContainsKey(r))
                    {
                        w.WriteAttributeString("ht", "23");
                        w.WriteAttributeString("customHeight", "1");
                    }
                    for (int c = 0; c < hoja.Filas[r].Length; c++)
                        Celda(w, Columna(c) + (r + inicio), hoja.Filas[r][c], r == 0,
                            hoja.Nombre == "Productos" ? (r == 0 ? 8 : 7) : 0);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                Vacio(w, "autoFilter", HojaNs, "ref", "A" + inicio + ":" + Columna(hoja.Filas[0].Length - 1) + (hoja.Desplazamiento + hoja.Filas.Count));
                if (hoja.Indicadores != null)
                {
                    w.WriteStartElement("mergeCells", HojaNs);
                    Vacio(w, "mergeCell", HojaNs, "ref", "A3:B4");
                    Vacio(w, "mergeCell", HojaNs, "ref", "A6:B7");
                    foreach (int fila in new[] { 3, 4, 6, 7 })
                        for (int c = 2; c <= 6; c += 2)
                            Vacio(w, "mergeCell", HojaNs, "ref", Columna(c) + fila + ":" + Columna(c + 1) + fila);
                    w.WriteEndElement();
                }
                if (hoja.Fotos.Count > 0)
                {
                    w.WriteStartElement("drawing", HojaNs);
                    w.WriteAttributeString("r", "id", Relaciones, "rId1");
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            });
        }

        static void EscribirFotos(ZipArchive zip, int indice, Hoja hoja)
        {
            var fotos = hoja.Fotos.OrderBy(p => p.Key).ToArray();
            string dibujo = "drawing" + indice + ".xml";
            Func<int, string> nombre = fila => "producto-" + indice + "-" + fila + ".png";
            Xml(zip, "xl/worksheets/_rels/sheet" + indice + ".xml.rels", w =>
            {
                w.WriteStartElement("Relationships", Paquete);
                Relacion(w, "rId1", "drawing", "../drawings/" + dibujo);
                w.WriteEndElement();
            });
            Xml(zip, "xl/drawings/_rels/" + dibujo + ".rels", w =>
            {
                w.WriteStartElement("Relationships", Paquete);
                for (int i = 0; i < fotos.Length; i++)
                    Relacion(w, "rId" + (i + 1), "image", "../media/" + nombre(fotos[i].Key));
                w.WriteEndElement();
            });
            var medidas = new Dictionary<int, long[]>();
            foreach (var foto in fotos)
            {
                using (var imagen = foto.Key < -1 ? IconoIndicador(-2 - foto.Key) : foto.Key == -1 ? (Ui.Imagen(foto.Value) ?? Ui.Marca()) : Ui.Imagen(foto.Value))
                using (var flujo = new MemoryStream())
                {
                    double escala = Math.Min((foto.Key == -1 ? 360d : foto.Key < -1 ? 28d : 44d) / imagen.Width, (foto.Key == -1 ? 86d : foto.Key < -1 ? 28d : 23d) / imagen.Height);
                    int ancho = Math.Max(1, (int)(imagen.Width * escala));
                    int alto = Math.Max(1, (int)(imagen.Height * escala));
                    medidas.Add(foto.Key, new[] { ancho * 9525L, alto * 9525L });
                    // Excel escala el logo original al tamaño del ancla sin remuestrear el PNG.
                    if (foto.Key == -1) imagen.Save(flujo, System.Drawing.Imaging.ImageFormat.Png);
                    else using (var miniatura = new System.Drawing.Bitmap(imagen, ancho, alto))
                        miniatura.Save(flujo, System.Drawing.Imaging.ImageFormat.Png);
                    flujo.Position = 0;
                    using (var entrada = zip.CreateEntry("xl/media/" + nombre(foto.Key)).Open()) flujo.CopyTo(entrada);
                }
            }
            Xml(zip, "xl/drawings/" + dibujo, w =>
            {
                w.WriteStartElement("xdr", "wsDr", Dibujo);
                for (int i = 0; i < fotos.Length; i++)
                {
                    int fila = fotos[i].Key;
                    long ancho = medidas[fila][0], alto = medidas[fila][1];
                    string id = (i + 1).ToString(CultureInfo.InvariantCulture);
                    w.WriteStartElement("oneCellAnchor", Dibujo);
                    w.WriteStartElement("from", Dibujo);
                    w.WriteElementString("col", Dibujo, (fila < -1 ? 2 + 2 * ((-2 - fila) % 3) : fila == -1 ? 0 : hoja.Filas[0].Length - 1).ToString());
                    w.WriteElementString("colOff", Dibujo, "40000");
                    w.WriteElementString("row", Dibujo, (fila < -1 ? 2 + ((-2 - fila) / 3) * 3 : fila == -1 ? 2 : fila + hoja.Desplazamiento).ToString());
                    w.WriteElementString("rowOff", Dibujo, fila == -1 ? ((90 * 9525L - alto) / 2).ToString() : fila < -1 ? "95000" : "40000");
                    w.WriteEndElement();
                    Vacio(w, "ext", Dibujo, "cx", ancho.ToString(), "cy", alto.ToString());
                    w.WriteStartElement("pic", Dibujo);
                    w.WriteStartElement("nvPicPr", Dibujo);
                    Vacio(w, "cNvPr", Dibujo, "id", id, "name", "Imagen " + id);
                    Vacio(w, "cNvPicPr", Dibujo);
                    w.WriteEndElement();
                    w.WriteStartElement("blipFill", Dibujo);
                    w.WriteStartElement("blip", Arte);
                    w.WriteAttributeString("r", "embed", Relaciones, "rId" + id);
                    w.WriteEndElement();
                    w.WriteStartElement("stretch", Arte);
                    Vacio(w, "fillRect", Arte);
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteStartElement("spPr", Dibujo);
                    w.WriteStartElement("prstGeom", Arte);
                    w.WriteAttributeString("prst", "rect");
                    Vacio(w, "avLst", Arte);
                    w.WriteEndElement();
                    w.WriteEndElement();
                    w.WriteEndElement();
                    Vacio(w, "clientData", Dibujo);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            });
        }

        // Los símbolos se incrustan como PNG. Excel puede mostrarlos en equipos sin la fuente de Windows.
        static System.Drawing.Bitmap IconoIndicador(int indice)
        {
            string[] simbolos = { "\uE7B8", "\uE8B7", "\uE896", "\uE898", "\uE8C7", "\uE7BA" };
            string[] colores = { "#7465AA", "#347887", "#237758", "#9A5564", "#876921", "#9B4251" };
            var imagen = new System.Drawing.Bitmap(72, 72);
            using (var g = System.Drawing.Graphics.FromImage(imagen))
            using (var fondo = new System.Drawing.SolidBrush(System.Drawing.ColorTranslator.FromHtml(colores[indice])))
            using (var fuente = new System.Drawing.Font("Segoe MDL2 Assets", 34, System.Drawing.GraphicsUnit.Pixel))
            using (var centro = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center,
                LineAlignment = System.Drawing.StringAlignment.Center })
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(fondo, 1, 1, 70, 70);
                g.DrawString(simbolos[indice], fuente, System.Drawing.Brushes.White,
                    new System.Drawing.RectangleF(0, 0, 72, 72), centro);
            }
            return imagen;
        }

        static string Columna(int indice)
        {
            string letras = "";
            for (int n = indice + 1; n > 0; n = (n - 1) / 26)
                letras = ((char)('A' + (n - 1) % 26)) + letras;
            return letras;
        }

        static void Celda(XmlWriter w, string direccion, object dato, bool cabecera, int estilo = 0)
        {
            w.WriteStartElement("c", HojaNs);
            w.WriteAttributeString("r", direccion);
            if (cabecera || estilo != 0) w.WriteAttributeString("s", estilo != 0 ? estilo.ToString() : "1");
            if (dato is DateTime && ((DateTime)dato).Year >= 1900)
            {
                w.WriteAttributeString("s", "2");
                w.WriteElementString("v", HojaNs, ((DateTime)dato).ToOADate().ToString(CultureInfo.InvariantCulture));
            }
            else if (dato is decimal || dato is int)
                w.WriteElementString("v", HojaNs, Convert.ToString(dato, CultureInfo.InvariantCulture));
            else
            {
                // inlineStr conserva ceros iniciales y evita interpretar texto del usuario como fórmula.
                w.WriteAttributeString("t", "inlineStr");
                w.WriteStartElement("is", HojaNs);
                w.WriteStartElement("t", HojaNs);
                w.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
                string texto = Convert.ToString(dato, CultureInfo.InvariantCulture) ?? "";
                var seguro = new StringBuilder(texto.Length);
                for (int i = 0; i < texto.Length; i++)
                {
                    if (i + 1 < texto.Length && char.IsSurrogatePair(texto, i))
                    {
                        seguro.Append(texto[i]).Append(texto[i + 1]);
                        i++;
                    }
                    else if (XmlConvert.IsXmlChar(texto[i])) seguro.Append(texto[i]);
                }
                w.WriteString(seguro.ToString());
                w.WriteEndElement();
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }

        static void Relacion(XmlWriter w, string id, string tipo, string destino)
        {
            Vacio(w, "Relationship", Paquete, "Id", id, "Type", Relaciones + "/" + tipo, "Target", destino);
        }

        static void Vacio(XmlWriter w, string nombre, string ns, params string[] atributos)
        {
            w.WriteStartElement(nombre, ns);
            for (int i = 0; i < atributos.Length; i += 2) w.WriteAttributeString(atributos[i], atributos[i + 1]);
            w.WriteEndElement();
        }

        static void Xml(ZipArchive zip, string nombre, Action<XmlWriter> escribir)
        {
            using (var entrada = zip.CreateEntry(nombre).Open())
            using (var writer = XmlWriter.Create(entrada, new XmlWriterSettings { Encoding = new UTF8Encoding(false) }))
                escribir(writer);
        }
    }
}

