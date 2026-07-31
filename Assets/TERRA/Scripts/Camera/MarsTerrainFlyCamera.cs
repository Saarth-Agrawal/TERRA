using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TERRA.Rover;

namespace TERRA.CameraControl
{
    [RequireComponent(typeof(Camera))]
    public sealed class MarsTerrainFlyCamera : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float walkSpeed = 65.0f;
        [SerializeField, Min(0.1f)] private float flySpeed = 65.0f;
        [SerializeField, Min(1.0f)] private float fastMultiplier = 4.0f;
        [SerializeField, Min(0.01f)] private float lookSensitivity = 0.18f;
        [SerializeField, Min(1.0f)] private float gamepadLookSensitivity = 140.0f;
        [SerializeField, Min(0.1f)] private float scrollSensitivity = 8.0f;
        [SerializeField, Min(0.1f)] private float eyeHeight = 4.0f;
        [SerializeField] private bool groundMode;

        private float yaw;
        private float pitch;
        private float heightAboveGround;
        private GUIStyle headingStyle;
        private GUIStyle labelStyle;

        public bool IsGroundMode => groundMode;

        public void SetGroundMode(bool enabled)
        {
            groundMode = enabled;
            if (groundMode) SnapToGround();
            else UpdateHeightAboveGround();
            LockCursor();
        }

        private void OnEnable()
        {
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x > 180.0f ? euler.x - 360.0f : euler.x;
        }

        private void Start()
        {
            if (groundMode)
            {
                SnapToGround();
            }
            else UpdateHeightAboveGround();

            LockCursor();
        }

        private void OnDisable()
        {
            ReleaseCursor();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad gamepad = Gamepad.current;

            if ((keyboard != null && keyboard.gKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.rightTrigger.wasPressedThisFrame))
            {
                ReleaseCursor();
                SceneManager.LoadScene("MarsGlobe");
                return;
            }

            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
            {
                groundMode = !groundMode;
                LockCursor();
            }
            if (keyboard != null && keyboard.digit1Key.wasPressedThisFrame) GoToLandingSite();
            if (keyboard != null && keyboard.digit2Key.wasPressedThisFrame) GoToHiRiseSurvey();
            if (keyboard != null && keyboard.digit3Key.wasPressedThisFrame) GoToRegionalSurvey();

            if (gamepad != null)
            {
                if (gamepad.dpad.right.wasPressedThisFrame || gamepad.dpad.up.wasPressedThisFrame)
                    CycleExplorerMode(1);
                else if (gamepad.dpad.left.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame)
                    CycleExplorerMode(-1);
            }

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                ReleaseCursor();
            }
            else if (mouse != null && Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }

