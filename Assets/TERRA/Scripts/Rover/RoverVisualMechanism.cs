using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TERRA.Rover
{
    /// <summary>
    /// Animates the preserved Onshape/FBX assembly instead of substituting simplified
    /// wheel meshes. The six wheel assemblies follow the suspension contacts, the
    /// imported rims and tyres roll at their actual 88 mm diameter, and the two
    /// imported rocker-bogie structures articulate about their side pivots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoverVisualMechanism : MonoBehaviour
    {
        private const float WheelRadiusMetres = 0.044f;
        // Keep the imported joints visually connected. The rigid CAD export has
        // no authored joint pivots, so only small compliant travel is shown while
        // each complete side follows one shared rocker pivot.
        private const float MaximumSuspensionTravelMetres = 0.012f;
        private const float MaximumRockerAngleDegrees = 10.0f;
        private const float MaximumSteeringAngleDegrees = 28.0f;
        private const float SteeringSpeedDegreesPerSecond = 75.0f;
        private const float SteeringReturnDegreesPerSecond = 95.0f;

        private sealed class WheelVisual
        {
            public Transform MotionPivot;
            public Transform SpinPivot;
            public Vector3 MotionBaseLocalPosition;
            public Quaternion MotionBaseLocalRotation;
            public Vector3 CentreInRoverSpace;
            public int SuspensionIndex;
            public float SuspensionOffset;
            public float SpinAngle;
            public float DisplayedSteeringAngle;
        }

        private sealed class RockerVisual
        {
            public Transform Pivot;
            public Quaternion BaseLocalRotation;
            public int SideIndex;
            public float DisplayedAngle;
        }

        private readonly List<WheelVisual> wheels = new();
        private readonly List<RockerVisual> rockers = new();
        private Transform visualRoot;

        public bool IsInitialized { get; private set; }

        public void Initialize()
        {
            if (IsInitialized) return;

            visualRoot = GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(candidate =>
                    candidate.name.Contains("Visual Model", StringComparison.OrdinalIgnoreCase));
            if (visualRoot == null)
            {
                Debug.LogWarning("Rover visual mechanism could not find the imported CAD root.");
                return;
            }

            BuildWheelVisuals();
            BuildRockerVisuals();
            IsInitialized = wheels.Count == 6;
            if (!IsInitialized)
            {
                Debug.LogWarning(
                    $"Rover visual mechanism found {wheels.Count}/6 wheel assemblies; " +
                    "drive physics remains active but CAD articulation is incomplete.");
                return;
            }

            Debug.Log(
                $"Rover CAD mechanism initialized: {wheels.Count} rolling wheel assemblies, " +
                $"{rockers.Count} articulated rocker-bogie sides.");
        }

        public void UpdateMechanism(RaycastHit[] groundHits, bool[] grounded,
            float forwardSpeed, float yawRate, float steeringInput, float deltaTime)
        {
            if (!IsInitialized || deltaTime <= 0.0f) return;

            float smoothing = 1.0f - Mathf.Exp(-10.0f * deltaTime);
            foreach (WheelVisual wheel in wheels)
            {
                int index = wheel.SuspensionIndex;
                float targetOffset = 0.0f;
                if (grounded[index])
                {
                    Vector3 unarticulatedCentre = transform.TransformPoint(wheel.CentreInRoverSpace);
                    Vector3 desiredCentre = groundHits[index].point +
                                            (groundHits[index].normal * WheelRadiusMetres);
                    targetOffset = Mathf.Clamp(
                        Vector3.Dot(desiredCentre - unarticulatedCentre, transform.up),
                        -MaximumSuspensionTravelMetres,
                        MaximumSuspensionTravelMetres);
                }

                wheel.SuspensionOffset = Mathf.Lerp(
                    wheel.SuspensionOffset, targetOffset, smoothing);
                wheel.MotionPivot.localPosition = wheel.MotionBaseLocalPosition +
                                                  (Vector3.forward * wheel.SuspensionOffset);

                int axle = index / 2;
                float targetSteeringAngle = axle switch
                {
                    0 => steeringInput * MaximumSteeringAngleDegrees,
                    2 => -steeringInput * MaximumSteeringAngleDegrees,
                    _ => 0.0f
                };
                float steeringSpeed = Mathf.Abs(targetSteeringAngle) <
                                      Mathf.Abs(wheel.DisplayedSteeringAngle)
                    ? SteeringReturnDegreesPerSecond
                    : SteeringSpeedDegreesPerSecond;
                wheel.DisplayedSteeringAngle = Mathf.MoveTowards(
                    wheel.DisplayedSteeringAngle,
                    targetSteeringAngle,
                    steeringSpeed * deltaTime);
                wheel.MotionPivot.localRotation = wheel.MotionBaseLocalRotation *
                                                  Quaternion.AngleAxis(
                                                      wheel.DisplayedSteeringAngle,
                                                      Vector3.forward);

                float wheelSpeed = forwardSpeed -
                                   (yawRate * wheel.CentreInRoverSpace.x);
                wheel.SpinAngle = Mathf.Repeat(
                    wheel.SpinAngle +
                    ((wheelSpeed / WheelRadiusMetres) * Mathf.Rad2Deg * deltaTime),
                    360.0f);
                wheel.SpinPivot.localRotation = Quaternion.AngleAxis(
                    wheel.SpinAngle, Vector3.up);
            }

            UpdateRockerBogie(groundHits, grounded, smoothing);
        }

        private void BuildWheelVisuals()
        {
            Transform[] driveAssemblies = visualRoot.GetComponentsInChildren<Transform>(true)
                .Where(candidate => candidate.name.StartsWith(
                    "drive wheel assy", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            foreach (Transform driveAssembly in driveAssemblies)
            {
                Transform rim = FindDescendant(driveAssembly, "occurrence of Rim 88mm");
                Transform tyre = FindDescendant(driveAssembly, "occurrence of Rubber V0.5 88mm");
                if (rim == null || tyre == null) continue;

                Bounds wheelBounds = CalculateBounds(new[] { rim, tyre });
                Vector3 centre = wheelBounds.center;
                Vector3 centreInRoverSpace = transform.InverseTransformPoint(centre);
                Transform motionAssembly = FindTopLevelAssembly(driveAssembly);

                GameObject motionObject = new($"Suspension motion {wheels.Count + 1}");
                Transform motionPivot = motionObject.transform;
                motionPivot.SetParent(visualRoot, false);
                motionPivot.SetPositionAndRotation(centre, visualRoot.rotation);
                motionAssembly.SetParent(motionPivot, true);

                GameObject spinObject = new($"Wheel roll {wheels.Count + 1}");
                Transform spinPivot = spinObject.transform;
                spinPivot.SetParent(motionPivot, false);
                spinPivot.SetPositionAndRotation(centre, motionPivot.rotation);
                rim.SetParent(spinPivot, true);
                tyre.SetParent(spinPivot, true);

                wheels.Add(new WheelVisual
                {
                    MotionPivot = motionPivot,
                    SpinPivot = spinPivot,
                    MotionBaseLocalPosition = motionPivot.localPosition,
                    MotionBaseLocalRotation = motionPivot.localRotation,
                    CentreInRoverSpace = centreInRoverSpace
                });
            }

            AssignSuspensionIndices();
        }

        private void AssignSuspensionIndices()
        {
            WheelVisual[] left = wheels.Where(wheel => wheel.CentreInRoverSpace.x < 0.0f)
                .OrderByDescending(wheel => wheel.CentreInRoverSpace.z).ToArray();
            WheelVisual[] right = wheels.Where(wheel => wheel.CentreInRoverSpace.x >= 0.0f)
                .OrderByDescending(wheel => wheel.CentreInRoverSpace.z).ToArray();
            if (left.Length != 3 || right.Length != 3) return;

            for (int axle = 0; axle < 3; axle++)
            {
                left[axle].SuspensionIndex = axle * 2;
                right[axle].SuspensionIndex = (axle * 2) + 1;
            }
        }

        private void BuildRockerVisuals()
        {
            Transform[] assemblies = visualRoot.GetComponentsInChildren<Transform>(true)
                .Where(candidate => candidate.name.StartsWith(
                    "rocker-bogie", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            foreach (Transform assembly in assemblies)
            {
                Bounds bounds = CalculateBounds(new[] { assembly });
                Vector3 localCentre = transform.InverseTransformPoint(bounds.center);
                int sideIndex = localCentre.x < 0.0f ? 0 : 1;
                WheelVisual[] sideWheels = wheels
                    .Where(wheel => (wheel.CentreInRoverSpace.x < 0.0f ? 0 : 1) == sideIndex)
                    .ToArray();
                if (sideWheels.Length != 3) continue;

                float sideX = sideWheels.Average(wheel => wheel.CentreInRoverSpace.x);
                float wheelY = sideWheels.Average(wheel => wheel.CentreInRoverSpace.y);
                Vector3 pivotInRoverSpace = new(sideX, wheelY + 0.17f, 0.0f);

                GameObject pivotObject = new($"Rocker-bogie pivot {(sideIndex == 0 ? "left" : "right")}");
                Transform pivot = pivotObject.transform;
                pivot.SetParent(visualRoot, false);
                pivot.SetPositionAndRotation(
                    transform.TransformPoint(pivotInRoverSpace), visualRoot.rotation);
                assembly.SetParent(pivot, true);
                foreach (WheelVisual wheel in sideWheels)
                {
                    // The rocker arm and all three wheel assemblies on a side must
                    // share a parent. This preserves their mechanical connection
                    // while the entire rocker responds to the terrain.
                    wheel.MotionPivot.SetParent(pivot, true);
                    wheel.MotionBaseLocalPosition = wheel.MotionPivot.localPosition;
                    wheel.MotionBaseLocalRotation = wheel.MotionPivot.localRotation;
                }
                rockers.Add(new RockerVisual
                {
                    Pivot = pivot,
                    BaseLocalRotation = pivot.localRotation,
                    SideIndex = sideIndex
                });
            }
        }

        private void UpdateRockerBogie(RaycastHit[] hits, bool[] grounded, float smoothing)
        {
            foreach (RockerVisual rocker in rockers)
            {
                int side = rocker.SideIndex;
                int front = side;
                int middle = 2 + side;
                int rear = 4 + side;
                float targetAngle = 0.0f;
                if (grounded[front] && grounded[middle] && grounded[rear])
                {
                    float frontHeight = Vector3.Dot(hits[front].point, transform.up);
                    float bogieHeight = 0.5f * (
                        Vector3.Dot(hits[middle].point, transform.up) +
                        Vector3.Dot(hits[rear].point, transform.up));
                    targetAngle = -Mathf.Atan2(frontHeight - bogieHeight, 0.43f) *
                                  Mathf.Rad2Deg;
                    targetAngle = Mathf.Clamp(
                        targetAngle, -MaximumRockerAngleDegrees, MaximumRockerAngleDegrees);
                }

                rocker.DisplayedAngle = Mathf.Lerp(
                    rocker.DisplayedAngle, targetAngle, smoothing);
                rocker.Pivot.localRotation = rocker.BaseLocalRotation *
                                             Quaternion.AngleAxis(
                                                 rocker.DisplayedAngle, Vector3.up);
            }
        }

        private Transform FindTopLevelAssembly(Transform descendant)
        {
            Transform current = descendant;
            while (current.parent != null && current.parent != visualRoot)
            {
                current = current.parent;
            }
            return current;
        }

        private static Transform FindDescendant(Transform root, string prefix)
        {
            return root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(candidate => candidate.name.StartsWith(
                    prefix, StringComparison.OrdinalIgnoreCase));
        }

        private static Bounds CalculateBounds(IEnumerable<Transform> roots)
        {
            Renderer[] renderers = roots.SelectMany(
                root => root.GetComponentsInChildren<Renderer>(true)).ToArray();
            if (renderers.Length == 0) return new Bounds();
            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
            {
                bounds.Encapsulate(renderers[index].bounds);
            }
            return bounds;
        }
    }
}
