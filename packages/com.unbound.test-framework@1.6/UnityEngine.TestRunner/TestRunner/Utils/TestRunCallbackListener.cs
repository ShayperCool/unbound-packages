// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework.Interfaces;

namespace UnityEngine.TestRunner.Utils
{
    internal class TestRunCallbackListener : ScriptableObject
    {
        private ITestRunCallback[] m_Callbacks;

        internal void EnsureInitialized()
        {
            if (m_Callbacks != null)
                return;

            var list = new List<ITestRunCallback>();
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var asm = assemblies[i];
                if (asm.IsDynamic)
                    continue;

                object[] attrs;
                try
                {
                    attrs = asm.GetCustomAttributes(typeof(TestRunCallbackAttribute), false);
                }
                catch
                {
                    continue;
                }

                for (int j = 0; j < attrs.Length; j++)
                {
                    if (attrs[j] is TestRunCallbackAttribute cbAttr)
                    {
                        try
                        {
                            var cb = cbAttr.ConstructCallback();
                            if (cb != null)
                                list.Add(cb);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogException(ex);
                        }
                    }
                }
            }
            m_Callbacks = list.ToArray();
        }

        public void RunStarted(ITest testsToRun)
        {
            EnsureInitialized();
            for (int i = 0; i < m_Callbacks.Length; i++)
            {
                try { m_Callbacks[i].RunStarted(testsToRun); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void RunFinished(ITestResult testResults)
        {
            EnsureInitialized();
            for (int i = 0; i < m_Callbacks.Length; i++)
            {
                try { m_Callbacks[i].RunFinished(testResults); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void TestStarted(ITest test)
        {
            EnsureInitialized();
            for (int i = 0; i < m_Callbacks.Length; i++)
            {
                try { m_Callbacks[i].TestStarted(test); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void TestFinished(ITestResult result)
        {
            EnsureInitialized();
            for (int i = 0; i < m_Callbacks.Length; i++)
            {
                try { m_Callbacks[i].TestFinished(result); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }
    }
}
