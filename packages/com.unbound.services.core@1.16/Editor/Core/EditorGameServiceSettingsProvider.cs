using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace Unity.Services.Core.Editor
{
    public class EditorGameServiceRemoteConfiguration<T> where T : new()
    {
        private readonly string _configUrl;
        private T _cached;
        private bool _hasCached;

        public EditorGameServiceRemoteConfiguration(string configUrl)
        {
            _configUrl = configUrl;
        }

        public void ClearCache()
        {
            _cached = default;
            _hasCached = false;
        }

        public void GetConfiguration(Action<T> onGetConfigurationCompleted)
        {
            if (!_hasCached)
            {
                _cached = new T();
                _hasCached = true;
            }
            onGetConfigurationCompleted?.Invoke(_cached);
        }
    }

    public class CdnConfiguredEndpoint<T> : EditorGameServiceRemoteConfiguration<T> where T : new()
    {
        public CdnConfiguredEndpoint()
            : base(string.Empty)
        {
        }
    }

    public abstract class EditorGameServiceSettingsProvider : SettingsProvider
    {
        protected abstract IEditorGameService EditorGameService { get; }
        protected abstract string Title { get; }
        protected abstract string Description { get; }

        protected EditorGameServiceSettingsProvider(string path, SettingsScope scopes, IEnumerable<string> keywords = null)
            : base(path, scopes, keywords)
        {
        }

        protected static string GenerateProjectSettingsPath(string serviceName)
        {
            return "Project/Services/" + serviceName;
        }

        protected abstract VisualElement GenerateServiceDetailUI();

        protected virtual VisualElement GenerateUnsupportedDetailUI()
        {
            return new VisualElement();
        }
    }

    public static class PlatformSupportUiHelper
    {
        public static VisualElement GeneratePlatformSupport(IEnumerable<string> platforms)
        {
            var container = new VisualElement();
            if (platforms != null)
            {
                foreach (var platform in platforms)
                {
                    if (!string.IsNullOrEmpty(platform))
                    {
                        container.Add(new Label(platform));
                    }
                }
            }
            return container;
        }
    }
}
