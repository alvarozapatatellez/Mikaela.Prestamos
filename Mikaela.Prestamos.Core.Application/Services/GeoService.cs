using Mikaela.Prestamos.Core.Application.Interfaces;
using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Application.Services
{
    public class GeoService : IGeoService
    {
        private const double RadioTierraKm = 6371.0;

        public double CalcularDistancia(double lat1, double lng1, double lat2, double lng2)
        {
            var dLat = ToRad(lat2 - lat1);
            var dLng = ToRad(lng2 - lng1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                    Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            return RadioTierraKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        public double CalcularDistancia(Point punto1, Point punto2)
        {
            return CalcularDistancia(punto1.Y, punto1.X, punto2.Y, punto2.X);
        }

        public List<(double Lat, double Lng)> BuscarEnRadio(double centroLat, double centroLng, double radioKm, List<(double Lat, double Lng)> puntos)
        {
            return puntos.Where(p => CalcularDistancia(centroLat, centroLng, p.Lat, p.Lng) <= radioKm).ToList();
        }

        public Point? CrearPunto(double? latitud, double? longitud)
        {
            if (!latitud.HasValue || !longitud.HasValue)
                return null;

            return new Point(longitud.Value, latitud.Value) { SRID = 4326 };
        }

        private static double ToRad(double grados) => grados * Math.PI / 180.0;
    }
}
