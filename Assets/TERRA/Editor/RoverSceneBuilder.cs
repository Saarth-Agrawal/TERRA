using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TERRA.Editor
{
    public static class RoverSceneBuilder
    {
        private const string ModelPath =
            "Assets/TERRA/Models/Rover/Imported/NASA_JPL_OSR_v2_Runtime.fbx";
        private const string ScenePath = "Assets/TERRA/Scenes/JezeroTerrain.unity";
        private const string RoverName = "NASA JPL Open Source Rover v2";

        // Measured from the untouched Onshape GLTF export. The source origin is
        // at the assembly centre, 0.2866 m above its lowest wheel geometry.
        private const float WheelClearanceFromOriginMetres = 0.2866f;
        private const float SurfaceClearanceMetres = 0.015f;
        private const string AutoPlacementSessionKey = "TERRA.Rover.AutoPlacementChecked";

        [InitializeOnLoadMethod]
        private static void ScheduleInitialPlacement()
        {
            if (SessionState.GetBool(AutoPlacementSessionKey, false))
            {
                return;
            }

            SessionState.SetBool(AutoPlacementSessionKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ModelPath) || !File.Exists(ScenePath) ||
                    GameObject.Find(RoverName) != null)
                {
                    return;
                }

                ImportAndPlace();
            };
        }

        [MenuItem("T.E.R.R.A./Rover/Import and Place NASA JPL Rover in Jezero")]
        public static void ImportAndPlace()
        {
            ConfigureModelImporter();
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);

            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (source == null)
            {
                throw new InvalidOperationException(
                    $"Unity could not import the rover FBX at {ModelPath}.");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject previous = GameObject.Find(RoverName);
            if (previous != null)
            {
                UnityEngine.Object.DestroyImmediate(previous);
            }

            GameObject rover = PrefabUtility.InstantiatePrefab(source, scene) as GameObject;
            if (rover == null)
            {
                throw new InvalidOperationException("Unity could not instantiate the rover model.");
            }

            rover.name = RoverName;
            rover.transform.SetPositionAndRotation(
                new Vector3(0.0f, WheelClearanceFromOriginMetres + SurfaceClearanceMetres, 0.0f),
                Quaternion.Euler(0.0f, -90.0f, 0.0f));
            rover.transform.localScale = Vector3.one;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = rover;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log(
                "Placed the true-scale NASA/JPL Open Source Rover v2 at the centre of Jezero. " +
                "The FBX keeps the source assembly hierarchy and is visual-only; rover physics " +
                "proxies will be added separately.");
        }

        [MenuItem("T.E.R.R.A./Rover/Validate NASA JPL Rover")]
        public static void ValidateRover()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject rover = GameObject.Find(RoverName);
            if (rover == null)
            {
                throw new InvalidOperationException("The NASA/JPL rover is missing from Jezero.");
            }

            MeshFilter[] meshes = rover.GetComponentsInChildren<MeshFilter>(true);
            Renderer[] renderers = rover.GetComponentsInChildren<Renderer>(true);
            if (meshes.Length < 1000 || renderers.Length < 1000)
            {
                throw new InvalidOperationException(
                    $"The rover hierarchy looks incomplete: {meshes.Length} meshes and " +
                    $"{renderers.Length} renderers.");
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            if (bounds.size.x < 0.35f || bounds.size.x > 0.85f ||
                bounds.size.y < 0.35f || bounds.size.y > 0.70f ||
                bounds.size.z < 0.35f || bounds.size.z > 0.85f)
            {
                throw new InvalidOperationException(
                    $"The rover is not at the expected real-world scale: {bounds.size} metres.");
            }

            Debug.Log(
                $"NASA/JPL rover validation passed: {meshes.Length} mesh instances, " +
                $"{renderers.Length} renderers, bounds {bounds.size} metres.");
        }

        private static void ConfigureModelImporter()
        {
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
            {
                throw new InvalidOperationException($"No model importer exists for {ModelPath}.");
            }

            importer.globalScale = 1.0f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.importConstraints = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
        }
    }
}
