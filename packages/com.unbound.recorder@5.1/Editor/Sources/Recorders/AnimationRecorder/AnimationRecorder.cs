// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.IO;
using UnityEditor.Animations;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class AnimationRecorder : GenericRecorder<AnimationRecorderSettings>
    {
        protected internal override void RecordFrame(RecordingSession ctx)
        {
            // AnimationInput.NewFrameReady records each frame snapshot via GameObjectRecorder.TakeSnapshot.
        }

        protected internal override void EndRecording(RecordingSession session)
        {
            if (Recording && m_Inputs != null && m_Inputs.Count > 0 && m_Inputs[0] is AnimationInput animInput)
            {
                var goRecorder = animInput.GameObjectRecorder;
                if (goRecorder != null && goRecorder.isRecording)
                {
                    var clip = new AnimationClip();
                    var inputSettings = Settings.AnimationInputSettings;
                    float fps = Settings.FrameRate > 0.0f ? Settings.FrameRate : 30.0f;

                    var filter = new CurveFilterOptions
                    {
                        keyframeReduction = inputSettings.SimplyCurves != AnimationInputSettings.CurveSimplificationOptions.Disabled,
                        positionError = inputSettings.SimplyCurves == AnimationInputSettings.CurveSimplificationOptions.Lossy ? 0.5f : 0.0f,
                        rotationError = inputSettings.SimplyCurves == AnimationInputSettings.CurveSimplificationOptions.Lossy ? 0.5f : 0.0f,
                        scaleError = inputSettings.SimplyCurves == AnimationInputSettings.CurveSimplificationOptions.Lossy ? 0.5f : 0.0f,
                        floatError = inputSettings.SimplyCurves == AnimationInputSettings.CurveSimplificationOptions.Lossy ? 0.5f : 0.0f
                    };

                    goRecorder.SaveToClip(clip, fps, filter);

                    if (inputSettings.ClampedTangents)
                    {
                        var bindings = AnimationUtility.GetCurveBindings(clip);
                        for (int i = 0; i < bindings.Length; i++)
                        {
                            var curve = AnimationUtility.GetEditorCurve(clip, bindings[i]);
                            if (curve == null)
                                continue;
                            for (int k = 0; k < curve.length; k++)
                            {
                                AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                                AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.ClampedAuto);
                            }
                            AnimationUtility.SetEditorCurve(clip, bindings[i], curve);
                        }
                    }

                    string absPath = Settings.FileNameGenerator.BuildAbsolutePath(session);
                    string assetPath = ToProjectRelativeAssetPath(absPath);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        string absDir = Path.GetDirectoryName(absPath);
                        if (!string.IsNullOrEmpty(absDir) && !Directory.Exists(absDir))
                            Directory.CreateDirectory(absDir);

                        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
                        if (existing != null)
                        {
                            EditorUtility.CopySerialized(clip, existing);
                            EditorUtility.SetDirty(existing);
                            UnityHelpers.Destroy(clip);
                        }
                        else
                        {
                            AssetDatabase.CreateAsset(clip, assetPath);
                        }
                        AssetDatabase.SaveAssets();
                    }
                    else
                    {
                        ConsoleLogMessage("[Recorder] Animation clip output path must be inside Assets/: " + absPath, LogType.Error);
                        UnityHelpers.Destroy(clip);
                    }
                }
            }

            base.EndRecording(session);
        }

        private static string ToProjectRelativeAssetPath(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath))
                return null;

            string normAbs = FileNameGenerator.SanitizePath(Path.GetFullPath(absolutePath));
            string normData = FileNameGenerator.SanitizePath(Path.GetFullPath(Application.dataPath));
            if (normAbs.StartsWith(normData + "/", StringComparison.OrdinalIgnoreCase))
                return "Assets" + normAbs.Substring(normData.Length);

            return null;
        }
    }
}
