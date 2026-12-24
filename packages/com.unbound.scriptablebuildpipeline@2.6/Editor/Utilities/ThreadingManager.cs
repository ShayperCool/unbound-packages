using System;
using System.Collections.Generic;
using System.Threading.Tasks;

internal static class ThreadingManager
{
    public static void QueueTasks(IList<Action> actions, bool multiThreaded)
    {
        if (actions == null || actions.Count == 0)
            return;

        if (!multiThreaded || actions.Count == 1)
        {
            for (int i = 0; i < actions.Count; i++)
                actions[i]?.Invoke();
            return;
        }

        Parallel.For(0, actions.Count, i => actions[i]?.Invoke());
    }
}
