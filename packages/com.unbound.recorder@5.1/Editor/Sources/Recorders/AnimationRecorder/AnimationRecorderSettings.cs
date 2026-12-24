// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [Serializable]
    [RecorderSettings(typeof(AnimationRecorder), "Animation Clip", "animation_recorder")]
    public class AnimationRecorderSettings : RecorderSettings
    {
        [SerializeField]
        private AnimationInputSettings m_AnimationInputSettings = new AnimationInputSettings();

        public AnimationRecorderSettings()
        {
            FileNameGenerator.ForceAssetsFolder = true;
            FileNameGenerator.Root = OutputPath.Root.AssetsFolder;
            FileNameGenerator.Leaf = "Animations";
            FileNameGenerator.FileName = "animation_" + DefaultWildcard.GeneratePattern("GameObject") + "_" + DefaultWildcard.Take;
            RegisterWildcards();
        }

        public AnimationInputSettings AnimationInputSettings
        {
            get => m_AnimationInputSettings ?? (m_AnimationInputSettings = new AnimationInputSettings());
            set => m_AnimationInputSettings = value;
        }

        public override IEnumerable<RecorderInputSettings> InputsSettings
        {
            get
            {
                yield return AnimationInputSettings;
            }
        }

        protected internal override string Extension => "anim";

        public override bool IsPlatformSupported => true;

        public override void OnAfterDuplicate()
        {
            base.OnAfterDuplicate();
            AnimationInputSettings.DuplicateExposedReference();
        }

        protected override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize();
            FileNameGenerator.ForceAssetsFolder = true;
            RegisterWildcards();
        }

        protected internal override void GetErrors(List<string> errors)
        {
            base.GetErrors(errors);
        }

        private void RegisterWildcards()
        {
            FileNameGenerator.AddWildcard(DefaultWildcard.GeneratePattern("GameObject"), ResolveGameObjectName);
            FileNameGenerator.AddWildcard(DefaultWildcard.GeneratePattern("GameObjectScene"), ResolveGameObjectSceneName);
        }

        private string ResolveGameObjectName(RecordingSession session)
        {
            var go = AnimationInputSettings.gameObject;
            return go != null ? go.name : "None";
        }

        private string ResolveGameObjectSceneName(RecordingSession session)
        {
            var go = AnimationInputSettings.gameObject;
            return (go != null && go.scene.IsValid() && !string.IsNullOrEmpty(go.scene.name)) ? go.scene.name : "None";
        }
    }
}
