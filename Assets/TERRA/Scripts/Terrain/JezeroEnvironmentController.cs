using UnityEngine;
using UnityEngine.InputSystem;
using TERRA.Rover;

namespace TERRA.Terrain
{
    [DisallowMultipleComponent]
    public sealed class JezeroEnvironmentController : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField] private Camera explorationCamera;
        [SerializeField] private Transform contextTerrain;
        [SerializeField] private Transform highResolutionTerrain;
        [SerializeField, Range(0.0f, 24.0f)] private float solarTimeHours = 14.25f;
        [SerializeField, Range(0.0f, 1.0f)] private float dustOpacity = 0.06f;
        [SerializeField, Range(0.0f, 30.0f)] private float windSpeedMetresPerSecond = 5.0f;
        [SerializeField, Range(1.0f, 4.0f)] private float verticalExaggeration = 1.0f;
        [SerializeField] private bool dustEnabled = true;

        private ParticleSystem dustParticles;
        private RoverDriveController rover;
        private GUIStyle headingStyle;
        private GUIStyle labelStyle;
        private float appliedVerticalExaggeration = -1.0f;

        public void Configure(Light directionalSun, Camera sceneCamera, Transform context,
            Transform highResolution)
        {
            sun = directionalSun;
            explorationCamera = sceneCamera;
            contextTerrain = context;
            highResolutionTerrain = highResolution;
        }

        public void SetDustEnabled(bool enabled)
        {
            dustEnabled = enabled;
            if (!dustEnabled) dustOpacity = 0.0f;
            ApplyEnvironment();
        }

        private void Start()
        {
            CreateDustParticles();
            ApplyEnvironment();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            if (keyboard != null)
            {
                if (dustEnabled && keyboard.leftBracketKey.wasPressedThisFrame)
                    dustOpacity = Mathf.Clamp01(dustOpacity - 0.05f);
                if (dustEnabled && keyboard.rightBracketKey.wasPressedThisFrame)
                    dustOpacity = Mathf.Clamp01(dustOpacity + 0.05f);
                if (keyboard.tKey.wasPressedThisFrame)
                    solarTimeHours = Mathf.Repeat(solarTimeHours + 1.0f, 24.0f);
                if (keyboard.commaKey.wasPressedThisFrame)
                    windSpeedMetresPerSecond = Mathf.Max(0.0f, windSpeedMetresPerSecond - 1.0f);
                if (keyboard.periodKey.wasPressedThisFrame)
                    windSpeedMetresPerSecond = Mathf.Min(30.0f, windSpeedMetresPerSecond + 1.0f);
            }
            if ((keyboard != null && keyboard.xKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.leftTrigger.wasPressedThisFrame))
            {
                verticalExaggeration = verticalExaggeration >= 4.0f
                    ? 1.0f
                    : Mathf.Min(4.0f, verticalExaggeration + 1.0f);
            }
            if (!dustEnabled) dustOpacity = 0.0f;
            ApplyEnvironment();
            ApplyTerrainScale();
        }

        private void ApplyTerrainScale()
        {
            if (Mathf.Approximately(appliedVerticalExaggeration, verticalExaggeration))
                return;

            bool isRuntimeReliefChange = appliedVerticalExaggeration >= 0.0f;
            Vector3 scale = new(1.0f, verticalExaggeration, 1.0f);
            if (contextTerrain != null) contextTerrain.localScale = scale;
            if (highResolutionTerrain != null) highResolutionTerrain.localScale = scale;
            appliedVerticalExaggeration = verticalExaggeration;
            Physics.SyncTransforms();

            if (!isRuntimeReliefChange) return;
            rover ??= FindFirstObjectByType<RoverDriveController>();
            rover?.ReseatAfterTerrainReliefChange();
        }

        private void ApplyEnvironment()
        {
            float hoursFromNoon = Mathf.Abs(Mathf.DeltaAngle(solarTimeHours * 15.0f, 180.0f)) / 15.0f;
            float daylight = Mathf.Clamp01(1.0f - (hoursFromNoon / 7.0f));
            float elevationDegrees = Mathf.Lerp(-8.0f, 68.0f, Mathf.Sin(daylight * Mathf.PI * 0.5f));
            float azimuthDegrees = (solarTimeHours - 6.0f) * 15.0f;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(elevationDegrees, azimuthDegrees, 0.0f);
                sun.intensity = Mathf.Lerp(0.04f, 1.25f, daylight) *
                                Mathf.Lerp(1.0f, 0.48f, dustOpacity);
                sun.color = Color.Lerp(new Color(1.0f, 0.48f, 0.26f),
                    new Color(1.0f, 0.90f, 0.77f), daylight);
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Lerp(0.000003f, 0.00016f, dustOpacity);
            RenderSettings.fogColor = Color.Lerp(
                new Color(0.12f, 0.045f, 0.025f),
                new Color(0.56f, 0.25f, 0.13f), dustOpacity);
            float ambient = Mathf.Lerp(0.04f, 0.30f, daylight) * Mathf.Lerp(1.0f, 0.65f, dustOpacity);
            RenderSettings.ambientIntensity = ambient;
            if (explorationCamera != null)
            {
                explorationCamera.backgroundColor = Color.Lerp(
                    new Color(0.035f, 0.012f, 0.010f),
                    new Color(0.46f, 0.20f, 0.12f), dustOpacity + (daylight * 0.18f));
            }

            if (dustParticles != null)
            {
                ParticleSystem.EmissionModule emission = dustParticles.emission;
                emission.rateOverTime = Mathf.Lerp(0.0f, 42.0f,
                    Mathf.InverseLerp(0.12f, 1.0f, dustOpacity));
                ParticleSystem.VelocityOverLifetimeModule velocity = dustParticles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.x = new ParticleSystem.MinMaxCurve(windSpeedMetresPerSecond * 0.12f);
            }
        }

        private void CreateDustParticles()
        {
            if (explorationCamera == null || dustParticles != null) return;
            GameObject dustObject = new("Local Windblown Dust");
            dustObject.transform.SetParent(explorationCamera.transform, false);
            dustParticles = dustObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = dustParticles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 12.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.032f);
            main.startColor = new Color(0.86f, 0.48f, 0.27f, 0.075f);
            main.maxParticles = 450;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = dustParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0.0f, 3.0f, 24.0f);
            shape.scale = new Vector3(50.0f, 14.0f, 24.0f);
            ParticleSystemRenderer renderer = dustObject.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material material = new(shader) { name = "Mars Airborne Dust" };
                material.color = new Color(0.92f, 0.53f, 0.30f, 0.075f);
                renderer.sharedMaterial = material;
            }
            dustParticles.Play();
        }

        private void OnGUI()
        {
            headingStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.79f, 0.62f) }
            };
            labelStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = Color.white }
            };

            float x = Screen.width - 368.0f;
            GUI.Box(new Rect(x, 18, 350, 222), GUIContent.none);
            GUI.Label(new Rect(x + 16, 26, 320, 25), "JEZERO CONDITIONS", headingStyle);
            GUI.Label(new Rect(x + 16, 55, 150, 22), $"Solar time  {solarTimeHours:00.0} h", labelStyle);
            solarTimeHours = GUI.HorizontalSlider(new Rect(x + 172, 61, 158, 18),
                solarTimeHours, 0.0f, 24.0f);
            GUI.Label(new Rect(x + 16, 87, 150, 22),
                dustEnabled ? $"Dust  {dustOpacity:0.00}" : "Dust  disabled", labelStyle);
            if (dustEnabled)
            {
                dustOpacity = GUI.HorizontalSlider(new Rect(x + 172, 93, 158, 18),
                    dustOpacity, 0.0f, 1.0f);
            }
            GUI.Label(new Rect(x + 16, 119, 150, 22), $"Wind  {windSpeedMetresPerSecond:0} m/s", labelStyle);
            windSpeedMetresPerSecond = GUI.HorizontalSlider(new Rect(x + 172, 125, 158, 18),
                windSpeedMetresPerSecond, 0.0f, 30.0f);
            GUI.Label(new Rect(x + 16, 151, 320, 20), "Keys: T time   [ ] dust   , . wind", labelStyle);
            GUI.Label(new Rect(x + 16, 177, 160, 22),
                $"Relief  {verticalExaggeration:0.0}x{(verticalExaggeration <= 1.01f ? " (true scale)" : "")}", labelStyle);
            verticalExaggeration = GUI.HorizontalSlider(new Rect(x + 172, 183, 158, 18),
                verticalExaggeration, 1.0f, 4.0f);
            GUI.Label(new Rect(x + 16, 203, 320, 20), "X/L2 cycles relief; keep 1x for physical accuracy", labelStyle);
        }
    }
}
