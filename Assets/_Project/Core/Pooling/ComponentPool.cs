using System.Collections.Generic;
using UnityEngine;

namespace ShipSim.Core
{
    public interface IPoolable
    {
        void OnSpawnedFromPool();
        void OnReturnedToPool();
    }

    /// <summary>
    /// Zero-GC mobile component pool for wake foam ribbons, splashes, luggage props, and NPCs.
    /// </summary>
    public sealed class ComponentPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly int _maxCapacity;
        private readonly Stack<T> _available;
        private readonly HashSet<T> _inUse;

        public int ActiveCount => _inUse.Count;
        public int AvailableCount => _available.Count;

        public ComponentPool(T prefab, int prewarmCount, int maxCapacity, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            _maxCapacity = Mathf.Max(1, maxCapacity);
            _available = new Stack<T>(prewarmCount);
            _inUse = new HashSet<T>();

            Prewarm(Mathf.Clamp(prewarmCount, 0, _maxCapacity));
        }

        public T Rent(Vector3 position, Quaternion rotation)
        {
            T instance;
            if (_available.Count > 0)
            {
                instance = _available.Pop();
            }
            else if (_inUse.Count < _maxCapacity)
            {
                instance = Object.Instantiate(_prefab, _parent);
            }
            else
            {
                return null;
            }

            var t = instance.transform;
            t.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            _inUse.Add(instance);

            if (instance is IPoolable poolable)
            {
                poolable.OnSpawnedFromPool();
            }

            return instance;
        }

        public void Return(T instance)
        {
            if (instance == null || !_inUse.Remove(instance))
            {
                return;
            }

            if (instance is IPoolable poolable)
            {
                poolable.OnReturnedToPool();
            }

            instance.gameObject.SetActive(false);
            if (_parent != null)
            {
                instance.transform.SetParent(_parent, false);
            }
            _available.Push(instance);
        }

        public void ReturnAll(List<T> buffer)
        {
            buffer.Clear();
            foreach (var item in _inUse)
            {
                buffer.Add(item);
            }

            for (int i = 0; i < buffer.Count; i++)
            {
                Return(buffer[i]);
            }
            buffer.Clear();
        }

        private void Prewarm(int count)
        {
            if (_prefab == null) return;
            for (int i = 0; i < count; i++)
            {
                T instance = Object.Instantiate(_prefab, _parent);
                instance.gameObject.SetActive(false);
                _available.Push(instance);
            }
        }
    }
}
