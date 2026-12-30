using System;
using System.Collections.Generic;

namespace ShipSim.Core
{
    /// <summary>
    /// Minimal explicit service registry for decoupled cross-assembly lookups.
    /// Avoids slow FindObjectOfType scans and keeps dependency ownership transparent.
    /// </summary>
    public static class ServiceRegistry
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>(32);

        public static void Register<TService>(TService instance) where TService : class
        {
            if (instance == null)
            {
                throw new ArgumentNullException(nameof(instance));
            }

            Services[typeof(TService)] = instance;
        }

        public static bool TryResolve<TService>(out TService service) where TService : class
        {
            if (Services.TryGetValue(typeof(TService), out var raw) && raw is TService typed)
            {
                service = typed;
                return true;
            }

            service = null;
            return false;
        }

        public static TService Resolve<TService>() where TService : class
        {
            if (TryResolve<TService>(out var service))
            {
                return service;
            }

            throw new InvalidOperationException(
                $"[ServiceRegistry] Required service '{typeof(TService).Name}' is not registered. Ensure GameBootstrap ran first.");
        }

        public static void Unregister<TService>(TService instance = null) where TService : class
        {
            var key = typeof(TService);
            if (instance == null)
            {
                Services.Remove(key);
                return;
            }

            if (Services.TryGetValue(key, out var existing) && ReferenceEquals(existing, instance))
            {
                Services.Remove(key);
            }
        }

        public static void Clear()
        {
            Services.Clear();
        }
    }
}
