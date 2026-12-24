// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;
using UnityEngine.SpatialTracking;

namespace UnityEditor.XR.LegacyInputHelpers
{
    internal static class MenuUtils
    {
#if !XRI_PRESENT
        [MenuItem("GameObject/XR/Convert Main Camera To XR Rig", false, 10)]
        private static void UpgradeMainCameraToXRRig()
        {
            GameObject[] mainCameras = GameObject.FindGameObjectsWithTag("MainCamera");
            if (mainCameras == null || mainCameras.Length != 1)
            {
                Debug.LogWarning("Unable to convert Main Camera to XR Rig: expected exactly one active GameObject tagged 'MainCamera'.");
                return;
            }

            GameObject mainCameraGo = mainCameras[0];
            Camera mainCamera = mainCameraGo.GetComponent<Camera>();
            if (mainCamera == null)
            {
                Debug.LogWarning("Unable to convert Main Camera to XR Rig: GameObject tagged 'MainCamera' has no Camera component.");
                return;
            }

            if (mainCameraGo.transform.parent != null)
            {
                Debug.LogWarning("Unable to convert Main Camera to XR Rig: Main Camera must be a root GameObject.");
                return;
            }

            MonoBehaviour[] attachedScripts = mainCameraGo.GetComponents<MonoBehaviour>();
            for (int i = 0; i < attachedScripts.Length; i++)
            {
                if (attachedScripts[i] != null && !(attachedScripts[i] is TrackedPoseDriver))
                {
                    Debug.LogWarningFormat("Unable to convert Main Camera to XR Rig: unrecognized component '{0}' on Main Camera.", attachedScripts[i].GetType().Name);
                    return;
                }
            }

            GameObject xrRig = new GameObject("XRRig");
            Undo.RegisterCreatedObjectUndo(xrRig, "Convert Main Camera To XR Rig");

            GameObject cameraOffsetGo = new GameObject("Camera Offset");
            Undo.RegisterCreatedObjectUndo(cameraOffsetGo, "Convert Main Camera To XR Rig");
            Undo.SetTransformParent(cameraOffsetGo.transform, xrRig.transform, "Convert Main Camera To XR Rig");
            cameraOffsetGo.transform.localPosition = Vector3.zero;
            cameraOffsetGo.transform.localRotation = Quaternion.identity;

            xrRig.transform.position = mainCameraGo.transform.position;
            xrRig.transform.rotation = mainCameraGo.transform.rotation;

            Undo.SetTransformParent(mainCameraGo.transform, cameraOffsetGo.transform, "Convert Main Camera To XR Rig");
            Undo.RecordObject(mainCameraGo.transform, "Convert Main Camera To XR Rig");
            mainCameraGo.transform.localPosition = Vector3.zero;
            mainCameraGo.transform.localRotation = Quaternion.identity;

            Undo.RecordObject(mainCamera, "Convert Main Camera To XR Rig");
            mainCamera.orthographic = false;
            mainCamera.nearClipPlane = 0.01f;

            TrackedPoseDriver tpd = mainCameraGo.GetComponent<TrackedPoseDriver>();
            if (tpd == null)
            {
                tpd = Undo.AddComponent<TrackedPoseDriver>(mainCameraGo);
            }
            else
            {
                Undo.RecordObject(tpd, "Convert Main Camera To XR Rig");
            }
            tpd.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice, TrackedPoseDriver.TrackedPose.Center);
            tpd.UseRelativeTransform = false;

            CameraOffset cameraOffset = Undo.AddComponent<CameraOffset>(xrRig);
            cameraOffset.cameraFloorOffsetObject = cameraOffsetGo;
            cameraOffset.TrackingOriginMode = UnityEngine.XR.TrackingOriginModeFlags.Device;
        }
#endif
    }
}
