// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using Unity.AI.Navigation.Editor.Converter;
using UnityEditor;

namespace Unity.AI.Navigation.Updater
{
    internal sealed class OffMeshLinkConverter : SystemConverter
    {
        public override string name => "OffMeshLink Converter";
        public override string info => "Replaces legacy OffMeshLink components with NavMeshLink components.";
        public override int priority => 1;
        public override Type container => typeof(NavigationConverterContainer);

        public override void OnInitialize(InitializeConverterContext context, Action callback)
        {
            var sceneGuids = AssetDatabase.FindAssets("t:Scene");
            for (int i = 0; i < sceneGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                if (!string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal))
                {
                    context.AddAssetToConvert(new ConverterItemDescriptor
                    {
                        name = System.IO.Path.GetFileNameWithoutExtension(path),
                        info = path,
                        additionalData = path,
                    });
                }
            }
            callback?.Invoke();
        }

        public override void OnRun(ref RunItemContext context)
        {
            string scenePath = context.item.descriptor.additionalData;
            if (string.IsNullOrEmpty(scenePath))
            {
                context.didFail = true;
                context.info = "Missing scene path.";
                return;
            }

            if (!OffMeshLinkUpdaterUtility.ConvertOffMeshLinksInScene(scenePath, out string message))
            {
                context.didFail = true;
                context.info = message;
            }
            else
            {
                context.info = message;
            }
        }
    }
}
