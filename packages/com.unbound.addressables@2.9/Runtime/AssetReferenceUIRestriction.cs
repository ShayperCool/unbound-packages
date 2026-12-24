using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PackedPlayModeBuildLogs
{
    [Serializable]
    public struct RuntimeBuildLog
    {
        public LogType Type;
        public string Message;

        public RuntimeBuildLog(LogType type, string message)
        {
            Type = type;
            Message = message;
        }
    }

    [SerializeField]
    private List<RuntimeBuildLog> m_RuntimeBuildLogs = new List<RuntimeBuildLog>();

    public List<RuntimeBuildLog> RuntimeBuildLogs
    {
        get => m_RuntimeBuildLogs;
        set => m_RuntimeBuildLogs = value;
    }
}

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public class AssetReferenceUIRestriction : Attribute
    {
        public virtual bool ValidateAsset(Object obj)
        {
            return true;
        }

        public virtual bool ValidateAsset(string path)
        {
            return true;
        }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class AssetReferenceUILabelRestriction : AssetReferenceUIRestriction
    {
        public string[] m_AllowedLabels;
        public string m_CachedToString;

        public AssetReferenceUILabelRestriction(params string[] allowedLabels)
        {
            m_AllowedLabels = allowedLabels;
        }

        public override bool ValidateAsset(Object obj)
        {
            return true;
        }

        public override bool ValidateAsset(string path)
        {
            return true;
        }

        public override string ToString()
        {
            if (m_CachedToString == null)
            {
                if (m_AllowedLabels == null || m_AllowedLabels.Length == 0)
                    m_CachedToString = string.Empty;
                else
                    m_CachedToString = string.Join(", ", m_AllowedLabels);
            }
            return m_CachedToString;
        }
    }
}
