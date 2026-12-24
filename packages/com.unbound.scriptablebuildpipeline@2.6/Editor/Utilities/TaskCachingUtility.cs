using System;
using System.Collections.Generic;
using UnityEditor.Build.Pipeline.Interfaces;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal static class TaskCachingUtility
    {
        internal class WorkItem<T>
        {
            public T Context;
            public CacheEntry Entry;
            public CachedInfo Info;
            public int Index;

            public WorkItem(T context, int index)
            {
                Context = context;
                Index = index;
            }
        }

        internal interface IRunCachedCallbacks<T>
        {
            CacheEntry CreateCacheEntry(WorkItem<T> item);
            CachedInfo CreateCachedInfo(WorkItem<T> item);
            void ProcessCached(WorkItem<T> item, CachedInfo info);
            void ProcessUncached(WorkItem<T> item);
            void PostProcess(WorkItem<T> item);
        }

        public static ReturnCode RunCachedOperation<T>(
            IBuildCache cache,
            IBuildLogger log,
            IProgressTracker tracker,
            IList<T> items,
            IRunCachedCallbacks<T> callbacks)
        {
            if (items == null || items.Count == 0)
                return ReturnCode.Success;

            var workItems = new List<WorkItem<T>>(items.Count);
            for (int i = 0; i < items.Count; i++)
                workItems.Add(new WorkItem<T>(items[i], i));

            IList<CachedInfo> loaded = null;
            if (cache != null)
            {
                var entries = new CacheEntry[workItems.Count];
                for (int i = 0; i < workItems.Count; i++)
                {
                    workItems[i].Entry = callbacks.CreateCacheEntry(workItems[i]);
                    entries[i] = workItems[i].Entry;
                }
                cache.LoadCachedData(entries, out loaded);
            }

            var toSave = new List<CachedInfo>();
            for (int i = 0; i < workItems.Count; i++)
            {
                if (tracker != null && !tracker.UpdateInfo($"Item {i + 1}/{workItems.Count}"))
                    return ReturnCode.Canceled;

                var item = workItems[i];
                CachedInfo info = (loaded != null && i < loaded.Count) ? loaded[i] : null;
                if (info != null && cache != null && !cache.HasAssetOrDependencyChanged(info))
                {
                    item.Info = info;
                    callbacks.ProcessCached(item, info);
                }
                else
                {
                    callbacks.ProcessUncached(item);
                    if (cache != null)
                    {
                        var newInfo = callbacks.CreateCachedInfo(item);
                        if (newInfo != null)
                            toSave.Add(newInfo);
                    }
                }
                callbacks.PostProcess(item);
            }

            if (cache != null && toSave.Count > 0)
                cache.SaveCachedData(toSave);

            return ReturnCode.Success;
        }
    }
}
