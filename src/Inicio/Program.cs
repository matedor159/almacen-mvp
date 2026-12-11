using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

/*!
  ███╗   ███╗██╗   ██╗██████╗     ██╗      █████╗ ██████╗ ███████╗
  ████╗ ████║██║   ██║██╔══██╗    ██║     ██╔══██╗██╔══██╗██╔════╝
  ██╔████╔██║██║   ██║██████╔╝    ██║     ███████║██████╔╝███████╗
  ██║╚██╔╝██║╚██╗ ██╔╝██╔═══╝     ██║     ██╔══██║██╔══██╗╚════██║
  ██║ ╚═╝ ██║ ╚████╔╝ ██║         ███████╗██║  ██║██████╔╝███████║
  ╚═╝     ╚═╝  ╚═══╝  ╚═╝         ╚══════╝╚═╝  ╚═╝╚═════╝ ╚══════╝

  Código diseñado y desarrollado por MVP LABS
  © 2026 MVP Labs · Uso local gratuito según LICENSE.md.
*/
namespace MvpAlmacen
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("es-PE");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MVPLabs", "Almacen", "Datos");
            Directory.CreateDirectory(carpeta);
            try
            {
                // Se bloquea el archivo mientras el programa está abierto para evitar escrituras simultáneas.
                using (var bloqueo = new FileStream(Path.Combine(carpeta, "sesion.lock"),
                    FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    var almacen = new AlmacenLocal(carpeta);
                    // Cancelar la primera apertura deja la carpeta lista para volver a intentarlo.
                    if (!File.Exists(Path.Combine(carpeta, "almacen.json")))
                    {
                        using (var alta = new PrimerAcceso(almacen))
                            if (alta.ShowDialog() != DialogResult.OK) return;
                    }
                    var datos = almacen.Abrir();
                    almacen.CopiaDelDia();
                    Ui.AplicarTema(datos.ModoOscuro);
                    using (var acceso = new Acceso(datos))
                        if (acceso.ShowDialog() != DialogResult.OK) return;
                    bool repetir;
                    do
                    {
                        Ui.AplicarTema(datos.ModoOscuro);
                        using (var ventana = new Ventana(almacen, datos))
                        {
                            Application.Run(ventana);
                            repetir = ventana.TemaCambiado;
                            datos = ventana.EstadoActual;
                        }
                    } while (repetir);
                }
            }
            catch (Exception error)
            {
                MessageBox.Show("No se pudo abrir el almacén. Comprueba si ya está abierto.\n\n" +
                    error.Message, "Almacén MVP", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
