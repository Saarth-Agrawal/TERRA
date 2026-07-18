using System;

namespace TERRA.Core
{
    [Serializable]
    public readonly struct MarsCoordinate
    {
        public MarsCoordinate(double latitudeDegrees, double longitudeDegrees, double elevationMetres)
        {
            if (latitudeDegrees is < -90.0 or > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitudeDegrees));
            }

            LatitudeDegrees = latitudeDegrees;
            LongitudeDegrees = NormalizeLongitude(longitudeDegrees);
            ElevationMetres = elevationMetres;
        }

        public double LatitudeDegrees { get; }
        public double LongitudeDegrees { get; }
        public double ElevationMetres { get; }

        private static double NormalizeLongitude(double longitudeDegrees)
        {
            double normalized = longitudeDegrees % 360.0;
            if (normalized > 180.0)
            {
                normalized -= 360.0;
            }
            else if (normalized < -180.0)
            {
                normalized += 360.0;
            }

            return normalized;
        }
    }
}

