namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IBuildTask
    {
        int Version { get; }
        ReturnCode Run();
    }

    public interface IScriptsCallback : IContextObject
    {
        ReturnCode PostScripts(IBuildParameters parameters, IBuildResults results);
    }

    public interface IDependencyCallback : IContextObject
    {
        ReturnCode PostDependency(IBuildParameters parameters, IDependencyData dependencyData);
    }

    public interface IPackingCallback : IContextObject
    {
        ReturnCode PostPacking(IBuildParameters parameters, IDependencyData dependencyData, IWriteData writeData);
    }

    public interface IWritingCallback : IContextObject
    {
        ReturnCode PostWriting(IBuildParameters parameters, IDependencyData dependencyData, IWriteData writeData, IBuildResults results);
    }
}
