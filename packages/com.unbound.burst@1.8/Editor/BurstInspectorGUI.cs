// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Burst
{
    internal enum BurstTargetCpu
    {
        Auto = 0
    }
}

namespace Unity.Burst.Editor
{
    internal enum DisassemblyKind
    {
        Asm = 0,
        IL = 1,
        UnoptimizedIR = 2,
        OptimizedIR = 3,
        IRPassAnalysis = 4
    }

    internal sealed class BurstInspectorGUI : EditorWindow
    {
        [SerializeField] private BurstTargetCpu _targetCpu = BurstTargetCpu.Auto;
        [SerializeField] private DisassemblyKind _disasmKind = DisassemblyKind.Asm;
        [SerializeField] private DisassemblyKind _oldDisasmKind = DisassemblyKind.Asm;
        [SerializeField] private int _previousTargetIndex = -1;
        [SerializeField] private bool _safetyChecks = false;
        [SerializeField] private bool _showBranchMarkers = true;
        [SerializeField] private bool _enhancedDisassembly = true;
        [SerializeField] private string _searchFilterJobs;
        [SerializeField] private bool _showUnityNamespaceJobs = false;
        [SerializeField] private bool _showDOTSGeneratedJobs = false;
        [SerializeField] private bool _flowCompileTogglesToNewLine = false;
        [SerializeField] private bool _focusTargetJob = true;
        [SerializeField] private string _searchFilterAssembly;
        [SerializeField] private bool _sameTargetButDifferentAssemblyKind = false;
        [SerializeField] internal Vector2 _scrollPos;
        [SerializeField] private bool _searchBarVisible = true;
        [SerializeField] private string _selectedItem;
        [SerializeField] private List<string> targetNames;
        [SerializeField] private bool _isCompileError = false;
        [SerializeField] private bool _prevWasCompileError;
        [SerializeField] private bool _smellTest = false;

        internal static void OpenWindow()
        {
            GetWindow<BurstInspectorGUI>("Burst Inspector");
        }
    }
}
