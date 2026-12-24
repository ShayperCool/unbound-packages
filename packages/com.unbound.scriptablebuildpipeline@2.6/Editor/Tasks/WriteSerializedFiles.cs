using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Content;
using UnityEditor.Build.Pipeline.Injector;
using UnityEditor.Build.Pipeline.Interfaces;
using UnityEditor.Build.Pipeline.Utilities;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Tasks
{
    public class WriteSerializedFiles : IBuildTask, TaskCachingUtility.IRunCachedCallbacks<WriteSerializedFiles.Item>
    {
        internal class Item
        {
            public IWriteOperation Operation;
            public WriteResult Result;
            public SerializedFileMetaData MetaData;
        }

        public int Version => 4;

        [InjectContext(ContextUsage.In)]
        private IBuildParameters m_Parameters;

        [InjectContext(ContextUsage.In)]
        private IDependencyData m_DependencyData;

        [InjectContext(ContextUsage.In)]
        private IWriteData m_WriteData;

        [InjectContext(ContextUsage.InOut)]
        private IBuildResults m_Results;

        [InjectContext(ContextUsage.In, true)]
        private IBuildCache m_Cache;

        [InjectContext(ContextUsage.In, true)]
        private IBuildLogger m_Log;

        [InjectContext(ContextUsage.In, true)]
        private IProgressTracker m_Tracker;

        private BuildSettings m_BuildSettings;
        private string m_OutputFolder;

        public WriteSerializedFiles()
        {
        }

        public ReturnCode Run()
        {
            if (m_WriteData.WriteOperations == null || m_WriteData.WriteOperations.Count == 0)
                return ReturnCode.SuccessNotRun;

            m_BuildSettings = m_Parameters.GetContentBuildSettings();
            m_OutputFolder = string.IsNullOrEmpty(m_Parameters.TempOutputFolder)
                ? ContentPipeline.kTempBuildPath
                : m_Parameters.TempOutputFolder;
            Directory.CreateDirectory(m_OutputFolder);

            var items = new List<Item>(m_WriteData.WriteOperations.Count);
            for (int i = 0; i < m_WriteData.WriteOperations.Count; i++)
                items.Add(new Item { Operation = m_WriteData.WriteOperations[i] });

            return TaskCachingUtility.RunCachedOperation(m_Cache, m_Log, m_Tracker, items, this);
        }

        CacheEntry TaskCachingUtility.IRunCachedCallbacks<Item>.CreateCacheEntry(TaskCachingUtility.WorkItem<Item> item)
        {
            var op = item.Context.Operation;
            Hash128 opHash = op != null ? op.GetHash128(m_Log) : default;
            string fileKey = !string.IsNullOrEmpty(op?.Command?.fileName) ? op.Command.fileName : op?.Command?.internalName;
            return new CacheEntry(CacheEntry.EntryType.Data, default, fileKey, null, Version, opHash);
        }

        CachedInfo TaskCachingUtility.IRunCachedCallbacks<Item>.CreateCachedInfo(TaskCachingUtility.WorkItem<Item> item)
        {
            if (m_Cache != null && item.Entry.IsValid() && item.Context.Result.resourceFiles != null)
            {
                string artDir = m_Cache.GetCachedArtifactsDirectory(item.Entry);
                Directory.CreateDirectory(artDir);
                for (int i = 0; i < item.Context.Result.resourceFiles.Count; i++)
                {
                    var rf = item.Context.Result.resourceFiles[i];
                    if (!string.IsNullOrEmpty(rf.fileName) && File.Exists(rf.fileName))
                    {
                        string dst = Path.Combine(artDir, Path.GetFileName(rf.fileName));
                        File.Copy(rf.fileName, dst, overwrite: true);
                    }
                }
            }

            return new CachedInfo
            {
                Asset = item.Entry,
                Dependencies = Array.Empty<CacheEntry>(),
                Data = new object[] { item.Context.Result, item.Context.MetaData }
            };
        }

        void TaskCachingUtility.IRunCachedCallbacks<Item>.ProcessCached(TaskCachingUtility.WorkItem<Item> item, CachedInfo info)
        {
            if (info?.Data != null && info.Data.Length >= 2 && info.Data[0] is WriteResult cachedResult && m_Cache != null)
            {
                string artDir = m_Cache.GetCachedArtifactsDirectory(info.Asset);
                bool allRestored = true;
                if (cachedResult.resourceFiles != null)
                {
                    for (int i = 0; i < cachedResult.resourceFiles.Count; i++)
                    {
                        var rf = cachedResult.resourceFiles[i];
                        if (string.IsNullOrEmpty(rf.fileName))
                            continue;
                        string src = Path.Combine(artDir, Path.GetFileName(rf.fileName));
                        if (!File.Exists(src))
                        {
                            allRestored = false;
                            break;
                        }
                        string dstDir = Path.GetDirectoryName(rf.fileName);
                        if (!string.IsNullOrEmpty(dstDir))
                            Directory.CreateDirectory(dstDir);
                        File.Copy(src, rf.fileName, overwrite: true);
                    }
                }

                if (allRestored)
                {
                    item.Context.Result = cachedResult;
                    item.Context.MetaData = info.Data[1] as SerializedFileMetaData;
                    return;
                }
            }

            ProcessUncachedInternal(item);
        }

        void TaskCachingUtility.IRunCachedCallbacks<Item>.ProcessUncached(TaskCachingUtility.WorkItem<Item> item)
        {
            ProcessUncachedInternal(item);
        }

        void TaskCachingUtility.IRunCachedCallbacks<Item>.PostProcess(TaskCachingUtility.WorkItem<Item> item)
        {
            var op = item.Context.Operation;
            string fileKey = !string.IsNullOrEmpty(op?.Command?.fileName) ? op.Command.fileName : op?.Command?.internalName;
            if (string.IsNullOrEmpty(fileKey))
                return;

            m_Results.WriteResults[fileKey] = item.Context.Result;
            if (item.Context.MetaData != null)
                m_Results.WriteResultsMetaData[fileKey] = item.Context.MetaData;
        }

        private void ProcessUncachedInternal(TaskCachingUtility.WorkItem<Item> item)
        {
            var op = item.Context.Operation;
            if (op == null)
                return;

            var writeResult = op.Write(m_OutputFolder, m_BuildSettings, m_DependencyData.GlobalUsage);
            item.Context.Result = writeResult;

            Hash128 contentHash = op.GetHash128(m_Log);
            Hash128 rawHash = contentHash;
            if (writeResult.resourceFiles != null && writeResult.resourceFiles.Count > 0)
            {
                string firstFile = writeResult.resourceFiles[0].fileName;
                if (!string.IsNullOrEmpty(firstFile) && File.Exists(firstFile))
                    rawHash = HashingMethods.CalculateFile(firstFile).ToHash128();
            }

            item.Context.MetaData = new SerializedFileMetaData
            {
                ContentHash = contentHash,
                RawFileHash = rawHash
            };
        }
    }
}
