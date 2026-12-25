// Clean-room Unbound implementation of ProductCatalogEditor and exporters (MIT License)

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Purchasing;

namespace UnityEditor.Purchasing
{
    public class ProductCatalogEditor : EditorWindow
    {
        public const string ProductCatalogEditorMenuPath = "Services/In-App Purchasing/IAP Catalog...";

        protected static class CompatibleGUI
        {
            public static bool parsedVersion;

            public static bool Foldout(bool foldout, string text, bool toggleOnLabelClick, GUIStyle style)
            {
                return FoldoutHelper(foldout, text, toggleOnLabelClick, style);
            }

            public static bool FoldoutHelper(bool foldout, string text, bool toggleOnLabelClick, GUIStyle style)
            {
                parsedVersion = true;
                return style != null
                    ? EditorGUILayout.Foldout(foldout, text, toggleOnLabelClick, style)
                    : EditorGUILayout.Foldout(foldout, text, toggleOnLabelClick);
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

            public override Vector2 GetWindowSize()
            {
                return new Vector2(kWidth, 120f);
            }

            public override void OnGUI(Rect rect)
            {
                GUILayout.Label("Export IAP Catalog", EditorStyles.boldLabel);
                if (GUILayout.Button("Google Play CSV"))
                    Export(GooglePlay.Name, "Temp/IAPExport", false);
                if (GUILayout.Button("Apple App Store CSV"))
                    Export(AppleAppStore.Name, "Temp/IAPExport", false);
                if (GUILayout.Button("Amazon Appstore JSON"))
                    Export(AmazonApps.Name, "Temp/IAPExport", false);
            }
        }

        public class ProductCatalogItemEditor
        {
            [Obsolete("UDP support is deprecated.", false)]
            public bool udpItemSyncing;

            [Obsolete("UDP support is deprecated.", false)]
            public string udpSyncErrorMsg;

            private readonly ProductCatalogItem m_Item;
            private bool m_IsDuplicateId;
            private bool m_IsInvalidId;
            private bool m_ShouldBeMarked;
            private ExporterValidationResults m_ValidationResults;

            public ProductCatalogItem Item => m_Item;

            public ProductCatalogItemEditor()
                : this(new ProductCatalogItem())
            {
            }

            public ProductCatalogItemEditor(ProductCatalogItem description)
            {
                m_Item = description ?? new ProductCatalogItem();
            }

            public void OnGUI()
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                m_Item.id = EditorGUILayout.TextField("ID", m_Item.id ?? string.Empty);
                m_Item.type = (ProductType)EditorGUILayout.EnumPopup("Type", m_Item.type);
                if (m_Item.defaultDescription != null)
                {
                    m_Item.defaultDescription.Title = EditorGUILayout.TextField("Title", m_Item.defaultDescription.Title ?? string.Empty);
                    m_Item.defaultDescription.Description = EditorGUILayout.TextField("Description", m_Item.defaultDescription.Description ?? string.Empty);
                }

                if (m_IsDuplicateId)
                    EditorGUILayout.HelpBox("Duplicate product ID in catalog.", MessageType.Error);
                if (m_IsInvalidId)
                    EditorGUILayout.HelpBox("Product ID is empty or invalid.", MessageType.Error);
                if (m_ValidationResults != null && !m_ValidationResults.Valid)
                {
                    for (int i = 0; i < m_ValidationResults.errors.Count; i++)
                        EditorGUILayout.HelpBox(m_ValidationResults.errors[i], MessageType.Error);
                }
                EditorGUILayout.EndVertical();
            }

            public void SetIDDuplicateError(bool isDuplicate) => m_IsDuplicateId = isDuplicate;
            public void SetIDInvalidError(bool isValid) => m_IsInvalidId = isValid;
            public void SetShouldBeMarked(bool marked) => m_ShouldBeMarked = marked;
            public void SetValidationResults(ExporterValidationResults results) => m_ValidationResults = results;
        }

        private sealed class DefaultCsvExporter : IProductCatalogExporter
        {
            public string DisplayName { get; }
            public string DefaultFileName { get; }
            public string FileExtension => "csv";
            public string StoreName { get; }
            public string MandatoryExportFolder => null;
            public List<string> FilesToCopy { get; } = new List<string>();
            public bool SaveCompletePackage => false;

