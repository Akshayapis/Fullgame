using UnityEngine;

namespace IronHorizon.Core
{
    /// <summary>Lightweight singletons for runtime managers without scene-prefab hard references.</summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T _instance;
        public static T Instance { get { return _instance; } }
        public static bool HasInstance { get { return _instance != null; } }

        protected virtual bool PersistAcrossScenes { get { return false; } }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = (T)this;
            if (PersistAcrossScenes) DontDestroyOnLoad(gameObject);
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
