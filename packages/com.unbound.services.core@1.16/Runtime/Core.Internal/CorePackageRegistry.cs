using System;
using System.Collections.Generic;

namespace Unity.Services.Core.Internal
{
    public sealed class CorePackageRegistry
    {
        internal sealed class PackageNode
        {
            public readonly IInitializablePackage Package;
            public readonly List<int> ProvidedSlots = new List<int>(4);
            public readonly List<(int Slot, Type ComponentType)> RequiredDependencies = new List<(int, Type)>(4);
            public readonly List<int> OptionalDependencies = new List<int>(2);

            public PackageNode(IInitializablePackage package)
            {
                Package = package;
            }
        }

        internal sealed class ResolvedPlan
        {
            public readonly IInitializablePackage[] OrderedPackages;
            public readonly int[] UnprovidedOptionalSlots;

            public ResolvedPlan(IInitializablePackage[] orderedPackages, int[] unprovidedOptionalSlots)
            {
                OrderedPackages = orderedPackages;
                UnprovidedOptionalSlots = unprovidedOptionalSlots;
            }
        }

        private readonly object _sync = new object();
        private readonly List<PackageNode> _packages = new List<PackageNode>(8);
        private readonly Dictionary<int, int> _providerByComponentSlot = new Dictionary<int, int>(32);
        private int _version;
        private int _cachedPlanVersion = -1;
        private ResolvedPlan _cachedPlan;

        public static CorePackageRegistry Instance { get; internal set; } = new CorePackageRegistry();

        internal CorePackageRegistry()
        {
        }

        public CoreRegistration Register<TPackage>(TPackage package) where TPackage : IInitializablePackage
        {
            if (package == null)
            {
                throw new ArgumentNullException(nameof(package));
            }

            lock (_sync)
            {
                int index = _packages.Count;
                _packages.Add(new PackageNode(package));
                _version++;
                return new CoreRegistration(this, index);
            }
        }

        internal void AddProvidedComponent<T>(int packageIndex) where T : IServiceComponent
        {
            int slot = CoreRegistry.GetComponentSlotId<T>();
            lock (_sync)
            {
                if ((uint)packageIndex >= (uint)_packages.Count)
                {
                    return;
                }
                _packages[packageIndex].ProvidedSlots.Add(slot);
                _providerByComponentSlot[slot] = packageIndex;
                _version++;
            }
        }

        internal void AddRequiredDependency<T>(int packageIndex) where T : IServiceComponent
        {
            int slot = CoreRegistry.GetComponentSlotId<T>();
            lock (_sync)
            {
                if ((uint)packageIndex >= (uint)_packages.Count)
                {
                    return;
                }
                _packages[packageIndex].RequiredDependencies.Add((slot, typeof(T)));
                _version++;
            }
        }

        internal void AddOptionalDependency<T>(int packageIndex) where T : IServiceComponent
        {
            int slot = CoreRegistry.GetComponentSlotId<T>();
            lock (_sync)
            {
                if ((uint)packageIndex >= (uint)_packages.Count)
                {
                    return;
                }
                _packages[packageIndex].OptionalDependencies.Add(slot);
                _version++;
            }
        }

        internal ResolvedPlan BuildInitializationPlan()
        {
            lock (_sync)
            {
                if (_cachedPlan != null && _cachedPlanVersion == _version)
                {
                    return _cachedPlan;
                }

                int count = _packages.Count;
                var adjacency = new List<int>[count];
                var inDegree = new int[count];
                for (int i = 0; i < count; i++)
                {
                    adjacency[i] = new List<int>(4);
                }

                var unprovidedOptionals = new HashSet<int>();

                for (int pkgIdx = 0; pkgIdx < count; pkgIdx++)
                {
                    var node = _packages[pkgIdx];
                    var reqs = node.RequiredDependencies;
                    for (int r = 0; r < reqs.Count; r++)
                    {
                        var (depSlot, depType) = reqs[r];
                        if (!_providerByComponentSlot.TryGetValue(depSlot, out int providerIdx))
                        {
                            throw new ServicesInitializationException(
                                $"Missing required component dependency '{depType.FullName}' for package '{node.Package.GetType().FullName}'.");
                        }
                        if (providerIdx != pkgIdx)
                        {
                            adjacency[providerIdx].Add(pkgIdx);
                            inDegree[pkgIdx]++;
                        }
                    }

                    var opts = node.OptionalDependencies;
                    for (int o = 0; o < opts.Count; o++)
                    {
                        int depSlot = opts[o];
                        if (_providerByComponentSlot.TryGetValue(depSlot, out int providerIdx))
                        {
                            if (providerIdx != pkgIdx)
                            {
                                adjacency[providerIdx].Add(pkgIdx);
                                inDegree[pkgIdx]++;
                            }
                        }
                        else
                        {
                            unprovidedOptionals.Add(depSlot);
                        }
                    }
                }

                // O(V + E) Kahn topological sort with explicit cycle detection.
                var queue = new Queue<int>(count);
                for (int i = 0; i < count; i++)
                {
                    if (inDegree[i] == 0)
                    {
                        queue.Enqueue(i);
                    }
                }

                var ordered = new IInitializablePackage[count];
                int outIndex = 0;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    ordered[outIndex++] = _packages[current].Package;
                    var neighbors = adjacency[current];
                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        int next = neighbors[i];
                        if (--inDegree[next] == 0)
                        {
                            queue.Enqueue(next);
                        }
                    }
                }

                if (outIndex != count)
                {
                    throw new CircularDependencyException("Circular dependency detected among registered service packages.");
                }

                var optionalArray = unprovidedOptionals.Count == 0 ? Array.Empty<int>() : new int[unprovidedOptionals.Count];
                int optIdx = 0;
                foreach (int slot in unprovidedOptionals)
                {
                    optionalArray[optIdx++] = slot;
                }

                _cachedPlan = new ResolvedPlan(ordered, optionalArray);
                _cachedPlanVersion = _version;
                return _cachedPlan;
            }
        }
    }
}
