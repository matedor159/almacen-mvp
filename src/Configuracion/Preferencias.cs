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
        void Configuracion()
        {
            Pantalla("Configuración", "Personaliza la empresa y tu cuenta de administrador.");

            var desplazamiento = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            contenido.Controls.Add(desplazamiento);
            desplazamiento.Controls.Add(pagina);
            pagina.Dock = DockStyle.Top;
            pagina.AutoSize = true;
            Agregar(IdentidadEmpresa());

            var vistaPerfil = new PictureBox { Size = new Size(60, 60), Image = Ui.Avatar(datos.FotoPerfil, 60),
                Margin = new Padding(0, 0, 12, 4) };
            vistaPerfil.Disposed += delegate { if (vistaPerfil.Image != null) vistaPerfil.Image.Dispose(); };
            var cuenta = Ui.Fila();
            cuenta.Controls.Add(vistaPerfil);
            cuenta.Controls.Add(Ui.Accion("Cambiar foto de perfil", "\uEB9F", () => CambiarImagen(true), true));
            cuenta.Controls.Add(Ui.Peligro("Quitar foto", () => GuardarImagen(true, null)));
            cuenta.Controls.Add(Ui.Accion("Cambiar contraseña", "\uE72E", () =>
            {
                using (var d = new CambiarClave(datos, c => Guardar(() => datos.CambiarClave(c))))
                    if (d.ShowDialog(this) == DialogResult.OK) MessageBox.Show(this, "Contraseña guardada.");
            }));
            var nombrePerfil = Ui.Entrada("Nombre para mostrar");
            nombrePerfil.Text = datos.NombrePerfil ?? "Admin";
            nombrePerfil.MaxLength = 48;
            nombrePerfil.Width = 234;
            var ajustesNombre = Ui.Fila();
            ajustesNombre.Controls.Add(Ui.CampoRedondo(nombrePerfil));
            ajustesNombre.Controls.Add(Ui.Accion("Guardar perfil", "\uE74E", () => Ejecutar(() =>
            {
                if (nombrePerfil.Text.Trim().Length == 0) throw new InvalidOperationException("Escribe un nombre para mostrar.");
                Guardar(() => datos.NombrePerfil = nombrePerfil.Text.Trim(), "Guardar el nombre de perfil.");
                ActualizarIdentidad();
            }), true));
            Agregar(TarjetaAjustes("Perfil de administrador", "El nombre y la foto aparecen en la barra superior.", ajustesNombre, cuenta));

            var respaldo = Ui.Fila();
            respaldo.Controls.Add(Ui.Accion("Guardar respaldo", "\uE74E", () => Ejecutar(() =>
            {
                using (var d = new SaveFileDialog { Filter = "Respaldo de Almacén|*.json",
                    FileName = "Almacen-" + DateTime.Today.ToString("yyyyMMdd") + ".json" })
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        almacen.Respaldar(d.FileName);
                        MessageBox.Show(this, "Respaldo guardado.");
                    }
            })));
            respaldo.Controls.Add(Ui.Accion("Restaurar respaldo", "\uE777", () => Ejecutar(RestaurarRespaldo)));
            Agregar(TarjetaAjustes("Respaldo de datos", almacen.UltimoRespaldo + " · Copia automática diaria al abrir o guardar.", respaldo));
        }

        Panel IdentidadEmpresa()
        {
            var tarjeta = Ui.Tarjeta();
            tarjeta.Height = 318;
            tarjeta.Margin = new Padding(0, 0, 0, 15);
            tarjeta.Padding = new Padding(24, 17, 24, 14);
            var disposicion = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 2,
                BackColor = Ui.Panel, Margin = new Padding(0) };
            disposicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            disposicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            disposicion.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            disposicion.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tarjeta.Controls.Add(disposicion);
            var cabecera = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            cabecera.Paint += (o, e) => Ui.Superficie(e.Graphics, new Rectangle(0, 6, 5, 24), Ui.Oro, Ui.Oro, 3);
            var titulo = Ui.Texto("Datos de la empresa", 14, true);
            titulo.Location = new Point(15, 3);
            cabecera.Controls.Add(titulo);
            disposicion.Controls.Add(cabecera, 0, 0);
            disposicion.SetColumnSpan(cabecera, 2);

            var marca = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1,
                Margin = new Padding(24, 0, 0, 0) };
            marca.RowStyles.Add(new RowStyle(SizeType.Absolute, 29));
            marca.RowStyles.Add(new RowStyle(SizeType.Absolute, 149));
            marca.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            var etiquetaLogo = Ui.Texto("Logo de la empresa", 11, true);
            marca.Controls.Add(etiquetaLogo);
            var marcoLogo = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 11),
                Padding = new Padding(22, 12, 22, 12), BackColor = Ui.Panel };
            marcoLogo.Resize += delegate { marcoLogo.Invalidate(); };
            marcoLogo.Paint += (o, e) => Ui.Superficie(e.Graphics,
                new Rectangle(0, 0, marcoLogo.Width - 1, marcoLogo.Height - 1), Ui.Panel, Ui.Borde, 13);
            var vistaLogo = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom,
                Image = Ui.Imagen(datos.Logo) ?? Ui.Marca(), AccessibleName = "Vista previa del logo" };
            vistaLogo.Disposed += delegate { if (vistaLogo.Image != null) vistaLogo.Image.Dispose(); };
            marcoLogo.Controls.Add(vistaLogo);
            marca.Controls.Add(marcoLogo, 0, 1);
            var logos = Ui.Fila();
            logos.Controls.Add(Ui.Accion("Elegir logo", "\uEB9F", () => CambiarImagen(false), true));
            logos.Controls.Add(Ui.Peligro("Restaurar logo", () => GuardarImagen(false, null)));
            marca.Controls.Add(logos);
            disposicion.Controls.Add(marca, 1, 1);

            var formulario = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5,
                Margin = new Padding(0) };
            formulario.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int alto in new[] { 27, 54, 34, 49, 49 })
                formulario.RowStyles.Add(new RowStyle(SizeType.Absolute, alto));
            var etiqueta = Ui.Texto("Nombre de la empresa *", 11, true);
            formulario.Controls.Add(etiqueta, 0, 0);

            // El contorno se dibuja fuera del editor nativo para conservar la selección y el teclado.
            var caja = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 1, 0, 3),
                BackColor = Ui.Panel, Padding = new Padding(14, 13, 14, 0) };
            var nombre = Ui.Entrada("Nombre de la empresa");
            nombre.BorderStyle = BorderStyle.None;
            nombre.BackColor = Ui.Panel;
            nombre.Font = new Font("Segoe UI", 12);
            nombre.Dock = DockStyle.Top;
            nombre.MaxLength = 60;
            nombre.Text = datos.Empresa;
            nombre.Enter += delegate { caja.Invalidate(); };
            nombre.Leave += delegate { caja.Invalidate(); };
            caja.Click += delegate { nombre.Focus(); };
            caja.Resize += delegate { caja.Invalidate(); };
            caja.Paint += (o, e) =>
            {
                var rect = new Rectangle(2, 2, caja.Width - 5, caja.Height - 5);
                if (nombre.Focused)
                    Ui.Superficie(e.Graphics, new Rectangle(0, 0, caja.Width - 1, caja.Height - 1),
                        Ui.BordeOro, Ui.BordeOro, 14);
                Ui.Superficie(e.Graphics, rect, Ui.Panel, nombre.Focused ? Ui.Oro : Ui.Borde, 12);
            };
            caja.Controls.Add(nombre);
            formulario.Controls.Add(caja, 0, 1);

            var etiquetaVista = Ui.Texto("Así se mostrará", 11, true);
            etiquetaVista.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            etiquetaVista.Margin = new Padding(0, 0, 0, 6);
            formulario.Controls.Add(etiquetaVista, 0, 2);
            var vista = new Panel { Name = "VistaNombreEmpresa", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 4),
                AccessibleName = "Vista previa del nombre" };
            vista.Font = new Font("Segoe UI Semibold", 12);
            vista.Resize += delegate { vista.Invalidate(); };
            vista.Paint += (o, e) =>
            {
                if (vista.Width < 2 || vista.Height < 2) return;
                var rect = new Rectangle(0, 0, vista.Width - 1, vista.Height - 1);
                Ui.Superficie(e.Graphics, rect, Ui.SeleccionOro, Ui.BordeOro, 12);
                TextRenderer.DrawText(e.Graphics, vista.Text, vista.Font, new Rectangle(13, 0, vista.Width - 26, vista.Height),
                    Ui.Oro, TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            Action actualizar = () =>
            {
                vista.Text = nombre.Text.Trim().Length == 0 ? "—" : nombre.Text.Trim();
                vista.Invalidate();
            };
            nombre.TextChanged += delegate { actualizar(); };
            actualizar();
            formulario.Controls.Add(vista, 0, 3);

            Action guardar = () => Ejecutar(() =>
            {
                string valor = nombre.Text.Trim();
                if (valor.Length == 0) throw new InvalidOperationException("Escribe el nombre de la empresa.");
                Guardar(() => datos.NombreEmpresa = valor, "Guardar el nombre de la empresa.");
                ActualizarIdentidad();
                Configuracion();
            });
            nombre.KeyDown += (o, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                guardar();
            };
            var boton = Ui.Accion("Guardar nombre", "\uE74E", guardar, true);
            boton.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            boton.Margin = new Padding(0, 0, 0, 1);
            formulario.Controls.Add(boton, 0, 4);
            disposicion.Controls.Add(formulario, 0, 1);
            return tarjeta;
        }

        static Panel TarjetaAjustes(string titulo, string descripcion, params Control[] filas)
        {
            var tarjeta = Ui.Tarjeta();
            tarjeta.Height = filas.Length > 1 ? 203 : 171;
            tarjeta.Margin = new Padding(0, 0, 0, 15);
            var cuerpo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                WrapContents = false, BackColor = Ui.Panel };
            cuerpo.Controls.Add(Ui.Texto(titulo, 14, true));
            var nota = Ui.Texto(descripcion, 10);
            nota.ForeColor = Ui.Suave;
            cuerpo.Controls.Add(nota);
            foreach (var fila in filas)
            {
                fila.Dock = DockStyle.None;
                fila.Margin = new Padding(0);
                cuerpo.Controls.Add(fila);
            }
            tarjeta.Controls.Add(cuerpo);
            return tarjeta;
        }

        void CambiarImagen(bool perfil)
        {
            Ejecutar(() =>
            {
                string imagen = Ui.ElegirImagen();
                if (imagen != null) GuardarImagen(perfil, imagen);
            });
        }

        void GuardarImagen(bool perfil, string imagen)
        {
            Ejecutar(() =>
            {
                Guardar(() =>
                {
                    if (perfil) datos.FotoPerfil = imagen;
                    else datos.Logo = imagen;
                });
                ActualizarIdentidad();
                Configuracion();
            });
        }

    }
}
