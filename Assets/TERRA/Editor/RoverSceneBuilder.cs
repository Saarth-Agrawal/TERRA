using System;
using System.IO;
using TERRA.Rover;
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

        // Measured from the untouched Onshape GLTF export. Blender uses source
        // Z as physical up; the lowest wheel geometry is 0.24325 m below origin.
        private const float WheelClearanceFromOriginMetres = 0.24325f;
        private const float SurfaceClearanceMetres = 0.015f;
        private const string AutoPlacementSessionKey = "TERRA.Rover.DriveV2AutoPlacementChecked";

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
                if (!File.Exists(ModelPath) || !File.Exists(ScenePath))
                {
                    return;
                }

                GameObject rover = GameObject.Find(RoverName);
                if (rover == null || rover.GetComponent<RoverDriveController>() == null)
                {
                    ImportAndPlace();
                }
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

            GameObject rover = new(RoverName);
            SceneManager.MoveGameObjectToScene(rover, scene);
            rover.transform.SetPositionAndRotation(
                new Vector3(0.0f, WheelClearanceFromOriginMetres + SurfaceClearanceMetres, 0.0f),
                Quaternion.identity);
            rover.AddComponent<BoxCollider>();
            rover.AddComponent<RoverDriveController>();

            GameObject visualModel = PrefabUtility.InstantiatePrefab(source, scene) as GameObject;
            if (visualModel == null)
            {
                throw new InvalidOperationException("Unity could not instantiate the rover model.");
            }

            visualModel.name = "NASA JPL OSR v2 Visual Model";
            visualModel.transform.SetParent(rover.transform, false);
            visualModel.transform.localPosition = Vector3.zero;
            // Source X is rover length, source Y is width and source Z is up.
            // Map those axes to Unity +Z forward, +X right and +Y up.
            visualModel.transform.localRotation = Quaternion.LookRotation(
                Vector3.up, Vector3.right);
            visualModel.transform.localScale = Vector3.one;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = rover;
            SceneView.lastActiveSceneView?.FrameSelected();
            Debug.Log(
                "Placed the true-scale NASA/JPL Open Source Rover v2 at the centre of Jezero. " +
                "The FBX keeps the source assembly hierarchy, while a six-point suspension and " +
                "lightweight chassis proxy provide runtime driving physics.");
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

            if (rover.GetComponent<RoverDriveController>() == null ||
                rover.GetComponent<Rigidbody>() == null ||
                rover.GetComponent<BoxCollider>() == null)
            {
                throw new InvalidOperationException(
                    "The rover driving controller or physics proxy is missing.");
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

            if (bounds.size.x < 0.50f || bounds.size.x > 0.65f ||
                bounds.size.y < 0.32f || bounds.size.y > 0.46f ||
                bounds.size.z < 0.68f || bounds.size.z > 0.82f)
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
