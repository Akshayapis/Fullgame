using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronHorizon.Core
{
    /// <summary>Simple service container so systems can talk through interfaces without scene wiring.</summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T instance) where T : class
        {
            if (instance == null) throw new ArgumentNullException("instance");
            Services[typeof(T)] = instance;
        }

        public static void Unregister<T>() where T : class
        {
            Services.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            object result;
            if (Services.TryGetValue(typeof(T), out result)) return (T)result;
            return null;
        }

        public static bool IsRegistered<T>() where T : class
        {
            return Services.ContainsKey(typeof(T));
        }

        public static void Clear()
        {
            Services.Clear();
        }
    }
}
