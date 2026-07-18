using UnityEngine;

namespace TERRA.Core
{
    public sealed class SimulationBootstrap : MonoBehaviour
    {
        [SerializeField, Min(0.001f)] private float physicsStepSeconds = 0.01f;

        private void Awake()
        {
            Physics.gravity = Vector3.down * MarsConstants.SurfaceGravityMetresPerSecondSquared;
            Time.fixedDeltaTime = physicsStepSeconds;
        }
    }
}

