// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using UnityEngine.TestTools.TestRunner.GUI;

namespace UnityEngine.TestTools.TestRunner
{
    [AddComponentMenu("")]
    internal class PlaymodeTestsController : MonoBehaviour
    {
        internal const string kPlaymodeTestControllerName = "Code-based tests runner";

        [SerializeField]
        private List<string> m_AssembliesWithTests = new List<string>();

        [SerializeField]
        internal TestStartedEvent testStartedEvent = new TestStartedEvent();

        [SerializeField]
        internal TestFinishedEvent testFinishedEvent = new TestFinishedEvent();

        [SerializeField]
        internal RunStartedEvent runStartedEvent = new RunStartedEvent();

        [SerializeField]
        internal RunFinishedEvent runFinishedEvent = new RunFinishedEvent();

        [SerializeField]
        public PlaymodeTestsControllerSettings settings = new PlaymodeTestsControllerSettings();

        [NonSerialized]
        public bool RunInfrastructureHasRegistered;

        private Coroutine m_RunCoroutine;
        private IEnumerator m_ActiveFlattenedRoutine;
        private UnityTestExecutionEngine m_Engine;
        private bool m_IsRunning;
        private bool m_HasStarted;

        internal List<string> AssembliesWithTests
        {
            get => m_AssembliesWithTests;
            set => m_AssembliesWithTests = value ?? new List<string>();
        }

        internal bool IsRunning => m_IsRunning;
        internal ITestResult LastResult { get; private set; }
        internal Action<ITestResult> OnCompleted { get; set; }

        public static bool IsControllerOnScene()
        {
            return GameObject.Find(kPlaymodeTestControllerName) != null;
        }

        public static PlaymodeTestsController GetController()
        {
            var go = GameObject.Find(kPlaymodeTestControllerName);
            return go != null ? go.GetComponent<PlaymodeTestsController>() : null;
        }

        private void Start()
        {
            if (m_HasStarted || m_IsRunning || !Application.isPlaying)
                return;

            if (RunInfrastructureHasRegistered || (m_AssembliesWithTests != null && m_AssembliesWithTests.Count > 0))
            {
                BeginRun();
            }
        }

        internal void BeginRun()
        {
            if (m_HasStarted || m_IsRunning)
                return;

            m_HasStarted = true;
            m_IsRunning = true;
            m_RunCoroutine = StartCoroutine(RunTestsCoroutine());
        }

        internal void CancelRun()
        {
            if (m_RunCoroutine != null)
            {
                StopCoroutine(m_RunCoroutine);
                m_RunCoroutine = null;
            }
            DisposeActiveRoutine();
            m_Engine?.Cancel();
            m_IsRunning = false;
        }

        private void DisposeActiveRoutine()
        {
            var routine = m_ActiveFlattenedRoutine;
            m_ActiveFlattenedRoutine = null;
            if (routine is IDisposable d)
            {
                try { d.Dispose(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        private IEnumerator RunTestsCoroutine()
        {
            var assemblies = UnityTestExecutionEngine.ResolveAssembliesByName(m_AssembliesWithTests);
            var filters = settings?.filters;
            var rootSuite = UnityTestExecutionEngine.BuildTestTree(
                Application.productName ?? "Tests",
                assemblies,
                TestPlatform.PlayMode,
                isEditorOnly: false,
                filters,
                settings?.orderedTestNames,
                settings?.randomOrderSeed ?? 0);

            m_Engine = new UnityTestExecutionEngine(
                isPlayMode: true,
                retryCount: settings?.retryCount ?? 0,
                repeatCount: settings?.repeatCount ?? 0,
                onRunStarted: t => runStartedEvent?.Invoke(t),
                onTestStarted: t => testStartedEvent?.Invoke(t),
                onTestFinished: r => testFinishedEvent?.Invoke(r),
                onRunFinished: r =>
                {
                    LastResult = r;
                    runFinishedEvent?.Invoke(r);
                });

            m_ActiveFlattenedRoutine = UnityTestExecutionEngine.FlattenCoroutine(m_Engine.ExecuteSuiteCoroutine(rootSuite));
            try
            {
                yield return m_ActiveFlattenedRoutine;
            }
            finally
            {
                DisposeActiveRoutine();
            }

            m_IsRunning = false;
            var completed = OnCompleted;
            completed?.Invoke(LastResult);
        }

        private void OnDestroy()
        {
            CancelRun();
        }
    }
}
