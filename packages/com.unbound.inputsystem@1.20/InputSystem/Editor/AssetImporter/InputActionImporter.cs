// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;

namespace UnityEngine.InputSystem.Editor
{
    [ScriptedImporter(14, "inputactions")]
    internal partial class InputActionImporter : ScriptedImporter
    {
        [SerializeField] internal bool m_GenerateWrapperCode;
        [SerializeField] internal string m_WrapperCodePath;
        [SerializeField] internal string m_WrapperClassName;
        [SerializeField] internal string m_WrapperCodeNamespace;

        public override void OnImportAsset(AssetImportContext ctx)
        {
            if (ctx == null || string.IsNullOrEmpty(ctx.assetPath))
                return;

            string text = File.Exists(ctx.assetPath) ? File.ReadAllText(ctx.assetPath) : "{}";
            string fileName = Path.GetFileNameWithoutExtension(ctx.assetPath);

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.LoadFromJson(text);
            if (string.IsNullOrEmpty(asset.name))
                asset.name = fileName;

            ctx.AddObjectToAsset("<root>", asset);
            ctx.SetMainObject(asset);

            var maps = asset.actionMaps;
            for (int m = 0; m < maps.Count; m++)
            {
                var map = maps[m];
                var actions = map.actions;
                for (int a = 0; a < actions.Count; a++)
                {
                    var action = actions[a];
                    string actionId = action.id.ToString();
                    string subAssetName = $"{map.name}/{action.name}";

                    // Primary visible InputActionReference sub-asset keyed by action GUID
                    var actionRef = ScriptableObject.CreateInstance<InputActionReference>();
                    actionRef.Set(action);
                    actionRef.name = subAssetName;
                    ctx.AddObjectToAsset(actionId, actionRef);

                    // Hidden legacy sub-asset keyed by "Map/Action" for older YAML references
                    var legacyRef = ScriptableObject.CreateInstance<InputActionReference>();
                    legacyRef.Set(action);
                    legacyRef.name = subAssetName;
                    legacyRef.hideFlags = HideFlags.HideInHierarchy;
                    ctx.AddObjectToAsset(subAssetName, legacyRef);
                }
            }

            if (m_GenerateWrapperCode)
            {
                string codePath = !string.IsNullOrEmpty(m_WrapperCodePath)
                    ? m_WrapperCodePath
                    : Path.ChangeExtension(ctx.assetPath, ".cs");

                var options = new InputActionCodeGenerator.Options
                {
                    className = !string.IsNullOrEmpty(m_WrapperClassName) ? m_WrapperClassName : fileName,
                    namespaceName = m_WrapperCodeNamespace,
                    sourceAssetPath = ctx.assetPath
                };

                InputActionCodeGenerator.GenerateWrapperCode(codePath, asset, options);
            }
        }
    }
}
#endif
