using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Water
{
    /// <summary>
    /// Snapshot of a single wake trail cross-section drifting with water currents.
    /// </summary>
    public struct WakeSamplePoint
    {
        public Vector3 CenterPosition;
        public Vector3 LateralDirection;
        public float HalfWidth;
        public float Intensity;
        public float AgeSeconds;
        public float LifetimeSeconds;
        public float DistanceAlongTrail;
    }

    /// <summary>
    /// Reusable dynamic quad-strip mesh builder for stern propeller boil and Kelvin V-wake arms.
    /// Keeps vertices lifted slightly above wave height to prevent Z-fighting.
    /// </summary>
    public sealed class WakeRibbonMesh
    {
        private readonly List<WakeSamplePoint> _points = new List<WakeSamplePoint>(256);
        private readonly Mesh _mesh;
        private readonly List<Vector3> _vertices = new List<Vector3>(512);
        private readonly List<Vector2> _uvs = new List<Vector2>(512);
        private readonly List<Color> _colors = new List<Color>(512);
        private readonly List<int> _indices = new List<int>(1536);

        private int _maxSegments;
        private float _cumulativeDistance;

        public Mesh Mesh => _mesh;
        public int PointCount => _points.Count;
        public IReadOnlyList<WakeSamplePoint> Points => _points;

        public WakeRibbonMesh(string meshName, int maxSegments = 80)
        {
            _maxSegments = Mathf.Max(8, maxSegments);
            _mesh = new Mesh { name = meshName };
            _mesh.MarkDynamic();
        }

        public void SetMaxSegments(int maxSegments)
        {
            _maxSegments = Mathf.Max(8, maxSegments);
            while (_points.Count > _maxSegments)
            {
                _points.RemoveAt(0);
            }
        }

        public void Clear()
        {
            _points.Clear();
            _cumulativeDistance = 0f;
            _mesh.Clear();
        }

        public void EmitPoint(
            Vector3 worldPosition,
            Vector3 lateralRight,
            float halfWidth,
            float intensity,
            float lifetimeSeconds)
        {
            if (_points.Count > 0)
            {
                var prev = _points[_points.Count - 1];
                float dx = worldPosition.x - prev.CenterPosition.x;
                float dz = worldPosition.z - prev.CenterPosition.z;
                _cumulativeDistance += Mathf.Sqrt(dx * dx + dz * dz);
            }

            _points.Add(new WakeSamplePoint
            {
                CenterPosition = worldPosition,
                LateralDirection = lateralRight,
                HalfWidth = Mathf.Max(0.25f, halfWidth),
                Intensity = Mathf.Clamp01(intensity),
                AgeSeconds = 0f,
                LifetimeSeconds = Mathf.Max(0.4f, lifetimeSeconds),
                DistanceAlongTrail = _cumulativeDistance
            });

            if (_points.Count > _maxSegments)
            {
                _points.RemoveAt(0);
            }
        }

        /// <summary>
        /// Ages wake segments, expands foam width with turbulence, advects points by river current,
        /// and keeps elevation synced slightly above the live water surface.
        /// </summary>
        public void StepAndRebuildMesh(
            float deltaTime,
            IWaterSurfaceProvider waterProvider,
            float verticalOffsetMeters,
            float widthExpansionPerSec)
        {
            for (int i = _points.Count - 1; i >= 0; i--)
            {
                var p = _points[i];
                p.AgeSeconds += deltaTime;
                if (p.AgeSeconds >= p.LifetimeSeconds)
                {
                    _points.RemoveAt(i);
                    continue;
                }

                p.HalfWidth += widthExpansionPerSec * deltaTime;
                if (waterProvider != null)
                {
                    WaterSurfaceSample sample = waterProvider.SampleSurface(p.CenterPosition);
                    p.CenterPosition = new Vector3(
                        p.CenterPosition.x + sample.CurrentVelocity.x * deltaTime,
                        sample.Height + verticalOffsetMeters,
                        p.CenterPosition.z + sample.CurrentVelocity.z * deltaTime);
                }
                _points[i] = p;
            }

            _vertices.Clear();
            _uvs.Clear();
            _colors.Clear();
            _indices.Clear();

            if (_points.Count < 2)
            {
                _mesh.Clear();
                return;
            }

            for (int i = 0; i < _points.Count; i++)
            {
                var p = _points[i];
                float lifeAlpha = 1f - Mathf.Clamp01(p.AgeSeconds / p.LifetimeSeconds);
                // Smooth fade-out quadratic tail + crisp emission head
                float alpha = p.Intensity * lifeAlpha * lifeAlpha;

                Vector3 left = new Vector3(
                    p.CenterPosition.x - p.LateralDirection.x * p.HalfWidth,
                    p.CenterPosition.y,
                    p.CenterPosition.z - p.LateralDirection.z * p.HalfWidth);
                Vector3 right = new Vector3(
                    p.CenterPosition.x + p.LateralDirection.x * p.HalfWidth,
                    p.CenterPosition.y,
                    p.CenterPosition.z + p.LateralDirection.z * p.HalfWidth);

                _vertices.Add(left);
                _vertices.Add(right);

                float v = p.DistanceAlongTrail * 0.16f;
                _uvs.Add(new Vector2(0f, v));
                _uvs.Add(new Vector2(1f, v));

                Color c = new Color(1f, 1f, 1f, alpha);
                _colors.Add(c);
                _colors.Add(c);

                if (i < _points.Count - 1)
                {
                    int idx = i * 2;
                    _indices.Add(idx);
                    _indices.Add(idx + 2);
                    _indices.Add(idx + 1);

                    _indices.Add(idx + 1);
                    _indices.Add(idx + 2);
                    _indices.Add(idx + 3);
                }
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.SetIndices(_indices, MeshTopology.Triangles, 0);
            _mesh.RecalculateBounds();
        }
    }
}
