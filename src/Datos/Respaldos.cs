using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace MvpAlmacen
{
    public sealed partial class AlmacenLocal
    {
        public string CarpetaRespaldos { get { return Path.Combine(Carpeta, "Respaldos"); } }
        string CopiaDiaria { get { return Path.Combine(CarpetaRespaldos, "Diario-" + DateTime.Today.ToString("yyyy-MM-dd") + ".json"); } }
        public string UltimoRespaldo
        {
            get
            {
                var carpeta = new DirectoryInfo(CarpetaRespaldos);
                var copia = carpeta.Exists ? carpeta.GetFiles("*.json").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault() : null;
                return copia == null ? "Aún no hay copias automáticas." : "Última copia local: " + copia.LastWriteTime.ToString("dd/MM/yyyy HH:mm");
            }
        }

        void CopiarCompleto(string origen, string destino)
        {
            string temporal = destino + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(origen, temporal);
                File.SetLastWriteTimeUtc(temporal,DateTime.UtcNow);
                File.Move(temporal, destino);
            }
            finally { if (File.Exists(temporal)) File.Delete(temporal); }
        }

        public void CopiaDelDia()
        {
            Directory.CreateDirectory(CarpetaRespaldos);
            if (!File.Exists(CopiaDiaria)) CopiarCompleto(archivo, CopiaDiaria);
        }

        public Datos LeerCopia(string origen)
        {
            using (var flujo = File.OpenRead(origen))
            {
                var copia = (Datos)Formato.ReadObject(flujo);
                if (copia == null || copia.Productos == null || copia.Movimientos == null ||
                    copia.Sal == null || copia.Clave == null || Convert.FromBase64String(copia.Sal).Length < 8 ||
                    Convert.FromBase64String(copia.Clave).Length != 32 || copia.SiguienteProducto < 1 ||
                    copia.SiguienteEntrada < 1 || copia.SiguienteSalida < 1)
                    throw new InvalidDataException("El archivo no contiene un respaldo válido de Almacén MVP.");
                var codigos = new HashSet<string>(StringComparer.Ordinal);
                if (copia.Productos.Any(p => p == null || string.IsNullOrWhiteSpace(p.Codigo) ||
                    string.IsNullOrWhiteSpace(p.Nombre) || !codigos.Add(p.Codigo) || p.Inicial < 0 || p.Costo < 0 || p.Precio < 0))
                    throw new InvalidDataException("El catálogo del respaldo contiene productos inválidos.");
                if (copia.Movimientos.Any(m => m == null || m.Lineas == null || m.Lineas.Count == 0 ||
                    m.Lineas.Any(l => l == null || !codigos.Contains(l.Codigo) || l.Cantidad <= 0 || l.Costo < 0)))
                    throw new InvalidDataException("El historial del respaldo contiene líneas inválidas.");
                var actas = copia.Actas().ToList();
                if (actas.Any(a => a == null || a.Lineas == null || a.Lineas.Count == 0 || a.MovimientosPrevios < 0 ||
                        a.MovimientosPrevios > copia.Movimientos.Count || string.IsNullOrWhiteSpace(a.Id)) ||
                    actas.Select(a => a.Id).Distinct().Count() != actas.Count)
                    throw new InvalidDataException("El respaldo contiene actas de conteo inválidas.");
                foreach (var filas in actas.Select(a => a.Lineas).Concat(new[] { copia.Borrador }).Where(f => f != null))
                    if (filas.Any(l => l == null || !codigos.Contains(l.Codigo) || l.Fisico < 0) ||
                        filas.Select(l => l.Codigo).Distinct().Count() != filas.Count)
                        throw new InvalidDataException("El respaldo contiene mediciones inválidas.");
                return copia;
            }
        }

        public void ConservarAntesDeRestaurar()
        {
            Directory.CreateDirectory(CarpetaRespaldos);
            CopiarCompleto(archivo,Path.Combine(CarpetaRespaldos,"Antes-de-restaurar-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N") + ".json"));
        }
    }

    partial class Ventana
    {
        void RestaurarRespaldo()
        {
            using (var elegir = new OpenFileDialog { Filter = "Respaldo de Almacén|*.json",
                InitialDirectory = almacen.CarpetaRespaldos, Title = "Seleccionar respaldo para revisar" })
            {
                if (elegir.ShowDialog(this) != DialogResult.OK) return;
                var copia = almacen.LeerCopia(elegir.FileName);
                string detalle = "Restaurar " + copia.Empresa + " desde " + Path.GetFileName(elegir.FileName) +
                    "\nFecha del archivo: " + File.GetLastWriteTime(elegir.FileName).ToString("dd/MM/yyyy HH:mm") +
                    "\nProductos: " + copia.Productos.Count + " · Movimientos: " + copia.Movimientos.Count +
                    "\nSe reemplazarán los datos, la configuración y la contraseña por los de esta copia. Se conservará una copia del estado actual.";
                Guardar(() => { almacen.ConservarAntesDeRestaurar(); datos = copia; }, detalle);
                MessageBox.Show(this,"Respaldo restaurado. Abre la aplicación con la contraseña del respaldo.");
                Close();
            }
        }
    }
}

