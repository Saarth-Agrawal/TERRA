using System;
using System.IO;
using TERRA.CameraControl;
using TERRA.Core;
using TERRA.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TERRA.Editor
{
    public static class JezeroSceneBuilder
    {
        private const string ScenePath = "Assets/TERRA/Scenes/JezeroTerrain.unity";

        [MenuItem("T.E.R.R.A./Create or Refresh Jezero Terrain Scene")]
        public static void CreateScene()
        {
            EnsureRuntimeDataExists();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            new GameObject("T.E.R.R.A. Simulation").AddComponent<SimulationBootstrap>();
            GameObject contextObject = new("Jezero CTX Context — 32 km");
            contextObject.AddComponent<JezeroContextTerrain>().BuildTerrain();
            GameObject terrainObject = new("Jezero HiRISE Landing Zone — 500 m");
            terrainObject.AddComponent<JezeroTerrain>().BuildTerrain();

            Light sun = CreateSun();
            Camera camera = CreateCamera();
            GameObject environmentObject = new("Mars Surface Conditions");
            environmentObject.AddComponent<JezeroEnvironmentController>().Configure(
                sun, camera, contextObject.transform, terrainObject.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            MarsGlobeSceneBuilder.EnsureBuildScenes();
            Selection.activeGameObject = terrainObject;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log($"Created real-scale Jezero terrain scene at {ScenePath}.");
        }

        [MenuItem("T.E.R.R.A./Validate Jezero Terrain Scene")]
        public static void ValidateScene()
        {
            EnsureRuntimeDataExists();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            JezeroTerrain terrain = UnityEngine.Object.FindFirstObjectByType<JezeroTerrain>();
            if (terrain == null)
            {
                throw new InvalidOperationException("The Jezero terrain component is missing from the scene.");
            }

            JezeroContextTerrain context = UnityEngine.Object.FindFirstObjectByType<JezeroContextTerrain>();
            if (context == null)
            {
                throw new InvalidOperationException("The CTX context terrain component is missing.");
            }

            terrain.BuildTerrain();
            context.BuildTerrain();
            MeshFilter[] meshFilters = terrain.GetComponentsInChildren<MeshFilter>();
            MeshCollider[] colliders = terrain.GetComponentsInChildren<MeshCollider>();
            if (meshFilters.Length != 16 || colliders.Length != 16)
            {
                throw new InvalidOperationException(
                    $"Expected 16 mesh chunks and colliders, found {meshFilters.Length} and {colliders.Length}.");
            }

            int vertexCount = 0;
            int triangleCount = 0;
            Bounds bounds = meshFilters[0].sharedMesh.bounds;
            foreach (MeshFilter meshFilter in meshFilters)
            {
                Mesh mesh = meshFilter.sharedMesh;
                vertexCount += mesh.vertexCount;
                triangleCount += (int)mesh.GetIndexCount(0) / 3;
                bounds.Encapsulate(mesh.bounds);
            }

            if (vertexCount != 254016 || triangleCount != 500000)
            {
                throw new InvalidOperationException(
                    $"Unexpected mesh topology: {vertexCount} vertices and {triangleCount} triangles.");
            }

            if (Mathf.Abs(bounds.size.x - 500.0f) > 0.01f ||
                Mathf.Abs(bounds.size.z - 500.0f) > 0.01f)
            {
                throw new InvalidOperationException($"Unexpected terrain bounds: {bounds.size}.");
            }

            Material material = meshFilters[0].GetComponent<MeshRenderer>().sharedMaterial;
            string textureProperty = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            Texture texture = material.GetTexture(textureProperty);
            if (texture == null || texture.width != 2001 || texture.height != 2001)
            {
                throw new InvalidOperationException("The aligned 2001 x 2001 HiRISE texture is missing.");
            }

            MeshFilter[] contextMeshes = context.GetComponentsInChildren<MeshFilter>();
            MeshCollider[] contextColliders = context.GetComponentsInChildren<MeshCollider>();
            if (contextMeshes.Length != 16 || contextColliders.Length != 16)
            {
                throw new InvalidOperationException(
                    $"Expected 16 CTX mesh chunks and colliders, found {contextMeshes.Length} and {contextColliders.Length}.");
            }

            int contextVertices = 0;
            int contextTriangles = 0;
            foreach (MeshFilter meshFilter in contextMeshes)
            {
                contextVertices += meshFilter.sharedMesh.vertexCount;
                contextTriangles += (int)meshFilter.sharedMesh.GetIndexCount(0) / 3;
            }
            if (contextVertices != 153946 || contextTriangles != 301644)
            {
                throw new InvalidOperationException(
                    $"Unexpected CTX topology: {contextVertices} vertices and {contextTriangles} triangles.");
            }

            Material contextMaterial = contextMeshes[0].GetComponent<MeshRenderer>().sharedMaterial;
            string contextTextureProperty = contextMaterial.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            Texture contextTexture = contextMaterial.GetTexture(contextTextureProperty);
            if (contextTexture == null || contextTexture.width != 4096 || contextTexture.height != 3880)
            {
                throw new InvalidOperationException("The aligned 4096 x 3880 CTX texture is missing.");
            }

            Debug.Log(
                $"Jezero terrain validation passed: {meshFilters.Length} chunks, {vertexCount} vertices, " +
                $"{triangleCount} HiRISE triangles, {contextTriangles} CTX triangles, " +
                $"HiRISE texture {texture.width} x {texture.height}, CTX texture " +
                $"{contextTexture.width} x {contextTexture.height}.");
        }

        private static Light CreateSun()
        {
            GameObject sunObject = new("Mars Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1.0f, 0.90f, 0.78f);
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(38.0f, -32.0f, 0.0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.15f, 0.11f);
            RenderSettings.ambientEquatorColor = new Color(0.15f, 0.09f, 0.07f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.035f, 0.025f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00005f;
            RenderSettings.fogColor = new Color(0.31f, 0.13f, 0.075f);
            return sun;
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new("Terrain Exploration Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 65.0f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60000.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.025f, 0.018f);
            cameraObject.transform.position = new Vector3(0.0f, 330.0f, -390.0f);
            cameraObject.transform.LookAt(Vector3.zero);
            cameraObject.AddComponent<MarsTerrainFlyCamera>();
            return camera;
        }

        private static void EnsureRuntimeDataExists()
        {
            string dataRoot = Path.Combine(Application.streamingAssetsPath, "TERRA/Mars/Jezero");
            if (!File.Exists(Path.Combine(dataRoot, "jezero_landing_500m_dtm_float32.bin")) ||
                !File.Exists(Path.Combine(dataRoot, "jezero_landing_500m_ortho_25cm.png")) ||
                !File.Exists(Path.Combine(dataRoot, "Context/jezero_ctx_32km_dtm_float32.bin")) ||
                !File.Exists(Path.Combine(dataRoot, "Context/jezero_ctx_32km_ortho_8m.jpg")))
            {
                throw new FileNotFoundException(
                    "Jezero HiRISE or CTX runtime data is missing.");
            }
        }
    }
}
