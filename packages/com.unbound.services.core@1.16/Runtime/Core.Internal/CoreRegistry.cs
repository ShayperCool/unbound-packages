using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace Unity.Services.Core.Internal
{
    public sealed class CoreRegistry
    {
        private const byte StateUndeclared = 0;
        private const byte StatePresent = 1;
        private const byte StateOptionalMissing = 2;

        private static int s_NextComponentSlotId;
        private static int s_NextServiceSlotId;

        private static class ComponentSlot<T> where T : IServiceComponent
        {
            public static readonly int Id = Interlocked.Increment(ref s_NextComponentSlotId) - 1;
        }

        private static class ServiceSlot<T>
        {
            public static readonly int Id = Interlocked.Increment(ref s_NextServiceSlotId) - 1;
        }

        private IServiceComponent[] _components = new IServiceComponent[32];
        private byte[] _componentState = new byte[32];
        private object[] _services = new object[32];

        public static CoreRegistry Instance { get; internal set; } = new CoreRegistry();

        public string InstanceId { get; }

        internal InitializationOptions InitializationOptions { get; set; }

        internal CoreRegistry()
            : this(null)
        {
        }

        internal CoreRegistry(string instanceId)
        {
            InstanceId = instanceId;
        }

        internal static int GetComponentSlotId<T>() where T : IServiceComponent => ComponentSlot<T>.Id;

        public CoreRegistration RegisterPackage<TPackage>(TPackage package) where TPackage : IInitializablePackage
        {
            return CorePackageRegistry.Instance.Register(package);
        }

        [SuppressMessage("ReSharper", "RedundantTypeArgumentsOfMethod")]
        public void RegisterServiceComponent<TComponent>(TComponent component) where TComponent : IServiceComponent
        {
            if (component == null)
            {
                throw new ArgumentNullException(nameof(component));
            }

            int slot = ComponentSlot<TComponent>.Id;
            EnsureComponentCapacity(slot);
            _components[slot] = component;
            _componentState[slot] = StatePresent;
        }

        public TComponent GetServiceComponent<TComponent>() where TComponent : IServiceComponent
        {
            int slot = ComponentSlot<TComponent>.Id;
            var states = _componentState;
            if ((uint)slot < (uint)states.Length)
            {
                byte state = states[slot];
                if (state == StatePresent)
                {
                    return (TComponent)_components[slot];
                }
                if (state == StateOptionalMissing)
                {
                    return default;
                }
            }

            throw new KeyNotFoundException($"There is no component '{typeof(TComponent).Name}' registered in CoreRegistry.");
        }

        public bool TryGetServiceComponent<TComponent>(out TComponent component) where TComponent : IServiceComponent
        {
            int slot = ComponentSlot<TComponent>.Id;
            var states = _componentState;
            if ((uint)slot < (uint)states.Length && states[slot] == StatePresent)
            {
                component = (TComponent)_components[slot];
                return true;
            }

            component = default;
            return false;
        }

        public void RegisterService<T>(T service)
        {
            int slot = ServiceSlot<T>.Id;
            EnsureServiceCapacity(slot);
            _services[slot] = service;
        }

        public T GetService<T>()
        {
            int slot = ServiceSlot<T>.Id;
            var services = _services;
            if ((uint)slot < (uint)services.Length)
            {
                object val = services[slot];
                if (val != null)
                {
                    return (T)val;
                }
            }

            return default;
        }

        internal void MarkOptionalMissingSlots(int[] optionalSlots)
        {
            if (optionalSlots == null || optionalSlots.Length == 0)
            {
                return;
            }

            for (int i = 0; i < optionalSlots.Length; i++)
            {
                int slot = optionalSlots[i];
                EnsureComponentCapacity(slot);
                if (_componentState[slot] == StateUndeclared)
                {
                    _componentState[slot] = StateOptionalMissing;
                }
            }
        }

        internal void ResetComponentsAndServices()
        {
            Array.Clear(_components, 0, _components.Length);
            Array.Clear(_componentState, 0, _componentState.Length);
            Array.Clear(_services, 0, _services.Length);
        }

        private void EnsureComponentCapacity(int slot)
        {
            if (slot < _components.Length)
            {
                return;
            }

            int newSize = _components.Length * 2;
            while (newSize <= slot)
            {
                newSize *= 2;
            }

            Array.Resize(ref _components, newSize);
            Array.Resize(ref _componentState, newSize);
        }

        private void EnsureServiceCapacity(int slot)
        {
            if (slot < _services.Length)
            {
                return;
            }

            int newSize = _services.Length * 2;
            while (newSize <= slot)
            {
                newSize *= 2;
            }

            Array.Resize(ref _services, newSize);
        }
    }
}
