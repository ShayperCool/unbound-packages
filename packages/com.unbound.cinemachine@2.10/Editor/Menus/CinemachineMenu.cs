// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal static class CinemachineMenu
    {
        [MenuItem("GameObject/Cinemachine/Virtual Camera", false, 10)]
        private static void CreateVirtualCamera()
        {
            var go = InspectorUtility.CreateGameObject("CM vcam1", typeof(CinemachineVirtualCamera));
            EnsureBrainOnMainCamera();
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/FreeLook Camera", false, 11)]
        private static void CreateFreeLookCamera()
        {
            var go = InspectorUtility.CreateGameObject("CM FreeLook1", typeof(CinemachineFreeLook));
            EnsureBrainOnMainCamera();
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/Blend List Camera", false, 12)]
        private static void CreateBlendListCamera()
        {
            var go = InspectorUtility.CreateGameObject("CM BlendListCamera1", typeof(CinemachineBlendListCamera));
            EnsureBrainOnMainCamera();
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/ClearShot Camera", false, 13)]
        private static void CreateClearShotCamera()
        {
            var go = InspectorUtility.CreateGameObject("CM ClearShot1", typeof(CinemachineClearShot));
            EnsureBrainOnMainCamera();
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/Mixing Camera", false, 14)]
        private static void CreateMixingCamera()
        {
            var go = InspectorUtility.CreateGameObject("CM MixingCamera1", typeof(CinemachineMixingCamera));
            EnsureBrainOnMainCamera();
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/Target Group Camera", false, 15)]
        private static void CreateTargetGroup()
        {
            var go = InspectorUtility.CreateGameObject("TargetGroup1", typeof(CinemachineTargetGroup));
            Selection.activeGameObject = go;
        }

        [MenuItem("GameObject/Cinemachine/Dolly Track with Cart", false, 16)]
        private static void CreateDollyTrackWithCart()
        {
            var trackGo = InspectorUtility.CreateGameObject("DollyTrack1", typeof(CinemachineSmoothPath));
            var cartGo = InspectorUtility.CreateGameObject("DollyCart1", typeof(CinemachineDollyCart));
            cartGo.GetComponent<CinemachineDollyCart>().m_Path = trackGo.GetComponent<CinemachineSmoothPath>();
            Selection.activeGameObject = trackGo;
        }

        [MenuItem("Assets/Create/Cinemachine/Noise Settings")]
        private static void CreateNoiseSettings()
        {
            ScriptableObjectUtility.Create<NoiseSettings>();
        }

        [MenuItem("Assets/Create/Cinemachine/Blender Settings")]
        private static void CreateBlenderSettings()
        {
            ScriptableObjectUtility.Create<CinemachineBlenderSettings>();
        }

        private static void EnsureBrainOnMainCamera()
        {
            Camera main = Camera.main;
            if (main != null && main.GetComponent<CinemachineBrain>() == null)
                Undo.AddComponent<CinemachineBrain>(main.gameObject);
        }
    }
}
