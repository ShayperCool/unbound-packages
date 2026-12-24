using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public abstract partial class InputAxisControllerBase<T> : MonoBehaviour, IInputAxisController
        where T : IInputAxisReader, new()
    {
        public bool ScanRecursively = true;
        public bool SuppressInputWhileBlending = true;
        public bool IgnoreTimeScale = false;

        [SerializeField]
        internal InputAxisControllerManager<T> m_ControllerManager = new InputAxisControllerManager<T>();

        [Serializable]
        public partial class Controller
        {
            [HideInInspector]
            public string Name;
            [HideInInspector]
            public UnityEngine.Object Owner;
            public bool Enabled = true;
            public T Input = new T();
            public float InputValue;
            public DefaultInputAxisDriver Driver = DefaultInputAxisDriver.Default;

            internal IInputAxisOwner.AxisDescriptor.AxisGetter DrivenAxis;
            internal IInputAxisOwner.AxisDescriptor.Hints Hint;

            public Controller() { }
        }

        private readonly List<IInputAxisOwner> m_ScratchOwners = new List<IInputAxisOwner>(4);
        private readonly List<IInputAxisOwner.AxisDescriptor> m_ScratchAxes = new List<IInputAxisOwner.AxisDescriptor>(8);

        public List<Controller> Controllers
        {
            get
            {
                if (m_ControllerManager == null)
                    m_ControllerManager = new InputAxisControllerManager<T>();
                if (m_ControllerManager.Controllers == null)
                    m_ControllerManager.Controllers = new List<Controller>();
                return m_ControllerManager.Controllers;
            }
        }

        protected virtual void Reset()
        {
            SynchronizeControllers();
        }

        protected virtual void OnValidate()
        {
            var list = Controllers;
            for (int i = 0; i < list.Count; i++)
                list[i]?.Driver.Validate();
        }

        protected virtual void OnEnable()
        {
            SynchronizeControllers();
        }

        protected virtual void OnDisable() { }

        protected virtual void InitializeControllerDefaultsForAxis(
            in IInputAxisOwner.AxisDescriptor axis, Controller controller) { }

        public bool ControllersAreValid()
        {
            var list = Controllers;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null || list[i].Owner == null)
                    return false;
            }
            return list.Count > 0;
        }

        public void SynchronizeControllers()
        {
            m_ScratchOwners.Clear();
            if (ScanRecursively)
                GetComponentsInChildren(true, m_ScratchOwners);
            else
                GetComponents(m_ScratchOwners);

            var list = Controllers;
            int idx = 0;
            for (int o = 0; o < m_ScratchOwners.Count; o++)
            {
                var owner = m_ScratchOwners[o];
                m_ScratchAxes.Clear();
                owner.GetInputAxes(m_ScratchAxes);
                for (int a = 0; a < m_ScratchAxes.Count; a++)
                {
                    var desc = m_ScratchAxes[a];
                    Controller ctrl = null;
                    for (int k = idx; k < list.Count; k++)
                    {
                        if (list[k] != null && list[k].Name == desc.Name && ReferenceEquals(list[k].Owner, owner as UnityEngine.Object))
                        {
                            ctrl = list[k];
                            if (k != idx)
                            {
                                list[k] = list[idx];
                                list[idx] = ctrl;
                            }
                            break;
                        }
                    }
                    if (ctrl == null)
                    {
                        ctrl = new Controller
                        {
                            Name = desc.Name,
                            Owner = owner as UnityEngine.Object,
                            Enabled = true,
                            Input = new T(),
                            Driver = DefaultInputAxisDriver.Default,
                        };
                        InitializeControllerDefaultsForAxis(in desc, ctrl);
                        if (idx < list.Count)
                            list.Insert(idx, ctrl);
                        else
                            list.Add(ctrl);
                    }
                    ctrl.DrivenAxis = desc.DrivenAxis;
                    ctrl.Hint = desc.Hint;
                    idx++;
                }
            }
            while (list.Count > idx)
                list.RemoveAt(list.Count - 1);
        }

        public Controller GetController(string axisName)
        {
            var list = Controllers;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].Name == axisName)
                    return list[i];
            }
            return null;
        }

        public bool TriggerRecentering(string axisName)
        {
            var ctrl = GetController(axisName);
            if (ctrl != null && ctrl.DrivenAxis != null)
            {
                ctrl.DrivenAxis().TriggerRecentering();
                return true;
            }
            return false;
        }

        protected void UpdateControllers()
        {
            float dt = IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
            UpdateControllers(dt);
        }

        protected void UpdateControllers(float deltaTime)
        {
            bool suppress = false;
            if (SuppressInputWhileBlending)
            {
                var vcam = GetComponent<CinemachineVirtualCameraBase>();
                if (vcam != null)
                {
                    if (vcam.IsParticipatingInBlend())
                    {
                        suppress = true;
                    }
                    else
                    {
                        var brain = CinemachineCore.FindPotentialTargetBrain(vcam);
                        if (brain != null && brain.IsBlending && ReferenceEquals(brain.ActiveVirtualCamera, vcam))
                            suppress = true;
                    }
                }
            }

            var list = Controllers;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c == null || !c.Enabled || c.DrivenAxis == null || c.Input == null)
                    continue;
                c.InputValue = suppress ? 0f : c.Input.GetValue(this, c.Hint);
                c.Driver.ProcessInput(ref c.DrivenAxis(), c.InputValue, deltaTime);
            }
        }
    }
}
