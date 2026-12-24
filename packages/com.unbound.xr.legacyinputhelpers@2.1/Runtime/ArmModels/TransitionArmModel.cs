// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using UnityEngine.SpatialTracking;

namespace UnityEngine.XR.LegacyInputHelpers
{
    /// <summary>
    /// Serializable key-to-<see cref="ArmModel"/> entry used by <see cref="TransitionArmModel"/>.
    /// </summary>
    [Serializable]
    public class ArmModelTransition
    {
        [SerializeField]
        private string m_KeyName;

        [SerializeField]
        private ArmModel m_ArmModel;

        public string transitionKeyName
        {
            get => m_KeyName;
            set => m_KeyName = value;
        }

        public ArmModel armModel
        {
            get => m_ArmModel;
            set => m_ArmModel = value;
        }
    }

    /// <summary>
    /// Smoothly blends between a current <see cref="ArmModel"/> and queued target arm models
    /// as the controller moves.
    /// </summary>
    public class TransitionArmModel : ArmModel
    {
        private struct ActiveTransition
        {
            public ArmModel model;
            public float blend;
        }

        private const int MAX_ACTIVE_TRANSITIONS = 10;
        private const float DROP_TRANSITION_THRESHOLD = 0.035f;
        private const float COMPLETE_TRANSITION_SNAP = 0.95f;
        private const float MIN_ANGULAR_VELOCITY = 0.2f;
        private const float ANGULAR_VELOCITY_DIVISOR = 45.0f;
        private const float MAX_BLEND_STEP = 0.1f;

        [SerializeField]
        private ArmModel m_CurrentArmModelComponent = null;

        [SerializeField]
        public List<ArmModelTransition> m_ArmModelTransitions = new List<ArmModelTransition>();

        private readonly List<ActiveTransition> m_ActiveTransitions = new List<ActiveTransition>(MAX_ACTIVE_TRANSITIONS);

        public ArmModel currentArmModelComponent
        {
            get => m_CurrentArmModelComponent;
            set => m_CurrentArmModelComponent = value;
        }

        /// <summary>
        /// Queues the first configured transition whose <see cref="ArmModelTransition.transitionKeyName"/> matches <paramref name="key"/>.
        /// </summary>
        public bool Queue(string key)
        {
            if (m_ArmModelTransitions == null)
            {
                return false;
            }

            int count = m_ArmModelTransitions.Count;
            for (int i = 0; i < count; i++)
            {
                ArmModelTransition entry = m_ArmModelTransitions[i];
                if (entry != null && entry.transitionKeyName == key)
                {
                    Queue(entry.armModel);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Queues a smooth blend toward <paramref name="newArmModel"/>.
        /// </summary>
        public void Queue(ArmModel newArmModel)
        {
            if (newArmModel == null)
            {
                return;
            }

            if (m_CurrentArmModelComponent == null)
            {
                m_CurrentArmModelComponent = newArmModel;
                return;
            }

            for (int i = m_ActiveTransitions.Count - 1; i >= 0; i--)
            {
                if (m_ActiveTransitions[i].blend < DROP_TRANSITION_THRESHOLD || m_ActiveTransitions[i].model == null)
                {
                    m_ActiveTransitions.RemoveAt(i);
                }
            }

            if (m_ActiveTransitions.Count >= MAX_ACTIVE_TRANSITIONS)
            {
                m_ActiveTransitions.RemoveAt(0);
            }

            m_ActiveTransitions.Add(new ActiveTransition
            {
                model = newArmModel,
                blend = 0.0f,
            });
        }

        public override PoseDataFlags GetPoseFromProvider(out Pose output)
        {
            if (m_CurrentArmModelComponent == null || !m_CurrentArmModelComponent.OnControllerInputUpdated())
            {
                output = Pose.identity;
                return PoseDataFlags.NoData;
            }

            CopyJointState(m_CurrentArmModelComponent);

            // Prune destroyed queued models first.
            for (int i = m_ActiveTransitions.Count - 1; i >= 0; i--)
            {
                if (m_ActiveTransitions[i].model == null)
                {
                    m_ActiveTransitions.RemoveAt(i);
                }
            }

            if (m_ActiveTransitions.Count > 0)
            {
                if (!TryGetAngularVelocity(poseSource, out Vector3 angVel))
                {
                    Debug.LogError("Unable to get angular acceleration for node");
                    output = Pose.identity;
                    return PoseDataFlags.NoData;
                }

                float blendStep = Mathf.Clamp((angVel.magnitude - MIN_ANGULAR_VELOCITY) / ANGULAR_VELOCITY_DIVISOR, 0.0f, MAX_BLEND_STEP);
                int lastCompletedIndex = -1;

                for (int i = 0; i < m_ActiveTransitions.Count; i++)
                {
                    ActiveTransition tr = m_ActiveTransitions[i];
                    tr.blend = Mathf.Lerp(tr.blend, 1.0f, blendStep);
                    if (tr.blend > COMPLETE_TRANSITION_SNAP)
                    {
                        tr.blend = 1.0f;
                    }
                    m_ActiveTransitions[i] = tr;

                    if (tr.blend >= 1.0f)
                    {
                        lastCompletedIndex = i;
                    }
                }

                if (lastCompletedIndex >= 0)
                {
                    m_CurrentArmModelComponent = m_ActiveTransitions[lastCompletedIndex].model;
                    m_ActiveTransitions.RemoveRange(0, lastCompletedIndex + 1);

                    if (m_CurrentArmModelComponent == null || !m_CurrentArmModelComponent.OnControllerInputUpdated())
                    {
                        output = Pose.identity;
                        return PoseDataFlags.NoData;
                    }

                    CopyJointState(m_CurrentArmModelComponent);
                }

                int remainingCount = m_ActiveTransitions.Count;
                for (int i = 0; i < remainingCount; i++)
                {
                    ActiveTransition tr = m_ActiveTransitions[i];
                    if (tr.model != null && tr.model.OnControllerInputUpdated())
                    {
                        float t = tr.blend;
                        m_NeckPosition = Vector3.Slerp(m_NeckPosition, tr.model.neckPosition, t);
                        m_ElbowPosition = Vector3.Slerp(m_ElbowPosition, tr.model.elbowPosition, t);
                        m_WristPosition = Vector3.Slerp(m_WristPosition, tr.model.wristPosition, t);
                        m_ControllerPosition = Vector3.Slerp(m_ControllerPosition, tr.model.controllerPosition, t);
                        m_ElbowRotation = Quaternion.Slerp(m_ElbowRotation, tr.model.elbowRotation, t);
                        m_WristRotation = Quaternion.Slerp(m_WristRotation, tr.model.wristRotation, t);
                        m_ControllerRotation = Quaternion.Slerp(m_ControllerRotation, tr.model.controllerRotation, t);
                    }
                }
            }

            finalPose = new Pose(m_ControllerPosition, m_ControllerRotation);
            output = finalPose;
            return PoseDataFlags.Position | PoseDataFlags.Rotation;
        }

        private void OnDestroy()
        {
            m_ActiveTransitions.Clear();
        }

        private void CopyJointState(ArmModel source)
        {
            m_NeckPosition = source.neckPosition;
            m_ElbowPosition = source.elbowPosition;
            m_WristPosition = source.wristPosition;
            m_ControllerPosition = source.controllerPosition;
            m_ElbowRotation = source.elbowRotation;
            m_WristRotation = source.wristRotation;
            m_ControllerRotation = source.controllerRotation;
#if UNITY_EDITOR
            m_TorsoDirection = source.torsoDirection;
            m_TorsoRotation = source.torsoRotation;
#endif
        }
    }
}
