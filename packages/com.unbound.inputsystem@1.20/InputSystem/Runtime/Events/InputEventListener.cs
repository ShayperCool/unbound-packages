// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial struct InputEventListener : global::System.IObservable<global::UnityEngine.InputSystem.LowLevel.InputEventPtr>
    {
        private sealed class ObserverSubscription : IDisposable
        {
            private IObserver<InputEventPtr> m_Observer;
            private Action<InputEventPtr, InputDevice> m_Callback;

            public ObserverSubscription(IObserver<InputEventPtr> observer)
            {
                m_Observer = observer;
                m_Callback = OnEvent;
                InputSystem.EnsureInitialized().m_OnEvent += m_Callback;
            }

            private void OnEvent(InputEventPtr eventPtr, InputDevice device)
            {
                m_Observer?.OnNext(eventPtr);
            }

            public void Dispose()
            {
                if (m_Callback != null)
                {
                    if (InputSystem.s_Manager != null)
                        InputSystem.s_Manager.m_OnEvent -= m_Callback;
                    m_Callback = null;
                }
                m_Observer = null;
            }
        }

        public global::System.IDisposable Subscribe(global::System.IObserver<global::UnityEngine.InputSystem.LowLevel.InputEventPtr> observer)
        {
            if (observer == null) throw new ArgumentNullException(nameof(observer));
            return new ObserverSubscription(observer);
        }

        public static global::UnityEngine.InputSystem.LowLevel.InputEventListener operator +(
            global::UnityEngine.InputSystem.LowLevel.InputEventListener listener,
            global::System.Action<global::UnityEngine.InputSystem.LowLevel.InputEventPtr, global::UnityEngine.InputSystem.InputDevice> callback)
        {
            if (callback != null)
                InputSystem.EnsureInitialized().m_OnEvent += callback;
            return listener;
        }

        public static global::UnityEngine.InputSystem.LowLevel.InputEventListener operator -(
            global::UnityEngine.InputSystem.LowLevel.InputEventListener listener,
            global::System.Action<global::UnityEngine.InputSystem.LowLevel.InputEventPtr, global::UnityEngine.InputSystem.InputDevice> callback)
        {
            if (callback != null && InputSystem.s_Manager != null)
                InputSystem.s_Manager.m_OnEvent -= callback;
            return listener;
        }
    }
}
