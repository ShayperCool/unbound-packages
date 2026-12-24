using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.U2D.Animation;
using UnityEngine.U2D.Common;

namespace UnityEngine.U2D.IK
{
    [ExecuteInEditMode]
    [DefaultExecutionOrder(UpdateOrder.ikUpdateOrder)]
    [AddComponentMenu("2D Animation/IK Manager 2D")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.animation@10.2/manual/2DIK.html")]
    [Icon("Packages/com.unity.2d.animation/Editor/Assets/ComponentIcons/Animation.IKManager.png")]
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public partial class IKManager2D : MonoBehaviour, IPreviewable
    {
        [Serializable]
        internal struct SolverEditorData
        {
            public Color color;
            public bool showGizmo;

            public static SolverEditorData defaultValue => new SolverEditorData
            {
                color = Color.green,
                showGizmo = true
            };
        }

        [SerializeField]
        private List<Solver2D> m_Solvers = new List<Solver2D>();

        [SerializeField]
        [Range(0f, 1f)]
        private float m_Weight = 1f;

        [SerializeField]
        private bool m_AlwaysUpdate = true;

        [SerializeField]
        private List<SolverEditorData> m_SolverEditorData = new List<SolverEditorData>();

        public float weight
        {
            get => m_Weight;
            set => m_Weight = Mathf.Clamp01(value);
        }

        public List<Solver2D> solvers => m_Solvers;

        public bool alwaysUpdate
        {
            get => m_AlwaysUpdate;
            set
            {
                if (m_AlwaysUpdate != value)
                {
                    m_AlwaysUpdate = value;
                    UpdateCullingRegistration();
                }
            }
        }

        private void OnEnable()
        {
            UpdateCullingRegistration();
        }

        private void OnDisable()
        {
            if (CullingManager.hasInstance)
                CullingManager.instance.Unregister(this);
        }

        private void OnDestroy()
        {
            if (CullingManager.hasInstance)
                CullingManager.instance.Unregister(this);
        }

        private void OnValidate()
        {
            m_Weight = Mathf.Clamp01(m_Weight);
        }

        private void UpdateCullingRegistration()
        {
            if (!isActiveAndEnabled)
                return;

            if (m_AlwaysUpdate)
            {
                if (CullingManager.hasInstance)
                    CullingManager.instance.Unregister(this);
            }
            else
            {
                CullingManager.instance.Register(this);
            }
        }

        public void AddSolver(Solver2D solver)
        {
            if (solver == null)
                return;

            if (m_Solvers == null)
                m_Solvers = new List<Solver2D>();

            if (!m_Solvers.Contains(solver))
            {
                m_Solvers.Add(solver);
                if (m_SolverEditorData == null)
                    m_SolverEditorData = new List<SolverEditorData>();
                m_SolverEditorData.Add(SolverEditorData.defaultValue);
            }
        }

        public void RemoveSolver(Solver2D solver)
        {
            if (solver == null || m_Solvers == null)
                return;

            int idx = m_Solvers.IndexOf(solver);
            if (idx >= 0)
            {
                m_Solvers.RemoveAt(idx);
                if (m_SolverEditorData != null && idx < m_SolverEditorData.Count)
                    m_SolverEditorData.RemoveAt(idx);
            }
        }

        public void UpdateManager()
        {
            if (m_Solvers == null)
                return;

            int count = m_Solvers.Count;
            for (int i = 0; i < count; i++)
            {
                Solver2D solver = m_Solvers[i];
                if (solver != null && solver.isActiveAndEnabled)
                {
                    if (!solver.isValid)
                        solver.Initialize();
                    solver.UpdateIK(m_Weight);
                }
            }
        }

        public void OnPreviewUpdate()
        {
            UpdateManager();
        }

        private void LateUpdate()
        {
            if (m_AlwaysUpdate || !CullingManager.hasInstance || CullingManager.instance.IsVisible(this))
                UpdateManager();
        }
    }
}