            public DefaultCsvExporter(string displayName, string fileName, string storeName)
            {
                DisplayName = displayName;
                DefaultFileName = fileName;
                StoreName = storeName;
            }

            public string Export(ProductCatalog catalog)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Product ID,Type,Title,Description,Price");
                if (catalog != null)
                {
                    foreach (ProductCatalogItem item in catalog.allValidProducts)
                    {
                        string storeId = item.GetStoreID(StoreName) ?? item.id;
                        string title = item.defaultDescription?.Title ?? string.Empty;
                        string desc = item.defaultDescription?.Description ?? string.Empty;
                        string price = item.googlePrice != null
                            ? item.googlePrice.value.ToString(CultureInfo.InvariantCulture)
                            : "0";
                        sb.Append(EscapeCsv(storeId)).Append(',')
                          .Append(item.type).Append(',')
                          .Append(EscapeCsv(title)).Append(',')
                          .Append(EscapeCsv(desc)).Append(',')
                          .AppendLine(price);
                    }
                }
                return sb.ToString();
            }

            public ExporterValidationResults Validate(ProductCatalog catalog)
            {
                var res = new ExporterValidationResults();
                if (catalog == null || catalog.IsEmpty())
                    res.errors.Add("Catalog contains no valid products.");
                return res;
            }

            public ExporterValidationResults Validate(ProductCatalogItem item)
            {
                var res = new ExporterValidationResults();
                if (item == null || string.IsNullOrEmpty(item.id))
                    res.errors.Add("Product ID must not be empty.");
                return res;
            }

            public ProductCatalog NormalizeToType(ProductCatalog catalog) => catalog;

            private static string EscapeCsv(string value)
            {
                if (string.IsNullOrEmpty(value))
                    return string.Empty;
                if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                    return "\"" + value.Replace("\"", "\"\"") + "\"";
                return value;
            }
        }

        private sealed class DefaultAmazonJsonExporter : IProductCatalogExporter
        {
            public string DisplayName => "Amazon Appstore JSON";
            public string DefaultFileName => "AmazonProductCatalog";
            public string FileExtension => "json";
            public string StoreName => AmazonApps.Name;
            public string MandatoryExportFolder => null;
            public List<string> FilesToCopy { get; } = new List<string>();
            public bool SaveCompletePackage => false;

            public string Export(ProductCatalog catalog)
            {
                var root = new Dictionary<string, object>();
                if (catalog != null)
                {
                    foreach (ProductCatalogItem item in catalog.allValidProducts)
                    {
                        string sku = item.GetStoreID(AmazonApps.Name) ?? item.id;
                        root[sku] = new Dictionary<string, object>
                        {
                            ["itemType"] = item.type == ProductType.Consumable ? "CONSUMABLE" : item.type == ProductType.Subscription ? "SUBSCRIPTION" : "ENTITLED",
                            ["price"] = item.googlePrice != null ? (double)item.googlePrice.value : 0.0,
                            ["title"] = item.defaultDescription?.Title ?? item.id,
                            ["description"] = item.defaultDescription?.Description ?? string.Empty,
                        };
                    }
                }
                return MiniJson.JsonEncode(root);
            }

            public ExporterValidationResults Validate(ProductCatalog catalog)
            {
                var res = new ExporterValidationResults();
                if (catalog == null || catalog.IsEmpty())
                    res.errors.Add("Catalog contains no valid products.");
                return res;
            }

            public ExporterValidationResults Validate(ProductCatalogItem item)
            {
                var res = new ExporterValidationResults();
                if (item == null || string.IsNullOrEmpty(item.id))
                    res.errors.Add("Product ID must not be empty.");
                return res;
            }

            public ProductCatalog NormalizeToType(ProductCatalog catalog) => catalog;
        }

        private static readonly List<IProductCatalogExporter> s_Exporters = new List<IProductCatalogExporter>
        {
            new DefaultCsvExporter("Google Play CSV", "GooglePlayProductCatalog", GooglePlay.Name),
            new DefaultCsvExporter("Apple App Store CSV", "AppleProductCatalog", AppleAppStore.Name),
            new DefaultAmazonJsonExporter(),
        };

