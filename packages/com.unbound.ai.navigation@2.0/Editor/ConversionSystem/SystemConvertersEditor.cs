// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unity.AI.Navigation.Editor.Converter
{
    internal enum Status
    {
        Pending,
        Warning,
        Error,
        Success,
    }

    [Serializable]
    internal struct ConverterItemState
    {
        public bool isActive;
        public string message;
        public Status status;
    }

    [Serializable]
    internal class ConverterItems
    {
        public List<ConverterItemDescriptor> itemDescriptors = new List<ConverterItemDescriptor>();
    }

    [Serializable]
    internal class ConverterState
    {
        public bool isEnabled;
        public bool isActive;
        public bool isLoading;
        public bool isInitialized;
        public List<ConverterItemState> items = new List<ConverterItemState>();
        public int pending;
        public int warnings;
        public int errors;
        public int success;
    }

    internal class SystemConvertersEditor : EditorWindow
    {
        public VisualTreeAsset converterEditorAsset;
        public VisualTreeAsset converterListAsset;
        public VisualTreeAsset converterItem;

        [SerializeField]
        List<ConverterState> m_ConverterStates = new List<ConverterState>();

        readonly List<SystemConverter> m_Converters = new List<SystemConverter>();
        readonly List<ConverterItems> m_Items = new List<ConverterItems>();

        internal static void ShowWindow(string title, Type containerType)
        {
            var window = GetWindow<SystemConvertersEditor>(title);
            window.InitializeForContainer(containerType);
            window.Show();
        }

        internal void InitializeForContainer(Type containerType)
        {
            m_Converters.Clear();
            m_Items.Clear();
            m_ConverterStates.Clear();

            foreach (var type in TypeCache.GetTypesDerivedFrom<SystemConverter>())
            {
                if (type.IsAbstract)
                    continue;

                if (Activator.CreateInstance(type) is SystemConverter converter &&
                    (containerType == null || converter.container == containerType))
                {
                    m_Converters.Add(converter);
                }
            }

            m_Converters.Sort((a, b) => a.priority.CompareTo(b.priority));

            for (int i = 0; i < m_Converters.Count; i++)
            {
                m_Items.Add(new ConverterItems());
                m_ConverterStates.Add(new ConverterState { isEnabled = m_Converters[i].isEnabled, isActive = true });
            }
        }

        internal void InitializeConverters()
        {
            for (int i = 0; i < m_Converters.Count; i++)
            {
                var converter = m_Converters[i];
                var state = m_ConverterStates[i];
                var bag = m_Items[i];
                bag.itemDescriptors.Clear();
                state.items.Clear();
                state.pending = 0;
                state.warnings = 0;
                state.errors = 0;
                state.success = 0;
                state.isLoading = true;

                var ctx = new InitializeConverterContext();
                converter.OnInitialize(ctx, () =>
                {
                    bag.itemDescriptors.AddRange(ctx.items);
                    for (int j = 0; j < ctx.items.Count; j++)
                    {
                        var desc = ctx.items[j];
                        bool hasWarn = !string.IsNullOrEmpty(desc.warningMessage);
                        state.items.Add(new ConverterItemState
                        {
                            isActive = true,
                            message = desc.warningMessage ?? string.Empty,
                            status = hasWarn ? Status.Warning : Status.Pending,
                        });
                        if (hasWarn)
                            state.warnings++;
                        else
                            state.pending++;
                    }
                    state.isLoading = false;
                    state.isInitialized = true;
                });
            }
        }

        internal void RunActiveConverters()
        {
            for (int i = 0; i < m_Converters.Count; i++)
            {
                var state = m_ConverterStates[i];
                if (!state.isEnabled || !state.isActive || !state.isInitialized)
                    continue;

                var converter = m_Converters[i];
                var descriptors = m_Items[i].itemDescriptors;
                converter.OnPreRun();
                state.pending = 0;
                state.errors = 0;
                state.success = 0;

                for (int j = 0; j < descriptors.Count && j < state.items.Count; j++)
                {
                    var itemState = state.items[j];
                    if (!itemState.isActive)
                        continue;

                    var info = new ConverterItemInfo { index = j, descriptor = descriptors[j] };
                    var runCtx = new RunItemContext(info);
                    converter.OnRun(ref runCtx);

                    itemState.message = runCtx.info ?? string.Empty;
                    if (runCtx.didFail)
                    {
                        itemState.status = Status.Error;
                        state.errors++;
                    }
                    else
                    {
                        itemState.status = Status.Success;
                        state.success++;
                    }
                    state.items[j] = itemState;
                }

                converter.OnPostRun();
            }
        }

        void CreateGUI()
        {
            if (converterEditorAsset != null)
                converterEditorAsset.CloneTree(rootVisualElement);
        }
    }
}
