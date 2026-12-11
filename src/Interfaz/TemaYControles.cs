using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    static class Ui
    {
        public static Color Fondo, Panel, Borde, Blanco, Suave, Oro, Rojo, Confirmacion, BordeVerde, PeligroFondo, BordeRojo, SeleccionOro, BordeOro, Barra, CampoFondo, Activo, Verde;
        public static bool Oscuro { get; private set; }
        static Ui() { AplicarTema(false); }

        public static void AplicarTema(bool oscuro)
        {
            Oscuro = oscuro;
            Fondo = oscuro ? Color.FromArgb(16, 20, 33) : Color.FromArgb(246, 243, 234);
            Panel = oscuro ? Color.FromArgb(23, 29, 45) : Color.FromArgb(255, 255, 255);
            Borde = oscuro ? Color.FromArgb(42, 54, 76) : Color.FromArgb(215, 207, 185);
            Blanco = oscuro ? Color.FromArgb(234, 238, 248) : Color.FromArgb(28, 39, 60);
            Suave = oscuro ? Color.FromArgb(161, 174, 195) : Color.FromArgb(78, 91, 114);
            Oro = oscuro ? Color.FromArgb(214, 168, 75) : Color.FromArgb(120, 83, 14);
            Rojo = oscuro ? Color.FromArgb(246, 158, 170) : Color.FromArgb(155, 39, 59);
            Confirmacion = oscuro ? Color.FromArgb(29, 65, 56) : Color.FromArgb(225, 244, 235);
            BordeVerde = oscuro ? Color.FromArgb(58, 111, 93) : Color.FromArgb(23, 104, 76);
            PeligroFondo = oscuro ? Color.FromArgb(56, 34, 46) : Color.FromArgb(253, 235, 239);
            BordeRojo = oscuro ? Color.FromArgb(112, 64, 79) : Color.FromArgb(230, 183, 194);
            SeleccionOro = oscuro ? Color.FromArgb(53, 46, 30) : Color.FromArgb(249, 240, 216);
            BordeOro = oscuro ? Color.FromArgb(107, 87, 48) : Color.FromArgb(215, 189, 126);
            Barra = oscuro ? Color.FromArgb(20, 27, 43) : Color.FromArgb(234, 224, 197);
            CampoFondo = oscuro ? Color.FromArgb(30, 39, 57) : Color.FromArgb(249, 246, 236);
            Activo = oscuro ? Color.FromArgb(43, 51, 67) : Color.FromArgb(236, 225, 194);
            Verde = oscuro ? Color.FromArgb(98, 206, 167) : Color.FromArgb(23, 104, 76);
        }

        public static void Tema(Form form, string titulo)
        {
            AplicarControlesNativos(form);
            form.Text = titulo;
            form.BackColor = Fondo;
            form.ForeColor = Blanco;
            form.Font = new Font("Segoe UI", 10);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.HandleCreated += delegate
            {
                int oscuro = Oscuro ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, 20, ref oscuro, sizeof(int));
            };
            using (var recurso = typeof(Ui).Assembly.GetManifestResourceStream("mvp.ico"))
                form.Icon = new Icon(recurso);
        }

        // Windows dibuja las barras de desplazamiento fuera de la superficie pintada por la aplicación.
        // Los paneles se crean al navegar, por eso también se aplica el tema a los nuevos controles.
        static void AplicarControlesNativos(Control control)
        {
            if (!Oscuro) return;
            if (control is ScrollableControl || control is ScrollBar || control is ComboBox ||
                control is DataGridView || control is TextBoxBase || control is ListBox)
            {
                EventHandler aplicar = (s, e) => SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
                control.HandleCreated += aplicar;
                if (control.IsHandleCreated) aplicar(control, EventArgs.Empty);
            }
            control.ControlAdded += (s, e) => AplicarControlesNativos(e.Control);
            foreach (Control hijo in control.Controls) AplicarControlesNativos(hijo);
        }

        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr ventana, string tema, string clase);

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr ventana, int atributo, ref int valor, int tamanio);

        public static GraphicsPath Redondeado(Rectangle r, int radio)
        {
            var ruta = new GraphicsPath();
            int d = Math.Min(2 * radio, Math.Min(r.Width, r.Height));
            if (d < 2) { ruta.AddRectangle(r); return ruta; }
            ruta.AddArc(r.X, r.Y, d, d, 180, 90);
            ruta.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            ruta.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            ruta.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            ruta.CloseFigure();
            return ruta;
        }

        public static void Superficie(Graphics g, Rectangle r, Color fondo, Color borde, int radio = 12)
        {
            if (r.Width < 2 || r.Height < 2) return;
            var previo = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var contorno = Redondeado(r, radio))
            using (var pincel = new SolidBrush(fondo))
            using (var linea = new Pen(borde))
            {
                g.FillPath(pincel, contorno);
                if (borde.A > 0) g.DrawPath(linea, contorno);
            }
            g.SmoothingMode = previo;
        }

        public static Panel Tarjeta()
        {
            var p = new Panel { BackColor = Fondo, Dock = DockStyle.Fill, Padding = new Padding(16) };
            p.Resize += delegate { p.Invalidate(); };
            p.Paint += (s, e) => Superficie(e.Graphics, new Rectangle(0, 0, p.Width - 1, p.Height - 1), Panel, Borde);
            return p;
        }

        public static void EstiloLista(ComboBox lista)
        {
            lista.BackColor = CampoFondo;
            lista.ForeColor = Blanco;
            lista.FlatStyle = FlatStyle.Flat;
            lista.DrawMode = DrawMode.OwnerDrawFixed;
            lista.ItemHeight = 20;
            lista.DrawItem += (s, e) =>
            {
                var estado = (e.State & DrawItemState.Selected) != 0;
                using (var fondo = new SolidBrush(estado ? Activo : CampoFondo)) e.Graphics.FillRectangle(fondo, e.Bounds);
                if (e.Index >= 0)
                    TextRenderer.DrawText(e.Graphics, lista.GetItemText(lista.Items[e.Index]), lista.Font,
                        e.Bounds, Blanco, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                e.DrawFocusRectangle();
            };
        }

        public static Panel CampoRedondo(TextBox editor, int alto = 42)
        {
            var marco = new Panel { Height = alto, Width = editor.Width, BackColor = Panel,
                Padding = new Padding(13, editor.Multiline ? 9 : Math.Max(5, (alto - editor.Font.Height) / 2), 13, 6),
                Margin = editor.Margin };
            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = Panel;
            editor.ForeColor = Blanco;
            editor.Margin = new Padding(0);
            editor.Dock = editor.Multiline ? DockStyle.Fill : DockStyle.Top;
            editor.Enter += delegate { marco.Invalidate(); };
            editor.Leave += delegate { marco.Invalidate(); };
            marco.Resize += delegate { marco.Invalidate(); };
            // Hereda el fondo incluso cuando el grupo se integra después en el formulario.
            marco.BackColor = Color.Transparent;
            marco.Click += delegate { editor.Focus(); };
            marco.Paint += (o, e) => Superficie(e.Graphics, new Rectangle(1, 1, marco.Width - 3, marco.Height - 3),
                Panel, editor.Focused ? Oro : Borde, 11);
            marco.Controls.Add(editor);
            return marco;
        }

        public static bool ConfirmarDosVeces(IWin32Window padre, string operacion)
        {
            return DialogoConfirmacion(padre, "Revisar el cambio", operacion, "Continuar") &&
                DialogoConfirmacion(padre, "Confirmación final", "¿Aplicar este cambio? Puedes cancelar y revisar los datos.", "Confirmar");
        }

        static bool DialogoConfirmacion(IWin32Window padre, string titulo, string detalle, string etiqueta)
        {
            using (var ventana = new Form())
            {
                Tema(ventana, titulo);
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.FormBorderStyle = FormBorderStyle.FixedDialog;
                ventana.ClientSize = new Size(450, 173);
                ventana.MaximizeBox = false;
                ventana.MinimizeBox = false;
                var contenido = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                    Padding = new Padding(20, 15, 20, 12), WrapContents = false };
                var mensaje = Texto(detalle, 10);
                mensaje.MaximumSize = new Size(402, 0);
                ventana.ClientSize = new Size(450, Math.Max(173, mensaje.GetPreferredSize(new Size(402, 0)).Height + 139));
                contenido.Controls.Add(Texto(titulo, 16, true));
                contenido.Controls.Add(mensaje);
                var fila = Fila();
                var cancelar = Boton("Cancelar", () => { ventana.DialogResult = DialogResult.Cancel; });
                fila.Controls.Add(cancelar);
                fila.Controls.Add(Accion(etiqueta, "\uE73E", () => { ventana.DialogResult = DialogResult.OK; }, true));
                contenido.Controls.Add(fila);
                ventana.Controls.Add(contenido);
                ventana.CancelButton = cancelar;
                ventana.ActiveControl = cancelar;
                return ventana.ShowDialog(padre) == DialogResult.OK;
            }
        }

        public static Button Firma()
        {
            var firma = Boton("Desarrollado por", () => System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo("https://mvplabs.pe") { UseShellExecute = true }));
            firma.AccessibleName = "Desarrollado por MVP Labs. Abrir mvplabs.pe";
            firma.AutoSize = false;
            firma.Size = new Size(252, 39);
            firma.Font = new Font("Segoe UI", 9);
            firma.Image = Marca();
            firma.Disposed += delegate { if (firma.Image != null) firma.Image.Dispose(); };
            firma.BackColor = Fondo;
            firma.FlatAppearance.BorderColor = Fondo;
            return firma;
        }

        public static TextBox Entrada(string nombre)
        {
            var control = new TextBox { AccessibleName = nombre, BackColor = CampoFondo,
                ForeColor = Blanco, BorderStyle = BorderStyle.FixedSingle };
            return control;
        }

        public static Label Texto(string valor, int puntos = 10, bool grueso = false)
        {
            return new Label { Text = valor, AutoSize = true, ForeColor = Blanco,
                Font = new Font("Segoe UI", puntos, grueso ? FontStyle.Bold : FontStyle.Regular),
                Margin = new Padding(0, 4, 0, 8) };
        }

        public static Button Boton(string texto, Action accion, bool principal = false)
        {
            var b = new BotonMvp { Text = texto, AutoSize = true, MinimumSize = new Size(100, 40),
                Padding = new Padding(10, 0, 10, 0), FlatStyle = FlatStyle.Flat,
                BackColor = principal ? Confirmacion : Panel, ForeColor = principal ? Verde : Blanco, Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 7) };
            b.FlatAppearance.BorderColor = principal ? BordeVerde : Borde;
            if (principal) b.Font = new Font("Segoe UI Semibold", 10);
            b.Click += delegate { accion(); };
            return b;
        }

        public static Button Accion(string texto, string glifo, Action accion, bool principal = false)
        {
            var b = (BotonMvp)Boton(texto, accion, principal);
            b.Padding = new Padding(34, 0, 10, 0);
            b.Glifo = glifo;
            b.TextAlign = ContentAlignment.MiddleLeft;
            return b;
        }

        public static Button Peligro(string texto, Action accion)
        {
            var boton = Accion(texto, "\uE74D", accion);
            boton.BackColor = PeligroFondo;
            boton.ForeColor = Rojo;
            boton.FlatAppearance.BorderColor = BordeRojo;
            return boton;
        }

        public static void Sugerencia(TextBox campo, string texto)
        {
            campo.HandleCreated += delegate { Enviar(campo.Handle, 0x1501, IntPtr.Zero, texto); };
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "SendMessageW")]
        static extern IntPtr Enviar(IntPtr ventana, int mensaje, IntPtr parametro, string texto);

        public static FlowLayoutPanel Fila()
        {
            return new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill,
                WrapContents = true, Margin = new Padding(0, 0, 0, 10) };
        }

        public static Image Marca(bool fondoOscuro = false)
        {
            using (var s = typeof(Ui).Assembly.GetManifestResourceStream("mvp.png"))
            using (var i = Image.FromStream(s))
            {
                var resultado = new Bitmap(i);
                if (!Oscuro && !fondoOscuro)
                {
                    // El texto blanco del logotipo necesita contraste sobre la superficie clara.
                    for (int y = 0; y < resultado.Height; y++)
                        for (int x = (int)(resultado.Width * .47); x < resultado.Width; x++)
                        {
                            Color pixel = resultado.GetPixel(x, y);
                            if (pixel.A > 0 && pixel.R == pixel.G && pixel.G == pixel.B)
                                resultado.SetPixel(x, y, Color.FromArgb(pixel.A, 34, 46, 66));
                        }
                }
                return resultado;
            }
        }

        public static Image Imagen(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return null;
            using (var s = new MemoryStream(Convert.FromBase64String(base64)))
            using (var i = Image.FromStream(s)) return new Bitmap(i);
        }

        public static string ElegirImagen()
        {
            using (var d = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp" })
            {
                if (d.ShowDialog() != DialogResult.OK) return null;
                using (var i = Image.FromFile(d.FileName))
                {
                    double escala = Math.Min(1, 640.0 / Math.Max(i.Width, i.Height));
                    using (var b = new Bitmap(Math.Max(1, (int)(i.Width * escala)), Math.Max(1, (int)(i.Height * escala))))
                    using (var g = Graphics.FromImage(b))
                    using (var s = new MemoryStream())
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(i, 0, 0, b.Width, b.Height);
                        b.Save(s, System.Drawing.Imaging.ImageFormat.Png);
                        return Convert.ToBase64String(s.ToArray());
                    }
                }
            }
        }

        public static Image Avatar(string foto, int lado)
        {
            var resultado = new Bitmap(lado, lado);
            using (var original = Imagen(foto))
            using (var g = Graphics.FromImage(resultado))
            using (var ruta = new GraphicsPath())
            {
                var cuadros = new Rectangle(0, 0, lado, lado);
                ruta.AddEllipse(cuadros);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                using (var fondo = new SolidBrush(CampoFondo)) g.FillPath(fondo, ruta);
                if (original == null)
                {
                    using (var inicial = new Font("Segoe UI", lado * .34f, FontStyle.Bold, GraphicsUnit.Pixel))
                        TextRenderer.DrawText(g, "A", inicial, cuadros, Blanco, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    int recorte = Math.Min(original.Width, original.Height);
                    var origen = new Rectangle((original.Width - recorte) / 2, (original.Height - recorte) / 2, recorte, recorte);
                    g.SetClip(ruta);
                    g.DrawImage(original, cuadros, origen, GraphicsUnit.Pixel);
                }
            }
            return resultado;
        }

        public static void Foto(PictureBox caja, Image imagen)
        {
            var anterior = caja.Image;
            caja.Image = imagen;
            if (anterior != null) anterior.Dispose();
        }

        public static string Moneda(decimal valor) { return "S/ " + valor.ToString("N2"); }

        public static DataGridView Tabla(params string[] columnas)
        {
            var t = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = Panel,
                BorderStyle = BorderStyle.None, ReadOnly = true, MultiSelect = false,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                ColumnHeadersHeight = 40, GridColor = Borde,
                CellBorderStyle = Oscuro ? DataGridViewCellBorderStyle.None : DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None };
            t.RowTemplate.Height = 42;
            t.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            t.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            t.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            t.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9);
            t.DefaultCellStyle.BackColor = Panel;
            t.DefaultCellStyle.ForeColor = Blanco;
            t.DefaultCellStyle.SelectionBackColor = Activo;
            t.DefaultCellStyle.SelectionForeColor = Blanco;
            t.AlternatingRowsDefaultCellStyle.BackColor = Oscuro ? Color.FromArgb(25, 33, 50) : CampoFondo;
            t.ColumnHeadersDefaultCellStyle.BackColor = CampoFondo;
            t.ColumnHeadersDefaultCellStyle.ForeColor = Suave;
            foreach (var c in columnas) t.Columns.Add(c, c);
            return t;
        }
    }

    // Windows sigue gestionando la lista y el teclado. La cara cerrada usa los colores del formulario.
    sealed class SelectorMvp : ComboBox
    {
        public SelectorMvp()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Ui.Fondo);
            Ui.Superficie(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1),
                Ui.CampoFondo, Focused ? Ui.Oro : Ui.Borde, 8);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(9, 0, Width - 35, Height),
                Ui.Blanco, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            int x = Width - 15, y = Height / 2;
            using (var pluma = new Pen(Ui.Suave, 1.5f))
                e.Graphics.DrawLines(pluma, new[] { new Point(x - 4, y - 2), new Point(x, y + 2), new Point(x + 4, y - 2) });
        }
        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }
    }

    // Conserva el enfoque, la accesibilidad y la activación por teclado del botón nativo.
    sealed class BotonMvp : Button
    {
        bool encima, presionado;
        public string Glifo;
        public bool CentrarContenido { get; set; }
        public int MargenTexto = 12, Radio = 11;
        public bool Seleccionado { get; set; }
        protected override void OnMouseEnter(EventArgs e) { encima = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { encima = false; presionado = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { presionado = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { presionado = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Color baseColor = Seleccionado ? Ui.SeleccionOro : BackColor;
            if (presionado) baseColor = ControlPaint.Dark(baseColor, .12f);
            else if (encima) baseColor = ControlPaint.Light(baseColor, .11f);
            var fondo = Parent == null ? Ui.Fondo : Parent.BackColor;
            e.Graphics.Clear(fondo);
            var contorno = new Rectangle(0, 0, Width - 1, Height - 1);
            Color borde = Focused ? Ui.Oro : Seleccionado ? Ui.BordeOro : FlatAppearance.BorderColor;
            Ui.Superficie(e.Graphics, contorno, baseColor, borde, Radio);
            Color tinta = !Enabled ? Ui.Suave : Seleccionado ? Ui.Oro : ForeColor;
            var limites = new Rectangle(MargenTexto, 0, Width - 2 * MargenTexto, Height);
            var formato = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (Image != null)
            {
                // Se escala desde el original en cada repintado para conservar la proporción y la nitidez.
                int anchoTexto = TextRenderer.MeasureText(Text, Font).Width;
                int ancho = Math.Max(1, Math.Min(144, Width - anchoTexto - 32));
                int alto = Math.Max(1, (int)Math.Round(ancho * Image.Height / (double)Image.Width));
                int x = Math.Max(0, (Width - anchoTexto - 12 - ancho) / 2);
                TextRenderer.DrawText(e.Graphics, Text, Font, new Point(x, (Height - Font.Height) / 2), tinta);
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(Image, new Rectangle(x + anchoTexto + 12, (Height - alto) / 2, ancho, alto));
                return;
            }
            if (CentrarContenido && !string.IsNullOrEmpty(Glifo))
            {
                var centrado = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                using (var icono = new Font("Segoe MDL2 Assets", 10))
                {
                    int anchoIcono = TextRenderer.MeasureText(e.Graphics, Glifo, icono, Size.Empty, centrado).Width;
                    int anchoTexto = TextRenderer.MeasureText(e.Graphics, Text, Font, Size.Empty, centrado).Width;
                    int espacio = string.IsNullOrEmpty(Text) ? 0 : 8;
                    if (espacio == 0) anchoTexto = 0;
                    int x = (Width - anchoIcono - espacio - anchoTexto) / 2;
                    TextRenderer.DrawText(e.Graphics, Glifo, icono, new Rectangle(x, 0, anchoIcono, Height), tinta, centrado);
                    if (anchoTexto > 0)
                        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(x + anchoIcono + espacio, 0, anchoTexto, Height), tinta, centrado);
                }
                return;
            }
            if (!string.IsNullOrEmpty(Glifo))
            {
                using (var icono = new Font("Segoe MDL2 Assets", 10))
                    TextRenderer.DrawText(e.Graphics, Glifo, icono, new Rectangle(12, 0, 22, Height), tinta, formato);
                limites.X += 27;
                limites.Width -= 27;
            }
            if (TextAlign == ContentAlignment.MiddleCenter) formato |= TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(e.Graphics, Text, Font, limites, tinta, formato);
        }
    }

}
