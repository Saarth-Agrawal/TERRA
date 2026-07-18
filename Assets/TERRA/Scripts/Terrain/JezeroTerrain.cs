using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TERRA.Terrain
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class JezeroTerrain : MonoBehaviour
    {
        private const string GeneratedRootName = "Generated HiRISE Terrain";

        [Header("USGS Jezero source crop")]
        [SerializeField] private string heightFile = "TERRA/Mars/Jezero/jezero_landing_500m_dtm_float32.bin";
        [SerializeField] private string orthoimageFile = "TERRA/Mars/Jezero/jezero_landing_500m_ortho_25cm.png";
        [SerializeField, Min(2)] private int sampleColumns = 501;
        [SerializeField, Min(2)] private int sampleRows = 501;
        [SerializeField, Min(0.01f)] private float metresPerSample = 1.0f;

        [Header("Mesh")]
        [SerializeField, Range(16, 200)] private int chunkQuads = 125;
        [SerializeField] private bool createMeshColliders = true;
        [SerializeField] private bool buildOnStart = true;

        [Header("Appearance")]
        [SerializeField] private Material materialOverride;
        [SerializeField] private Color surfaceTint = new(1.0f, 0.82f, 0.70f, 1.0f);

        private readonly List<Mesh> generatedMeshes = new();
        private Material generatedMaterial;
        private Texture2D generatedTexture;

        public float WidthMetres => (sampleColumns - 1) * metresPerSample;
        public float LengthMetres => (sampleRows - 1) * metresPerSample;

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
            if (buildOnStart && transform.Find(GeneratedRootName) == null)
            {
                BuildTerrain();
            }
        }

        [ContextMenu("Build HiRISE Terrain")]
        public void BuildTerrain()
        {
            ClearTerrain();

            string heightPath = ResolveStreamingAsset(heightFile);
            string imagePath = ResolveStreamingAsset(orthoimageFile);
            Float32HeightField heightField = Float32HeightField.LoadLittleEndian(
                heightPath,
                sampleColumns,
                sampleRows);

            float referenceElevation = heightField[sampleColumns / 2, sampleRows / 2];
            Material terrainMaterial = materialOverride != null
                ? materialOverride
                : CreateRuntimeMaterial(imagePath);

            GameObject root = new(GeneratedRootName);
            root.hideFlags = HideFlags.DontSaveInEditor;
            root.transform.SetParent(transform, false);

            int totalQuadsX = sampleColumns - 1;
            int totalQuadsZ = sampleRows - 1;
            for (int rowStart = 0; rowStart < totalQuadsZ; rowStart += chunkQuads)
            {
                int quadsZ = Math.Min(chunkQuads, totalQuadsZ - rowStart);
                for (int columnStart = 0; columnStart < totalQuadsX; columnStart += chunkQuads)
                {
                    int quadsX = Math.Min(chunkQuads, totalQuadsX - columnStart);
                    CreateChunk(root.transform, heightField, terrainMaterial, referenceElevation,
                        columnStart, rowStart, quadsX, quadsZ);
                }
            }
        }

        [ContextMenu("Clear Generated Terrain")]
        public void ClearTerrain()
        {
            Transform existingRoot = transform.Find(GeneratedRootName);
            if (existingRoot != null)
            {
                DestroyGeneratedObject(existingRoot.gameObject);
            }

            foreach (Mesh mesh in generatedMeshes)
            {
                DestroyGeneratedObject(mesh);
            }

            generatedMeshes.Clear();
            if (materialOverride == null)
            {
                DestroyGeneratedObject(generatedMaterial);
                DestroyGeneratedObject(generatedTexture);
            }

            generatedMaterial = null;
            generatedTexture = null;
        }

        private void OnDestroy()
        {
            ClearTerrain();
        }

        private void CreateChunk(Transform parent, Float32HeightField heightField,
            Material terrainMaterial, float referenceElevation, int columnStart, int rowStart,
            int quadsX, int quadsZ)
        {
            int verticesX = quadsX + 1;
            int verticesZ = quadsZ + 1;
            Vector3[] vertices = new Vector3[verticesX * verticesZ];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] textureCoordinates = new Vector2[vertices.Length];
            int[] triangles = new int[quadsX * quadsZ * 6];
            float halfWidth = (sampleColumns - 1) * 0.5f;
            float halfLength = (sampleRows - 1) * 0.5f;

            for (int localRow = 0; localRow < verticesZ; localRow++)
            {
                int sourceRow = rowStart + localRow;
                for (int localColumn = 0; localColumn < verticesX; localColumn++)
                {
                    int sourceColumn = columnStart + localColumn;
                    int vertexIndex = (localRow * verticesX) + localColumn;
                    vertices[vertexIndex] = new Vector3(
                        (sourceColumn - halfWidth) * metresPerSample,
                        heightField[sourceColumn, sourceRow] - referenceElevation,
                        (halfLength - sourceRow) * metresPerSample);
                    normals[vertexIndex] = CalculateNormal(heightField, sourceColumn, sourceRow);
                    textureCoordinates[vertexIndex] = new Vector2(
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
                name = $"Jezero {columnStart}-{rowStart}",
                indexFormat = IndexFormat.UInt32,
                vertices = vertices,
                normals = normals,
                uv = textureCoordinates,
                triangles = triangles
            };
            mesh.hideFlags = HideFlags.DontSaveInEditor;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            generatedMeshes.Add(mesh);

            GameObject chunk = new($"Chunk {columnStart / chunkQuads}, {rowStart / chunkQuads}");
            chunk.transform.SetParent(parent, false);
            chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
            chunk.AddComponent<MeshRenderer>().sharedMaterial = terrainMaterial;
            if (createMeshColliders)
            {
                chunk.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private Material CreateRuntimeMaterial(string imagePath)
        {
            byte[] imageBytes = File.ReadAllBytes(imagePath);
            generatedTexture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false)
            {
                name = "USGS Jezero HiRISE Orthoimage",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            generatedTexture.hideFlags = HideFlags.DontSaveInEditor;
            if (!generatedTexture.LoadImage(imageBytes, false))
            {
                throw new InvalidDataException($"Unity could not decode the orthoimage at {imagePath}.");
            }

            string shaderName = GraphicsSettings.currentRenderPipeline != null
                ? "Universal Render Pipeline/Lit"
                : "Standard";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException("No compatible lit terrain shader was found.");
            }

            generatedMaterial = new Material(shader) { name = "USGS Jezero Surface" };
            generatedMaterial.hideFlags = HideFlags.DontSaveInEditor;
            if (generatedMaterial.HasProperty("_BaseMap"))
            {
                generatedMaterial.SetTexture("_BaseMap", generatedTexture);
                generatedMaterial.SetColor("_BaseColor", surfaceTint);
                generatedMaterial.SetFloat("_Smoothness", 0.0f);
            }
            else
            {
                generatedMaterial.SetTexture("_MainTex", generatedTexture);
                generatedMaterial.SetColor("_Color", surfaceTint);
                generatedMaterial.SetFloat("_Glossiness", 0.0f);
            }

            return generatedMaterial;
        }

        private Vector3 CalculateNormal(Float32HeightField heightField, int column, int row)
        {
            int left = Math.Max(0, column - 1);
            int right = Math.Min(sampleColumns - 1, column + 1);
            int north = Math.Max(0, row - 1);
            int south = Math.Min(sampleRows - 1, row + 1);

            float heightChangeEast = heightField[right, row] - heightField[left, row];
            float eastDistance = (right - left) * metresPerSample;
            float heightChangeNorth = heightField[column, north] - heightField[column, south];
            float northDistance = (south - north) * metresPerSample;

            float eastSlope = heightChangeEast / eastDistance;
            float northSlope = heightChangeNorth / northDistance;
            return new Vector3(-eastSlope, 1.0f, -northSlope).normalized;
        }

        private static string ResolveStreamingAsset(string relativePath)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException(
                    "Required Jezero runtime data is missing. Run Scripts/prepare_unity_terrain.sh.",
                    fullPath);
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
