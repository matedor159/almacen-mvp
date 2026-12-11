using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;

namespace MvpAlmacen
{
    public sealed class Producto
    {
        public string Codigo, Nombre, Unidad, Foto, Marca, Categoria, Subcategoria, Descripcion;
        public decimal Inicial, Minimo, Costo, Precio;
    }

    public sealed class Linea
    {
        public string Codigo, Nombre, Unidad;
        public decimal Cantidad, Costo;
    }

    public sealed class Movimiento
    {
        public string Id, Documento, Responsable, Beneficiario, Area, Observacion;
        public DateTime Fecha;
        public bool Entrada;
        public List<Linea> Lineas = new List<Linea>();
        public decimal Total { get { return Lineas.Sum(l => l.Cantidad * l.Costo); } }
    }

    public sealed partial class Datos
    {
        public string Sal, Clave, Logo, NombreEmpresa, FotoPerfil, NombrePerfil;
        public bool ModoOscuro;
        public string Empresa { get { return string.IsNullOrWhiteSpace(NombreEmpresa) ? "Almacén MVP" : NombreEmpresa; } }
        public int SiguienteProducto = 1, SiguienteEntrada = 1, SiguienteSalida = 1;
        public List<Producto> Productos = new List<Producto>();
        public List<Movimiento> Movimientos = new List<Movimiento>();

        public decimal Cantidad(Producto p, bool entrada)
        {
            return Movimientos.Where(m => m.Entrada == entrada).SelectMany(m => m.Lineas)
                .Where(l => l.Codigo == p.Codigo).Sum(l => l.Cantidad);
        }

        public decimal Stock(Producto p) { return p.Inicial + Cantidad(p, true) - Cantidad(p, false) + AjusteAcumulado(p.Codigo); }

        public string Estado(Producto p)
        {
            decimal stock = Stock(p);
            if (stock <= 0) return "Sin stock";
            if (stock <= p.Minimo) return "Reponer";
            return "Normal";
        }

        public void CambiarClave(string clave)
        {
            byte[] sal = new byte[24];
            using (var generador = RandomNumberGenerator.Create()) generador.GetBytes(sal);
            Sal = Convert.ToBase64String(sal);
            Clave = Derivar(clave);
        }

        string Derivar(string clave)
        {
            using (var derivador = new Rfc2898DeriveBytes(clave, Convert.FromBase64String(Sal),
                210000, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(derivador.GetBytes(32));
        }

        public bool Verificar(string clave)
        {
            string calculada = Derivar(clave);
            int diferencia = 0;
            for (int i = 0; i < calculada.Length; i++) diferencia |= calculada[i] ^ Clave[i];
            return diferencia == 0;
        }

        public void Registrar(Movimiento movimiento)
        {
            if (movimiento.Lineas.Count == 0 || movimiento.Lineas.Any(l => l.Cantidad <= 0 || l.Costo < 0))
                throw new InvalidOperationException("Agrega productos con cantidades mayores que cero.");
            foreach (var grupo in movimiento.Lineas.GroupBy(l => l.Codigo))
            {
                var producto = Productos.Single(p => p.Codigo == grupo.Key);
                if (!movimiento.Entrada && grupo.Sum(l => l.Cantidad) > Stock(producto))
                    throw new InvalidOperationException("Stock insuficiente para " + producto.Nombre + ".");
            }

            // El correlativo y sus líneas se guardan juntos. Una salida completa consume un solo vale.
            movimiento.Id = Siguiente(movimiento.Entrada);
            if (movimiento.Entrada)
            {
                SiguienteEntrada++;
                foreach (var linea in movimiento.Lineas)
                    Productos.Single(p => p.Codigo == linea.Codigo).Costo = linea.Costo;
            }
            else SiguienteSalida++;
            Movimientos.Add(movimiento);
        }

        public string Siguiente(bool entrada)
        {
            return entrada ? "ENT-" + SiguienteEntrada.ToString("D6") : "SAL-" + SiguienteSalida.ToString("D6");
        }
    }

    public sealed partial class AlmacenLocal
    {
        public readonly string Carpeta;
        readonly string archivo;
        static readonly DataContractJsonSerializer Formato = new DataContractJsonSerializer(typeof(Datos));

        public AlmacenLocal(string carpeta)
        {
            Carpeta = carpeta;
            Directory.CreateDirectory(carpeta);
            archivo = Path.Combine(carpeta, "almacen.json");
        }

        public Datos Abrir()
        {
            if (File.Exists(archivo))
                using (var flujo = File.OpenRead(archivo)) return (Datos)Formato.ReadObject(flujo);
            throw new FileNotFoundException("No se encontró el inventario local.", archivo);
        }

        public void Guardar(Datos datos)
        {
            string temporal = archivo + ".tmp";
            try
            {
                using (var flujo = File.Create(temporal))
                {
                    Formato.WriteObject(flujo, datos);
                    flujo.Flush(true);
                }

                // El reemplazo conserva el último estado completo si se corta la escritura.
                if (File.Exists(archivo)) CopiaDelDia();
                if (File.Exists(archivo)) File.Replace(temporal, archivo, archivo + ".bak");
                else File.Move(temporal, archivo);
            }
            finally
            {
                if (File.Exists(temporal)) File.Delete(temporal);
            }
        }

        public string Respaldar(string destino)
        {
            File.Copy(archivo, destino, true);
            return destino;
        }
    }
}

