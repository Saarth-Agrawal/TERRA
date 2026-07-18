using UnityEngine;

namespace TERRA.Terrain
{
    [CreateAssetMenu(menuName = "T.E.R.R.A./Terrain Dataset Manifest")]
    public sealed class TerrainDatasetManifest : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string datasetId;
        [SerializeField] private string sourceUrl;
        [SerializeField] private string citation;

        [Header("Geospatial metadata")]
        [SerializeField] private double originLatitudeDegrees;
        [SerializeField] private double originLongitudeDegrees;
        [SerializeField] private double metresPerPixel = 1.0;
        [SerializeField] private string projection;
        [SerializeField] private string verticalDatum;

        public string DatasetId => datasetId;
        public string SourceUrl => sourceUrl;
        public string Citation => citation;
        public double OriginLatitudeDegrees => originLatitudeDegrees;
        public double OriginLongitudeDegrees => originLongitudeDegrees;
        public double MetresPerPixel => metresPerPixel;
        public string Projection => projection;
        public string VerticalDatum => verticalDatum;
    }
}

