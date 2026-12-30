using ShipSim.Core;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Snapshot of water surface height, normal, current flow velocity, and depth at a world point.
    /// </summary>
    public readonly struct WaterSurfaceSample
    {
        public readonly float Height;
        public readonly Vector3 Normal;
        public readonly Vector3 CurrentVelocity;
        public readonly float FoamFactor;
        public readonly float WaterDepth;
        public readonly WaterDomain Domain;

        public WaterSurfaceSample(
            float height,
            Vector3 normal,
            Vector3 currentVelocity,
            float foamFactor,
            float waterDepth,
            WaterDomain domain)
        {
            Height = height;
            Normal = normal;
            CurrentVelocity = currentVelocity;
            FoamFactor = foamFactor;
            WaterDepth = waterDepth;
            Domain = domain;
        }
    }

    /// <summary>
    /// Decoupled water query contract consumed by multi-point hull buoyancy, wake generation, and audio.
    /// Implemented in Phase 2 by the dual Ocean Gerstner + River Spline solver.
    /// </summary>
    public interface IWaterSurfaceProvider
    {
        WaterSurfaceSample SampleSurface(Vector3 worldPosition);
        Vector3 SampleCurrentVelocity(Vector3 worldPosition);
        SeaStatePreset ActiveSeaState { get; }
        Vector3 ActiveWindVector { get; }
        void SetSeaState(SeaStatePreset preset);
    }
}
