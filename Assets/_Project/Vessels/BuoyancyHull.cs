using ShipSim.Water;
using UnityEngine;

namespace ShipSim.Vessels
{
    /// <summary>
    /// Multi-point Archimedes buoyancy solver applying heave, pitch, roll, keel lateral drag,
    /// wave-slam damping, and river-current advection scaled by vessel tonnage.
    /// </summary>
    public sealed class BuoyancyHull
    {
        private readonly ShipSpecSO _spec;
        private readonly float _submergedScale;

        public float AverageWaterDepthMeters { get; private set; } = 12f;
        public float AverageSubmergence { get; private set; } = 0.5f;
        public float LastWaveSlamImpulse { get; private set; }
        public Vector3 AverageCurrentVelocity { get; private set; }

        public BuoyancyHull(ShipSpecSO spec)
        {
            _spec = spec;
            _submergedScale = Mathf.Max(0.4f, spec != null ? spec.DraftMeters * 0.85f : 1.0f);
        }

        public void Step(Rigidbody body, IWaterSurfaceProvider water, float fixedDeltaTime, bool moored)
        {
            LastWaveSlamImpulse = 0f;
            if (body == null || _spec == null || water == null)
            {
                return;
            }

            if (moored)
            {
                // Keep vessel gently stabilized alongside mooring bollards when clamped.
                body.velocity = Vector3.Lerp(body.velocity, Vector3.zero, Mathf.Clamp01(fixedDeltaTime * 8f));
                body.angularVelocity = Vector3.Lerp(body.angularVelocity, Vector3.zero, Mathf.Clamp01(fixedDeltaTime * 8f));
                return;
            }

            BuoyancyProbePoint[] probes = _spec.BuoyancyProbes;
            if (probes == null || probes.Length == 0)
            {
                return;
            }

            float totalWeight = 0f;
            for (int i = 0; i < probes.Length; i++) totalWeight += Mathf.Max(0.1f, probes[i].Weight);

            float gravity = Mathf.Abs(Physics.gravity.y);
            float perUnitWeightForce = (_spec.MassKg * gravity * _spec.BuoyancyStiffness) / totalWeight;

            Vector3 currentSum = new Vector3(0f, 0f, 0f);
            float depthSum = 0f;
            float submergeSum = 0f;
            float maxSlam = 0f;

            Transform t = body.transform;
            Vector3 up = new Vector3(0f, 1f, 0f);

            for (int i = 0; i < probes.Length; i++)
            {
                var probe = probes[i];
                Vector3 worldProbe = t.TransformPoint(probe.LocalPosition);
                WaterSurfaceSample sample = water.SampleSurface(worldProbe);

                currentSum += sample.CurrentVelocity;
                depthSum += sample.WaterDepth;

                float depthBelowSurface = sample.Height - worldProbe.y;
                float submergence = Mathf.Clamp01((depthBelowSurface / _submergedScale) * 0.65f + 0.35f * (depthBelowSurface > 0f ? 1f : 0f));
                submergeSum += submergence;

                if (depthBelowSurface > 0f)
                {
                    Vector3 pointVel = body.GetPointVelocity(worldProbe);
                    float relativeVertVel = pointVel.y;

                    // Extra slam damping when hull drops onto wave crests at speed.
                    if (relativeVertVel < -1.2f)
                    {
                        float slamMag = (-relativeVertVel - 1.2f) * _spec.WaveSlamDamping;
                        maxSlam = Mathf.Max(maxSlam, slamMag);
                    }

                    // Equilibrium buoyancy force pushes upward with progressive damping against bobbing overshoot.
                    float springFactor = Mathf.Clamp(depthBelowSurface / _submergedScale, 0f, 1.8f);
                    float buoyancyMag = perUnitWeightForce * probe.Weight * (springFactor * 1.15f);
                    float dampingForce = -relativeVertVel * (_spec.MassKg * _spec.VerticalHeaveDamping * (probe.Weight / totalWeight));

                    Vector3 netVertical = new Vector3(0f, Mathf.Max(-perUnitWeightForce * 1.5f, buoyancyMag + dampingForce), 0f);
                    body.AddForceAtPosition(netVertical, worldProbe, ForceMode.Force);
                }
            }

            float invCount = 1f / probes.Length;
            AverageWaterDepthMeters = depthSum * invCount;
            AverageSubmergence = submergeSum * invCount;
            AverageCurrentVelocity = currentSum * invCount;
            LastWaveSlamImpulse = maxSlam;

            // Hydrodynamic drag computed relative to moving river/ocean water current!
            // This naturally pushes vessels sideways/downstream when idling or docking.
            Vector3 relativeWaterVel = body.velocity - AverageCurrentVelocity;
            Vector3 fwd = t.forward;
            Vector3 right = t.right;
            fwd = new Vector3(fwd.x, 0f, fwd.z);
            right = new Vector3(right.x, 0f, right.z);

            float fwdSpeedRel = Vector3.Dot(relativeWaterVel, fwd);
            float latSpeedRel = Vector3.Dot(relativeWaterVel, right);

            float submergedDragFactor = Mathf.Clamp(AverageSubmergence, 0.25f, 1.0f);
            Vector3 linearDragForce =
                fwd * (-fwdSpeedRel * _spec.MassKg * _spec.LinearWaterDrag * submergedDragFactor) +
                right * (-latSpeedRel * _spec.MassKg * _spec.LateralKeelDrag * submergedDragFactor);

            body.AddForce(linearDragForce, ForceMode.Force);

            // Angular pitch/roll/yaw hydrodynamic damping (prevents wild spinning or perpetual rocking).
            Vector3 av = body.angularVelocity;
            Vector3 angularDamp = new Vector3(
                -av.x * _spec.MassKg * _spec.PitchRollDamping * 1.35f,
                -av.y * _spec.MassKg * _spec.AngularWaterDrag * 1.6f,
                -av.z * _spec.MassKg * _spec.PitchRollDamping * 1.35f);
            body.AddTorque(angularDamp * Mathf.Max(1f, _spec.LengthMeters * 0.14f), ForceMode.Force);

            // Gentle upright keel restoring torque keeping center of buoyancy below deck.
            Vector3 hullUp = t.up;
            Vector3 tiltAxis = Vector3.Cross(hullUp, up);
            float rightingStrength = _spec.MassKg * gravity * Mathf.Clamp(_spec.BeamMeters * 0.16f, 0.45f, 3.2f);
            body.AddTorque(tiltAxis * rightingStrength, ForceMode.Force);
        }
    }
}
