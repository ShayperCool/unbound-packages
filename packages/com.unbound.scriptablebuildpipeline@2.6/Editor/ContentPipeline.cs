using System;
using System.Collections.Generic;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEditor.Build.Utilities;

namespace UnityEditor.Build.Pipeline
{
    public static class ContentPipeline
    {
        public const string kScriptBuildPath = "Library/PlayerScriptAssemblies";
        public const string kTempBuildPath = "Temp/ContentBuildData";

        public static BuildCallbacks BuildCallbacks = new BuildCallbacks();

        public static ReturnCode BuildAssetBundles(
            IBundleBuildParameters parameters,
            IBundleBuildContent content,
            out IBundleBuildResults result)
        {
            var taskList = DefaultBuildTasks.Create(DefaultBuildTasks.Preset.AssetBundleCompatible);
            return BuildAssetBundles(parameters, content, out result, taskList);
        }

        public static ReturnCode BuildAssetBundles(
            IBundleBuildParameters parameters,
            IBundleBuildContent content,
            out IBundleBuildResults result,
            IList<IBuildTask> taskList,
            params IContextObject[] contextObjects)
        {
            result = new BundleBuildResults();

            if (parameters == null)
            {
                BuildLogger.LogException(new ArgumentNullException(nameof(parameters)));
                return ReturnCode.Exception;
            }

            if (content == null)
            {
                BuildLogger.LogException(new ArgumentNullException(nameof(content)));
                return ReturnCode.Exception;
            }

            if (taskList == null)
            {
                BuildLogger.LogException(new ArgumentNullException(nameof(taskList)));
                return ReturnCode.Exception;
            }

            BuildContext buildContext;
            try
            {
                buildContext = new BuildContext(contextObjects);
            }
            catch (Exception ex)
            {
                BuildLogger.LogException(ex);
                return ReturnCode.Exception;
            }

            buildContext.SetContextObject(parameters);
            buildContext.SetContextObject(content);
            buildContext.SetContextObject(result);

            if (BuildCallbacks != null)
            {
                if (!buildContext.ContainsContextObject<IScriptsCallback>())
                    buildContext.SetContextObject<IScriptsCallback>(BuildCallbacks);
                if (!buildContext.ContainsContextObject<IDependencyCallback>())
                    buildContext.SetContextObject<IDependencyCallback>(BuildCallbacks);
                if (!buildContext.ContainsContextObject<IPackingCallback>())
                    buildContext.SetContextObject<IPackingCallback>(BuildCallbacks);
                if (!buildContext.ContainsContextObject<IWritingCallback>())
                    buildContext.SetContextObject<IWritingCallback>(BuildCallbacks);
            }

            BuildCache ownedCache = null;
            ProgressTracker ownedTracker = null;
            BuildInterfacesWrapper ownedInterfacesWrapper = null;
            SceneStateCleanup ownedSceneCleanup = null;

            try
            {
                if (!buildContext.ContainsContextObject<IBuildLogger>())
                    buildContext.SetContextObject(new BuildLog());

                if (!buildContext.ContainsContextObject<IProgressTracker>())
                {
                    ownedTracker = new ProgressTracker();
                    buildContext.SetContextObject(ownedTracker);
                }

                if (parameters.UseCache && !buildContext.ContainsContextObject<IBuildCache>())
                {
                    ownedCache = string.IsNullOrEmpty(parameters.CacheServerHost)
                        ? new BuildCache()
                        : new BuildCache(parameters.CacheServerHost, parameters.CacheServerPort);
                    buildContext.SetContextObject(ownedCache);
                }

                if (!buildContext.ContainsContextObject<IDeterministicIdentifiers>())
                    buildContext.SetContextObject(new PrefabPackedIdentifiers());

                if (!buildContext.ContainsContextObject<IEditorBuildCallbacks>())
                {
                    ownedInterfacesWrapper = new BuildInterfacesWrapper();
                    ownedInterfacesWrapper.InitializeCallbacks();
                    buildContext.SetContextObject(ownedInterfacesWrapper);
                }

                ownedSceneCleanup = new SceneStateCleanup();

                return BuildTasksRunner.Run(taskList, buildContext);
            }
            catch (Exception ex)
            {
                BuildLogger.LogException(ex);
                return ReturnCode.Exception;
            }
            finally
            {
                ownedSceneCleanup?.Dispose();
                ownedInterfacesWrapper?.Dispose();
                ownedTracker?.Dispose();
                ownedCache?.Dispose();
            }
        }
    }
}