            if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
            {
                Vector2 lookDelta = mouse.delta.ReadValue();
                // Minecraft-style first-person look in both ground and flight modes:
                // the cursor stays centred and no mouse button needs to be held.
                yaw += lookDelta.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - lookDelta.y * lookSensitivity, -89.0f, 89.0f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0.0f);
            }
            if (Cursor.lockState == CursorLockMode.Locked && gamepad != null)
            {
                Vector2 lookInput = gamepad.rightStick.ReadValue();
                yaw += lookInput.x * gamepadLookSensitivity * Time.unscaledDeltaTime;
                pitch = Mathf.Clamp(
                    pitch - (lookInput.y * gamepadLookSensitivity * Time.unscaledDeltaTime),
                    -89.0f,
                    89.0f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0.0f);
            }

            Vector2 gamepadMove = gamepad == null ? Vector2.zero : gamepad.leftStick.ReadValue();
            float strafe = StrongerInput(
                keyboard == null ? 0.0f : Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed),
                gamepadMove.x);
            float forward = StrongerInput(
                keyboard == null ? 0.0f : Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed),
                gamepadMove.y);
            Vector3 movement;
            float speed = groundMode ? walkSpeed : flySpeed;
            if (groundMode)
            {
                Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                movement = (flatRight * strafe) + (flatForward * forward);
            }
            else
            {
                movement = transform.TransformDirection(new Vector3(
                    strafe,
                    keyboard == null ? 0.0f : Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed),
                    forward));
            }
            if ((keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)) ||
                (gamepad != null && gamepad.buttonSouth.isPressed))
            {
                speed *= fastMultiplier;
            }

            transform.position += movement.normalized * speed * Time.unscaledDeltaTime;
            if (!groundMode)
            {
                float scroll = mouse == null ? 0.0f : mouse.scroll.ReadValue().y / 120.0f;
                transform.position += transform.forward * scroll * scrollSensitivity;
            }

            if (groundMode) SnapToGround();
            else UpdateHeightAboveGround();
        }

        private void CycleExplorerMode(int direction)
        {
            int currentMode = groundMode ? 0 : 1;
            int nextMode = (currentMode + direction + 3) % 3;
            if (nextMode == 2)
            {
                RoverDriveController rover = FindFirstObjectByType<RoverDriveController>();
                rover?.ActivateRoverCamera();
                return;
            }

            SetGroundMode(nextMode == 0);
        }

        private void GoToLandingSite()
        {
            groundMode = true;
            LockCursor();
            transform.position = new Vector3(0.0f, 20.0f, -120.0f);
            // A modest downward pitch keeps nearby rocks and ripples visible while retaining
            // enough horizon for orientation, like a rover mast camera rather than a level eye.
            SetLookDirection(new Vector3(0.0f, -73.0f, 45.0f));
            SnapToGround();
        }

        private void GoToHiRiseSurvey()
        {
            groundMode = false;
            LockCursor();
            transform.position = new Vector3(0.0f, 330.0f, -390.0f);
            SetLookDirection(Vector3.zero);
            UpdateHeightAboveGround();
        }

        private void GoToRegionalSurvey()
        {
            groundMode = false;
            LockCursor();
            transform.position = new Vector3(0.0f, 24500.0f, -24500.0f);
            SetLookDirection(Vector3.zero);
            UpdateHeightAboveGround();
        }

        private void SetLookDirection(Vector3 target)
        {
            transform.LookAt(target);
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x > 180.0f ? euler.x - 360.0f : euler.x;
        }

        private void SnapToGround()
        {
            Vector3 rayOrigin = transform.position + (Vector3.up * 1200.0f);
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 5000.0f))
            {
                transform.position = new Vector3(transform.position.x, hit.point.y + eyeHeight,
                    transform.position.z);
                heightAboveGround = eyeHeight;
            }
        }

        private void UpdateHeightAboveGround()
        {
            Vector3 rayOrigin = transform.position + (Vector3.up * 1200.0f);
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 70000.0f))
                heightAboveGround = Mathf.Max(0.0f, transform.position.y - hit.point.y);
            else
                heightAboveGround = transform.position.y;
        }

        private void OnGUI()
        {
            headingStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.79f, 0.62f) }
            };
            labelStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = Color.white }
            };
            float y = Screen.height - 142.0f;
            GUI.Box(new Rect(18, y, 590, 124), GUIContent.none);
            GUI.Label(new Rect(34, y + 9, 460, 25), "JEZERO SURFACE EXPLORATION", headingStyle);
            GUI.Label(new Rect(34, y + 38, 460, 22),
                $"Mode: {(groundMode ? "GROUND" : "FLIGHT")}    Local position: {transform.position.x:0} E, {transform.position.z:0} N", labelStyle);
            GUI.Label(new Rect(34, y + 62, 460, 22),
                $"Height above terrain: {heightAboveGround:0.0} m    Data: Jezero CTX regional terrain", labelStyle);
            GUI.Label(new Rect(34, y + 86, 560, 22),
                "DS4: D-pad modes   left stick move   right stick look   R2 globe", labelStyle);
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1.0f : 0.0f) - (negative ? 1.0f : 0.0f);
        }

        private static float StrongerInput(float first, float second)
        {
            return Mathf.Abs(second) > Mathf.Abs(first) ? second : first;
        }
    }
}
