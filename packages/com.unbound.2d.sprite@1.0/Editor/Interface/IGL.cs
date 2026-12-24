#if UNITY_EDITOR
using UnityEngine;

namespace UnityEngine.U2D.Sprites
{
    internal interface IGL
    {
        void PushMatrix();
        void PopMatrix();
        void MultMatrix(Matrix4x4 m);
        void Begin(int mode);
        void End();
        void Color(Color c);
        void Vertex(Vector3 v);
    }

    internal class GLSystem : IGL
    {
        public void PushMatrix() => GL.PushMatrix();
        public void PopMatrix() => GL.PopMatrix();
        public void MultMatrix(Matrix4x4 m) => GL.MultMatrix(m);
        public void Begin(int mode) => GL.Begin(mode);
        public void End() => GL.End();
        public void Color(Color c) => GL.Color(c);
        public void Vertex(Vector3 v) => GL.Vertex(v);
    }
}
#endif
