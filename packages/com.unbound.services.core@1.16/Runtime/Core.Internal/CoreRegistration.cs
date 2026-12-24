namespace Unity.Services.Core.Internal
{
    public readonly struct CoreRegistration
    {
        private readonly CorePackageRegistry _registry;
        private readonly int _packageIndex;

        internal CoreRegistration(CorePackageRegistry registry, int packageIndex)
        {
            _registry = registry;
            _packageIndex = packageIndex;
        }

        public CoreRegistration DependsOn<T>() where T : IServiceComponent
        {
            _registry?.AddRequiredDependency<T>(_packageIndex);
            return this;
        }

        public CoreRegistration OptionallyDependsOn<T>() where T : IServiceComponent
        {
            _registry?.AddOptionalDependency<T>(_packageIndex);
            return this;
        }

        public CoreRegistration ProvidesComponent<T>() where T : IServiceComponent
        {
            _registry?.AddProvidedComponent<T>(_packageIndex);
            return this;
        }
    }
}
