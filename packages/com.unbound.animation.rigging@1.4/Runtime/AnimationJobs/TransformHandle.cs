using System;

namespace UnityEngine.Animations.Rigging
{
    public struct ReadWriteTransformHandle
    {
        private TransformStreamHandle m_Handle;

        public static ReadWriteTransformHandle Bind(Animator animator, Transform transform)
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));
            if (animator == null)
                throw new ArgumentNullException(nameof(animator));
            if (!transform.IsChildOf(animator.avatarRoot))
                throw new InvalidOperationException($"Transform '{transform.name}' must be a child of Animator avatarRoot '{animator.avatarRoot.name}'.");

            return new ReadWriteTransformHandle
            {
                m_Handle = animator.BindStreamTransform(transform)
            };
        }

        public bool IsValid(AnimationStream stream) => m_Handle.IsValid(stream);
        public void Resolve(AnimationStream stream) => m_Handle.Resolve(stream);
        public bool IsResolved(AnimationStream stream) => m_Handle.IsResolved(stream);

        public Vector3 GetLocalPosition(AnimationStream stream) => m_Handle.GetLocalPosition(stream);
        public void SetLocalPosition(AnimationStream stream, Vector3 position) => m_Handle.SetLocalPosition(stream, position);

        public Quaternion GetLocalRotation(AnimationStream stream) => m_Handle.GetLocalRotation(stream);
        public void SetLocalRotation(AnimationStream stream, Quaternion rotation) => m_Handle.SetLocalRotation(stream, rotation);

        public Vector3 GetLocalScale(AnimationStream stream) => m_Handle.GetLocalScale(stream);
        public void SetLocalScale(AnimationStream stream, Vector3 scale) => m_Handle.SetLocalScale(stream, scale);

        public void GetLocalTRS(AnimationStream stream, out Vector3 position, out Quaternion rotation, out Vector3 scale)
            => m_Handle.GetLocalTRS(stream, out position, out rotation, out scale);

        public void SetLocalTRS(AnimationStream stream, Vector3 position, Quaternion rotation, Vector3 scale, bool useMask = false)
            => m_Handle.SetLocalTRS(stream, position, rotation, scale, useMask);

        public Vector3 GetPosition(AnimationStream stream) => m_Handle.GetPosition(stream);
        public void SetPosition(AnimationStream stream, Vector3 position) => m_Handle.SetPosition(stream, position);

        public Quaternion GetRotation(AnimationStream stream) => m_Handle.GetRotation(stream);
        public void SetRotation(AnimationStream stream, Quaternion rotation) => m_Handle.SetRotation(stream, rotation);

        public void GetGlobalTR(AnimationStream stream, out Vector3 position, out Quaternion rotation)
            => m_Handle.GetGlobalTR(stream, out position, out rotation);

        public void SetGlobalTR(AnimationStream stream, Vector3 position, Quaternion rotation, bool useMask = false)
            => m_Handle.SetGlobalTR(stream, position, rotation, useMask);
    }

    public struct ReadOnlyTransformHandle
    {
        private TransformStreamHandle m_StreamHandle;
        private TransformSceneHandle m_SceneHandle;
        private byte m_InStream;

        public static ReadOnlyTransformHandle Bind(Animator animator, Transform transform)
        {
            if (transform == null)
                throw new ArgumentNullException(nameof(transform));
            if (animator == null)
                throw new ArgumentNullException(nameof(animator));

            var handle = new ReadOnlyTransformHandle();
            if (transform.IsChildOf(animator.avatarRoot))
            {
                handle.m_StreamHandle = animator.BindStreamTransform(transform);
                handle.m_InStream = 1;
            }
            else
            {
                handle.m_SceneHandle = animator.BindSceneTransform(transform);
                handle.m_InStream = 0;
            }

            return handle;
        }

        public bool IsValid(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.IsValid(stream) : m_SceneHandle.IsValid(stream);

        public void Resolve(AnimationStream stream)
        {
            if (m_InStream != 0)
                m_StreamHandle.Resolve(stream);
        }

        public bool IsResolved(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.IsResolved(stream) : true;

        public Vector3 GetLocalPosition(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetLocalPosition(stream) : m_SceneHandle.GetLocalPosition(stream);

        public Quaternion GetLocalRotation(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetLocalRotation(stream) : m_SceneHandle.GetLocalRotation(stream);

        public Vector3 GetLocalScale(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetLocalScale(stream) : m_SceneHandle.GetLocalScale(stream);

        public void GetLocalTRS(AnimationStream stream, out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            if (m_InStream != 0)
                m_StreamHandle.GetLocalTRS(stream, out position, out rotation, out scale);
            else
                m_SceneHandle.GetLocalTRS(stream, out position, out rotation, out scale);
        }

        public Matrix4x4 GetLocalToParentMatrix(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetLocalToParentMatrix(stream) : m_SceneHandle.GetLocalToParentMatrix(stream);

        public Matrix4x4 GetLocalToWorldMatrix(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetLocalToWorldMatrix(stream) : m_SceneHandle.GetLocalToWorldMatrix(stream);

        public Vector3 GetPosition(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetPosition(stream) : m_SceneHandle.GetPosition(stream);

        public Quaternion GetRotation(AnimationStream stream)
            => m_InStream != 0 ? m_StreamHandle.GetRotation(stream) : m_SceneHandle.GetRotation(stream);

        public void GetGlobalTR(AnimationStream stream, out Vector3 position, out Quaternion rotation)
        {
            if (m_InStream != 0)
                m_StreamHandle.GetGlobalTR(stream, out position, out rotation);
            else
                m_SceneHandle.GetGlobalTR(stream, out position, out rotation);
        }
    }
}
