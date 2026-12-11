using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MvpAlmacen
{
    class Formulario : Form
    {
        protected readonly TableLayoutPanel Campos;

        protected Formulario(string titulo, int ancho = 500, int alto = 420)
        {
            Ui.Tema(this, titulo);
            ClientSize = new Size(ancho, alto);
            MinimizeBox = false;
            MaximizeBox = false;
            AutoScroll = true;
            Campos = new TableLayoutPanel { AutoSize = true, ColumnCount = 1,
                Dock = DockStyle.Top, Padding = new Padding(24, 16, 24, 12) };
            Controls.Add(Campos);
            Campos.Controls.Add(Ui.Texto(titulo, 20, true));
        }

        protected TextBox Campo(string nombre, string valor = "", bool clave = false)
        {
            var t = new TextBox { Text = valor ?? "", UseSystemPasswordChar = clave,
                Dock = DockStyle.Fill, BackColor = Ui.CampoFondo, ForeColor = Ui.Blanco,
                BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 8) };
            Campos.Controls.Add(Ui.Texto(nombre));
            var caja = Ui.CampoRedondo(t);
            caja.Dock = DockStyle.Fill;
            Campos.Controls.Add(caja);
            return t;
        }

        protected void Validar(Action accion)
        {
            try { accion(); }
            catch (OperationCanceledException) { }
            catch (Exception e) { MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }

    class Acceso : Formulario
    {
        public Acceso(Datos datos) : base(datos.Empresa, 460, 325)
        {
            ClientSize = new Size(920, 559);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            var identidad = new Panel { Width = 405, Dock = DockStyle.Left };
            identidad.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using (var gradiente = new LinearGradientBrush(identidad.ClientRectangle,
                    Color.FromArgb(48, 56, 77), Color.FromArgb(26, 33, 50), 50f))
                    g.FillRectangle(gradiente, identidad.ClientRectangle);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var arco = new Pen(Color.FromArgb(90, Ui.Oro), 2))
                    for (int i = 0; i < 5; i++) g.DrawEllipse(arco, 247 - i * 16, 273 - i * 16, 270 + i * 32, 270 + i * 32);
            };
            var marca = new PictureBox { Image = Ui.Imagen(datos.Logo) ?? Ui.Marca(true),
                Size = new Size(194, 42), Location = new Point(37, 40), SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent };
            identidad.Controls.Add(marca);
            var nombre = Ui.Texto(datos.Empresa, 27, true);
            nombre.MaximumSize = new Size(337, 125);
            nombre.Location = new Point(33, 157);
            nombre.BackColor = Color.Transparent;
            nombre.ForeColor = Color.White;
            identidad.Controls.Add(nombre);
            var detalle = Ui.Texto("Consulta existencias, registra movimientos\ny emite vales de almacén.", 12);
            detalle.Location = new Point(39, 287);
            detalle.BackColor = Color.Transparent;
            detalle.ForeColor = Color.WhiteSmoke;
            identidad.Controls.Add(detalle);
            Controls.Remove(Campos);
            Controls.Add(identidad);
            var acceso = new Panel { Dock = DockStyle.Fill, BackColor = Ui.Fondo, Padding = new Padding(52, 79, 52, 0) };
            Controls.Add(acceso);
            acceso.BringToFront();
            acceso.Controls.Add(Campos);
            Campos.Padding = new Padding(0);
            Campos.Controls[0].Text = "Iniciar sesión";
            Campos.Controls[0].Font = new Font("Segoe UI", 23, FontStyle.Bold);
            var indicacion = Ui.Texto("Ingresa con tu cuenta de administrador.");
            indicacion.ForeColor = Ui.Suave;
            Campos.Controls.Add(indicacion);
            var usuario = Campo("Usuario");
            var clave = Campo("Contraseña", "", true);
            var entrar = Ui.Accion("Iniciar sesión", "\uE8D7", () => Validar(() =>
            {
                if (!string.Equals(usuario.Text.Trim(), "admin", StringComparison.OrdinalIgnoreCase)
                    || !datos.Verificar(clave.Text))
                {
                    clave.Clear();
                    clave.Focus();
                    throw new InvalidOperationException("Usuario o contraseña incorrectos.");
                }
                DialogResult = DialogResult.OK;
            }), true);
            entrar.Dock = DockStyle.Fill;
            entrar.Margin = new Padding(0, 14, 0, 0);
            Campos.Controls.Add(entrar);
            var credito = Ui.Firma();
            credito.Margin = new Padding(0, 20, 0, 0);
            Campos.Controls.Add(credito);
            AcceptButton = entrar;
        }
    }

    sealed class PrimerAcceso : Formulario
    {
        public PrimerAcceso(AlmacenLocal almacen) : base("Configura tu almacén", 520, 390)
        {
            Campos.Controls.Add(Ui.Texto("Crea la contraseña local del usuario admin."));
            var clave = Campo("Contraseña de 8 caracteres como mínimo", "", true);
            var repetir = Campo("Repite la contraseña", "", true);
            var crear = Ui.Boton("Crear cuenta", () => Validar(() =>
            {
                if (clave.Text.Trim().Length < 8 || clave.Text != repetir.Text)
                    throw new InvalidOperationException("Comprueba la longitud y repite la misma contraseña.");
                var datos = new Datos();
                datos.CambiarClave(clave.Text);
                almacen.Guardar(datos);
                DialogResult = DialogResult.OK;
            }), true);
            Campos.Controls.Add(crear);
            AcceptButton = crear;
        }
    }

    class CambiarClave : Formulario
    {
        public CambiarClave(Datos datos, Action<string> guardar) : base("Cambiar contraseña", 470, 410)
        {
            var actual = Campo("Contraseña actual", "", true);
            var nueva = Campo("Nueva contraseña (8 caracteres como mínimo)", "", true);
            var repetir = Campo("Confirmar nueva contraseña", "", true);
            var aceptar = Ui.Accion("Guardar contraseña", "\uE74E", () => Validar(() =>
            {
                if (!datos.Verificar(actual.Text)) throw new InvalidOperationException("La contraseña actual es incorrecta.");
                if (nueva.Text.Length < 8 || nueva.Text != repetir.Text)
                    throw new InvalidOperationException("Escribe al menos 8 caracteres y confirma la misma contraseña.");
                guardar(nueva.Text);
                DialogResult = DialogResult.OK;
            }), true);
            Campos.Controls.Add(aceptar);
            AcceptButton = aceptar;
        }
    }

}
