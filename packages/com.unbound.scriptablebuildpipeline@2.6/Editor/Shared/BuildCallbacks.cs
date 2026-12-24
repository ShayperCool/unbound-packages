using System;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline
{
    public class BuildCallbacks : IScriptsCallback, IDependencyCallback, IPackingCallback, IWritingCallback
    {
        public Func<IBuildParameters, IBuildResults, ReturnCode> PostScriptsCallbacks { get; set; }
        public Func<IBuildParameters, IDependencyData, ReturnCode> PostDependencyCallback { get; set; }
        public Func<IBuildParameters, IDependencyData, IWriteData, ReturnCode> PostPackingCallback { get; set; }
        public Func<IBuildParameters, IDependencyData, IWriteData, IBuildResults, ReturnCode> PostWritingCallback { get; set; }

        public ReturnCode PostScripts(IBuildParameters parameters, IBuildResults results)
        {
            if (PostScriptsCallbacks == null)
                return ReturnCode.Success;
            return PostScriptsCallbacks(parameters, results);
        }

        public ReturnCode PostDependency(IBuildParameters buildParameters, IDependencyData dependencyData)
        {
            if (PostDependencyCallback == null)
                return ReturnCode.Success;
            return PostDependencyCallback(buildParameters, dependencyData);
        }

        public ReturnCode PostPacking(IBuildParameters buildParameters, IDependencyData dependencyData, IWriteData writeData)
        {
            if (PostPackingCallback == null)
                return ReturnCode.Success;
            return PostPackingCallback(buildParameters, dependencyData, writeData);
        }

        public ReturnCode PostWriting(IBuildParameters parameters, IDependencyData dependencyData, IWriteData writeData, IBuildResults results)
        {
            if (PostWritingCallback == null)
                return ReturnCode.Success;
            return PostWritingCallback(parameters, dependencyData, writeData, results);
        }
    }
}
