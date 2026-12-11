using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace MvpAlmacen
{
    // El calendario usa los mismos colores en ambos temas, incluido el menú desplegable.
    sealed class FechaCampo : UserControl
    {
        readonly Button boton;
        ToolStripDropDown menu;
        DateTime valor = DateTime.Today;
        public DateTime Value
        {
            get { return valor; }
            set { valor = value.Date; boton.Text = valor.ToString("dd/MM/yyyy"); }
        }

        public FechaCampo()
        {
            Size = new Size(148, 42);
            BackColor = Ui.Fondo;
            AccessibleName = "Fecha";
            boton = Ui.Accion(valor.ToString("dd/MM/yyyy"), "", Elegir);
            boton.AutoSize = false;
            boton.Dock = DockStyle.Fill;
            boton.MinimumSize = Size.Empty;
            boton.Margin = new Padding(0);
            Controls.Add(boton);
        }

        void Elegir()
        {
            if (menu != null) { menu.Close(); return; }
            var popup = new ToolStripDropDown { Padding = new Padding(0) };
            menu = popup;
            var calendario = new Panel { Size = new Size(294, 282), BackColor = Ui.Panel };
            {
                DateTime mes = new DateTime(valor.Year, valor.Month, 1);
                var cabecera = Ui.Texto("", 10, true);
                cabecera.Location = new Point(43, 14);
                var dias = new TableLayoutPanel { ColumnCount = 7, RowCount = 7, Bounds = new Rectangle(7, 46, 280, 196) };
                for (int i = 0; i < 7; i++)
                {
                    dias.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 / 7f));
                    dias.RowStyles.Add(new RowStyle(SizeType.Percent, 100 / 7f));
                }
                Action dibujar = () =>
                {
                    calendario.SuspendLayout();
                    while (dias.Controls.Count > 0) dias.Controls[0].Dispose();
                    cabecera.Text = mes.ToString("MMMM yyyy");
                    int inicio = (int)mes.DayOfWeek;
                    for (int i = 0; i < 7; i++)
                    {
                        var dia = Ui.Texto(CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames[i], 8);
                        dia.Dock = DockStyle.Fill;
                        dia.TextAlign = ContentAlignment.MiddleCenter;
                        dias.Controls.Add(dia, i, 0);
                    }
                    for (int i = 1; i <= DateTime.DaysInMonth(mes.Year, mes.Month); i++)
                    {
                        DateTime elegida = mes.AddDays(i - 1);
                        var b = (BotonMvp)Ui.Boton(i.ToString(), () => { Value = elegida; popup.Close(); });
                        b.AutoSize = false;
                        b.MinimumSize = Size.Empty;
                        b.MargenTexto = 1;
                        b.Dock = DockStyle.Fill;
                        b.Margin = new Padding(1);
                        b.Seleccionado = elegida == valor;
                        int posicion = inicio + i - 1;
                        dias.Controls.Add(b, posicion % 7, 1 + posicion / 7);
                    }
                    calendario.ResumeLayout(true);
                };
                var anterior = Ui.Boton("‹", () => { if (mes.Year > 1 || mes.Month > 1) { mes = mes.AddMonths(-1); dibujar(); } });
                var siguiente = Ui.Boton("›", () => { if (mes.Year < 9999 || mes.Month < 12) { mes = mes.AddMonths(1); dibujar(); } });
                var hoy = Ui.Boton("Hoy", () => { Value = DateTime.Today; popup.Close(); });
                foreach (var b in new[] { anterior, siguiente, hoy }) { b.AutoSize = false; b.MinimumSize = Size.Empty; ((BotonMvp)b).MargenTexto = 2; }
                anterior.Bounds = new Rectangle(8, 7, 29, 29);
                siguiente.Bounds = new Rectangle(255, 7, 29, 29);
                hoy.Bounds = new Rectangle(215, 248, 69, 28);
                calendario.Controls.AddRange(new Control[] { cabecera, anterior, siguiente, dias, hoy });
                dibujar();
                var host = new ToolStripControlHost(calendario) { Margin = new Padding(0), Padding = new Padding(0), AutoSize = false, Size = calendario.Size };
                popup.Items.Add(host);
                popup.Closed += delegate
                {
                    menu = null;
                    // WinForms todavía usa la ventana desplegable al emitir Closed.
                    BeginInvoke(new Action(popup.Dispose));
                };
                popup.Show(this, new Point(0, Height));
            }
        }
    }
}

