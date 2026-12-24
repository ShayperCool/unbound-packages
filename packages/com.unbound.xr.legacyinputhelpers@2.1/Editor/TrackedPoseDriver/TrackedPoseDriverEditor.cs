// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;

namespace UnityEngine.SpatialTracking
{
    [CustomEditor(typeof(TrackedPoseDriver))]
    [CanEditMultipleObjects]
    internal class TrackedPoseDriverEditor : Editor
    {
        private static readonly GUIContent s_DeviceLabel = new GUIContent("Device");
        private static readonly GUIContent s_PoseSourceLabel = new GUIContent("Pose Source");

        private static readonly TrackedPoseDriver.TrackedPose[] s_GenericDevicePoses =
        {
            TrackedPoseDriver.TrackedPose.LeftEye,
            TrackedPoseDriver.TrackedPose.RightEye,
            TrackedPoseDriver.TrackedPose.Center,
            TrackedPoseDriver.TrackedPose.Head,
            TrackedPoseDriver.TrackedPose.ColorCamera,
        };

        private static readonly GUIContent[] s_GenericDevicePoseLabels =
        {
            new GUIContent("Left Eye"),
            new GUIContent("Right Eye"),
            new GUIContent("Center Eye - HMD Reference"),
            new GUIContent("Head"),
            new GUIContent("Color Camera"),
        };

        private static readonly TrackedPoseDriver.TrackedPose[] s_ControllerPoses =
        {
            TrackedPoseDriver.TrackedPose.LeftPose,
            TrackedPoseDriver.TrackedPose.RightPose,
        };

        private static readonly GUIContent[] s_ControllerPoseLabels =
        {
            new GUIContent("Left Controller"),
            new GUIContent("Right Controller"),
        };

        private static readonly TrackedPoseDriver.TrackedPose[] s_RemotePoses =
        {
            TrackedPoseDriver.TrackedPose.RemotePose,
        };

        private static readonly GUIContent[] s_RemotePoseLabels =
        {
            new GUIContent("Remote"),
        };

        private SerializedProperty m_Device;
        private SerializedProperty m_PoseSource;
        private SerializedProperty m_PoseProviderComponent;
        private SerializedProperty m_TrackingType;
        private SerializedProperty m_UpdateType;
        private SerializedProperty m_UseRelativeTransform;

        private void OnEnable()
        {
            m_Device = serializedObject.FindProperty("m_Device");
            m_PoseSource = serializedObject.FindProperty("m_PoseSource");
            m_PoseProviderComponent = serializedObject.FindProperty("m_PoseProviderComponent");
            m_TrackingType = serializedObject.FindProperty("m_TrackingType");
            m_UpdateType = serializedObject.FindProperty("m_UpdateType");
            m_UseRelativeTransform = serializedObject.FindProperty("m_UseRelativeTransform");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(m_Device, s_DeviceLabel);
            bool deviceChanged = EditorGUI.EndChangeCheck();

            if (!m_Device.hasMultipleDifferentValues)
            {
                TrackedPoseDriver.DeviceType selectedDevice = (TrackedPoseDriver.DeviceType)m_Device.intValue;
                GetAllowedPoses(selectedDevice, out TrackedPoseDriver.TrackedPose[] allowedPoses, out GUIContent[] labels);

                TrackedPoseDriver.TrackedPose currentPose = (TrackedPoseDriver.TrackedPose)m_PoseSource.intValue;
                int currentIndex = FindPoseIndex(allowedPoses, currentPose);
                if (deviceChanged && currentIndex < 0)
                {
                    currentIndex = selectedDevice == TrackedPoseDriver.DeviceType.GenericXRDevice ? 2 : 0;
                    m_PoseSource.intValue = (int)allowedPoses[currentIndex];
                }

                EditorGUI.showMixedValue = m_PoseSource.hasMultipleDifferentValues;
                EditorGUI.BeginChangeCheck();
                int nextIndex = EditorGUILayout.Popup(s_PoseSourceLabel, currentIndex < 0 ? 0 : currentIndex, labels);
                if (EditorGUI.EndChangeCheck() && nextIndex >= 0 && nextIndex < allowedPoses.Length)
                {
                    m_PoseSource.intValue = (int)allowedPoses[nextIndex];
                }
                EditorGUI.showMixedValue = false;
            }
            else
            {
                EditorGUILayout.PropertyField(m_PoseSource, s_PoseSourceLabel);
            }

            EditorGUILayout.PropertyField(m_PoseProviderComponent);
            EditorGUILayout.PropertyField(m_TrackingType);
            EditorGUILayout.PropertyField(m_UpdateType);
            EditorGUILayout.PropertyField(m_UseRelativeTransform);

            serializedObject.ApplyModifiedProperties();
        }

        private static void GetAllowedPoses(
            TrackedPoseDriver.DeviceType device,
            out TrackedPoseDriver.TrackedPose[] poses,
            out GUIContent[] labels)
        {
            switch (device)
            {
                case TrackedPoseDriver.DeviceType.GenericXRController:
                    poses = s_ControllerPoses;
                    labels = s_ControllerPoseLabels;
                    break;
                case TrackedPoseDriver.DeviceType.GenericXRRemote:
                    poses = s_RemotePoses;
                    labels = s_RemotePoseLabels;
                    break;
                default:
                    poses = s_GenericDevicePoses;
                    labels = s_GenericDevicePoseLabels;
                    break;
            }
        }

        private static int FindPoseIndex(TrackedPoseDriver.TrackedPose[] poses, TrackedPoseDriver.TrackedPose value)
        {
            for (int i = 0; i < poses.Length; i++)
            {
                if (poses[i] == value)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
