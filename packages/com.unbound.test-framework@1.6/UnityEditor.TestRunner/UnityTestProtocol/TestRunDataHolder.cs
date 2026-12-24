// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TestRunner.UnityTestProtocol
{
    [Obsolete("No longer in use")]
    public class TestRunDataHolder : ScriptableSingleton<TestRunDataHolder>, ITestRunDataHolder, ISerializationCallbackReceiver
    {
        [SerializeField]
        private TestRunData[] TestRunData;

        private readonly List<TestRunData> m_TestRunDataList = new List<TestRunData>();

        public IList<TestRunData> TestRunDataList => m_TestRunDataList;

        public TestRunDataHolder()
        {
        }

        public void OnBeforeSerialize()
        {
            TestRunData = m_TestRunDataList.ToArray();
        }

        public void OnAfterDeserialize()
        {
            m_TestRunDataList.Clear();
            if (TestRunData != null)
            {
                for (int i = 0; i < TestRunData.Length; i++)
                {
                    if (TestRunData[i] != null)
                        m_TestRunDataList.Add(TestRunData[i]);
                }
            }
        }
    }
}
