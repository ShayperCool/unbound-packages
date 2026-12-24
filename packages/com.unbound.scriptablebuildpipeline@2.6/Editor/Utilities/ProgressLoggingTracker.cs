namespace UnityEditor.Build.Pipeline.Utilities
{
    public class ProgressLoggingTracker : ProgressTracker
    {
        public ProgressLoggingTracker()
        {
        }

        public override bool UpdateTask(string taskTitle)
        {
            bool result = base.UpdateTask(taskTitle);
            BuildLogger.Log($"[{CurrentTask}/{TaskCount}] {taskTitle}");
            return result;
        }

        public override bool UpdateInfo(string taskInfo)
        {
            bool result = base.UpdateInfo(taskInfo);
            if (!string.IsNullOrEmpty(taskInfo))
                BuildLogger.Log($"  {taskInfo}");
            return result;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
