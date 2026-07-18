using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TERRA.Terrain
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class JezeroContextTerrain : MonoBehaviour
    {
        private const string GeneratedRootName = "Generated CTX Context Terrain";

        [Header("USGS Mars 2020 CTX mosaic")]
        [SerializeField] private string heightFile =
            "TERRA/Mars/Jezero/Context/jezero_ctx_32km_dtm_float32.bin";
        [SerializeField] private string orthoimageFile =
            "TERRA/Mars/Jezero/Context/jezero_ctx_32km_ortho_8m.jpg";
        [SerializeField, Min(2)] private int sampleColumns = 400;
        [SerializeField, Min(2)] private int sampleRows = 379;
        [SerializeField] private float upperLeftEastingMetres = 4573663.250853f;
        [SerializeField] private float upperLeftNorthingMetres = 1109693.140188f;
        [SerializeField] private float metresPerSampleX = 79.8f;
        [SerializeField] private float metresPerSampleZ = 79.788918f;
        [SerializeField] private float landingEastingMetres = 4590872.742938f;
        [SerializeField] private float landingNorthingMetres = 1093304.013408f;
        [SerializeField] private float landingReferenceElevationMetres = -2567.1807f;

        [Header("Mesh")]
        [SerializeField, Range(32, 160)] private int chunkQuads = 100;
        [SerializeField] private bool createMeshColliders = true;
        [SerializeField] private bool buildOnStart = true;
        [SerializeField, Min(0.0f)] private float insetClearanceMetres = 1.25f;

        [Header("Appearance")]
        [SerializeField] private Material materialOverride;
        [SerializeField] private Color surfaceTint = new(0.94f, 0.67f, 0.52f, 1.0f);

        private readonly List<Mesh> generatedMeshes = new();
        private Material generatedMaterial;
        private Texture2D generatedTexture;

        public float WidthMetres => (sampleColumns - 1) * metresPerSampleX;
        public float LengthMetres => (sampleRows - 1) * metresPerSampleZ;

        private void OnEnable()
        {
            if (!Application.isPlaying && buildOnStart && gameObject.scene.IsValid() &&
                transform.Find(GeneratedRootName) == null)
            {
                BuildTerrain();
            }
        }

        private void Start()
        {
            if (buildOnStart && transform.Find(GeneratedRootName) == null) BuildTerrain();
        }

        [ContextMenu("Build USGS CTX Context Terrain")]
        public void BuildTerrain()
        {
            ClearTerrain();
            Float32HeightField heightField = Float32HeightField.LoadLittleEndian(
                ResolveStreamingAsset(heightFile), sampleColumns, sampleRows);
            Material material = materialOverride != null
                ? materialOverride
                : CreateRuntimeMaterial(ResolveStreamingAsset(orthoimageFile));

            GameObject root = new(GeneratedRootName) { hideFlags = HideFlags.DontSaveInEditor };
            root.transform.SetParent(transform, false);
            int totalQuadsX = sampleColumns - 1;
            int totalQuadsZ = sampleRows - 1;
            for (int rowStart = 0; rowStart < totalQuadsZ; rowStart += chunkQuads)
            {
                int quadsZ = Math.Min(chunkQuads, totalQuadsZ - rowStart);
                for (int columnStart = 0; columnStart < totalQuadsX; columnStart += chunkQuads)
                {
                    int quadsX = Math.Min(chunkQuads, totalQuadsX - columnStart);
                    CreateChunk(root.transform, heightField, material, columnStart, rowStart,
                        quadsX, quadsZ);
                }
            }
        }

        [ContextMenu("Clear Generated CTX Terrain")]
        public void ClearTerrain()
        {
            Transform root = transform.Find(GeneratedRootName);
            if (root != null) DestroyGeneratedObject(root.gameObject);
            foreach (Mesh mesh in generatedMeshes) DestroyGeneratedObject(mesh);
            generatedMeshes.Clear();
            if (materialOverride == null)
            {
                DestroyGeneratedObject(generatedMaterial);
                DestroyGeneratedObject(generatedTexture);
            }
            generatedMaterial = null;
            generatedTexture = null;
        }

        private void OnDestroy() => ClearTerrain();

        private void CreateChunk(Transform parent, Float32HeightField heights, Material material,
            int columnStart, int rowStart, int quadsX, int quadsZ)
        {
            int verticesX = quadsX + 1;
            int verticesZ = quadsZ + 1;
            Vector3[] vertices = new Vector3[verticesX * verticesZ];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[quadsX * quadsZ * 6];

            for (int localRow = 0; localRow < verticesZ; localRow++)
            {
                int sourceRow = rowStart + localRow;
                float northing = upperLeftNorthingMetres - ((sourceRow + 0.5f) * metresPerSampleZ);
                float localZ = northing - landingNorthingMetres;
                for (int localColumn = 0; localColumn < verticesX; localColumn++)
                {
                    int sourceColumn = columnStart + localColumn;
                    float easting = upperLeftEastingMetres + ((sourceColumn + 0.5f) * metresPerSampleX);
                    float localX = easting - landingEastingMetres;
                    float height = heights[sourceColumn, sourceRow] - landingReferenceElevationMetres;

                    float insetDistance = Mathf.Max(Mathf.Abs(localX), Mathf.Abs(localZ));
                    float insetBlend = 1.0f - Mathf.SmoothStep(260.0f, 430.0f, insetDistance);
                    height -= insetBlend * insetClearanceMetres;

                    int index = (localRow * verticesX) + localColumn;
                    vertices[index] = new Vector3(localX, height, localZ);
                    normals[index] = CalculateNormal(heights, sourceColumn, sourceRow);
                    uvs[index] = new Vector2(
                        sourceColumn / (float)(sampleColumns - 1),
                        1.0f - (sourceRow / (float)(sampleRows - 1)));
                }
            }

            int triangleIndex = 0;
            for (int row = 0; row < quadsZ; row++)
            {
                for (int column = 0; column < quadsX; column++)
                {
                    int topLeft = (row * verticesX) + column;
                    int topRight = topLeft + 1;
                    int bottomLeft = topLeft + verticesX;
                    int bottomRight = bottomLeft + 1;
                    triangles[triangleIndex++] = topLeft;
                    triangles[triangleIndex++] = topRight;
                    triangles[triangleIndex++] = bottomLeft;
                    triangles[triangleIndex++] = topRight;
                    triangles[triangleIndex++] = bottomRight;
                    triangles[triangleIndex++] = bottomLeft;
                }
            }

            Mesh mesh = new()
            {
                name = $"Jezero CTX {columnStart}-{rowStart}",
                indexFormat = IndexFormat.UInt32,
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles,
                hideFlags = HideFlags.DontSaveInEditor
            };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            generatedMeshes.Add(mesh);

            GameObject chunk = new($"CTX Chunk {columnStart / chunkQuads}, {rowStart / chunkQuads}");
            chunk.transform.SetParent(parent, false);
            chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
            chunk.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (createMeshColliders) chunk.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private Vector3 CalculateNormal(Float32HeightField heights, int column, int row)
        {
            int left = Math.Max(0, column - 1);
            int right = Math.Min(sampleColumns - 1, column + 1);
            int north = Math.Max(0, row - 1);
            int south = Math.Min(sampleRows - 1, row + 1);
            float eastSlope = (heights[right, row] - heights[left, row]) /
                              ((right - left) * metresPerSampleX);
            float northSlope = (heights[column, north] - heights[column, south]) /
                               ((south - north) * metresPerSampleZ);
            return new Vector3(-eastSlope, 1.0f, -northSlope).normalized;
        }

        private Material CreateRuntimeMaterial(string imagePath)
        {
            generatedTexture = new Texture2D(2, 2, TextureFormat.RGB24, true, false)
            {
                name = "USGS Mars 2020 Jezero CTX Orthomosaic",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
                hideFlags = HideFlags.DontSaveInEditor
            };
            if (!generatedTexture.LoadImage(File.ReadAllBytes(imagePath), false))
                throw new InvalidDataException($"Unity could not decode {imagePath}.");

            string shaderName = GraphicsSettings.currentRenderPipeline != null
                ? "Universal Render Pipeline/Lit"
                : "Standard";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("No compatible terrain shader found.");
            generatedMaterial = new Material(shader)
            {
                name = "USGS Jezero CTX Context Surface",
                hideFlags = HideFlags.DontSaveInEditor
            };
            string textureProperty = generatedMaterial.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            string colorProperty = generatedMaterial.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            generatedMaterial.SetTexture(textureProperty, generatedTexture);
            generatedMaterial.SetColor(colorProperty, surfaceTint);
            if (generatedMaterial.HasProperty("_Smoothness")) generatedMaterial.SetFloat("_Smoothness", 0.0f);
            if (generatedMaterial.HasProperty("_Glossiness")) generatedMaterial.SetFloat("_Glossiness", 0.0f);
            return generatedMaterial;
        }

        private static string ResolveStreamingAsset(string relativePath)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(path)) throw new FileNotFoundException("CTX Jezero data is missing.", path);
            return path;
        }

        private static void DestroyGeneratedObject(UnityEngine.Object target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
