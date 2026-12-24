#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Common;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UIElements;

namespace UnityEditor.U2D.PSD
{
    internal class PSDImporterEditorExternalData : ScriptableObject
    {
        public List<TextureImporterPlatformSettings> platformSettings = new List<TextureImporterPlatformSettings>();

        public void Init(PSDImporter importer)
        {
            if (platformSettings == null)
                platformSettings = new List<TextureImporterPlatformSettings>();
            else
                platformSettings.Clear();

            if (importer == null)
                return;

            var src = importer.platformSettingsList;
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i] == null)
                    continue;
                var copy = new TextureImporterPlatformSettings();
                src[i].CopyTo(copy);
                platformSettings.Add(copy);
            }
        }
    }

    [CanEditMultipleObjects]
    [CustomEditor(typeof(PSDImporter))]
    [MovedFrom("UnityEditor.Experimental.AssetImporters")]
    public class PSDImporterEditor : ScriptedImporterEditor, ITexturePlatformSettingsDataProvider
    {
        private SerializedProperty m_TextureTypeProp;
        private SerializedProperty m_SpriteModeProp;
        private SerializedProperty m_PlatformSettingsProp;
        private TexturePlatformSettingsHelper m_PlatformSettingsHelper;

        public PSDImporterEditor()
        {
        }

        protected override Type extraDataType => typeof(PSDImporterEditorExternalData);

        public override bool showImportedObject => false;

        public SerializedProperty platformSettingsArray => m_PlatformSettingsProp;

        TextureImporterType ITexturePlatformSettingsDataProvider.textureType
        {
            get
            {
                if (target is PSDImporter importer)
                    return importer.textureType;
                return TextureImporterType.Sprite;
            }
        }

        SpriteImportMode ITexturePlatformSettingsDataProvider.spriteImportMode
        {
            get
            {
                if (target is PSDImporter importer)
                    return importer.spriteImportMode;
                return SpriteImportMode.Multiple;
            }
        }

        bool ITexturePlatformSettingsDataProvider.textureTypeHasMultipleDifferentValues =>
            m_TextureTypeProp != null && m_TextureTypeProp.hasMultipleDifferentValues;

        public override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject != null)
            {
                m_TextureTypeProp = serializedObject.FindProperty("m_TextureImporterSettings.m_TextureType");
                m_SpriteModeProp = serializedObject.FindProperty("m_TextureImporterSettings.m_SpriteMode");
            }
            if (extraDataSerializedObject != null)
                m_PlatformSettingsProp = extraDataSerializedObject.FindProperty("platformSettings");

            m_PlatformSettingsHelper = new TexturePlatformSettingsHelper(this);
        }

        public override void OnDisable()
        {
            m_PlatformSettingsHelper = null;
            base.OnDisable();
        }

        protected override void InitializeExtraDataInstance(UnityEngine.Object extraTarget, int targetIndex)
        {
            if (extraTarget is PSDImporterEditorExternalData ext &&
                targets != null && targetIndex >= 0 && targetIndex < targets.Length &&
                targets[targetIndex] is PSDImporter importer)
            {
                ext.Init(importer);
            }
        }

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var imgui = new IMGUIContainer(() =>
            {
                if (serializedObject == null || target == null)
                    return;
                serializedObject.Update();
                DrawDefaultInspector();
                m_PlatformSettingsHelper?.ShowPlatformSpecificSettings();
                serializedObject.ApplyModifiedProperties();
                ApplyRevertGUI();
            });
            root.Add(imgui);
            return root;
        }

        public override bool HasModified()
        {
            if (m_PlatformSettingsHelper != null && m_PlatformSettingsHelper.HasModified())
                return true;
            return base.HasModified();
        }

        protected override void Apply()
        {
            m_PlatformSettingsHelper?.Apply();
            if (targets != null && extraDataTargets != null)
            {
                int count = Math.Min(targets.Length, extraDataTargets.Length);
                for (int i = 0; i < count; i++)
                {
                    if (targets[i] is PSDImporter importer && extraDataTargets[i] is PSDImporterEditorExternalData ext && ext.platformSettings != null)
                    {
                        for (int p = 0; p < ext.platformSettings.Count; p++)
                            importer.SetImporterPlatformSettings(ext.platformSettings[p]);
                    }
                }
            }
            base.Apply();
        }

        public override void SaveChanges()
        {
            base.SaveChanges();
        }

        public override void DiscardChanges()
        {
            base.DiscardChanges();
            if (targets != null && targets.Length > 0)
                m_PlatformSettingsHelper = new TexturePlatformSettingsHelper(this);
            else
                m_PlatformSettingsHelper = null;
        }

        [Obsolete("UnityUpgradeable () -> DiscardChanges")]
        protected override void ResetValues()
        {
            DiscardChanges();
        }

        public override void DrawPreview(Rect r)
        {
            base.DrawPreview(r);
        }

        public override void OnPreviewSettings()
        {
            base.OnPreviewSettings();
        }

        public override bool RequiresConstantRepaint()
        {
            return false;
        }

        public string GetBuildTargetName(SerializedProperty sp)
        {
            if (sp == null)
                return TexturePlatformSettingsHelper.defaultPlatformName;
            var nameProp = sp.FindPropertyRelative("m_Name");
            return nameProp != null && !string.IsNullOrEmpty(nameProp.stringValue)
                ? nameProp.stringValue
                : TexturePlatformSettingsHelper.defaultPlatformName;
        }

        int ITexturePlatformSettingsDataProvider.GetTargetCount() => targets != null ? targets.Length : 0;

        bool ITexturePlatformSettingsDataProvider.ShowPresetSettings() => false;

        bool ITexturePlatformSettingsDataProvider.DoesSourceTextureHaveAlpha(int i) => true;

        bool ITexturePlatformSettingsDataProvider.IsSourceTextureHDR(int i) => false;

        TextureImporterPlatformSettings ITexturePlatformSettingsDataProvider.GetPlatformTextureSettings(int i, string name)
        {
            if (extraDataTargets != null && i >= 0 && i < extraDataTargets.Length &&
                extraDataTargets[i] is PSDImporterEditorExternalData ext && ext.platformSettings != null)
            {
                for (int p = 0; p < ext.platformSettings.Count; p++)
                {
                    if (ext.platformSettings[p] != null && string.Equals(ext.platformSettings[p].name, name, StringComparison.Ordinal))
                    {
                        var copy = new TextureImporterPlatformSettings();
                        ext.platformSettings[p].CopyTo(copy);
                        return copy;
                    }
                }
            }
            if (targets != null && i >= 0 && i < targets.Length && targets[i] is PSDImporter importer)
                return importer.GetPlatformSettingsByName(name);

            return new TextureImporterPlatformSettings { name = name };
        }

        void ITexturePlatformSettingsDataProvider.SetPlatformTextureSettings(int i, TextureImporterPlatformSettings platformSettings)
        {
            if (platformSettings == null)
                return;

            if (extraDataTargets != null && i >= 0 && i < extraDataTargets.Length &&
                extraDataTargets[i] is PSDImporterEditorExternalData ext)
            {
                if (ext.platformSettings == null)
                    ext.platformSettings = new List<TextureImporterPlatformSettings>();

                var copy = new TextureImporterPlatformSettings();
                platformSettings.CopyTo(copy);
                bool replaced = false;
                for (int p = 0; p < ext.platformSettings.Count; p++)
                {
                    if (ext.platformSettings[p] != null && string.Equals(ext.platformSettings[p].name, copy.name, StringComparison.Ordinal))
                    {
                        ext.platformSettings[p] = copy;
                        replaced = true;
                        break;
                    }
                }
                if (!replaced)
                    ext.platformSettings.Add(copy);
                return;
            }

            if (extraDataTargets == null && targets != null && i >= 0 && i < targets.Length && targets[i] is PSDImporter importer)
                importer.SetImporterPlatformSettings(platformSettings);
        }

        void ITexturePlatformSettingsDataProvider.GetImporterSettings(int i, TextureImporterSettings settings)
        {
            if (settings == null)
                return;
            if (targets != null && i >= 0 && i < targets.Length && targets[i] is PSDImporter importer && importer.textureImporterSettings != null)
                importer.textureImporterSettings.CopyTo(settings);
        }
    }
}
#endif
