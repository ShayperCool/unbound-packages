// MIT License - Copyright (c) 2026 Unbound Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;

namespace UnityEditor.TestTools.TestRunner
{
    internal class TestListCacheData : ScriptableSingleton<TestListCacheData>
    {
        [SerializeField]
        private List<TestPlatform> m_Platforms = new List<TestPlatform>();

        internal List<TestPlatform> Platforms => m_Platforms;
    }
}
