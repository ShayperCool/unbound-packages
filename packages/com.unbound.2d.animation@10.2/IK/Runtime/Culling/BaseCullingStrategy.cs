using System.Collections.Generic;

namespace UnityEngine.U2D.IK
{
    internal abstract class BaseCullingStrategy
    {
        protected readonly HashSet<int> m_ManagerIds = new HashSet<int>();

        public virtual bool enabled { get; set; } = true;

        public virtual void Initialize() { }
        public virtual void Disable() { }
        public virtual void Update() { }

        public virtual void AddRequestingObject(int id) => m_ManagerIds.Add(id);
        public virtual void RemoveRequestingObject(int id) => m_ManagerIds.Remove(id);

        public abstract bool AreBonesVisible(int id);
    }
}
