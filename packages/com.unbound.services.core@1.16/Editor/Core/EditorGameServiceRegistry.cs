using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unity.Services.Core.Editor
{
    public interface IEditorGameServiceIdentifier
    {
        string GetKey();
    }

    public interface IEditorGameServiceEnabler
    {
        void Enable();
        void Disable();
        bool IsEnabled();
    }

    public interface IEditorGameService
    {
        string Name { get; }
        IEditorGameServiceIdentifier Identifier { get; }
        bool RequiresCoppaCompliance { get; }
        bool HasDashboard { get; }
        IEditorGameServiceEnabler Enabler { get; }
        string GetFormattedDashboardUrl();
    }

    public interface IEditorGameServiceRegistry
    {
        IEditorGameService GetEditorGameService<T>() where T : struct, IEditorGameServiceIdentifier;
    }

    public sealed class EditorGameServiceRegistry : IEditorGameServiceRegistry
    {
        private static EditorGameServiceRegistry s_Instance;
        private readonly Dictionary<string, IEditorGameService> _services = new Dictionary<string, IEditorGameService>(StringComparer.Ordinal);
        private bool _discovered;

        public static EditorGameServiceRegistry Instance => s_Instance ??= new EditorGameServiceRegistry();

        internal EditorGameServiceRegistry()
        {
        }

        public IEditorGameService GetEditorGameService<TIdentifier>() where TIdentifier : struct, IEditorGameServiceIdentifier
        {
            EnsureDiscovered();
            string key = default(TIdentifier).GetKey();
            if (key != null && _services.TryGetValue(key, out var service))
            {
                return service;
            }
            return null;
        }

        private void EnsureDiscovered()
        {
            if (_discovered)
            {
                return;
            }
            _discovered = true;

            try
            {
                var types = TypeCache.GetTypesDerivedFrom<IEditorGameService>();
                for (int i = 0; i < types.Count; i++)
                {
                    var t = types[i];
                    if (t == null || t.IsAbstract || t.IsInterface || t.IsGenericTypeDefinition)
                    {
                        continue;
                    }
                    if (t.GetConstructor(Type.EmptyTypes) == null)
                    {
                        continue;
                    }
                    try
                    {
                        var svc = (IEditorGameService)Activator.CreateInstance(t);
                        string key = svc?.Identifier?.GetKey();
                        if (!string.IsNullOrEmpty(key) && !_services.ContainsKey(key))
                        {
                            _services[key] = svc;
                        }
                    }
                    catch (Exception)
                    {
                        // Skip types that fail optional construction.
                    }
                }
            }
            catch (Exception)
            {
                // Non-fatal if TypeCache is unavailable.
            }
        }
    }

    public abstract class EditorGameServiceFlagEnabler : IEditorGameServiceEnabler
    {
        protected abstract string FlagName { get; }
        public event Action ServiceFlagRequestComplete;

        public void Enable()
        {
            EnableLocalSettings();
            ServiceFlagRequestComplete?.Invoke();
        }

        public void Disable()
        {
            DisableLocalSettings();
            ServiceFlagRequestComplete?.Invoke();
        }

        protected abstract void EnableLocalSettings();
        protected abstract void DisableLocalSettings();
        public abstract bool IsEnabled();
    }

    public static class EditorGameServiceDashboardHelper
    {
        public static void OpenDashboard(this IEditorGameService editorGameService)
        {
            if (editorGameService == null || !editorGameService.HasDashboard)
            {
                return;
            }

            string url = editorGameService.GetFormattedDashboardUrl();
            if (!string.IsNullOrEmpty(url))
            {
                Application.OpenURL(url);
            }
        }
    }
}
