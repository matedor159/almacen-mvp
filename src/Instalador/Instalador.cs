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
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
using MvpAlmacen;

namespace MvpInstalador
{
    static class Inicio
    {
        const string Subclave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MVPLabs.Almacen";
        const string App = "AlmacenMVP.exe";
        const string Marca = "AlmacenMVP.instalado";
        const string Desinstalador = "Desinstalar Almacen MVP.exe";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if ((args.Length == 1 && args[0] == "--desinstalar") ||
                string.Equals(Path.GetFileName(Application.ExecutablePath), Desinstalador, StringComparison.OrdinalIgnoreCase))
            {
                Desinstalar();
                return;
            }

            Application.Run(new Asistente());
        }

        static string ProgramaMenu(bool quitar = false)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), quitar ? "Desinstalar Almacén MVP.lnk" : "Almacén MVP.lnk");
        }

        static void AccesoDirecto(string destino, bool quitar = false)
        {
            Type tipo = Type.GetTypeFromProgID("WScript.Shell", true);
            dynamic shell = Activator.CreateInstance(tipo);
            dynamic acceso = shell.CreateShortcut(ProgramaMenu(quitar));
            acceso.TargetPath = destino;
            if (quitar) acceso.Arguments = "--desinstalar";
            acceso.WorkingDirectory = Path.GetDirectoryName(destino);
            acceso.Description = "Almacén MVP · MVP Labs";
            acceso.Save();
        }

        static string InstalacionActual()
        {
            using (var registro = Registry.CurrentUser.OpenSubKey(Subclave))
                return registro == null ? null : registro.GetValue("InstallLocation") as string;
        }

        static void Instalar(string ruta)
        {
            var otro = InstalacionActual();
            if (otro != null && !string.Equals(otro, ruta, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ya existe una instalación registrada en " + otro +
                    ". Selecciona esa carpeta para actualizarla o desinstálala desde Configuración de Windows.");
            CopiarArchivos(ruta, Application.ExecutablePath);
            string ejecutable = Path.Combine(ruta, App);
            string quitar = Path.Combine(ruta, Desinstalador);
            AccesoDirecto(ejecutable);
            AccesoDirecto(quitar, true);
            using (var registro = Registry.CurrentUser.CreateSubKey(Subclave))
            {
                registro.SetValue("DisplayName", "Almacén MVP");
                registro.SetValue("Publisher", MvpAlmacen.Editor.Nombre);
                registro.SetValue("DisplayVersion", "1.2.0");
                registro.SetValue("InstallLocation", ruta);
                registro.SetValue("DisplayIcon", ejecutable);
                registro.SetValue("UninstallString", "\"" + quitar + "\" --desinstalar");
                registro.SetValue("NoModify", 1);
                registro.SetValue("NoRepair", 1);
            }
        }

        static void CopiarArchivos(string ruta, string instalador)
        {
            Directory.CreateDirectory(ruta);
            string ejecutable = Path.Combine(ruta, App);
            string quitar = Path.Combine(ruta, Desinstalador);
            string marca = Path.Combine(ruta, Marca);
            if (!File.Exists(marca) && (File.Exists(ejecutable) || File.Exists(quitar)))
                throw new IOException("La carpeta ya contiene archivos con esos nombres. Elige otra ubicación.");
            if (string.Equals(quitar, instalador, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ejecuta el instalador original para actualizar.");
            string temporal = Path.Combine(ruta, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var origen = typeof(Inicio).Assembly.GetManifestResourceStream("app.exe"))
                using (var destino = new FileStream(temporal, FileMode.CreateNew)) origen.CopyTo(destino);
                File.WriteAllText(marca, "MVP Labs · Almacén MVP");
                File.Copy(instalador, quitar, true);
                if (File.Exists(ejecutable)) File.Replace(temporal, ejecutable, null);
                else File.Move(temporal, ejecutable);
            }
            finally { if (File.Exists(temporal)) File.Delete(temporal); }
        }

        static void Desinstalar()
        {
            Application.Run(new AsistenteRetiro());
        }

        static string CarpetaDatos()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MVPLabs", "Almacen", "Datos");
        }

        static bool Identificada(string ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta) || !Path.IsPathRooted(ruta)) return false;
            var marca = Path.Combine(ruta, Marca);
            return File.Exists(marca) && File.ReadAllText(marca) == "MVP Labs · Almacén MVP";
        }

        static string BuscarInstalacion()
        {
            var normal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Almacen MVP");
            string registrada = null;
            // Si Windows restringe la consulta del registro, aún se pueden revisar las carpetas.
            try { registrada = InstalacionActual(); }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
            foreach (var ruta in new[] { registrada, Application.StartupPath, normal })
                try { if (Identificada(ruta)) return Path.GetFullPath(ruta); }
                catch (System.Security.SecurityException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                catch (IOException) { continue; }
            return null;
        }

        static void QuitarCarpetaVacia(string ruta)
        {
            if (Directory.Exists(ruta) && Directory.GetFileSystemEntries(ruta).Length == 0)
                Directory.Delete(ruta);
        }

        static void VerificarRuta(string ruta)
        {
            for (var dir = new DirectoryInfo(Path.GetFullPath(ruta)); dir != null; dir = dir.Parent)
                if (dir.Exists && (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("La ruta contiene un enlace de directorio. Revisa la ubicación: " + dir.FullName);
        }

        static void Quitar(string ruta, bool borrarDatos)
        {
            if (!Identificada(ruta)) throw new IOException("La carpeta ya no contiene la marca de instalación.");
            VerificarRuta(ruta);
            string datos = CarpetaDatos();
            if (Directory.Exists(datos))
            {
                VerificarRuta(datos);
                // La app mantiene este archivo abierto con acceso exclusivo durante toda la sesión.
                using (File.Open(Path.Combine(datos, "sesion.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)) { }
            }
            File.Delete(Path.Combine(ruta, App));
            if (borrarDatos && Directory.Exists(datos))
            {
                string copias = Path.Combine(datos, "Respaldos");
                VerificarRuta(copias);
                if (Directory.Exists(copias))
                {
                    foreach (var patron in new[] { "Diario-*.json", "Antes-de-restaurar-*.json" })
                        foreach (var copia in Directory.GetFiles(copias, patron)) File.Delete(copia);
                    QuitarCarpetaVacia(copias);
                }
                foreach (var archivo in new[] { "almacen.json", "almacen.json.bak", "almacen.json.tmp", "sesion.lock" })
                    File.Delete(Path.Combine(datos, archivo));
                QuitarCarpetaVacia(datos);
            }
            File.Delete(ProgramaMenu());
            File.Delete(ProgramaMenu(true));
            string quitar = Path.Combine(ruta, Desinstalador);
            if (string.Equals(Path.GetFullPath(quitar), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
            {
                // Windows mantiene el EXE en uso. El asistente libera el archivo al cerrarse.
                var ayuda = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
                {
                    Arguments = "-NoProfile -NonInteractive -Command \"Wait-Process -Id ([int]$env:MVP_RETIRO_PID) -ErrorAction SilentlyContinue; " +
                        "$ErrorActionPreference='Stop'; $dir=$env:MVP_RETIRO_RUTA; " +
                        "if ((Get-Content -LiteralPath (Join-Path $dir 'AlmacenMVP.instalado') -Raw -Encoding UTF8) -eq 'MVP Labs · Almacén MVP') {" +
                        "Remove-Item -LiteralPath (Join-Path $dir 'Desinstalar Almacen MVP.exe'); Remove-Item -LiteralPath (Join-Path $dir 'AlmacenMVP.instalado'); " +
                        "if (@(Get-ChildItem -LiteralPath $dir -Force).Count -eq 0) {[IO.Directory]::Delete($dir)} }\"",
                    UseShellExecute = false, CreateNoWindow = true
                };
                ayuda.EnvironmentVariables["MVP_RETIRO_PID"] = Process.GetCurrentProcess().Id.ToString();
                ayuda.EnvironmentVariables["MVP_RETIRO_RUTA"] = ruta;
                using (Process trabajador = Process.Start(ayuda)) { }
            }
            else
            {
                File.Delete(quitar);
                File.Delete(Path.Combine(ruta, Marca));
                QuitarCarpetaVacia(ruta);
            }
            Registry.CurrentUser.DeleteSubKeyTree(Subclave, false);
        }

        sealed class AsistenteRetiro : Form
        {
            readonly TableLayoutPanel cuerpo = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(25, 15, 25, 15) };
            string ruta;
            public AsistenteRetiro()
            {
                Ui.Tema(this, "Desinstalación de Almacén MVP");
                ClientSize = new Size(650, 400);
                AutoScroll = true;
                Controls.Add(cuerpo);
                try { ruta = BuscarInstalacion(); }
                catch (Exception e) { MessageBox.Show(this, e.Message); }
                Mostrar(false);
            }

            void Mostrar(bool terminado)
            {
                while (cuerpo.Controls.Count > 0) cuerpo.Controls[0].Dispose();
                var logo = new PictureBox { Image = Ui.Marca(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(170, 42) };
                logo.Disposed += delegate { logo.Image.Dispose(); };
                cuerpo.Controls.Add(logo);
                cuerpo.Controls.Add(Ui.Texto(terminado ? "Desinstalación completada" : "Desinstalar Almacén MVP", 23, true));
                if (terminado)
                {
                    cuerpo.Controls.Add(Ui.Texto("Pulsa Finalizar para cerrar el asistente y liberar sus archivos."));
                    cuerpo.Controls.Add(Ui.Boton("Finalizar", Close));
                    return;
                }
                var ubicacion = Ui.Texto(ruta == null ? "Selecciona la carpeta donde instalaste la aplicación." : "Instalación encontrada en " + ruta);
                ubicacion.MaximumSize = new Size(590, 0);
                cuerpo.Controls.Add(ubicacion);
                cuerpo.Controls.Add(Ui.Boton("Examinar carpeta", () => {
                    using (var d = new FolderBrowserDialog())
                        if (d.ShowDialog(this) == DialogResult.OK)
                            try {
                                if (!Identificada(d.SelectedPath)) throw new IOException("Esta carpeta no contiene una instalación de Almacén MVP.");
                                ruta = d.SelectedPath; Mostrar(false);
                            } catch (Exception e) { MessageBox.Show(this,e.Message); }
                }));
                var todo = new CheckBox { AutoSize = true, Text = "Eliminar también inventario, perfil, contraseña y respaldos locales" };
                cuerpo.Controls.Add(todo);
                cuerpo.Controls.Add(Ui.Texto("Datos de este usuario: " + CarpetaDatos(), 9));
                var acciones = Ui.Fila();
                var quitar = Ui.Peligro("Desinstalar", () => {
                    string aviso = todo.Checked ? "¿Eliminar definitivamente el inventario, los respaldos locales y el programa?" : "¿Quitar el programa y conservar el inventario?";
                    if (!Ui.ConfirmarDosVeces(this, aviso)) return;
                    try { Quitar(ruta, todo.Checked); Mostrar(true); }
                    catch (Exception e) { MessageBox.Show(this,"No se completó la desinstalación. Cierra Almacén MVP y reintenta.\n\n" + e.Message); }
                });
                quitar.Enabled = ruta != null;
                acciones.Controls.Add(quitar);
                acciones.Controls.Add(Ui.Boton("Cancelar", Close));
                cuerpo.Controls.Add(acciones);
            }
        }

        sealed class Asistente : Form
        {
            readonly TableLayoutPanel cuerpo = new TableLayoutPanel { Dock = DockStyle.Top,
                AutoSize = true, ColumnCount = 1, Padding = new Padding(25, 15, 25, 15) };
            string ruta = BuscarInstalacion() ?? Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "Programs", "Almacen MVP");
            int paso;

            public Asistente()
            {
                Ui.Tema(this, "Instalación de Almacén MVP");
                ClientSize = new Size(640, 365);
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                Controls.Add(cuerpo);
                Mostrar();
            }

            void Mostrar()
            {
                SuspendLayout();
                while (cuerpo.Controls.Count > 0) cuerpo.Controls[0].Dispose();
                cuerpo.Controls.Add(new PictureBox { Image = Ui.Marca(), SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(170, 42), Margin = new Padding(0, 0, 0, 10) });
                var acciones = Ui.Fila();
                if (paso == 0)
                {
                    cuerpo.Controls.Add(Ui.Texto("Instalar Almacén MVP", 23, true));
                    AgregarTexto("1 de 3 · Bienvenida\nEste asistente instalará la aplicación y agregará un acceso al menú Inicio.\nUso local gratuito · Licencia MVP Labs 1.0\nProveedor: " + MvpAlmacen.Editor.Nombre);
                    acciones.Controls.Add(Ui.Boton("Siguiente", () => { paso++; Mostrar(); }, true));
                    acciones.Controls.Add(Ui.Boton("Cancelar", Close));
                }
                else if (paso == 1)
                {
                    cuerpo.Controls.Add(Ui.Texto("Carpeta de instalación", 23, true));
                    AgregarTexto("2 de 3 · Ubicación y permisos\nLa instalación es para tu usuario de Windows. Selecciona una carpeta donde tengas permiso de escritura.");
                    var entrada = new TextBox { Text = ruta, Dock = DockStyle.Fill, AccessibleName = "Ruta de instalación" };
                    cuerpo.Controls.Add(entrada);
                    acciones.Controls.Add(Ui.Boton("Examinar", () =>
                    {
                        using (var d = new FolderBrowserDialog { Description = "Selecciona la carpeta de instalación",
                            SelectedPath = Directory.Exists(entrada.Text) ? entrada.Text : "" })
                            if (d.ShowDialog(this) == DialogResult.OK) entrada.Text = d.SelectedPath;
                    }));
                    acciones.Controls.Add(Ui.Boton("Atrás", () => { paso--; Mostrar(); }));
                    acciones.Controls.Add(Ui.Boton("Siguiente", () =>
                    {
                        try
                        {
                            if (string.IsNullOrWhiteSpace(entrada.Text) || !Path.IsPathRooted(entrada.Text.Trim()))
                                throw new IOException("Escribe una ruta completa o selecciona una carpeta.");
                            ruta = new DirectoryInfo(Path.GetFullPath(entrada.Text.Trim())).FullName.TrimEnd(Path.DirectorySeparatorChar);
                            if (ruta.Length <= 3) throw new IOException("Selecciona una subcarpeta.");
                            paso++;
                            Mostrar();
                        }
                        catch (Exception e) { MessageBox.Show(this, e.Message); }
                    }, true));
                }
                else if (paso == 2)
                {
                    cuerpo.Controls.Add(Ui.Texto("Listo para instalar", 23, true));
                    AgregarTexto("3 de 3 · Confirmación\nCarpeta: " + ruta +
                        "\nAl pulsar Instalar autorizas la copia de archivos y la creación del acceso en el menú Inicio.");
                    acciones.Controls.Add(Ui.Boton("Atrás", () => { paso--; Mostrar(); }));
                    acciones.Controls.Add(Ui.Boton("Instalar", () =>
                    {
                        try { Instalar(ruta); paso++; Mostrar(); }
                        catch (Exception e)
                        {
                            MessageBox.Show(this, "Comprueba los permisos de la carpeta y que la aplicación esté cerrada.\n\n" +
                                e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }, true));
                }
                else
                {
                    cuerpo.Controls.Add(Ui.Texto("Instalación completada", 23, true));
                    AgregarTexto("Puedes abrir Almacén MVP desde el menú Inicio.\nUsuario: admin\nEn una instalación nueva crearás tu contraseña al abrir la app.");
                    acciones.Controls.Add(Ui.Boton("Abrir Almacén MVP", () =>
                    {
                        try
                        {
                            using (Process proceso = Process.Start(new ProcessStartInfo(Path.Combine(ruta, App)) { UseShellExecute = true })) { }
                        }
                        catch (System.ComponentModel.Win32Exception error)
                        {
                            // La instalación ya terminó; Windows puede denegar el inicio del ejecutable.
                            MessageBox.Show(this, "Almacén MVP está instalado, pero Windows no pudo abrirlo.\n\n" +
                                error.Message + "\n\nArchivo: " + Path.Combine(ruta, App) +
                                "\n\nPuedes cerrar el asistente con Finalizar.", "No se pudo abrir Almacén MVP",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        Close();
                    }, true));
                    acciones.Controls.Add(Ui.Boton("Finalizar", Close));
                }
                cuerpo.Controls.Add(acciones);
                AcceptButton = acciones.Controls.CastButton();
                ResumeLayout(true);
            }

            void AgregarTexto(string texto)
            {
                var etiqueta = Ui.Texto(texto, 11);
                etiqueta.MaximumSize = new Size(585, 0);
                cuerpo.Controls.Add(etiqueta);
            }
        }

        static Button CastButton(this Control.ControlCollection opciones)
        {
            foreach (Control control in opciones)
            {
                var boton = control as Button;
                if (boton != null && boton.BackColor == Ui.Confirmacion) return boton;
            }
            return null;
        }
    }
}

