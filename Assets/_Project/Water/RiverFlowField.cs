using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Calm-water override box used around indented riverfront side-parking slips
    /// so currents weaken realistically inside berths while flowing swiftly mid-channel.
    /// </summary>
    [Serializable]
    public struct RiverCalmZone
    {
        public Vector3 Center;
        public float Radius;
        [Range(0f, 1f)] public float CurrentMultiplier;

        public RiverCalmZone(Vector3 center, float radius, float currentMultiplier = 0.15f)
        {
            Center = center;
            Radius = Mathf.Max(1f, radius);
            CurrentMultiplier = Mathf.Clamp01(currentMultiplier);
        }
    }

    /// <summary>
    /// Evaluates continuous downstream river flow along a smooth Catmull-Rom / waypoint channel spline.
    /// Faster along the thalweg (centerline), slower near banks and inside docking slips.
    /// </summary>
    public sealed class RiverFlowField : MonoBehaviour
    {
        [Header("Profile & Geometry")]
        [SerializeField] private WaterEnvironmentProfileSO riverProfile = null;
        [Tooltip("Ordered downstream centerline waypoints (upstream index 0 -> mouth/ocean last index).")]
        [SerializeField] private List<Transform> centerlineWaypoints = new List<Transform>();
        [SerializeField] private float halfChannelWidthMeters = 55f;
        [SerializeField] private float riverSurfaceLevelY = 0f;
        [SerializeField] private float maxChannelDepthMeters = 9.5f;
        [SerializeField] private float minBankDepthMeters = 1.2f;
        [SerializeField] private List<RiverCalmZone> dockSlipCalmZones = new List<RiverCalmZone>();

        private readonly List<Vector3> _bakedPoints = new List<Vector3>(64);
        private float _centerSpeedMps = 1.8f;
        private float _slipFactor = 0.18f;

        public float RiverSurfaceLevelY => riverSurfaceLevelY;
        public float HalfChannelWidthMeters => halfChannelWidthMeters;

        private void Awake()
        {
            RebuildBakedPoints();
            if (riverProfile != null)
            {
                _centerSpeedMps = riverProfile.CenterCurrentSpeedMps;
                _slipFactor = riverProfile.DockSlipCurrentFactor;
            }
        }

        /// <summary>
        /// Programmatic initializer supporting automated testing and procedural river generation.
        /// </summary>
        public void Configure(
            IReadOnlyList<Vector3> downstreamPoints,
            float halfWidth,
            float centerSpeedMps,
            float surfaceLevelY = 0f,
            float slipFactor = 0.18f,
            IReadOnlyList<RiverCalmZone> calmZones = null)
        {
            _bakedPoints.Clear();
            if (downstreamPoints != null)
            {
                for (int i = 0; i < downstreamPoints.Count; i++)
                {
                    _bakedPoints.Add(downstreamPoints[i]);
                }
            }

            halfChannelWidthMeters = Mathf.Max(5f, halfWidth);
            _centerSpeedMps = Mathf.Max(0f, centerSpeedMps);
            riverSurfaceLevelY = surfaceLevelY;
            _slipFactor = Mathf.Clamp01(slipFactor);

            dockSlipCalmZones.Clear();
            if (calmZones != null)
            {
                for (int i = 0; i < calmZones.Count; i++)
                {
                    dockSlipCalmZones.Add(calmZones[i]);
                }
            }
        }

        public void RebuildBakedPoints()
        {
            _bakedPoints.Clear();
            for (int i = 0; i < centerlineWaypoints.Count; i++)
            {
                if (centerlineWaypoints[i] != null)
                {
                    _bakedPoints.Add(centerlineWaypoints[i].position);
                }
            }
        }

        /// <summary>
        /// Returns true if worldPosition lies inside the river channel corridor and outputs
        /// downstream current velocity, channel blend weight (1 = center, 0 = outside), and depth.
        /// </summary>
        public bool TrySample(
            Vector3 worldPosition,
            out Vector3 currentVelocity,
            out float domainWeight,
            out float waterDepth)
        {
            currentVelocity = new Vector3(0f, 0f, 0f);
            domainWeight = 0f;
            waterDepth = maxChannelDepthMeters;

            if (_bakedPoints.Count < 2)
            {
                return false;
            }

            float bestDistSq = float.MaxValue;
            Vector3 bestTangent = new Vector3(0f, 0f, -1f);
            float lateralNormalized = 1f;

            for (int i = 0; i < _bakedPoints.Count - 1; i++)
            {
                Vector3 a = _bakedPoints[i];
                Vector3 b = _bakedPoints[i + 1];

                float abx = b.x - a.x;
                float abz = b.z - a.z;
                float abLenSq = abx * abx + abz * abz;
                if (abLenSq < 1e-4f) continue;

                float t = Mathf.Clamp01(((worldPosition.x - a.x) * abx + (worldPosition.z - a.z) * abz) / abLenSq);
                float cx = a.x + abx * t;
                float cz = a.z + abz * t;

                float dx = worldPosition.x - cx;
                float dz = worldPosition.z - cz;
                float distSq = dx * dx + dz * dz;

                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    float invLen = 1f / Mathf.Sqrt(abLenSq);
                    bestTangent = new Vector3(abx * invLen, 0f, abz * invLen);
                }
            }

            float distFromCenter = Mathf.Sqrt(bestDistSq);
            float extendedBank = halfChannelWidthMeters * 1.35f;
            if (distFromCenter > extendedBank)
            {
                return false;
            }

            lateralNormalized = Mathf.Clamp01(distFromCenter / halfChannelWidthMeters);
            // Parabolic cross-channel flow profile: fast center, gentle banks.
            float crossChannelFactor = riverProfile != null && riverProfile.CrossChannelFlowCurve != null
                ? Mathf.Clamp01(riverProfile.CrossChannelFlowCurve.Evaluate(lateralNormalized))
                : Mathf.Clamp01(1f - 0.85f * lateralNormalized * lateralNormalized);

            float calmModifier = 1f;
            for (int i = 0; i < dockSlipCalmZones.Count; i++)
            {
                var zone = dockSlipCalmZones[i];
                float dx = worldPosition.x - zone.Center.x;
                float dz = worldPosition.z - zone.Center.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < zone.Radius)
                {
                    float edge = Mathf.Clamp01(1f - d / zone.Radius);
                    float target = Mathf.Lerp(1f, Mathf.Min(zone.CurrentMultiplier, _slipFactor + 0.1f), edge);
                    calmModifier = Mathf.Min(calmModifier, target);
                }
            }

            float speed = _centerSpeedMps * crossChannelFactor * calmModifier;
            currentVelocity = new Vector3(bestTangent.x * speed, 0f, bestTangent.z * speed);

            // Smooth transition zone across estuary / river banks.
            domainWeight = distFromCenter <= halfChannelWidthMeters
                ? 1f
                : Mathf.Clamp01(1f - (distFromCenter - halfChannelWidthMeters) / (halfChannelWidthMeters * 0.35f));

            waterDepth = Mathf.Lerp(maxChannelDepthMeters, minBankDepthMeters, lateralNormalized * lateralNormalized);
            return true;
        }
    }
}
