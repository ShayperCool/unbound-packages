namespace UnityEditor.Build.Pipeline.Interfaces
{
    public interface IProgressTracker : IContextObject
    {
        float Progress { get; }
        int TaskCount { get; set; }
        bool UpdateInfo(string taskInfo);
        bool UpdateTask(string taskTitle);
    }
}
