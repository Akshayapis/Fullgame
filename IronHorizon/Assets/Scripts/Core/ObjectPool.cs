using System.Collections.Generic;
using UnityEngine;

namespace IronHorizon.Core
{
    /// <summary>Generic GameObject pool to avoid GC spikes during firefights.</summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _available = new Stack<T>();
        private readonly HashSet<T> _active = new HashSet<T>();

        public ObjectPool(T prefab, Transform parent, int prewarm = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                T obj = Create();
                obj.gameObject.SetActive(false);
                _available.Push(obj);
            }
        }

        private T Create()
        {
            T obj = Object.Instantiate(_prefab, _parent);
            return obj;
        }

        public T Acquire(Vector3 position, Quaternion rotation)
        {
            T obj = _available.Count > 0 ? _available.Pop() : Create();
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.gameObject.SetActive(true);
            _active.Add(obj);
            return obj;
        }

        public void Release(T obj)
        {
            if (obj == null || !_active.Remove(obj)) return;
            obj.gameObject.SetActive(false);
            _available.Push(obj);
        }

        public void ReleaseAll()
        {
            foreach (T obj in _active)
            {
                if (obj != null)
                {
                    obj.gameObject.SetActive(false);
                    _available.Push(obj);
                }
            }
            _active.Clear();
        }

        public int ActiveCount { get { return _active.Count; } }
    }
}
