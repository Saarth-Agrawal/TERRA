using TERRA.Terrain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TERRA.CameraControl
{
    [RequireComponent(typeof(Camera))]
    public sealed class MarsGlobeOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private MarsGlobe globe;
        [SerializeField, Min(0.01f)] private float orbitSensitivity = 0.32f;
        [SerializeField, Min(1.0f)] private float gamepadOrbitSensitivity = 95.0f;
        [SerializeField, Range(0.5f, 0.995f)] private float zoomStep = 0.975f;
        [SerializeField, Min(1.0f)] private float distance = 255.0f;
        [SerializeField] private float yawDegrees = 220.0f;
        [SerializeField] private float pitchDegrees = 18.0f;

        private GUIStyle titleStyle;
        private GUIStyle instructionStyle;
        private int inputWarmupFrames;

        public void Configure(Transform orbitTarget, MarsGlobe marsGlobe)
        {
            target = orbitTarget;
            globe = marsGlobe;
            ApplyTransform();
        }

        private void Start()
        {
            inputWarmupFrames = 3;
            ClampOrbit();
            ApplyTransform();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool acceptPointerInput = inputWarmupFrames <= 0;
            if (inputWarmupFrames > 0) inputWarmupFrames--;

            if (mouse != null && acceptPointerInput)
            {
                if (mouse.leftButton.isPressed || mouse.middleButton.isPressed ||
                    mouse.rightButton.isPressed)
                {
                    Vector2 delta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 120.0f);
                    yawDegrees += delta.x * orbitSensitivity;
                    pitchDegrees = Mathf.Clamp(pitchDegrees - delta.y * orbitSensitivity, -88.0f, 88.0f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    distance *= scroll > 0.0f ? zoomStep : 1.0f / zoomStep;
                }
            }

            if (keyboard != null)
            {
                float keyboardOrbit = 55.0f * Time.unscaledDeltaTime;
                if (keyboard.leftArrowKey.isPressed) yawDegrees -= keyboardOrbit;
                if (keyboard.rightArrowKey.isPressed) yawDegrees += keyboardOrbit;
                if (keyboard.upArrowKey.isPressed) pitchDegrees += keyboardOrbit;
                if (keyboard.downArrowKey.isPressed) pitchDegrees -= keyboardOrbit;
                pitchDegrees = Mathf.Clamp(pitchDegrees, -88.0f, 88.0f);

                if (keyboard.jKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("JezeroTerrain");
                    return;
                }

                if (keyboard.rKey.wasPressedThisFrame)
                {
                    ResetView();
                }
            }

            if (gamepad != null)
            {
                Vector2 orbitInput = gamepad.rightStick.ReadValue();
                yawDegrees += orbitInput.x * gamepadOrbitSensitivity * Time.unscaledDeltaTime;
                pitchDegrees = Mathf.Clamp(
                    pitchDegrees - (orbitInput.y * gamepadOrbitSensitivity * Time.unscaledDeltaTime),
                    -88.0f,
                    88.0f);
            }

            if (((keyboard != null && keyboard.xKey.wasPressedThisFrame) ||
                 (gamepad != null && gamepad.leftTrigger.wasPressedThisFrame)) && globe != null)
            {
                globe.ToggleElevationScale();
            }

            if (gamepad != null && gamepad.rightTrigger.wasPressedThisFrame)
            {
                SceneManager.LoadScene("JezeroTerrain");
                return;
            }

            ClampOrbit();
            ApplyTransform();
        }

        public void ResetView()
        {
            distance = 255.0f;
            yawDegrees = 220.0f;
            pitchDegrees = 18.0f;
            ClampOrbit();
            ApplyTransform();
        }

        private void ClampOrbit()
        {
            float radius = globe == null ? 100.0f : globe.PresentationRadius;
            distance = Mathf.Clamp(distance, radius + 7.0f, radius * 8.0f);
            pitchDegrees = Mathf.Clamp(pitchDegrees, -88.0f, 88.0f);
        }

        private void ApplyTransform()
        {
            if (target == null) return;
            Quaternion orbit = Quaternion.Euler(pitchDegrees, yawDegrees, 0.0f);
            transform.position = target.position + orbit * (Vector3.back * distance);
            transform.LookAt(target.position, Vector3.up);
        }

        private void OnGUI()
        {
            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.78f, 0.58f) }
            };
            instructionStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.92f, 0.92f, 0.92f) }
            };

            GUI.Box(new Rect(18, 18, 520, 112), GUIContent.none);
            GUI.Label(new Rect(32, 27, 380, 30), "T.E.R.R.A. — GLOBAL MARS", titleStyle);
            GUI.Label(new Rect(32, 61, 490, 24), "Drag/right stick: orbit    Scroll: zoom    R: reset    J/R2: Jezero surface", instructionStyle);
            string scale = globe == null ? "—" : $"{globe.ElevationExaggeration:0.#}×";
            GUI.Label(new Rect(32, 87, 430, 24), $"MOLA elevation: {scale}    X/L2: toggle true 1× / visible 5×", instructionStyle);
        }
    }
}