        private ProductCatalog m_Catalog;
        private readonly List<ProductCatalogItemEditor> m_ItemEditors = new List<ProductCatalogItemEditor>();
        private ExporterValidationResults m_CatalogValidationResults;
        private Vector2 m_ScrollPos;

        public ProductCatalog Catalog
        {
            get
            {
                if (m_Catalog == null)
                    LoadCatalog();
                return m_Catalog;
            }
        }

        public ProductCatalogEditor() { }

        [MenuItem(ProductCatalogEditorMenuPath)]
        public static void ShowWindow()
        {
            ProductCatalogEditor win = GetWindow<ProductCatalogEditor>(false, "IAP Catalog", true);
            win.LoadCatalog();
            win.Show();
        }

        private void LoadCatalog()
        {
            if (File.Exists(ProductCatalog.kCatalogPath))
            {
                m_Catalog = ProductCatalog.Deserialize(File.ReadAllText(ProductCatalog.kCatalogPath));
            }
            else if (File.Exists(ProductCatalog.kPrevCatalogPath))
            {
                m_Catalog = ProductCatalog.Deserialize(File.ReadAllText(ProductCatalog.kPrevCatalogPath));
            }
            else
            {
                m_Catalog = new ProductCatalog();
            }

            m_ItemEditors.Clear();
            foreach (ProductCatalogItem item in m_Catalog.allProducts)
                m_ItemEditors.Add(new ProductCatalogItemEditor(item));
        }

        private void OnGUI()
        {
            ProductCatalog cat = Catalog;
            m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);
            cat.enableCodelessAutoInitialization = EditorGUILayout.Toggle("Automatically initialize UnityPurchasing", cat.enableCodelessAutoInitialization);
            cat.enableUnityGamingServicesAutoInitialization = EditorGUILayout.Toggle("Automatically initialize Unity Gaming Services", cat.enableUnityGamingServicesAutoInitialization);

            for (int i = 0; i < m_ItemEditors.Count; i++)
                m_ItemEditors[i].OnGUI();

            if (GUILayout.Button("Add Product"))
            {
                var item = new ProductCatalogItem();
                cat.Add(item);
                m_ItemEditors.Add(new ProductCatalogItemEditor(item));
            }

            if (GUILayout.Button("Save Catalog"))
            {
                string dir = Path.GetDirectoryName(ProductCatalog.kCatalogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(ProductCatalog.kCatalogPath, ProductCatalog.Serialize(cat));
            }

            EditorGUILayout.EndScrollView();
        }

        public void SetCatalogValidationResults(
            ExporterValidationResults catalogResults,
            List<ExporterValidationResults> itemResults)
        {
            m_CatalogValidationResults = catalogResults;
            if (itemResults == null)
                return;
            int count = Math.Min(itemResults.Count, m_ItemEditors.Count);
            for (int i = 0; i < count; i++)
                m_ItemEditors[i].SetValidationResults(itemResults[i]);
        }

        [Obsolete("UDP synchronization is deprecated.", false)]
        public void GetAuthCode<T>(T response)
        {
            Debug.LogWarning("ProductCatalogEditor.GetAuthCode is deprecated along with UDP.");
        }

        public static bool Export(string storeName, string folder, bool eraseExport)
        {
            if (string.IsNullOrEmpty(storeName) || string.IsNullOrEmpty(folder))
                return false;

            IProductCatalogExporter exporter = null;
            for (int i = 0; i < s_Exporters.Count; i++)
            {
                if (string.Equals(s_Exporters[i].StoreName, storeName, StringComparison.OrdinalIgnoreCase))
                {
                    exporter = s_Exporters[i];
                    break;
                }
            }

            if (exporter == null)
                return false;

            ProductCatalog catalog = File.Exists(ProductCatalog.kCatalogPath)
                ? ProductCatalog.Deserialize(File.ReadAllText(ProductCatalog.kCatalogPath))
                : ProductCatalog.LoadDefaultCatalog();

            if (eraseExport && Directory.Exists(folder))
                Directory.Delete(folder, true);
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string exported = exporter.Export(catalog);
            string outPath = Path.Combine(folder, exporter.DefaultFileName + "." + exporter.FileExtension);
            File.WriteAllText(outPath, exported);
            return true;
        }
    }
}
