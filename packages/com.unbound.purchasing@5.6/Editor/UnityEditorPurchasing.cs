// Clean-room Unbound implementation of UnityEditor.Purchasing (MIT License)

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Purchasing;
using UnityEngine.UI;

namespace UnityEditor.Purchasing
{
    public enum CatalogPopupProductType
    {
        Consumable = 0,
        NonConsumable = 1,
        Subscription = 2,
    }

    [Obsolete("Internal API, it will be removed soon.")]
    public enum PurchasingServiceToggleEvent
    {
        Disabled = 0,
        Enabled = 1,
    }

    [Obsolete("Internal API, it will be removed soon.")]
    public static class EventSources { }

    [Obsolete("Internal API, it will be removed soon.")]
    public interface IWebRequest
    {
        UnityWebRequest BuildWebRequest(string uri);
    }

    public class SettingsWebRequests
    {
        internal SettingsWebRequests() { }
    }

    [Obsolete("Internal API, it will be removed soon.")]
    public abstract class BaseObfuscatorSection
    {
        [Obsolete("Internal API, it will be removed soon.")]
        protected string m_ErrorMessage;

        protected BaseObfuscatorSection() { }

        public abstract bool DoesTangleFileExist();
        public abstract void ObfuscateKeys();
    }

    public static class TangleObfuscator
    {
        private const int ChunkSize = 20;

        public class InvalidOrderArray : Exception
        {
            public InvalidOrderArray() : base("Order array is too small for the supplied data.") { }
        }

        public static byte[] Obfuscate(byte[] data, int[] order, out int rkey)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            int sliceCount = data.Length / ChunkSize + 1;
            if (order == null || order.Length < sliceCount)
                throw new InvalidOrderArray();

            var rngBytes = new byte[4];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(rngBytes);
            }
            // Pick a non-zero XOR key in [1..254] so obfuscated bytes always differ from plaintext.
            rkey = (rngBytes[0] % 254) + 1;
            byte xorKey = (byte)rkey;

            // Populate and deterministically Fisher-Yates shuffle order[0..sliceCount-1]
            for (int i = 0; i < sliceCount; i++)
                order[i] = i;

            var rnd = new System.Random(BitConverter.ToInt32(rngBytes, 0));
            for (int i = sliceCount - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                int tmp = order[i];
                order[i] = order[j];
                order[j] = tmp;
            }

            var output = new byte[data.Length];
            int dstOffset = 0;
            int lastSlice = sliceCount - 1;
            for (int i = 0; i < sliceCount; i++)
            {
                int origSlice = order[i];
                int srcStart = origSlice * ChunkSize;
                int len = origSlice == lastSlice ? (data.Length - srcStart) : ChunkSize;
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
        static UnityPurchasingEditor() { }

        public static void TargetAndroidStore(AppStore target)
        {
            string resourcesDir = Path.Combine(Application.dataPath, "Resources");
            if (!Directory.Exists(resourcesDir))
                Directory.CreateDirectory(resourcesDir);

            string billingModePath = Path.Combine(resourcesDir, "BillingMode.json");
            string storeName = target == AppStore.NotSpecified ? GooglePlay.Name : target.ToString();
            File.WriteAllText(billingModePath, "{\"androidStore\":\"" + storeName + "\"}");
        }

        public static string[] FindPaths(string filename)
        {
            if (string.IsNullOrEmpty(filename) || !Directory.Exists(Application.dataPath))
                return Array.Empty<string>();
            return Directory.GetFiles(Application.dataPath, filename, SearchOption.AllDirectories);
        }
    }

    public abstract class AbstractIAPButtonEditor : UnityEditor.Editor
    {
        protected void OnEnableInternal() { }

        protected void OnInspectorGuiInternal()
        {
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(CodelessIAPButton))]
    [CanEditMultipleObjects]
    public class CodelessIAPButtonEditor : AbstractIAPButtonEditor
    {
        public CodelessIAPButtonEditor() { }

        public void OnEnable() => OnEnableInternal();

        public override void OnInspectorGUI() => OnInspectorGuiInternal();
    }

    [CustomEditor(typeof(IAPButton))]
    [CanEditMultipleObjects]
    public class IAPButtonEditor : AbstractIAPButtonEditor
    {
        public IAPButtonEditor() { }

        public void OnEnable() => OnEnableInternal();

        public override void OnInspectorGUI() => OnInspectorGuiInternal();
    }

    public static class IAPButtonMenu
    {
        [MenuItem("Services/In-App Purchasing/Create IAP Button", false)]
        public static void CreateUnityCodelessIAPButton()
        {
            GameObjectCreateUnityCodelessIAPButton();
        }

        [MenuItem("GameObject/In-App Purchasing/IAP Button", false, 10)]
        public static void GameObjectCreateUnityCodelessIAPButton()
        {
            var go = new GameObject("IAP Button");
            var btn = go.AddComponent<Button>();
            var iapBtn = go.AddComponent<CodelessIAPButton>();
            iapBtn.button = btn;
            Selection.activeGameObject = go;
        }
    }

    public static class IAPListenerMenu
    {
        [MenuItem("Services/In-App Purchasing/Create IAP Listener", false)]
        public static void CreateUnityIAPListener()
        {
            GameObjectCreateUnityIAPListener();
        }

