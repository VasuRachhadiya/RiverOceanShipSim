using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Abstraction layer isolating URP calls from gameplay code so future high-end PC/console
    /// pipelines can swap in cleanly without changing simulation scripts.
    /// </summary>
    public interface IGraphicsTierApplier
    {
        void Apply(GraphicsTierProfileSO profile);
        void EnforceCameraAntiFlicker(Camera camera, bool isHelmView, GraphicsTierProfileSO profile);
    }
}
