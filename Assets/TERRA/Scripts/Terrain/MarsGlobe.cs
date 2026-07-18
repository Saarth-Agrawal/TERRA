using System;
using System.IO;
using TERRA.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TERRA.Terrain
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MarsGlobe : MonoBehaviour
    {
        private const string GeneratedRootName = "Generated MOLA Globe";

        [Header("NASA/USGS global data")]
        [SerializeField] private string heightFile =
            "TERRA/Mars/Global/mars_mola_topography_4ppd_int16_msb.bin";
        [SerializeField] private string surfaceImageFile =
            "TERRA/Mars/Global/mars_viking_global_4096x2048.jpg";
        [SerializeField, Min(2)] private int sourceColumns = 1440;
        [SerializeField, Min(2)] private int sourceRows = 720;

        [Header("Presentation mesh")]
        [SerializeField, Range(180, 1440)] private int longitudeSegments = 720;
        [SerializeField, Range(90, 720)] private int latitudeSegments = 360;
        [SerializeField, Min(1.0f)] private float presentationRadius = 100.0f;
        [SerializeField, Min(0.0f)] private float elevationExaggeration = 5.0f;
        [SerializeField] private bool buildOnStart = true;

        [Header("Appearance")]
        [SerializeField] private Material materialOverride;
        [SerializeField] private Color surfaceTint = Color.white;

        private Mesh generatedMesh;
        private Material generatedMaterial;
        private Texture2D generatedTexture;

        public float PresentationRadius => presentationRadius;
        public float ElevationExaggeration => elevationExaggeration;
        public int VertexCount => generatedMesh == null ? 0 : generatedMesh.vertexCount;
        public int TriangleCount => generatedMesh == null ? 0 : (int)generatedMesh.GetIndexCount(0) / 3;

        private void OnEnable()
        {
            if (!Application.isPlaying && buildOnStart && gameObject.scene.IsValid() &&
                transform.Find(GeneratedRootName) == null)
            {
                BuildGlobe();
            }
        }

        private void Start()
        {
            if (buildOnStart && transform.Find(GeneratedRootName) == null)
            {
                BuildGlobe();
            }
        }

        [ContextMenu("Build Global MOLA Globe")]
        public void BuildGlobe()
        {
            ClearGlobe();

            Int16HeightField heights = Int16HeightField.LoadBigEndian(
                ResolveStreamingAsset(heightFile), sourceColumns, sourceRows);
            Material surfaceMaterial = materialOverride != null
                ? materialOverride
                : CreateRuntimeMaterial(ResolveStreamingAsset(surfaceImageFile));

            int verticesPerRow = longitudeSegments + 1;
            int rowCount = latitudeSegments + 1;
            Vector3[] vertices = new Vector3[verticesPerRow * rowCount];
            Vector2[] textureCoordinates = new Vector2[vertices.Length];
            int[] triangles = new int[longitudeSegments * latitudeSegments * 6];
            float metresToUnity = presentationRadius / (float)MarsConstants.MeanRadiusMetres;

            for (int row = 0; row <= latitudeSegments; row++)
            {
                float latitudeFraction = row / (float)latitudeSegments;
                float latitudeRadians = Mathf.Lerp(Mathf.PI * 0.5f, -Mathf.PI * 0.5f,
                    latitudeFraction);
                int sourceRow = Mathf.Clamp(
                    Mathf.RoundToInt(latitudeFraction * (sourceRows - 1)), 0, sourceRows - 1);
                float cosLatitude = Mathf.Cos(latitudeRadians);
                float sinLatitude = Mathf.Sin(latitudeRadians);

                for (int column = 0; column <= longitudeSegments; column++)
                {
                    float longitudeFraction = column / (float)longitudeSegments;
                    float longitudeRadians = longitudeFraction * Mathf.PI * 2.0f;
                    int sourceColumn = Mathf.FloorToInt(longitudeFraction * sourceColumns) % sourceColumns;
                    float elevationMetres = heights[sourceColumn, sourceRow];
                    float radius = presentationRadius +
                        (elevationMetres * metresToUnity * elevationExaggeration);
                    Vector3 direction = new(
                        cosLatitude * Mathf.Sin(longitudeRadians),
                        sinLatitude,
                        cosLatitude * Mathf.Cos(longitudeRadians));
                    int vertexIndex = (row * verticesPerRow) + column;
                    vertices[vertexIndex] = direction * radius;
                    textureCoordinates[vertexIndex] = new Vector2(
                        longitudeFraction,
                        1.0f - latitudeFraction);
                }
            }

            int triangleIndex = 0;
            for (int row = 0; row < latitudeSegments; row++)
            {
                for (int column = 0; column < longitudeSegments; column++)
                {
                    int topLeft = (row * verticesPerRow) + column;
                    int topRight = topLeft + 1;
                    int bottomLeft = topLeft + verticesPerRow;
                    int bottomRight = bottomLeft + 1;
                    triangles[triangleIndex++] = topLeft;
                    triangles[triangleIndex++] = bottomLeft;
                    triangles[triangleIndex++] = topRight;
                    triangles[triangleIndex++] = topRight;
                    triangles[triangleIndex++] = bottomLeft;
                    triangles[triangleIndex++] = bottomRight;
                }
            }

            generatedMesh = new Mesh
            {
                name = "NASA MOLA Global Mars",
                indexFormat = IndexFormat.UInt32,
                vertices = vertices,
                uv = textureCoordinates,
                triangles = triangles,
                hideFlags = HideFlags.DontSaveInEditor
            };
            generatedMesh.RecalculateNormals();
            generatedMesh.RecalculateTangents();
            generatedMesh.RecalculateBounds();

            GameObject generatedRoot = new(GeneratedRootName)
            {
                hideFlags = HideFlags.DontSaveInEditor
            };
            generatedRoot.transform.SetParent(transform, false);
            generatedRoot.AddComponent<MeshFilter>().sharedMesh = generatedMesh;
            generatedRoot.AddComponent<MeshRenderer>().sharedMaterial = surfaceMaterial;
        }

        public void ToggleElevationScale()
        {
            elevationExaggeration = Mathf.Approximately(elevationExaggeration, 1.0f) ? 5.0f : 1.0f;
            BuildGlobe();
        }

        [ContextMenu("Clear Generated Globe")]
        public void ClearGlobe()
        {
            Transform existingRoot = transform.Find(GeneratedRootName);
            if (existingRoot != null)
            {
                DestroyGeneratedObject(existingRoot.gameObject);
            }

            DestroyGeneratedObject(generatedMesh);
            if (materialOverride == null)
            {
                DestroyGeneratedObject(generatedMaterial);
                DestroyGeneratedObject(generatedTexture);
            }

            generatedMesh = null;
            generatedMaterial = null;
            generatedTexture = null;
        }

        private void OnDestroy()
        {
            ClearGlobe();
        }

        private Material CreateRuntimeMaterial(string imagePath)
        {
            generatedTexture = new Texture2D(2, 2, TextureFormat.RGB24, true, false)
            {
                name = "USGS NASA Viking Global Mars Mosaic",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
                hideFlags = HideFlags.DontSaveInEditor
            };
            if (!generatedTexture.LoadImage(File.ReadAllBytes(imagePath), false))
            {
                throw new InvalidDataException($"Unity could not decode the Mars mosaic at {imagePath}.");
            }

            string shaderName = GraphicsSettings.currentRenderPipeline != null
                ? "Universal Render Pipeline/Lit"
                : "Standard";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException("No compatible lit globe shader was found.");
            }

            generatedMaterial = new Material(shader)
            {
                name = "USGS NASA Viking Mars Surface",
                hideFlags = HideFlags.DontSaveInEditor
            };
            string textureProperty = generatedMaterial.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            string colorProperty = generatedMaterial.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            generatedMaterial.SetTexture(textureProperty, generatedTexture);
            generatedMaterial.SetTextureOffset(textureProperty, new Vector2(0.5f, 0.0f));
            generatedMaterial.SetColor(colorProperty, surfaceTint);
            if (generatedMaterial.HasProperty("_Smoothness")) generatedMaterial.SetFloat("_Smoothness", 0.0f);
            if (generatedMaterial.HasProperty("_Glossiness")) generatedMaterial.SetFloat("_Glossiness", 0.0f);
            return generatedMaterial;
        }

        private static string ResolveStreamingAsset(string relativePath)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("Required global Mars data is missing.", fullPath);
            }

            return fullPath;
        }

        private static void DestroyGeneratedObject(UnityEngine.Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
