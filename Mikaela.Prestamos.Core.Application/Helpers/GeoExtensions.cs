using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Application.Helpers
{
    public static class GeoExtensions
    {
        public static Point? ToPoint(this double? latitud, double? longitud)
        {
            if (!latitud.HasValue || !longitud.HasValue)
                return null;

            return new Point(longitud.Value, latitud.Value) { SRID = 4326 };
        }

        public static double? GetLatitud(this Point? point)
            => point?.Y;

        public static double? GetLongitud(this Point? point)
            => point?.X;
    }
}
