using System;
using System.Collections.Generic;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;

namespace UnityEditor.Build.Pipeline
{
    public static class BuildTasksRunner
    {
        public static ReturnCode Validate(IList<IBuildTask> pipeline, IBuildContext context)
        {
            return ReturnCode.Success;
        }

        public static ReturnCode Run(IList<IBuildTask> pipeline, IBuildContext context)
        {
            if (pipeline == null)
            {
                BuildLogger.LogException(new ArgumentNullException(nameof(pipeline)));
                return ReturnCode.Exception;
            }

            if (context == null)
            {
                BuildLogger.LogException(new ArgumentNullException(nameof(context)));
                return ReturnCode.Exception;
            }

            context.TryGetContextObject(out IProgressTracker tracker);
            context.TryGetContextObject(out IBuildLogger log);

            if (tracker != null)
                tracker.TaskCount = pipeline.Count;

            for (int i = 0; i < pipeline.Count; i++)
            {
                IBuildTask task = pipeline[i];
                if (task == null)
                    continue;

                string taskName = task.GetType().Name;
                if (tracker != null && !tracker.UpdateTask(taskName))
                    return ReturnCode.Canceled;

                ReturnCode rc;
                try
                {
                    using (log.ScopedStep(LogLevel.Info, taskName))
                    {
                        ContextInjector.Inject(context, task);
                        rc = task.Run();
                        if (rc >= ReturnCode.Success)
                            ContextInjector.Extract(context, task);
                    }
                }
                catch (Exception ex)
                {
                    BuildLogger.LogError($"Build Task {taskName} failed with exception:\n{ex}");
                    return ReturnCode.Exception;
                }

                if (rc < ReturnCode.Success)
                    return rc;
            }

            return ReturnCode.Success;
        }
    }
}
