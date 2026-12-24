#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEditor.AssetImporters;
using UnityEditor.U2D.Aseprite.Common;
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class AnimatorControllerGeneration
    {
        public static AnimatorController Generate(
            AssetImportContext ctx,
            string assetName,
            List<AnimationClip> clips,
            GameObject rootGameObject,
            bool attachToPrefab)
        {
            if (clips == null || clips.Count == 0)
                return null;

            AnimatorController controller = AnimatorControllerHelper.CreateController(assetName);
            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i] != null)
                    controller.AddMotion(clips[i]);
            }

            ctx.AddObjectToAsset(controller.name + "_Controller", controller);

            var usedIds = new HashSet<string>(StringComparer.Ordinal)
            {
                controller.name + "_Controller"
            };

            var layers = controller.layers;
            for (int l = 0; l < layers.Length; l++)
            {
                var sm = layers[l].stateMachine;
                if (sm == null)
                    continue;

                string smId = MakeUniqueId(usedIds, sm.name + "_StateMachine");
                ctx.AddObjectToAsset(smId, sm);

                var states = sm.states;
                for (int s = 0; s < states.Length; s++)
                {
                    var st = states[s].state;
                    if (st == null)
                        continue;
                    string stId = MakeUniqueId(usedIds, st.name + "_State");
                    ctx.AddObjectToAsset(stId, st);
                }
            }

            if (attachToPrefab && rootGameObject != null)
            {
                var animator = rootGameObject.GetComponent<Animator>();
                if (animator == null)
                    animator = rootGameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
            }

            return controller;
        }

        private static string MakeUniqueId(HashSet<string> used, string baseId)
        {
            if (used.Add(baseId))
                return baseId;
            int suffix = 1;
            string candidate;
            do
            {
                candidate = $"{baseId}_{suffix++}";
            }
            while (!used.Add(candidate));
            return candidate;
        }
    }
}
#endif
