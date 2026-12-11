using System;
using System.Collections.Generic;
using System.Linq;

namespace MvpAlmacen
{
    public sealed class Medicion
    {
        public string Codigo;
        public decimal Base, Fisico;
    }

    public sealed class ActaConteo
    {
        public string Id, Responsable, Motivo;
        public DateTime Fecha;
        // Posición en el diario original. Una entrada con fecha anterior registrada mañana
        // debe figurar después del ajuste para reconstruir el saldo que vio el encargado.
        public int MovimientosPrevios;
        public List<Medicion> Lineas;
    }

    public sealed partial class Datos
    {
        public List<ActaConteo> Conteos;
        public List<Medicion> Borrador;
        public string MotivoBorrador, ResponsableBorrador;

        public IEnumerable<ActaConteo> Actas()
        {
            return Conteos ?? Enumerable.Empty<ActaConteo>();
        }

        decimal AjusteAcumulado(string codigo)
        {
            return Actas().SelectMany(a => a.Lineas).Where(l => l.Codigo == codigo)
                .Sum(l => l.Fisico - l.Base);
        }

        public void AplicarConteo(List<Medicion> filas, string responsable, string motivo)
        {
            if (filas == null || filas.Count == 0 || string.IsNullOrWhiteSpace(responsable))
                throw new InvalidOperationException("Indica el responsable y al menos una cantidad contada.");
            if (filas.Any(l => l.Fisico < 0) || filas.Select(l => l.Codigo).Distinct().Count() != filas.Count)
                throw new InvalidOperationException("Revisa las cantidades y los códigos del conteo.");
            foreach (var linea in filas)
            {
                var p = Productos.Single(pieza => pieza.Codigo == linea.Codigo);
                if (Stock(p) != linea.Base)
                    throw new InvalidOperationException("Cambió el stock de " + p.Nombre + ". Actualiza su base y vuelve a contarlo.");
            }
            if (filas.Any(l => l.Fisico != l.Base) && string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("Escribe el motivo de las diferencias.");
            if (Conteos == null) Conteos = new List<ActaConteo>();
            Conteos.Add(new ActaConteo { Id = "AJU-" + (Conteos.Count + 1).ToString("D6"),
                Fecha = DateTime.Now, Responsable = responsable.Trim(), Motivo = (motivo ?? "").Trim(),
                MovimientosPrevios = Movimientos.Count, Lineas = filas });
            Borrador = null;
            ResponsableBorrador = MotivoBorrador = null;
        }
    }
}
