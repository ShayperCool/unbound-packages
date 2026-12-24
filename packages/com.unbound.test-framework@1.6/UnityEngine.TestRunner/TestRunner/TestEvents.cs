// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using NUnit.Framework.Interfaces;
using UnityEngine.Events;

namespace UnityEngine.TestTools.TestRunner
{
    [Serializable]
    internal class TestStartedEvent : UnityEvent<ITest>
    {
    }

    [Serializable]
    internal class TestFinishedEvent : UnityEvent<ITestResult>
    {
    }

    [Serializable]
    internal class RunStartedEvent : UnityEvent<ITest>
    {
    }

    [Serializable]
    internal class RunFinishedEvent : UnityEvent<ITestResult>
    {
    }
}
