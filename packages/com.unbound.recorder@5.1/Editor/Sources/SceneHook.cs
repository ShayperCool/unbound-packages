// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;
using UnityEngine.Recorder;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityEditor.Recorder
{
    internal static class SceneHook
    {
        internal const string k_HostName = "Unity-RecorderSessions";
        private const string k_BindingsHostName = "Unity-RecorderBindings";
        private static int s_ActiveSessionUsers;
        private static readonly List<Action> s_PrepareFrameCallbacks = new List<Action>();
        private static readonly List<Action> s_FrameReadyCallbacks = new List<Action>();
        private static bool s_PlayerLoopHooked;

        private struct RecorderPrepareFrameLoop { }
        private struct RecorderEndOfFrameLoop { }

        public static void RegisterFrameCallbacks(Action onPrepareFrame, Action onFrameReady)
        {
            if (onPrepareFrame != null && !s_PrepareFrameCallbacks.Contains(onPrepareFrame))
                s_PrepareFrameCallbacks.Add(onPrepareFrame);
            if (onFrameReady != null && !s_FrameReadyCallbacks.Contains(onFrameReady))
                s_FrameReadyCallbacks.Add(onFrameReady);
            EnsurePlayerLoopHooked();
        }

        public static void UnregisterFrameCallbacks(Action onPrepareFrame, Action onFrameReady)
        {
            if (onPrepareFrame != null)
                s_PrepareFrameCallbacks.Remove(onPrepareFrame);
            if (onFrameReady != null)
                s_FrameReadyCallbacks.Remove(onFrameReady);
            if (s_PrepareFrameCallbacks.Count == 0 && s_FrameReadyCallbacks.Count == 0)
                RemovePlayerLoopHook();
        }

        private static void EnsurePlayerLoopHooked()
        {
            if (s_PlayerLoopHooked)
                return;

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            bool addedPrepare = InsertSubSystem(ref loop, typeof(PreLateUpdate), new PlayerLoopSystem
            {
                type = typeof(RecorderPrepareFrameLoop),
                updateDelegate = DispatchPrepareFrame
            });
            bool addedEnd = InsertSubSystem(ref loop, typeof(PostLateUpdate), new PlayerLoopSystem
            {
                type = typeof(RecorderEndOfFrameLoop),
                updateDelegate = DispatchFrameReady
            });

            if (addedPrepare || addedEnd)
            {
                PlayerLoop.SetPlayerLoop(loop);
                s_PlayerLoopHooked = true;
                AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
                AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            }
        }

        private static void OnBeforeAssemblyReload()
        {
            s_PrepareFrameCallbacks.Clear();
            s_FrameReadyCallbacks.Clear();
            RemovePlayerLoopHook();
        }

        private static void RemovePlayerLoopHook()
        {
            if (!s_PlayerLoopHooked)
                return;

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            RemoveSubSystem(ref loop, typeof(PreLateUpdate), typeof(RecorderPrepareFrameLoop));
            RemoveSubSystem(ref loop, typeof(PostLateUpdate), typeof(RecorderEndOfFrameLoop));
            PlayerLoop.SetPlayerLoop(loop);
            s_PlayerLoopHooked = false;
        }

        private static bool InsertSubSystem(ref PlayerLoopSystem root, Type parentType, PlayerLoopSystem toInsert)
        {
            if (root.subSystemList == null)
                return false;

            for (int i = 0; i < root.subSystemList.Length; i++)
            {
                if (root.subSystemList[i].type == parentType)
                {
                    var existing = root.subSystemList[i].subSystemList;
                    int count = existing != null ? existing.Length : 0;
                    for (int j = 0; j < count; j++)
                    {
                        if (existing[j].type == toInsert.type)
                            return true;
                    }
                    var next = new PlayerLoopSystem[count + 1];
                    if (count > 0)
                        Array.Copy(existing, next, count);
                    next[count] = toInsert;
                    root.subSystemList[i].subSystemList = next;
                    return true;
                }
            }
            return false;
        }

        private static void RemoveSubSystem(ref PlayerLoopSystem root, Type parentType, Type targetType)
        {
            if (root.subSystemList == null)
                return;

            for (int i = 0; i < root.subSystemList.Length; i++)
            {
                if (root.subSystemList[i].type == parentType && root.subSystemList[i].subSystemList != null)
                {
                    var existing = root.subSystemList[i].subSystemList;
                    var kept = new List<PlayerLoopSystem>(existing.Length);
                    for (int j = 0; j < existing.Length; j++)
                    {
                        if (existing[j].type != targetType)
                            kept.Add(existing[j]);
                    }
                    root.subSystemList[i].subSystemList = kept.ToArray();
                    return;
                }
            }
        }

        private static void DispatchPrepareFrame()
        {
            if (!Application.isPlaying || s_PrepareFrameCallbacks.Count == 0)
                return;

            for (int i = s_PrepareFrameCallbacks.Count - 1; i >= 0; i--)
            {
                if (i < s_PrepareFrameCallbacks.Count)
                    s_PrepareFrameCallbacks[i]?.Invoke();
            }
        }

        private static void DispatchFrameReady()
        {
            if (!Application.isPlaying || s_FrameReadyCallbacks.Count == 0)
                return;

            for (int i = s_FrameReadyCallbacks.Count - 1; i >= 0; i--)
            {
                if (i < s_FrameReadyCallbacks.Count)
                    s_FrameReadyCallbacks[i]?.Invoke();
            }
        }

        public static RecorderBindings AcquireSessionCoroutineHost()
        {
            var go = GetGameObject(createIfNotFound: true);
            if (go == null)
                return null;
            var host = go.GetComponent<RecorderBindings>();
            if (host == null)
                host = go.AddComponent<RecorderBindings>();
            s_ActiveSessionUsers++;
            return host;
        }

        public static void ReleaseSessionCoroutineHost()
        {
            if (s_ActiveSessionUsers > 0)
                s_ActiveSessionUsers--;
            CleanupSessionHostIfUnused();
        }

        public static GameObject GetGameObject(bool createIfNotFound)
        {
            var go = FindHostGameObject(k_HostName);
            if (go == null && createIfNotFound)
            {
                go = new GameObject(k_HostName);
                ApplyHideFlags(go);
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(go);
            }
            else if (go != null)
            {
                ApplyHideFlags(go);
            }
            return go;
        }

        public static GameObject GetBindingsGameObject(bool createIfNotFound)
        {
            var go = FindHostGameObject(k_BindingsHostName);
            if (go == null && createIfNotFound)
            {
                go = new GameObject(k_BindingsHostName);
                ApplyHideFlags(go);
            }
            else if (go != null)
            {
                ApplyHideFlags(go);
            }
            return go;
        }

        public static void UpdateRecorderGameObjectVisibility()
        {
            var host = FindHostGameObject(k_HostName);
            if (host != null)
                ApplyHideFlags(host);

            var bindingsHost = FindHostGameObject(k_BindingsHostName);
            if (bindingsHost != null)
                ApplyHideFlags(bindingsHost);
        }

        public static void CleanupSessionHostIfUnused()
        {
            if (s_ActiveSessionUsers > 0)
                return;

            var host = FindHostGameObject(k_HostName);
            if (host == null)
                return;

            var bindings = host.GetComponent<RecorderBindings>();
            if (bindings == null || bindings.IsEmpty())
                UnityHelpers.Destroy(host);
        }

        private static void ApplyHideFlags(GameObject go)
        {
            bool show = RecorderOptions.ShowRecorderGameObject;
            go.hideFlags = show ? HideFlags.None : HideFlags.HideInHierarchy;
        }

        private static GameObject FindHostGameObject(string name)
        {
            int sceneCount = SceneManager.sceneCount;
            for (int s = 0; s < sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                    continue;
                var roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] != null && roots[i].name == name)
                        return roots[i];
                }
            }

            // Also check DontDestroyOnLoad / hidden objects
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                var g = all[i];
                if (g != null && g.name == name && !EditorUtility.IsPersistent(g))
                    return g;
            }
            return null;
        }
    }

    public static class BindingManager
    {
        public static Object Get(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            var bindings = FindBindingsComponent(createIfMissing: false);
            if (bindings != null && bindings.HasBindingValue(id))
                return bindings.GetBindingValue(id);

            // Search any other RecorderBindings in loaded scenes
            var all = Resources.FindObjectsOfTypeAll<RecorderBindings>();
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                if (b != null && !EditorUtility.IsPersistent(b) && b.HasBindingValue(id))
                    return b.GetBindingValue(id);
            }
            return null;
        }

        public static void Set(string id, Object obj)
        {
            if (string.IsNullOrEmpty(id))
                return;

            if (obj == null)
            {
                var existing = FindBindingsComponent(createIfMissing: false);
                if (existing != null)
                    existing.RemoveBinding(id);

                var all = Resources.FindObjectsOfTypeAll<RecorderBindings>();
                for (int i = 0; i < all.Length; i++)
                {
                    var b = all[i];
                    if (b != null && !EditorUtility.IsPersistent(b) && b.HasBindingValue(id))
                        b.RemoveBinding(id);
                }
                return;
            }

            var bindings = FindBindingsComponent(createIfMissing: true);
            if (bindings != null)
                bindings.SetBindingValue(id, obj);
        }

        public static void Duplicate(string id, string newId)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(newId))
                return;

            var value = Get(id);
            if (value != null)
                Set(newId, value);
        }

        private static RecorderBindings FindBindingsComponent(bool createIfMissing)
        {
            var host = SceneHook.GetBindingsGameObject(createIfMissing);
            if (host == null)
                return null;

            var bindings = host.GetComponent<RecorderBindings>();
            if (bindings == null && createIfMissing)
                bindings = host.AddComponent<RecorderBindings>();
            return bindings;
        }
    }
}
