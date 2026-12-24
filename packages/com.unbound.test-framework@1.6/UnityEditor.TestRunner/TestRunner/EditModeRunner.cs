// MIT License - Copyright (c) 2026 Unbound Contributors

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.TestTools.TestRunner
{
    internal class EditModeRunner : ScriptableObject
    {
        [SerializeField]
        private int m_CurrentPC;

        [SerializeField]
        private bool m_ExecuteOnEnable;

        [SerializeField]
        private List<string> m_AlreadyStartedTests = new List<string>();

        [SerializeField]
        private List<TestResultSerializer> m_ExecutedTests = new List<TestResultSerializer>();

        [SerializeField]
        private string[] m_OrderedTestNames;

        [SerializeField]
        public bool RunFinished;

        [SerializeField]
        private bool m_DisableNestedEnumeratorBugfix;

        internal int CurrentPC
        {
            get => m_CurrentPC;
            set => m_CurrentPC = value;
        }

        internal bool ExecuteOnEnable
        {
            get => m_ExecuteOnEnable;
            set => m_ExecuteOnEnable = value;
        }

        internal List<string> AlreadyStartedTests => m_AlreadyStartedTests;
        internal List<TestResultSerializer> ExecutedTests => m_ExecutedTests;

        internal string[] OrderedTestNames
        {
            get => m_OrderedTestNames;
            set => m_OrderedTestNames = value;
        }

        internal bool DisableNestedEnumeratorBugfix
        {
            get => m_DisableNestedEnumeratorBugfix;
            set => m_DisableNestedEnumeratorBugfix = value;
        }
    }
}
