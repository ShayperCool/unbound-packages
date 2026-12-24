using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class TrackerExtensions
    {
        public static bool UpdateTaskUnchecked(this IProgressTracker tracker, string title)
        {
            return tracker == null || tracker.UpdateTask(title);
        }

        public static bool UpdateInfoUnchecked(this IProgressTracker tracker, string info)
        {
            return tracker == null || tracker.UpdateInfo(info);
        }
    }
}
