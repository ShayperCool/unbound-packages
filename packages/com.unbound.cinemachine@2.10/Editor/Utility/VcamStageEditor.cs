// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal class VcamStageEditor
    {
        public delegate void StageSelectionHandler(CinemachineCore.Stage stage, Type componentType);

        public static Dictionary<CinemachineCore.Stage, List<Type>> DiscoverStageComponents()
        {
            var map = new Dictionary<CinemachineCore.Stage, List<Type>>
            {
                { CinemachineCore.Stage.Body, new List<Type>() },
                { CinemachineCore.Stage.Aim, new List<Type>() },
                { CinemachineCore.Stage.Noise, new List<Type>() }
            };

            foreach (var t in Utility.ReflectionHelpers.GetTypesInAllDependentAssemblies(
                type => !type.IsAbstract && typeof(CinemachineComponentBase).IsAssignableFrom(type)))
            {
                CinemachineCore.Stage stage = InferStage(t);
                if (map.TryGetValue(stage, out var list) && !list.Contains(t))
                    list.Add(t);
            }
            return map;
        }

        private static CinemachineCore.Stage InferStage(Type t)
        {
            if (typeof(CinemachineBasicMultiChannelPerlin).IsAssignableFrom(t))
                return CinemachineCore.Stage.Noise;
            if (typeof(CinemachineComposer).IsAssignableFrom(t)
                || typeof(CinemachineHardLookAt).IsAssignableFrom(t)
                || typeof(CinemachinePOV).IsAssignableFrom(t)
                || typeof(CinemachineSameAsFollowTarget).IsAssignableFrom(t))
                return CinemachineCore.Stage.Aim;
            return CinemachineCore.Stage.Body;
        }
    }
}
