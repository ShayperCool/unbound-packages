namespace Unity.Services.Core.Environments.Internal
{
    internal sealed class Environments : IEnvironments
    {
        public string Current { get; internal set; }

        public Environments(string current)
        {
            Current = string.IsNullOrEmpty(current) ? "production" : current;
        }
    }
}