        [MenuItem("GameObject/In-App Purchasing/IAP Listener", false, 11)]
        public static void GameObjectCreateUnityIAPListener()
        {
            var go = new GameObject("IAP Listener");
            go.AddComponent<IAPListener>();
            Selection.activeGameObject = go;
        }
    }

    public class ProductCatalogEditor : EditorWindow
    {
        public const string ProductCatalogEditorMenuPath = "Services/In-App Purchasing/IAP Catalog...";

        public static class CompatibleGUI
        {
            public static bool parsedVersion;

            public static bool Foldout(bool foldout, string text, bool toggleOnLabelClick, GUIStyle style)
            {
                return FoldoutHelper(foldout, text, toggleOnLabelClick, style);
            }

            public static bool FoldoutHelper(bool foldout, string text, bool toggleOnLabelClick, GUIStyle style)
            {
                return EditorGUILayout.Foldout(foldout, text, toggleOnLabelClick, style ?? EditorStyles.foldout);
            }
        }

        public class ExporterValidationResults
        {
            public List<string> errors = new List<string>();
            public List<string> warnings = new List<string>();
            public Dictionary<string, string> fieldErrors = new Dictionary<string, string>();
            public bool Valid => errors.Count == 0 && fieldErrors.Count == 0;

            public ExporterValidationResults() { }
        }

        public interface IProductCatalogExporter
        {
            string DisplayName { get; }
            string DefaultFileName { get; }
            string FileExtension { get; }
            string StoreName { get; }
            string MandatoryExportFolder { get; }
            List<string> FilesToCopy { get; }
            bool SaveCompletePackage { get; }
            string Export(ProductCatalog catalog);
            ExporterValidationResults Validate(ProductCatalog catalog);
            ExporterValidationResults Validate(ProductCatalogItem item);
            ProductCatalog NormalizeToType(ProductCatalog catalog);
        }

        public class ProductCatalogExportWindow : PopupWindowContent
        {
            public const float kWidth = 200f;
            private readonly ProductCatalogEditor m_Editor;

            public ProductCatalogExportWindow(ProductCatalogEditor editor_)
            {
                m_Editor = editor_;
            }

            public override Vector2 GetWindowSize() => new Vector2(kWidth, 120f);

            public override void OnGUI(Rect rect)
            {
                GUILayout.Label("Export Product Catalog", EditorStyles.boldLabel);
            }
        }

        public class ProductCatalogItemEditor
        {
            public ProductCatalogItem Item { get; }

            public ProductCatalogItemEditor() : this(new ProductCatalogItem()) { }
            public ProductCatalogItemEditor(ProductCatalogItem description) { Item = description; }

            public void OnGUI() { }
            public void SetIDDuplicateError(bool isDuplicate) { }
            public void SetIDInvalidError(bool isValid) { }
            public void SetShouldBeMarked(bool marked) { }
            public void SetValidationResults(ExporterValidationResults results) { }
        }

        private ProductCatalog m_Catalog;

        public ProductCatalog Catalog => m_Catalog ?? (m_Catalog = ProductCatalog.LoadDefaultCatalog());

        public ProductCatalogEditor() { }

        [MenuItem(ProductCatalogEditorMenuPath)]
        public static void ShowWindow()
        {
            GetWindow<ProductCatalogEditor>(false, "IAP Catalog", true);
        }

        public static bool Export(string storeName, string folder, bool eraseExport)
        {
            return false;
        }

        public void SetCatalogValidationResults(ExporterValidationResults catalogResults, List<ExporterValidationResults> itemResults) { }

        private void OnGUI()
        {
            GUILayout.Label("Unbound IAP Product Catalog", EditorStyles.boldLabel);
        }
    }

    internal class IapEditorProjectSettings : ScriptableObject
    {
        [SerializeField]
        private bool m_IgnoreGoogleLicenseKeyWarning;
    }

    internal class ObfuscatorWindow : EditorWindow { }
    internal class RichEditorWindow : EditorWindow { }
    internal class SwitchStoreEditorWindow : EditorWindow { }

    internal class GenericEditorClickButtonEvent
    {
        [Serializable]
        internal class GenericEditorClickButtonParams
        {
            public string action;
            public string tool;
            public string component;
            public string option;
            public string platform;
        }
    }

    internal class GenericEditorClickCheckboxEvent
    {
        [Serializable]
        internal class GenericEditorClickCheckboxParams
        {
            public string name;
            public string tool;
            public string component;
            public bool value;
            public string platform;
        }
    }

    internal class GenericEditorClickMenuItemEvent
    {
        [Serializable]
        internal class GenericEditorClickMenuItemParams
        {
            public string action;
            public string source;
            public string component;
            public string platform;
        }
    }

    internal class GenericEditorEditFieldEvent
    {
        [Serializable]
        internal class GenericEditorEditFieldParams
        {
            public string tool;
            public string component;
            public string name;
            public string platform;
        }
    }

    internal class GenericEditorGameServiceEvent
    {
        [Serializable]
        internal class GenericEditorGameServiceEventParams
        {
            public string action;
            public string component;
            public string package;
        }
    }

    internal class GenericEditorSelectDropdownEvent
    {
        [Serializable]
        internal class GenericEditorSelectDropdownParams
        {
            public string component;
            public string tool;
            public string name;
            public string value;
            public string platform;
        }
    }
}
