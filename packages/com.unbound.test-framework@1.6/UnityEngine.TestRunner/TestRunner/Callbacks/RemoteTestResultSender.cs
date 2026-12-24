// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Text;
using NUnit.Framework.Interfaces;
using UnityEngine.Networking.PlayerConnection;
using UnityEngine.TestRunner.TestLaunchers;

namespace UnityEngine.TestTools.TestRunner.Callbacks
{
    [AddComponentMenu("")]
    internal class RemoteTestResultSender : MonoBehaviour
    {
        internal static readonly Guid kRunStartedMessageId = new Guid("55555555-1111-4000-8000-000000000001");
        internal static readonly Guid kRunFinishedMessageId = new Guid("55555555-1111-4000-8000-000000000002");
        internal static readonly Guid kTestStartedMessageId = new Guid("55555555-1111-4000-8000-000000000003");
        internal static readonly Guid kTestFinishedMessageId = new Guid("55555555-1111-4000-8000-000000000004");

        public void RunStarted(ITest testsToRun)
        {
            if (testsToRun == null)
                return;
            var payload = RemoteTestData.FromTest(testsToRun);
            SendJson(kRunStartedMessageId, payload);
        }

        public void RunFinished(ITestResult testResults)
        {
            if (testResults == null)
                return;
            var payload = RemoteTestResultDataWithTestData.FromResult(testResults);
            SendJson(kRunFinishedMessageId, payload);
        }

        public void TestStarted(ITest test)
        {
            if (test == null)
                return;
            var payload = RemoteTestData.FromTest(test);
            SendJson(kTestStartedMessageId, payload);
        }

        public void TestFinished(ITestResult result)
        {
            if (result == null)
                return;
            var payload = RemoteTestResultDataWithTestData.FromResult(result);
            SendJson(kTestFinishedMessageId, payload);
        }

        private static void SendJson(Guid messageId, object payload)
        {
            var connection = PlayerConnection.instance;
            if (connection == null || !connection.isConnected)
                return;

            string json = JsonUtility.ToJson(payload);
            connection.Send(messageId, Encoding.UTF8.GetBytes(json));
        }
    }
}
