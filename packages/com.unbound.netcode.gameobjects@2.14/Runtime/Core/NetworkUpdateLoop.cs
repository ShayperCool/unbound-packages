using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Unity.Netcode
{
    public enum NetworkUpdateStage : byte
    {
        Unset = 0,
        Initialization = 1,
        EarlyUpdate = 2,
        FixedUpdate = 3,
        PreUpdate = 4,
        Update = 5,
        PreLateUpdate = 6,
        PostLateUpdate = 7,
        PostScriptLateUpdate = 8,
    }

    public interface INetworkUpdateSystem
    {
        void NetworkUpdate(NetworkUpdateStage updateStage);
    }

    public static class NetworkUpdateLoop
    {
        public static NetworkUpdateStage UpdateStage;

        private const int k_StageCount = 9;
        private static readonly List<INetworkUpdateSystem>[] s_Systems = CreateStageLists();
        private static readonly List<INetworkUpdateSystem>[] s_Snapshot = CreateStageLists();
        private static bool s_LoopRegistered;

        private static List<INetworkUpdateSystem>[] CreateStageLists()
        {
            var arr = new List<INetworkUpdateSystem>[k_StageCount];
            for (int i = 0; i < k_StageCount; i++)
            {
                arr[i] = new List<INetworkUpdateSystem>(8);
            }
            return arr;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStaticsAndRegisterLoop()
        {
            for (int i = 0; i < k_StageCount; i++)
            {
                s_Systems[i].Clear();
                s_Snapshot[i].Clear();
            }
            UpdateStage = NetworkUpdateStage.Unset;
            s_LoopRegistered = false;
            EnsurePlayerLoopRegistered();
        }

        internal static void EnsurePlayerLoopRegistered()
        {
            if (s_LoopRegistered) return;
            s_LoopRegistered = true;

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            if (loop.subSystemList == null)
            {
                loop = PlayerLoop.GetDefaultPlayerLoop();
            }

            InjectStage(ref loop, typeof(Initialization), typeof(NetworkInitializationStage), RunInitialization, prepend: true);
            InjectStage(ref loop, typeof(EarlyUpdate), typeof(NetworkEarlyUpdateStage), RunEarlyUpdate, prepend: true);
            InjectStage(ref loop, typeof(FixedUpdate), typeof(NetworkFixedUpdateStage), RunFixedUpdate, prepend: true);
            InjectStage(ref loop, typeof(PreUpdate), typeof(NetworkPreUpdateStage), RunPreUpdate, prepend: true);
            InjectStage(ref loop, typeof(Update), typeof(NetworkUpdateStageMarker), RunUpdate, prepend: true);
            InjectStage(ref loop, typeof(PreLateUpdate), typeof(NetworkPreLateUpdateStage), RunPreLateUpdate, prepend: true);
            InjectStage(ref loop, typeof(PostLateUpdate), typeof(NetworkPostScriptLateUpdateStage), RunPostScriptLateUpdate, prepend: true);
            InjectStage(ref loop, typeof(PostLateUpdate), typeof(NetworkPostLateUpdateStage), RunPostLateUpdate, prepend: false);

            PlayerLoop.SetPlayerLoop(loop);
        }

        private static void InjectStage(ref PlayerLoopSystem root, Type parentType, Type markerType, PlayerLoopSystem.UpdateFunction callback, bool prepend)
        {
            if (root.subSystemList == null) return;
            for (int i = 0; i < root.subSystemList.Length; i++)
            {
                if (root.subSystemList[i].type == parentType)
                {
                    var subs = root.subSystemList[i].subSystemList ?? Array.Empty<PlayerLoopSystem>();
                    for (int j = 0; j < subs.Length; j++)
                    {
                        if (subs[j].type == markerType)
                        {
                            subs[j].updateDelegate = callback;
                            return;
                        }
                    }

                    var updated = new PlayerLoopSystem[subs.Length + 1];
                    var entry = new PlayerLoopSystem
                    {
                        type = markerType,
                        updateDelegate = callback
                    };

                    if (prepend)
                    {
                        updated[0] = entry;
                        Array.Copy(subs, 0, updated, 1, subs.Length);
                    }
                    else
                    {
                        Array.Copy(subs, 0, updated, 0, subs.Length);
                        updated[subs.Length] = entry;
                    }

                    root.subSystemList[i].subSystemList = updated;
                    return;
                }
            }
        }

        private struct NetworkInitializationStage { }
        private struct NetworkEarlyUpdateStage { }
        private struct NetworkFixedUpdateStage { }
        private struct NetworkPreUpdateStage { }
        private struct NetworkUpdateStageMarker { }
        private struct NetworkPreLateUpdateStage { }
        private struct NetworkPostScriptLateUpdateStage { }
        private struct NetworkPostLateUpdateStage { }

        private static void RunInitialization() => RunNetworkUpdateStage(NetworkUpdateStage.Initialization);
        private static void RunEarlyUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.EarlyUpdate);
        private static void RunFixedUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.FixedUpdate);
        private static void RunPreUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.PreUpdate);
        private static void RunUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.Update);
        private static void RunPreLateUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.PreLateUpdate);
        private static void RunPostScriptLateUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.PostScriptLateUpdate);
        private static void RunPostLateUpdate() => RunNetworkUpdateStage(NetworkUpdateStage.PostLateUpdate);

        internal static void RunNetworkUpdateStage(NetworkUpdateStage stage)
        {
            int idx = (int)stage;
            var list = s_Systems[idx];
            int count = list.Count;
            if (count == 0) return;

            var snap = s_Snapshot[idx];
            snap.Clear();
            for (int i = 0; i < count; i++)
            {
                snap.Add(list[i]);
            }

            UpdateStage = stage;
            for (int i = 0; i < snap.Count; i++)
            {
                var sys = snap[i];
                if (sys != null)
                {
                    try
                    {
                        sys.NetworkUpdate(stage);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
            }
            snap.Clear();
            UpdateStage = NetworkUpdateStage.Unset;
        }

        public static void RegisterNetworkUpdate(this INetworkUpdateSystem updateSystem, NetworkUpdateStage updateStage = NetworkUpdateStage.Update)
        {
            if (updateSystem == null || updateStage == NetworkUpdateStage.Unset) return;
            EnsurePlayerLoopRegistered();
            var list = s_Systems[(int)updateStage];
            if (!list.Contains(updateSystem))
            {
                list.Add(updateSystem);
            }
        }

        public static void RegisterAllNetworkUpdates(this INetworkUpdateSystem updateSystem)
        {
            if (updateSystem == null) return;
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.Initialization);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.EarlyUpdate);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.FixedUpdate);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.PreUpdate);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.Update);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.PreLateUpdate);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.PostScriptLateUpdate);
            RegisterNetworkUpdate(updateSystem, NetworkUpdateStage.PostLateUpdate);
        }

        public static void UnregisterNetworkUpdate(this INetworkUpdateSystem updateSystem, NetworkUpdateStage updateStage = NetworkUpdateStage.Update)
        {
            if (updateSystem == null || updateStage == NetworkUpdateStage.Unset) return;
            s_Systems[(int)updateStage].Remove(updateSystem);
        }

        public static void UnregisterAllNetworkUpdates(this INetworkUpdateSystem updateSystem)
        {
            if (updateSystem == null) return;
            for (int i = 1; i < k_StageCount; i++)
            {
                s_Systems[i].Remove(updateSystem);
            }
        }
    }
}
