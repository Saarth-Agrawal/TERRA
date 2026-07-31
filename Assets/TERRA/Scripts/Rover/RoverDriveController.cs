using System.Collections;
using TERRA.CameraControl;
using TERRA.Terrain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TERRA.Rover
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class RoverDriveController : MonoBehaviour
    {
        // The lowest point of the imported CAD tyres is 0.24325 m below the
        // rover origin. Sink the rigid tread 6 mm into the loose visual regolith
        // to represent tyre/soil compression and remove a visible contact gap.
        private const float RoverRootToTyreContactMetres = 0.23725f;

        [Header("Drive")]
        [SerializeField, Min(0.05f)] private float maximumSpeedMetresPerSecond = 1.25f;
        [SerializeField, Min(1.0f)] private float fastSpeedMultiplier = 2.0f;
        [SerializeField, Min(0.1f)] private float driveAcceleration = 3.2f;
        [SerializeField, Min(0.1f)] private float brakingAcceleration = 7.0f;
        [SerializeField, Range(10.0f, 120.0f)] private float maximumTurnRateDegrees = 55.0f;
        [SerializeField, Min(0.1f)] private float steeringResponse = 4.5f;
        [SerializeField, Min(0.1f)] private float steeringInputRate = 3.0f;
        [SerializeField, Min(0.1f)] private float steeringReturnRate = 4.5f;
        [SerializeField, Min(0.1f)] private float lateralGrip = 5.5f;

        [Header("Spawn")]
        // A broad CTX summit at source sample column 106, row 357. It is about
        // 1,049 m above the landing-site reference with a 3.9 degree local slope.
        [SerializeField] private Vector2 peakSpawnLocalCoordinates =
            new(-8710.8f, -12135.4f);

        [Header("Traction and passive resistance")]
        [SerializeField, Range(0.0f, 0.2f)] private float rollingResistanceCoefficient = 0.035f;
        [SerializeField, Min(0.0f)] private float passiveMotorHoldAcceleration = 2.0f;
        [SerializeField, Min(0.0f)] private float passiveMotorDamping = 4.0f;

        [Header("Six-point suspension")]
        [SerializeField, Min(0.05f)] private float suspensionRestLength = 0.23935f;
        [SerializeField, Min(1.0f)] private float springStrength = 850.0f;
        [SerializeField, Min(0.1f)] private float springDamper = 45.0f;
        [SerializeField] private LayerMask driveableSurfaces = ~0;

        [Header("Rover camera")]
        [SerializeField] private bool startWithRoverCamera = true;
        [SerializeField] private Vector3 roverCameraPivotLocalPosition =
            new(0.0f, 0.34f, 0.0f);
        [SerializeField, Min(0.5f)] private float roverCameraDistance = 2.2f;
        [SerializeField, Min(0.25f)] private float roverCameraMinimumDistance = 0.8f;
        [SerializeField, Min(0.5f)] private float roverCameraMaximumDistance = 8.0f;
        [SerializeField, Min(0.01f)] private float roverCameraZoomSensitivity = 0.35f;
        [SerializeField, Min(0.01f)] private float roverCameraCollisionRadius = 0.12f;
        [SerializeField, Min(0.01f)] private float roverLookSensitivity = 0.18f;
        [SerializeField, Range(-80.0f, 80.0f)] private float initialCameraPitch = 16.0f;

        [Header("Gamepad")]
        [Tooltip("Ignore small stick movement caused by controller drift.")]
        [SerializeField, Range(0.0f, 0.5f)] private float gamepadDeadZone = 0.15f;
        [SerializeField, Min(1.0f)] private float gamepadLookSensitivity = 140.0f;

        private static readonly Vector3[] SuspensionPoints =
        {
            new(-0.235f, 0.0f, 0.285f),
            new( 0.235f, 0.0f, 0.285f),
            new(-0.235f, 0.0f, 0.0f),
            new( 0.235f, 0.0f, 0.0f),
            new(-0.235f, 0.0f, -0.285f),
            new( 0.235f, 0.0f, -0.285f)
        };

        private readonly RaycastHit[] raycastHits = new RaycastHit[24];
        private readonly RaycastHit[] cameraRaycastHits = new RaycastHit[24];
        private readonly RaycastHit[] suspensionGroundHits = new RaycastHit[6];
        private readonly bool[] suspensionGrounded = new bool[6];
        private Rigidbody body;
        private RoverVisualMechanism visualMechanism;
        private Camera roverCamera;
        private MarsTerrainFlyCamera flyCamera;
        private Transform driveSurfaceRoot;
        private Vector3 resetPosition;
        private Quaternion resetRotation;
        private Vector3 averageGroundNormal = Vector3.up;
        private float throttleInput;
        private float steeringInput;
        private bool brakeInput;
        private bool fastInput;
        private bool roverCameraEnabled;
        private float roverCameraYawOffset;
        private float roverCameraPitch;
        private bool selfTestActive;
        private float selfTestStartedAt;
        private float selfTestMaximumSpeed;
        private float selfTestMaximumReverseSpeed;
        private float selfTestMinimumBrakingSpeed;
        private float selfTestMaximumHeadingChange;
        private int selfTestMinimumGroundedWheels;
        private Vector3 selfTestStartPosition;
        private Quaternion selfTestStartRotation;
        private int groundedWheels;
        private GUIStyle headingStyle;
        private GUIStyle labelStyle;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 12.0f;
            body.linearDamping = 0.08f;
            body.angularDamping = 1.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.maxAngularVelocity = 4.0f;
            body.centerOfMass = new Vector3(0.0f, 0.035f, 0.0f);
            body.isKinematic = true;
            visualMechanism = GetComponent<RoverVisualMechanism>();
            if (visualMechanism == null)
            {
                visualMechanism = gameObject.AddComponent<RoverVisualMechanism>();
            }

            BoxCollider chassis = GetComponent<BoxCollider>();
            chassis.center = new Vector3(0.0f, 0.055f, 0.0f);
            chassis.size = new Vector3(0.27f, 0.20f, 0.52f);

            resetPosition = transform.position;
            resetRotation = transform.rotation;
            roverCamera = Camera.main;
            if (roverCamera != null)
            {
                flyCamera = roverCamera.GetComponent<MarsTerrainFlyCamera>();
            }
        }

        private IEnumerator Start()
        {
            JezeroEnvironmentController environment =
                FindFirstObjectByType<JezeroEnvironmentController>();
            environment?.SetDustEnabled(false);

            // Terrain meshes are generated by their own Start methods. Wait one
            // frame, then use the same highest-surface rule as the walking camera.
            yield return null;
            SnapToPlayableSurface();
            visualMechanism.Initialize();
            body.isKinematic = false;
            body.WakeUp();

            if (startWithRoverCamera)
            {
                SetRoverCamera(true);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad gamepad = Gamepad.current;
            bool keyboardCanDrive = roverCameraEnabled && keyboard != null;
            bool gamepadCanDrive = roverCameraEnabled && gamepad != null;

            float keyboardThrottle = keyboardCanDrive
                ? Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed)
                : 0.0f;
            float keyboardSteering = keyboardCanDrive
                ? Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed)
                : 0.0f;
            Vector2 leftStick = gamepadCanDrive
                ? ApplyDeadZone(gamepad.leftStick.ReadValue(), gamepadDeadZone)
                : Vector2.zero;
            float gamepadThrottle = leftStick.y;
            throttleInput = roverCameraEnabled
                ? StrongerInput(keyboardThrottle, gamepadThrottle)
                : 0.0f;
            float targetSteeringInput = roverCameraEnabled
                ? StrongerInput(keyboardSteering, leftStick.x)
                : 0.0f;
            float steeringRate = Mathf.Abs(targetSteeringInput) < Mathf.Abs(steeringInput)
                ? steeringReturnRate
                : steeringInputRate;
            steeringInput = Mathf.MoveTowards(
                steeringInput,
                targetSteeringInput,
                steeringRate * Time.unscaledDeltaTime);
            brakeInput = roverCameraEnabled &&
                         ((keyboard != null && keyboard.spaceKey.isPressed) ||
                          (gamepad != null && gamepad.buttonEast.isPressed));
            fastInput = roverCameraEnabled &&
                        ((keyboard != null &&
                          (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)) ||
                         (gamepad != null && gamepad.buttonSouth.isPressed));

            if ((keyboard != null && keyboard.cKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.startButton.wasPressedThisFrame))
            {
                SetRoverCamera(!roverCameraEnabled);
            }
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                ResetRover();
            }
            if (((keyboard != null && keyboard.pKey.wasPressedThisFrame) ||
                 (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame)) && !selfTestActive)
            {
                BeginDriveSelfTest();
            }
            if (gamepad != null && gamepad.rightTrigger.wasPressedThisFrame)
            {
                ReleaseCursor();
                SceneManager.LoadScene("MarsGlobe");
                return;
            }
            if (gamepad != null)
            {
                if (gamepad.dpad.left.wasPressedThisFrame)
                    SelectExplorerMode(ExplorerMode.Walk);
                else if (gamepad.dpad.up.wasPressedThisFrame)
                    SelectExplorerMode(ExplorerMode.Flight);
                else if (gamepad.dpad.right.wasPressedThisFrame)
                    SelectExplorerMode(ExplorerMode.Rover);
                else if (gamepad.dpad.down.wasPressedThisFrame)
                    SelectExplorerMode(ExplorerMode.Walk);
            }

            if (selfTestActive)
            {
                UpdateDriveSelfTest();
            }

            if (roverCameraEnabled && mouse != null)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                {
                    ReleaseCursor();
                }
                else if (Cursor.lockState != CursorLockMode.Locked &&
                         mouse.leftButton.wasPressedThisFrame)
                {
                    LockCursor();
                }

                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 lookDelta = mouse.delta.ReadValue();
                    roverCameraYawOffset += lookDelta.x * roverLookSensitivity;
                    roverCameraPitch = Mathf.Clamp(
                        roverCameraPitch - (lookDelta.y * roverLookSensitivity),
                        -89.0f,
                        89.0f);
                }

                float zoom = mouse.scroll.ReadValue().y / 120.0f;
                roverCameraDistance = Mathf.Clamp(
                    roverCameraDistance - (zoom * roverCameraZoomSensitivity),
                    roverCameraMinimumDistance,
                    roverCameraMaximumDistance);
            }

            if (roverCameraEnabled && gamepad != null)
            {
                Vector2 lookInput = ApplyDeadZone(gamepad.rightStick.ReadValue(), gamepadDeadZone);
                roverCameraYawOffset += lookInput.x * gamepadLookSensitivity * Time.unscaledDeltaTime;
                roverCameraPitch = Mathf.Clamp(
                    roverCameraPitch - (lookInput.y * gamepadLookSensitivity * Time.unscaledDeltaTime),
                    -89.0f,
                    89.0f);

            }
        }

        private void FixedUpdate()
        {
            groundedWheels = 0;
            averageGroundNormal = Vector3.zero;
            Vector3 roverUp = transform.up;

            for (int wheelIndex = 0; wheelIndex < SuspensionPoints.Length; wheelIndex++)
            {
                Vector3 localPoint = SuspensionPoints[wheelIndex];
                Vector3 anchor = transform.TransformPoint(localPoint);
                if (!TryGroundHit(anchor, -roverUp, suspensionRestLength + 0.12f,
                        out RaycastHit hit))
                {
                    suspensionGrounded[wheelIndex] = false;
                    continue;
                }

                suspensionGrounded[wheelIndex] = true;
                suspensionGroundHits[wheelIndex] = hit;
                groundedWheels++;
                averageGroundNormal += hit.normal;
                float compression = Mathf.Clamp01(
                    (suspensionRestLength - hit.distance) / suspensionRestLength);
                float pointVelocity = Vector3.Dot(body.GetPointVelocity(anchor), roverUp);
                float suspensionAcceleration =
                    (compression * springStrength / body.mass) -
                    (pointVelocity * springDamper / body.mass);
                body.AddForceAtPosition(
                    roverUp * Mathf.Max(0.0f, suspensionAcceleration),
                    anchor,
                    ForceMode.Acceleration);
            }

            if (groundedWheels == 0) return;
            averageGroundNormal.Normalize();
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, averageGroundNormal).normalized;
            Vector3 right = Vector3.Cross(averageGroundNormal, forward).normalized;

            if (selfTestActive)
            {
                selfTestMaximumSpeed = Mathf.Max(selfTestMaximumSpeed, body.linearVelocity.magnitude);
                selfTestMinimumGroundedWheels = Mathf.Min(
                    selfTestMinimumGroundedWheels, groundedWheels);
                selfTestMaximumHeadingChange = Mathf.Max(selfTestMaximumHeadingChange,
                    Quaternion.Angle(selfTestStartRotation, transform.rotation));
                float testElapsed = Time.time - selfTestStartedAt;
                float longitudinalSpeed = Vector3.Dot(body.linearVelocity, forward);
                if (testElapsed >= 4.5f && testElapsed < 5.3f)
                {
                    selfTestMinimumBrakingSpeed = Mathf.Min(
                        selfTestMinimumBrakingSpeed, body.linearVelocity.magnitude);
                }
                if (testElapsed >= 5.3f && testElapsed < 7.1f)
                {
                    selfTestMaximumReverseSpeed = Mathf.Max(
                        selfTestMaximumReverseSpeed, -longitudinalSpeed);
                }
            }

            float forwardSpeed = Vector3.Dot(body.linearVelocity, forward);
            float speedLimit = maximumSpeedMetresPerSecond *
                               (fastInput ? fastSpeedMultiplier : 1.0f);
            float targetSpeed = brakeInput ? 0.0f : throttleInput * speedLimit;
            float response = brakeInput ? brakingAcceleration : driveAcceleration;
            float requestedAcceleration = Mathf.Clamp(
                (targetSpeed - forwardSpeed) * 3.0f,
                -response,
                response);
            body.AddForce(forward * requestedAcceleration, ForceMode.Acceleration);

            float lateralSpeed = Vector3.Dot(body.linearVelocity, right);
            body.AddForce(-right * lateralSpeed * lateralGrip, ForceMode.Acceleration);
            ApplyPassiveResistance();

            float currentYawRate = Vector3.Dot(body.angularVelocity, averageGroundNormal);
            float targetYawRate = steeringInput * maximumTurnRateDegrees * Mathf.Deg2Rad;
            float yawAcceleration = (targetYawRate - currentYawRate) * steeringResponse;
            body.AddTorque(averageGroundNormal * yawAcceleration, ForceMode.Acceleration);

            if (brakeInput)
            {
                body.AddForce(-body.linearVelocity * 2.0f, ForceMode.Acceleration);
                body.AddTorque(-body.angularVelocity * 2.0f, ForceMode.Acceleration);
            }
        }

        private void ApplyPassiveResistance()
        {
            Vector3 surfaceVelocity = Vector3.ProjectOnPlane(
                body.linearVelocity, averageGroundNormal);
            float surfaceSpeed = surfaceVelocity.magnitude;
            if (surfaceSpeed > 0.0001f)
            {
                float normalGravity = Mathf.Abs(
                    Vector3.Dot(Physics.gravity, averageGroundNormal));
                float resistanceAcceleration = Mathf.Min(
                    rollingResistanceCoefficient * normalGravity,
                    surfaceSpeed / Time.fixedDeltaTime);
                body.AddForce(
                    -surfaceVelocity.normalized * resistanceAcceleration,
                    ForceMode.Acceleration);
            }

            // The OSR's geared drive motors resist being back-driven when no
            // motion is commanded. Counter the component of gravity along the
            // terrain, up to the configured holding torque, and damp any creep.
            if (Mathf.Abs(throttleInput) > 0.01f || brakeInput) return;
            Vector3 slopeGravity = Vector3.ProjectOnPlane(
                Physics.gravity, averageGroundNormal);
            body.AddForce(
                -Vector3.ClampMagnitude(slopeGravity, passiveMotorHoldAcceleration),
                ForceMode.Acceleration);
            body.AddForce(
                -surfaceVelocity * passiveMotorDamping,
                ForceMode.Acceleration);
        }

        private void LateUpdate()
        {
            if (visualMechanism != null && visualMechanism.IsInitialized)
            {
                float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
                float yawRate = Vector3.Dot(body.angularVelocity, transform.up);
                visualMechanism.UpdateMechanism(
                    suspensionGroundHits,
                    suspensionGrounded,
                    forwardSpeed,
                    yawRate,
                    steeringInput,
                    Time.deltaTime);
            }

            if (!roverCameraEnabled || roverCamera == null) return;

            Vector3 pivot = transform.TransformPoint(roverCameraPivotLocalPosition);
            Quaternion viewRotation = Quaternion.Euler(
                roverCameraPitch,
                transform.eulerAngles.y + roverCameraYawOffset,
                0.0f);
            Vector3 cameraDirection = -(viewRotation * Vector3.forward);
            float availableDistance = FindCameraDistance(pivot, cameraDirection);
            roverCamera.transform.SetPositionAndRotation(
                pivot + (cameraDirection * availableDistance),
                viewRotation);
        }

        private float FindCameraDistance(Vector3 pivot, Vector3 cameraDirection)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                pivot,
                roverCameraCollisionRadius,
                cameraDirection,
                cameraRaycastHits,
                roverCameraDistance,
                driveableSurfaces,
                QueryTriggerInteraction.Ignore);
            float nearestDistance = roverCameraDistance;
            for (int index = 0; index < hitCount; index++)
            {
                RaycastHit candidate = cameraRaycastHits[index];
                if (candidate.collider == null || candidate.rigidbody == body ||
                    candidate.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                nearestDistance = Mathf.Min(
                    nearestDistance,
                    Mathf.Max(roverCameraMinimumDistance, candidate.distance - 0.05f));
            }
            return nearestDistance;
        }

        private bool TryGroundHit(Vector3 origin, Vector3 direction, float distance,
            out RaycastHit groundHit)
        {
            int hitCount = Physics.RaycastNonAlloc(origin, direction, raycastHits, distance,
                driveableSurfaces, QueryTriggerInteraction.Ignore);
            float nearestDistance = float.PositiveInfinity;
            groundHit = default;
            bool found = false;
            for (int index = 0; index < hitCount; index++)
            {
                RaycastHit candidate = raycastHits[index];
                if (candidate.collider == null || candidate.rigidbody == body ||
                    candidate.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (driveSurfaceRoot != null &&
                    !candidate.collider.transform.IsChildOf(driveSurfaceRoot))
                {
                    continue;
                }
                if (candidate.distance >= nearestDistance) continue;
                nearestDistance = candidate.distance;
                groundHit = candidate;
                found = true;
            }
            return found;
        }

        private void SnapToPlayableSurface()
        {
            // MarsTerrainFlyCamera.SnapToGround casts from 1,200 metres above and
            // uses the first surface below it. Starting well above every local
            // mesh and selecting the highest valid hit gives the rover precisely
            // the same playable surface, without relying on terrain object names.
            Vector3 summitPosition = transform.position;
            summitPosition.x = peakSpawnLocalCoordinates.x;
            summitPosition.z = peakSpawnLocalCoordinates.y;
            body.position = summitPosition;
            transform.position = summitPosition;

            Physics.SyncTransforms();
            if (!TryFindHighestSurface(summitPosition.x, summitPosition.z,
                    out RaycastHit selectedHit))
            {
                Debug.LogError(
                    "Cannot place rover: no playable terrain collider exists below it.");
                return;
            }

            JezeroTerrain highResolutionTerrain =
                selectedHit.collider.GetComponentInParent<JezeroTerrain>();
            JezeroContextTerrain contextTerrain =
                selectedHit.collider.GetComponentInParent<JezeroContextTerrain>();
            driveSurfaceRoot = highResolutionTerrain != null
                ? highResolutionTerrain.transform
                : contextTerrain != null
                    ? contextTerrain.transform
                    : selectedHit.collider.transform.root;

            SeatBodyOnSurface(selectedHit);
            Vector3 position = body.position;
            resetPosition = position;
            resetRotation = transform.rotation;
            Debug.Log(
                $"Placed rover at the CTX summit ({position.x:0.0}, {position.z:0.0}) on " +
                $"'{selectedHit.collider.name}' at elevation {selectedHit.point.y:0.00} m; " +
                $"rover root elevation is {position.y:0.00} m.");
        }

        public void ReseatAfterTerrainReliefChange()
        {
            if (body == null || driveSurfaceRoot == null) return;

            Physics.SyncTransforms();
            Vector3 previousPosition = body.position;
            if (!TryFindHighestSurface(previousPosition.x, previousPosition.z,
                    out RaycastHit surfaceHit))
            {
                Debug.LogWarning(
                    "Relief changed, but no collider was found beneath the rover. " +
                    "Returning to the last safe rover position.");
                ResetRover();
                return;
            }

            // A relief change can move the summit by kilometres because the CTX
            // mesh uses real elevations. Teleport the rigidbody with the collider
            // update and discard the now-invalid momentum so it cannot tunnel.
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            SeatBodyOnSurface(surfaceHit);
            resetPosition = body.position;
            resetRotation = transform.rotation;
            Physics.SyncTransforms();
            body.WakeUp();

            if (selfTestActive)
            {
                selfTestActive = false;
                Debug.Log("Rover drive self-test cancelled because terrain relief changed.");
            }
        }

        private void SeatBodyOnSurface(RaycastHit surfaceHit)
        {
            Vector3 surfaceNormal = surfaceHit.normal.normalized;
            Vector3 surfaceForward = Vector3.ProjectOnPlane(transform.forward, surfaceNormal);
            if (surfaceForward.sqrMagnitude < 0.0001f)
            {
                surfaceForward = Vector3.ProjectOnPlane(transform.right, surfaceNormal);
            }

            Quaternion surfaceRotation = Quaternion.LookRotation(
                surfaceForward.normalized, surfaceNormal);
            Vector3 surfacePosition =
                surfaceHit.point + (surfaceNormal * RoverRootToTyreContactMetres);
            body.rotation = surfaceRotation;
            transform.rotation = surfaceRotation;
            body.position = surfacePosition;
            transform.position = surfacePosition;
        }

        private bool TryFindHighestSurface(float x, float z, out RaycastHit selectedHit)
        {
            Ray ray = new(new Vector3(x, 50000.0f, z), Vector3.down);
            RaycastHit[] hits = Physics.RaycastAll(
                ray, 100000.0f, driveableSurfaces, QueryTriggerInteraction.Ignore);
            selectedHit = default;
            float highestSurface = float.NegativeInfinity;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (driveSurfaceRoot != null &&
                    !hit.collider.transform.IsChildOf(driveSurfaceRoot))
                {
                    continue;
                }
                if (hit.point.y <= highestSurface) continue;
                highestSurface = hit.point.y;
                selectedHit = hit;
            }
            return selectedHit.collider != null;
        }

        public void ActivateRoverCamera()
        {
            SetRoverCamera(true);
        }

        private enum ExplorerMode
        {
            Walk,
            Flight,
            Rover
        }

        private void SelectExplorerMode(ExplorerMode mode)
        {
            if (mode == ExplorerMode.Rover)
            {
                SetRoverCamera(true);
                return;
            }

            SetRoverCamera(false);
            flyCamera?.SetGroundMode(mode == ExplorerMode.Walk);
        }

        private void SetRoverCamera(bool enabled)
        {
            roverCameraEnabled = enabled;
            if (flyCamera != null)
            {
                flyCamera.enabled = !enabled;
            }
            if (enabled)
            {
                roverCameraYawOffset = 0.0f;
                roverCameraPitch = initialCameraPitch;
                LockCursor();
            }
            else
            {
                ReleaseCursor();
            }
        }

        private void ResetRover()
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = resetPosition + (Vector3.up * 0.25f);
            body.rotation = resetRotation;
            body.Sleep();
        }

        private void BeginDriveSelfTest()
        {
            selfTestActive = true;
            selfTestStartedAt = Time.time;
            selfTestStartPosition = transform.position;
            selfTestStartRotation = transform.rotation;
            selfTestMaximumSpeed = 0.0f;
            selfTestMaximumReverseSpeed = 0.0f;
            selfTestMinimumBrakingSpeed = float.PositiveInfinity;
            selfTestMaximumHeadingChange = 0.0f;
            selfTestMinimumGroundedWheels = 6;
            SetRoverCamera(true);
            Debug.Log("Rover drive self-test started.");
        }

        private void UpdateDriveSelfTest()
        {
            float elapsed = Time.time - selfTestStartedAt;
            fastInput = false;
            brakeInput = false;
            if (elapsed < 0.5f)
            {
                throttleInput = 0.0f;
                steeringInput = 0.0f;
                brakeInput = true;
            }
            else if (elapsed < 2.8f)
            {
                throttleInput = 1.0f;
                steeringInput = 0.0f;
            }
            else if (elapsed < 4.5f)
            {
                throttleInput = 0.75f;
                steeringInput = 0.65f;
            }
            else if (elapsed < 5.3f)
            {
                throttleInput = 0.0f;
                steeringInput = 0.0f;
                brakeInput = true;
            }
            else if (elapsed < 7.1f)
            {
                throttleInput = -0.75f;
                steeringInput = -0.35f;
            }
            else if (elapsed < 8.0f)
            {
                throttleInput = 0.0f;
                steeringInput = 0.0f;
                brakeInput = true;
            }
            else
            {
                FinishDriveSelfTest();
            }
        }

        private void FinishDriveSelfTest()
        {
            selfTestActive = false;
            throttleInput = 0.0f;
            steeringInput = 0.0f;
            brakeInput = true;
            float displacement = Vector3.Distance(selfTestStartPosition, transform.position);
            bool passed = displacement >= 0.35f && selfTestMaximumSpeed >= 0.35f &&
                          selfTestMaximumReverseSpeed >= 0.25f &&
                          selfTestMinimumBrakingSpeed <= 0.20f &&
                          selfTestMaximumHeadingChange >= 10.0f &&
                          selfTestMinimumGroundedWheels >= 4;
            string result =
                $"Rover drive self-test {(passed ? "PASSED" : "FAILED")}: " +
                $"displacement {displacement:0.00} m, maximum speed " +
                $"{selfTestMaximumSpeed:0.00} m/s, reverse " +
                $"{selfTestMaximumReverseSpeed:0.00} m/s, braking remainder " +
                $"{selfTestMinimumBrakingSpeed:0.00} m/s, steering change " +
                $"{selfTestMaximumHeadingChange:0.0} degrees, minimum grounded wheels " +
                $"{selfTestMinimumGroundedWheels}/6.";
            if (passed) Debug.Log(result);
            else Debug.LogError(result);
        }

        private void OnDisable()
        {
            if (flyCamera != null && roverCameraEnabled)
            {
                flyCamera.enabled = true;
            }
            ReleaseCursor();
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

            float y = 18.0f;
            GUI.Box(new Rect(18, y, 450, 132), GUIContent.none);
            GUI.Label(new Rect(34, y + 8, 350, 24), "T.E.R.R.A. ROVER DRIVE", headingStyle);
            GUI.Label(new Rect(34, y + 36, 350, 20),
                $"W/S drive   A/D steer   Shift fast   Space brake", labelStyle);
            GUI.Label(new Rect(34, y + 58, 350, 20),
                $"C camera   R recover   P self-test   Grounded: {groundedWheels}/6", labelStyle);
            GUI.Label(new Rect(34, y + 80, 350, 20),
                "DS4: left stick drive/steer   X fast   Circle brake", labelStyle);
            GUI.Label(new Rect(34, y + 102, 430, 20),
                $"Speed: {body.linearVelocity.magnitude:0.00} m/s" +
                $"    Camera: {(roverCameraEnabled ? "ROVER" : "FREE")}" +
                $"    Steer: {steeringInput:0.00}" +
                $"    DS4: {(Gamepad.current != null ? "CONNECTED" : "not detected")}" +
                (selfTestActive ? "    SELF-TEST" : string.Empty), labelStyle);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.55f, 0.18f);
            foreach (Vector3 localPoint in SuspensionPoints)
            {
                Vector3 anchor = transform.TransformPoint(localPoint);
                Gizmos.DrawLine(anchor, anchor - (transform.up * suspensionRestLength));
                Gizmos.DrawWireSphere(anchor, 0.018f);
            }
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1.0f : 0.0f) - (negative ? 1.0f : 0.0f);
        }

        private static float StrongerInput(float first, float second)
        {
            return Mathf.Abs(second) > Mathf.Abs(first) ? second : first;
        }

        private static Vector2 ApplyDeadZone(Vector2 input, float deadZone)
        {
            float magnitude = input.magnitude;
            if (magnitude <= deadZone) return Vector2.zero;

            float scaledMagnitude = (magnitude - deadZone) / (1.0f - deadZone);
            return input.normalized * Mathf.Clamp01(scaledMagnitude);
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
    }
}
