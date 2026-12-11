using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    partial class Ventana : Form
    {
        readonly AlmacenLocal almacen;
        Datos datos;
        public bool TemaCambiado { get; private set; }
        public Datos EstadoActual { get { return datos; } }
        readonly Label etiquetaCuenta = Ui.Texto("", 10, true);
        readonly Panel contenido = new Panel { Dock = DockStyle.Fill };
        readonly PictureBox logo = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
        readonly TableLayoutPanel lateral = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        readonly Dictionary<string, BotonMvp> navegacion = new Dictionary<string, BotonMvp>();
        readonly Label empresaMenu = Ui.Texto("", 11, true);
        readonly PictureBox avatar = new PictureBox { Size = new Size(43, 43), SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 2, 9, 0), AccessibleName = "Foto de perfil" };
        TableLayoutPanel pagina;
        FlowLayoutPanel menu;

        public Ventana(AlmacenLocal almacen, Datos datos)
        {
            this.almacen = almacen;
            this.datos = datos;
            Ui.Tema(this, "Almacén MVP");
            MinimumSize = new Size(1000, 690);
            ClientSize = new Size(1370, 850);
            WindowState = FormWindowState.Maximized;
            var marco = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = new Padding(0) };
            marco.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 276));
            marco.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            marco.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
            marco.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(marco);
            lateral.Margin = new Padding(0);
            marco.Controls.Add(lateral, 0, 0);
            marco.SetRowSpan(lateral, 2);
            contenido.Margin = new Padding(0);
            marco.Controls.Add(contenido, 1, 1);
            marco.Controls.Add(BarraSuperior(), 1, 0);
            lateral.BackColor = Ui.Barra;
            lateral.Padding = new Padding(14, 0, 13, 13);
            lateral.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            lateral.RowStyles.Add(new RowStyle(SizeType.Absolute, 168));
            lateral.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            lateral.RowStyles.Add(new RowStyle(SizeType.Absolute, 57));
            var marca = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            logo.Dock = DockStyle.None;
            logo.Bounds = new Rectangle(25, 19, 197, 52);
            marca.Controls.Add(logo);
            empresaMenu.ForeColor = Ui.Blanco;
            empresaMenu.AutoSize = false;
            empresaMenu.AutoEllipsis = true;
            empresaMenu.TextAlign = ContentAlignment.MiddleCenter;
            empresaMenu.Bounds = new Rectangle(0, 81, 248, 32);
            var plegar = (BotonMvp)Ui.Boton("Plegar menú", AlternarMenu);
            plegar.Glifo = "\uE76B";
            plegar.CentrarContenido = true;
            plegar.AutoSize = false;
            plegar.MinimumSize = Size.Empty;
            plegar.Bounds = new Rectangle(0, 121, 248, 33);
            plegar.BackColor = Ui.CampoFondo;
            marca.Controls.Add(plegar);
            marca.Controls.Add(empresaMenu);
            lateral.Controls.Add(marca, 0, 0);
            ActualizarIdentidad();

            menu = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
            lateral.Controls.Add(menu, 0, 1);
            Grupo("GENERAL");
            Navegar("Resumen", "\uE80F", Resumen);
            Navegar("Productos", "\uE7B8", Inventario);
            Grupo("MOVIMIENTOS");
            Navegar("Registrar entrada", "\uE896", () => Registro(true));
            Navegar("Registrar salida", "\uE898", () => Registro(false));
            Navegar("Historial de entradas", "\uE81C", () => Historial(true));
            Navegar("Historial de salidas y vales", "\uE8A5", () => Historial(false));
            Grupo("SISTEMA");
            Navegar("Configuración", "\uE713", Configuracion);
            Navegar("Exportar a Excel", "\uE896", ExportarExcel);
            Navegar("Guía de uso", "\uE897", Ayuda);
            Navegar("Cerrar sesión", "\uE8AC", CerrarSesion);

            var firma = Ui.Firma();
            firma.Dock = DockStyle.Fill;
            firma.BackColor = Ui.Barra;
            firma.FlatAppearance.BorderColor = Ui.Barra;
            lateral.Controls.Add(firma, 0, 2);
            Resumen();
        }

        void AlternarMenu()
        {
            var marco = (TableLayoutPanel)lateral.Parent;
            lateral.Visible = !lateral.Visible;
            marco.ColumnStyles[0].Width = lateral.Visible ? 276 : 0;
        }

        Control BarraSuperior()
        {
            var barra = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Ui.Barra,
                ColumnCount = 6, RowCount = 1, Margin = new Padding(0), Padding = new Padding(20, 10, 22, 8) };
            barra.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 39));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 297));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
            barra.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 159));
            var abrir = (BotonMvp)Ui.Boton("", AlternarMenu);
            abrir.AccessibleName = "Mostrar u ocultar menú";
            abrir.Glifo = "\uE700";
            abrir.CentrarContenido = true;
            abrir.AutoSize = false;
            abrir.MinimumSize = Size.Empty;
            abrir.Dock = DockStyle.Fill;
            abrir.Margin = new Padding(0, 1, 4, 3);
            abrir.BackColor = Ui.Barra;
            var buscar = (BotonMvp)Ui.Boton("Buscar sección o acción…        Ctrl+K", BuscarSeccion);
            buscar.Glifo = "\uE721";
            buscar.TextAlign = ContentAlignment.MiddleLeft;
            buscar.AutoSize = false;
            buscar.Dock = DockStyle.Fill;
            buscar.ForeColor = Ui.Suave;
            buscar.Margin = new Padding(0, 1, 8, 3);

            var hora = Ui.Texto("", 9, true);
            hora.ForeColor = Ui.Suave;
            hora.Anchor = AnchorStyles.Left;
            Action actualizar = () => hora.Text = DateTime.Now.ToString("ddd., dd/MM/yyyy") +
                "\n" + DateTime.Now.ToString("hh:mm tt");
            var reloj = new Timer { Interval = 30000 };
            reloj.Tick += delegate { actualizar(); };
            barra.Disposed += delegate { reloj.Dispose(); };
            actualizar();
            reloj.Start();

            var perfil = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            avatar.Cursor = Cursors.Hand;
            avatar.Click += delegate { Configuracion(); };
            etiquetaCuenta.Margin = new Padding(0, 3, 0, 0);
            var tema = Ui.Boton(datos.ModoOscuro ? "Modo claro" : "Modo oscuro", () => Ejecutar(() =>
            {
                Guardar(() => datos.ModoOscuro = !datos.ModoOscuro, "Cambiar la apariencia y guardar la preferencia.");
                TemaCambiado = true;
                Close();
            }));
            tema.Dock = DockStyle.Fill;
            tema.Margin = new Padding(0, 1, 8, 4);
            perfil.Controls.Add(avatar);
            perfil.Controls.Add(etiquetaCuenta);
            barra.Controls.Add(abrir, 0, 0);
            barra.Controls.Add(buscar, 1, 0);
            barra.Controls.Add(hora, 3, 0);
            barra.Controls.Add(tema, 4, 0);
            barra.Controls.Add(perfil, 5, 0);
            return barra;
        }

        protected override bool ProcessCmdKey(ref Message mensaje, Keys tecla)
        {
            if (tecla == (Keys.Control | Keys.K)) { BuscarSeccion(); return true; }
            return base.ProcessCmdKey(ref mensaje, tecla);
        }

        void BuscarSeccion()
        {
            using (var dialogo = new Form())
            {
                Ui.Tema(dialogo, "Buscar sección");
                dialogo.ClientSize = new Size(430, 310);
                dialogo.Padding = new Padding(18);
                var consulta = Ui.Entrada("Buscar una sección");
                consulta.Dock = DockStyle.Top;
                var opciones = new ListBox { Dock = DockStyle.Fill, BackColor = Ui.Panel, ForeColor = Ui.Blanco,
                    BorderStyle = BorderStyle.None, IntegralHeight = false };
                Action cargar = () =>
                {
                    opciones.Items.Clear();
                    opciones.Items.AddRange(navegacion.Keys.Where(n => Coincide(n, consulta.Text)).Cast<object>().ToArray());
                    if (opciones.Items.Count > 0) opciones.SelectedIndex = 0;
                };
                string destino = null;
                Action abrir = () =>
                {
                    destino = opciones.SelectedItem as string;
                    if (destino != null) dialogo.DialogResult = DialogResult.OK;
                };
                consulta.TextChanged += delegate { cargar(); };
                consulta.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { abrir(); e.SuppressKeyPress = true; }
                    if (e.KeyCode == Keys.Down) opciones.Focus();
                };
                opciones.DoubleClick += delegate { abrir(); };
                opciones.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) abrir(); };
                dialogo.Controls.Add(opciones);
                var caja = Ui.CampoRedondo(consulta);
                caja.Dock = DockStyle.Top;
                dialogo.Controls.Add(caja);
                cargar();
                dialogo.ActiveControl = consulta;
                if (dialogo.ShowDialog(this) == DialogResult.OK)
                {
                    Action accion = (Action)navegacion[destino].Tag;
                    Ejecutar(accion);
                }
            }
        }

        void ActualizarIdentidad()
        {
            Ui.Foto(logo, Ui.Imagen(datos.Logo) ?? Ui.Marca());
            Ui.Foto(avatar, Ui.Avatar(datos.FotoPerfil, 43));
            empresaMenu.Text = datos.Empresa;
            etiquetaCuenta.Text = (string.IsNullOrWhiteSpace(datos.NombrePerfil) ? "Admin" : datos.NombrePerfil) + "\nAdministrador";
            etiquetaCuenta.MaximumSize = new Size(106, 44);
            Text = datos.Empresa;
        }

        void Grupo(string texto)
        {
            var etiqueta = Ui.Texto(texto, 8, true);
            etiqueta.ForeColor = Ui.Suave;
            etiqueta.Margin = new Padding(11, 12, 0, 7);
            menu.Controls.Add(etiqueta);
        }

        void Navegar(string nombre, string icono, Action accion)
        {
            var b = (BotonMvp)Ui.Boton(nombre, () => Ejecutar(accion));
            b.Tag = accion;
            b.Glifo = icono;
            b.AutoSize = false;
            b.Width = 245;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.BackColor = Ui.Barra;
            b.ForeColor = Ui.Blanco;
            b.FlatAppearance.BorderColor = Ui.Barra;
            b.Margin = new Padding(0, 0, 0, 6);
            menu.Controls.Add(b);
            navegacion.Add(nombre, b);
        }

        void CerrarSesion()
        {
            foreach (Control control in contenido.Controls) control.Hide();
            using (var acceso = new Acceso(datos))
            {
                if (acceso.ShowDialog(this) != DialogResult.OK) { Close(); return; }
            }
            Resumen();
        }

        void Ejecutar(Action accion)
        {
            try { accion(); }
            catch (OperationCanceledException) { }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "Almacén MVP", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void Guardar(Action cambio, string operacion = "Guardar los cambios en el almacén.")
        {
            if (!Ui.ConfirmarDosVeces(this, operacion)) throw new OperationCanceledException();
            try { cambio(); almacen.Guardar(datos); }
            catch
            {
                // Si falla la validación o el disco, se vuelve al último estado persistido.
                // Conserva la referencia que comparte Program; solo la ventana recarga tras un fallo.
                datos = almacen.Abrir();
                throw;
            }
        }

        void Pantalla(string titulo, string descripcion)
        {
            foreach (var item in navegacion)
            {
                item.Value.Seleccionado = item.Key == titulo || (item.Key == "Productos" && titulo == "Detalle del producto");
                item.Value.Invalidate();
            }
            while (contenido.Controls.Count > 0) contenido.Controls[0].Dispose();
            pagina = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(32, 25, 32, 24) };
            pagina.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            contenido.Controls.Add(pagina);
            Agregar(Ui.Texto(titulo, 26, true));
            var detalle = Ui.Texto(descripcion);
            detalle.ForeColor = Ui.Suave;
            Agregar(detalle);
        }

        void Agregar(Control c, bool expandir = false)
        {
            int fila = pagina.RowCount++;
            pagina.RowStyles.Add(expandir ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            pagina.Controls.Add(c, 0, fila);
        }

        static TextBox Buscar(string acceso)
        {
            var campo = Ui.Entrada(acceso);
            campo.Width = 230;
            campo.Margin = new Padding(0, 7, 10, 7);
            return campo;
        }

        static bool Coincide(string texto, string busqueda)
        {
            return (texto ?? "").IndexOf(busqueda.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        void Historial(bool entrada)
        {
            string titulo = entrada ? "Historial de entradas" : "Historial de salidas y vales";
            Pantalla(titulo, entrada ? "Consulta mercadería recibida, documentos y costos."
                : "Busca un movimiento y selecciona una fila para emitir el vale completo.");
            var barra = Ui.Fila();
            var buscar = Buscar("Correlativo, documento, producto o persona");
            Ui.Sugerencia(buscar, "Correlativo, producto o persona");
            var tabla = Ui.Tabla("Correlativo", "Fecha", "Código", "Producto", "Unidad", "Cantidad",
                "Documento", "Responsable", "Beneficiario", "Área", "Costo unitario", "Total", "Observación");
            Action cargar = () =>
            {
                tabla.Rows.Clear();
                foreach (var m in datos.Movimientos.Where(x => x.Entrada == entrada)
                    .OrderByDescending(x => x.Fecha).ThenByDescending(x => x.Id))
                    foreach (var l in m.Lineas)
                    {
                        string q = buscar.Text;
                        if (!new[] { m.Id, m.Documento, m.Responsable, m.Beneficiario, m.Area, l.Codigo, l.Nombre }
                            .Any(x => Coincide(x, q))) continue;
                        int i = tabla.Rows.Add(m.Id, m.Fecha.ToString("dd/MM/yyyy"), l.Codigo, l.Nombre, l.Unidad,
                            l.Cantidad, m.Documento, m.Responsable, m.Beneficiario, m.Area,
                            Ui.Moneda(l.Costo), Ui.Moneda(l.Costo * l.Cantidad), m.Observacion);
                        tabla.Rows[i].Tag = m;
                    }
            };
            barra.Controls.Add(Ui.CampoRedondo(buscar));
            barra.Controls.Add(Ui.Boton(entrada ? "Nueva entrada" : "Nueva salida", () => Registro(entrada), true));
            barra.Controls.Add(Ui.Accion("Exportar historial", "\uE896", () => Ejecutar(() => ExportarTabla(titulo, tabla))));
            if (!entrada)
                barra.Controls.Add(Ui.Accion("Emitir vale", "\uE8A5", () => Ejecutar(() =>
                {
                    if (tabla.CurrentRow == null) throw new InvalidOperationException("Selecciona una salida.");
                    Vale((Movimiento)tabla.CurrentRow.Tag);
                })));
            Agregar(barra);
            var tarjeta = Ui.Tarjeta();
            tarjeta.Padding = new Padding(11);
            tarjeta.Controls.Add(tabla);
            Agregar(tarjeta, true);
            buscar.TextChanged += delegate { cargar(); };
            cargar();
        }

        void Ayuda()
        {
            Pantalla("Guía de uso", "Del alta de producto a la emisión de un vale.");
            var texto = new RichTextBox { Dock = DockStyle.Fill, BackColor = Ui.Panel, ForeColor = Ui.Blanco,
                BorderStyle = BorderStyle.None, ReadOnly = true, Font = new Font("Segoe UI", 12),
                Text = "1. INVENTARIO\nCrea un producto con su unidad, costo, precio, foto y stock mínimo. Registra el stock inicial solo si ya tienes existencias. Haz clic en la fila para abrir la ficha y pulsa Editar producto para modificarla. Exportar todo a Excel incluye el catálogo y los movimientos. Importar Excel permite descargar la plantilla, revisar los duplicados y confirmar los saldos iniciales. Imprimir inventario respeta los filtros de la tabla.\n\n" +
                "2. ENTRADA\nSelecciona el producto por nombre o código, completa cantidad y costo, agrega la línea y guarda el movimiento. El correlativo ENT se asigna al guardar.\n\n" +
                "3. SALIDA\nCompleta beneficiario y área. Agrega todos los productos del mismo vale antes de guardar. La aplicación valida las cantidades contra el stock disponible.\n\n" +
                "4. HISTORIAL Y VALES\nBusca por producto, correlativo, documento o persona. Selecciona una salida y pulsa Emitir vale para imprimir o guardar el PDF o exportar ese vale a Excel.\n\n" +
                "5. CONFIGURACIÓN\nEscribe el nombre de la empresa y guarda el cambio. El nombre y el logo aparecerán también en el próximo inicio de sesión. En Respaldo de datos revisa la fecha de la última copia diaria o restaura una copia tras revisar la empresa y sus registros. Personaliza el perfil y cambia la contraseña desde esta sección. El botón de tema de la barra superior recuerda tu elección al cerrar la aplicación.\n\n" +
                "6. RESUMEN\nRevisa el valor de las existencias a último costo, las alertas de reposición y las entradas y salidas del período seleccionado. Para cambiar el intervalo, usa los botones de la cabecera." };
            var tarjeta = Ui.Tarjeta();
            tarjeta.Controls.Add(texto);
            Agregar(tarjeta, true);
        }
    }
}






