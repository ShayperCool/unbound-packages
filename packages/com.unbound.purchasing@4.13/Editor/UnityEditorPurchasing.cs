// Clean-room Unbound implementation of UnityEditor.Purchasing core utilities and Codeless editors (MIT License)

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

namespace UnityEditor.Purchasing
{
    public static class TangleObfuscator
    {
        public class InvalidOrderArray : Exception
        {
            public InvalidOrderArray() { }
        }

        private const int ChunkSize = 20;

        public static byte[] Obfuscate(byte[] data, int[] order, out int rkey)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            int sliceCount = data.Length / ChunkSize + 1;
            if (order == null || order.Length < sliceCount)
                throw new InvalidOrderArray();

            var rngBytes = new byte[4];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(rngBytes);
            }

            // Guarantee non-zero 8-bit XOR key in [1..254] so ciphertext always differs from plaintext.
            int keyByte = (rngBytes[0] % 254) + 1;
            rkey = keyByte;

            var indices = new int[sliceCount];
            for (int i = 0; i < sliceCount; i++)
                indices[i] = i;

            // Fisher-Yates shuffle using cryptographic randomness.
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                var buf = new byte[4];
                for (int i = sliceCount - 1; i > 0; i--)
                {
                    rng.GetBytes(buf);
                    int j = (int)(BitConverter.ToUInt32(buf, 0) % (uint)(i + 1));
                    int tmp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = tmp;
                }
            }

            for (int i = 0; i < sliceCount; i++)
                order[i] = indices[i];

            var output = new byte[data.Length];
            int lastSliceIndex = sliceCount - 1;
            int dstOffset = 0;
            byte xorKey = (byte)keyByte;

            for (int i = 0; i < sliceCount; i++)
            {
                int origSlice = order[i];
                int srcStart = origSlice * ChunkSize;
                int len = origSlice == lastSliceIndex ? (data.Length - srcStart) : ChunkSize;
                for (int j = 0; j < len; j++)
                    output[dstOffset + j] = (byte)(data[srcStart + j] ^ xorKey);
                dstOffset += len;
            }

            return output;
        }
    }

    [InitializeOnLoad]
    public static class UnityPurchasingEditor
    {
        private const string BillingModePath = "Assets/Plugins/UnityPurchasing/Resources/BillingMode.json";

        static UnityPurchasingEditor() { }

        public static string[] FindPaths(string filename)
        {
            if (string.IsNullOrEmpty(filename) || !Directory.Exists("Assets"))
                return Array.Empty<string>();

            var matches = new List<string>();
            try
            {
                foreach (string path in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories))
                {
                    if (string.Equals(Path.GetFileName(path), filename, StringComparison.OrdinalIgnoreCase))
                        matches.Add(path.Replace('\\', '/'));
                }
            }
            catch
            {
                // Ignore filesystem permission issues during asset scans.
            }

            return matches.ToArray();
        }

        public static void TargetAndroidStore(AppStore target)
        {
            string dir = Path.GetDirectoryName(BillingModePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = "{\"androidStore\":\"" + target + "\"}";
            File.WriteAllText(BillingModePath, json);
        }
    }

    public abstract class AbstractIAPButtonEditor : Editor
    {
        protected SerializedProperty m_ProductIDProperty;

        protected void OnEnableInternal()
        {
            if (serializedObject != null)
                m_ProductIDProperty = serializedObject.FindProperty("productId");
        }

        protected void OnInspectorGuiInternal()
        {
            if (serializedObject == null)
                return;

            serializedObject.Update();
            DrawDefaultInspector();
            if (m_ProductIDProperty != null)
            {
                EditorGUILayout.PropertyField(m_ProductIDProperty, new GUIContent("Product ID"));
            }
            if (GUILayout.Button("IAP Catalog..."))
            {
                ProductCatalogEditor.ShowWindow();
            }
            serializedObject.ApplyModifiedProperties();
        }
    }

#pragma warning disable CS0618
    [CustomEditor(typeof(IAPButton))]
    [CanEditMultipleObjects]
    public class IAPButtonEditor : AbstractIAPButtonEditor
    {
        public IAPButtonEditor() { }

        public void OnEnable()
        {
            OnEnableInternal();
        }

        public override void OnInspectorGUI()
        {
            OnInspectorGuiInternal();
        }
    }
#pragma warning restore CS0618

    [CustomEditor(typeof(CodelessIAPButton))]
    [CanEditMultipleObjects]
    public class CodelessIAPButtonEditor : AbstractIAPButtonEditor
    {
        public CodelessIAPButtonEditor() { }

        public void OnEnable()
        {
            OnEnableInternal();
        }

        public override void OnInspectorGUI()
        {
            OnInspectorGuiInternal();
        }
    }

    public static class IAPButtonMenu
    {
        [MenuItem("Services/In-App Purchasing/Create Codeless IAP Button", false)]
        public static void CreateUnityCodelessIAPButton()
        {
            CreateCodelessButtonGameObject();
        }

        [MenuItem("GameObject/In-App Purchasing/Codeless IAP Button", false, 10)]
        public static void GameObjectCreateUnityCodelessIAPButton()
        {
            CreateCodelessButtonGameObject();
        }

        [MenuItem("Services/In-App Purchasing/Create IAP Button (Legacy)", false)]
        public static void CreateUnityIAPButton()
        {
            CreateLegacyButtonGameObject();
        }

        [MenuItem("GameObject/In-App Purchasing/IAP Button (Legacy)", false, 11)]
        public static void GameObjectCreateUnityIAPButton()
        {
            CreateLegacyButtonGameObject();
        }

        private static void CreateCodelessButtonGameObject()
        {
            var go = new GameObject("CodelessIAPButton");
            Button btn = go.AddComponent<Button>();
            CodelessIAPButton iapBtn = go.AddComponent<CodelessIAPButton>();
            iapBtn.button = btn;
            Selection.activeGameObject = go;
        }

        private static void CreateLegacyButtonGameObject()
        {
            var go = new GameObject("IAPButton");
            go.AddComponent<Button>();
#pragma warning disable CS0618
            go.AddComponent<IAPButton>();
#pragma warning restore CS0618
            Selection.activeGameObject = go;
        }
    }

    public static class IAPListenerMenu
    {
        [MenuItem("Services/In-App Purchasing/Create IAP Listener", false)]
        public static void CreateUnityIAPListener()
        {
            CreateListenerGameObject();
        }

        [MenuItem("GameObject/In-App Purchasing/IAP Listener", false, 12)]
        public static void GameObjectCreateUnityIAPListener()
        {
            CreateListenerGameObject();
        }

        private static void CreateListenerGameObject()
        {
            var go = new GameObject("IAPListener");
            go.AddComponent<IAPListener>();
            Selection.activeGameObject = go;
        }
    }
}
