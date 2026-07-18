using System;
using System.IO;
using TERRA.CameraControl;
using TERRA.Core;
using TERRA.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TERRA.Editor
{
    public static class MarsGlobeSceneBuilder
    {
        public const string ScenePath = "Assets/TERRA/Scenes/MarsGlobe.unity";
        private const string JezeroScenePath = "Assets/TERRA/Scenes/JezeroTerrain.unity";

        [MenuItem("T.E.R.R.A./Create or Refresh Global Mars Scene")]
        public static void CreateScene()
        {
            EnsureRuntimeDataExists();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = new("Mars — NASA Global Data");
            MarsGlobe globe = root.AddComponent<MarsGlobe>();
            globe.BuildGlobe();

            CreateSun();
            CreateCamera(root.transform, globe);
            CreateJezeroMarker(root.transform, globe.PresentationRadius);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScenes();
            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log($"Created global MOLA Mars scene at {ScenePath}.");
        }

        [MenuItem("T.E.R.R.A./Validate Global Mars Scene")]
        public static void ValidateScene()
        {
            EnsureRuntimeDataExists();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            MarsGlobe globe = UnityEngine.Object.FindFirstObjectByType<MarsGlobe>();
            if (globe == null) throw new InvalidOperationException("The Mars globe component is missing.");
            globe.BuildGlobe();

            int expectedVertices = (720 + 1) * (360 + 1);
            int expectedTriangles = 720 * 360 * 2;
            if (globe.VertexCount != expectedVertices || globe.TriangleCount != expectedTriangles)
            {
                throw new InvalidOperationException(
                    $"Unexpected globe topology: {globe.VertexCount} vertices and {globe.TriangleCount} triangles.");
            }

            Transform generated = globe.transform.Find("Generated MOLA Globe");
            MeshRenderer renderer = generated == null ? null : generated.GetComponent<MeshRenderer>();
            if (renderer == null) throw new InvalidOperationException("The generated globe renderer is missing.");
            string property = renderer.sharedMaterial.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            Texture texture = renderer.sharedMaterial.GetTexture(property);
            if (texture == null || texture.width != 4096 || texture.height != 2048)
            {
                throw new InvalidOperationException("The 4096 x 2048 Viking globe texture is missing.");
            }

            EnsureBuildScenes();
            Debug.Log(
                $"Global Mars validation passed: {globe.VertexCount} vertices, {globe.TriangleCount} triangles, " +
                $"Viking texture {texture.width} x {texture.height}, MOLA elevation {globe.ElevationExaggeration:0.#}x.");
        }

        public static void EnsureBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(JezeroScenePath, true)
            };
            AssetDatabase.SaveAssets();
            string[] registeredScenes = Array.ConvertAll(
                EditorBuildSettings.scenes, scene => scene.path);
            Debug.Log("Registered build scenes: " + string.Join(", ", registeredScenes));
        }

        private static void CreateCamera(Transform target, MarsGlobe globe)
        {
            GameObject cameraObject = new("Mars Orbit Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 55.0f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2500.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.003f, 0.004f, 0.009f);
            cameraObject.AddComponent<MarsGlobeOrbitCamera>().Configure(target, globe);
        }

        private static void CreateSun()
        {
            GameObject sunObject = new("Sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.color = new Color(1.0f, 0.94f, 0.84f);
            sun.shadows = LightShadows.Soft;
            sunObject.transform.rotation = Quaternion.Euler(24.0f, -38.0f, 0.0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.055f, 0.065f, 0.09f);
            RenderSettings.ambientEquatorColor = new Color(0.035f, 0.025f, 0.025f);
            RenderSettings.ambientGroundColor = new Color(0.008f, 0.006f, 0.008f);
        }

        private static void CreateJezeroMarker(Transform parent, float radius)
        {
            const float latitudeDegrees = 18.4447f;
            const float longitudeDegrees = 77.4508f;
            float latitude = latitudeDegrees * Mathf.Deg2Rad;
            float longitude = longitudeDegrees * Mathf.Deg2Rad;
            Vector3 direction = new(
                Mathf.Cos(latitude) * Mathf.Sin(longitude),
                Mathf.Sin(latitude),
                Mathf.Cos(latitude) * Mathf.Cos(longitude));

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Jezero Landing Region — press J";
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = direction * (radius + 3.2f);
            marker.transform.localScale = Vector3.one * 1.7f;
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());

            Shader shader = Shader.Find(GraphicsSettings.currentRenderPipeline != null
                ? "Universal Render Pipeline/Lit"
                : "Standard");
            Material markerMaterial = new(shader) { name = "Jezero Marker" };
            Color markerColor = new(1.0f, 0.48f, 0.12f);
            if (markerMaterial.HasProperty("_BaseColor")) markerMaterial.SetColor("_BaseColor", markerColor);
            else markerMaterial.SetColor("_Color", markerColor);
            if (markerMaterial.HasProperty("_EmissionColor"))
            {
                markerMaterial.EnableKeyword("_EMISSION");
                markerMaterial.SetColor("_EmissionColor", markerColor * 1.5f);
            }
            marker.GetComponent<MeshRenderer>().sharedMaterial = markerMaterial;
        }

        private static void EnsureRuntimeDataExists()
        {
            string root = Path.Combine(Application.streamingAssetsPath, "TERRA/Mars/Global");
            if (!File.Exists(Path.Combine(root, "mars_mola_topography_4ppd_int16_msb.bin")) ||
                !File.Exists(Path.Combine(root, "mars_viking_global_4096x2048.jpg")))
            {
                throw new FileNotFoundException("Global Mars runtime data is missing from StreamingAssets.");
            }
        }
    }
}
