using NetTopologySuite.Geometries;

namespace Mikaela.Prestamos.Core.Application.Interfaces
{
    public interface IGeoService
    {
        double CalcularDistancia(double lat1, double lng1, double lat2, double lng2);
        double CalcularDistancia(Point punto1, Point punto2);
        List<(double Lat, double Lng)> BuscarEnRadio(double centroLat, double centroLng, double radioKm, List<(double Lat, double Lng)> puntos);
        Point? CrearPunto(double? latitud, double? longitud);
    }
}
