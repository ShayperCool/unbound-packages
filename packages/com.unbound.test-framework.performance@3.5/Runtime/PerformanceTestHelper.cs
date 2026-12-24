// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEngine;

namespace Unity.PerformanceTesting
{
    [AddComponentMenu("")]
    internal class PerformanceTestHelper : MonoBehaviour
    {
        [SerializeField]
        public PerformanceTest ActiveTest;

        private void OnEnable()
        {
            if (PerformanceTest.Active == null && ActiveTest != null)
            {
                PerformanceTest.Active = ActiveTest;
            }

            if (PerformanceTest.ActiveHelperObject == null)
            {
                PerformanceTest.ActiveHelperObject = gameObject;
            }
        }
    }
}
