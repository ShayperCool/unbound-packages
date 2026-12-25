// Clean-room Unbound implementation of UnityEditor.Purchasing editor windows, obfuscator base, UDP DTOs, and analytics structs (MIT License)

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityEditor.Purchasing
{
    [Obsolete("Use TangleObfuscator directly.", false)]
    public abstract class BaseObfuscatorSection
    {
        [Obsolete("Use TangleObfuscator directly.", false)]
        protected string m_ErrorMessage;

        [Obsolete("Use TangleObfuscator directly.", false)]
        protected abstract void ObfuscateKeys();

        [Obsolete("Use TangleObfuscator directly.", false)]
        protected abstract bool DoesTangleFileExist();
    }

    internal class RichEditorWindow : EditorWindow
    {
        protected Vector2 m_ScrollPosition;
    }

    internal class ObfuscatorWindow : RichEditorWindow
    {
        private string m_GooglePlayKeyBase64 = string.Empty;

        private void OnGUI()
        {
            GUILayout.Label("Receipt Validation Obfuscator", EditorStyles.boldLabel);
            m_GooglePlayKeyBase64 = EditorGUILayout.TextField("Google Play Public Key", m_GooglePlayKeyBase64);
        }
    }

    internal class SwitchStoreEditorWindow : EditorWindow
    {
        private UnityEngine.Purchasing.AppStore m_SelectedStore = UnityEngine.Purchasing.AppStore.GooglePlay;

        private void OnGUI()
        {
            m_SelectedStore = (UnityEngine.Purchasing.AppStore)EditorGUILayout.EnumPopup("Target Android Store", m_SelectedStore);
            if (GUILayout.Button("Apply"))
                UnityPurchasingEditor.TargetAndroidStore(m_SelectedStore);
        }
    }

    internal class UdpDeprecatedDisclaimerWindow : EditorWindow
    {
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Unity Distribution Portal (UDP) is deprecated.", MessageType.Warning);
        }
    }

    internal class UdpInstallInstructionsWindow : EditorWindow
    {
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Install or remove UDP via the Package Manager.", MessageType.Info);
        }
    }

    [Obsolete("Legacy editor analytics constants.", false)]
    public static class EventSources
    {
    }

    [Obsolete("Legacy editor service toggle enum.", false)]
    public enum PurchasingServiceToggleEvent
    {
        Disabled = 0,
        Enabled = 1,
    }

    [Obsolete("UDP web request abstraction is deprecated.", false)]
    public interface IWebRequest
    {
        [Obsolete("UDP web request abstraction is deprecated.", false)]
        UnityWebRequest BuildWebRequest(string uri);
    }

    [Serializable]
    public class GeneralResponse
    {
        public string message;
        public GeneralResponse() { }
    }

    [Serializable]
    public class ErrorDetail
    {
        public string field;
        public string reason;
        public ErrorDetail() { }
    }

    [Serializable]
    public class ErrorResponse : GeneralResponse
    {
        public string code;
        public ErrorDetail[] details;
        public ErrorResponse() { }
    }

    [Serializable]
    public class PriceDetail
    {
        public string price;
        public string currency = "USD";
        public PriceDetail() { }
    }

    [Serializable]
    public class PriceMap
    {
        public List<PriceDetail> DEFAULT;
        public PriceMap() { }
    }

    [Serializable]
    public class PurchaseFee
    {
        public string priceType = "CUSTOM";
        public PriceMap priceMap;
        public PurchaseFee() { }
    }

    [Serializable]
    public class PriceSets
    {
        public PurchaseFee PurchaseFee;
        public PriceSets() { }
    }

    [Serializable]
    public class Properties
    {
        public string description;
        public Properties() { }
    }

    [Serializable]
    public class IapItem
    {
        public string id;
        public string slug;
        public string name;
        public string masterItemSlug;
        public bool consumable = true;
        public string type = "IAP";
        public string status = "STAGE";
        public string ownerId;
        public string ownerType = "ORGANIZATION";
        public PriceSets priceSets;
        public Properties properties;

        public IapItem() { }

        public string ValidationCheck()
        {
            if (string.IsNullOrEmpty(slug))
                return "Product slug must not be empty.";
            if (string.IsNullOrEmpty(name))
                return "Product name must not be empty.";
            if (priceSets == null || priceSets.PurchaseFee == null || priceSets.PurchaseFee.priceMap == null ||
                priceSets.PurchaseFee.priceMap.DEFAULT == null || priceSets.PurchaseFee.priceMap.DEFAULT.Count == 0)
            {
                return "Product must specify a default price.";
            }
            return string.Empty;
        }
    }

    [Serializable]
    public class IapItemResponse : GeneralResponse
    {
        public string id;
        public IapItemResponse() { }
    }

    [Serializable]
    public class IapItemSearchResponse : GeneralResponse
    {
        public int total;
        public List<IapItem> results;
        public IapItemSearchResponse() { }
    }

    [Serializable]
    public class OrgIdResponse : GeneralResponse
    {
        public string org_foreign_key;
        public OrgIdResponse() { }
    }

    [Serializable]
    public class OrgRoleResponse : GeneralResponse
    {
        public List<string> roles;
        public OrgRoleResponse() { }
    }

    [Serializable]
    public class TokenInfo : GeneralResponse
    {
        public string access_token;
        public string refresh_token;
        public TokenInfo() { }
    }

    [Serializable]
    public class TokenRequest
    {
        public string code;
        public string client_id;
        public string client_secret;
        public string grant_type;
        public string redirect_uri;
        public string refresh_token;
        public TokenRequest() { }
    }

    [Obsolete("UDP installer is deprecated.", false)]
    public class UdpInstaller
    {
        public UdpInstaller() { }
    }

    [Obsolete("UDP synchronization API is deprecated.", false)]
    public static class UdpSynchronizationApi
    {
        [Obsolete("UDP synchronization API is deprecated.", false)]
        public static object CreateStoreItem(string accessToken, string orgId, IapItem iapItem)
        {
            return new ErrorResponse { code = "UDP_DEPRECATED", message = "UDP synchronization is deprecated." };
        }

        [Obsolete("UDP synchronization API is deprecated.", false)]
        public static object GetAccessToken(string authCode)
        {
            return new ErrorResponse { code = "UDP_DEPRECATED", message = "UDP synchronization is deprecated." };
        }

        [Obsolete("UDP synchronization API is deprecated.", false)]
        public static object GetOrgId(string accessToken, string projectGuid)
        {
            return new ErrorResponse { code = "UDP_DEPRECATED", message = "UDP synchronization is deprecated." };
        }

        [Obsolete("UDP synchronization API is deprecated.", false)]
        public static object SearchStoreItem(string accessToken, string orgId, string appItemSlug)
        {
            return new ErrorResponse { code = "UDP_DEPRECATED", message = "UDP synchronization is deprecated." };
        }

        [Obsolete("UDP synchronization API is deprecated.", false)]
        public static object UpdateStoreItem(string accessToken, IapItem iapItem)
        {
            return new ErrorResponse { code = "UDP_DEPRECATED", message = "UDP synchronization is deprecated." };
        }
    }

    internal static class GenericEditorClickButtonEvent
    {
        [Serializable]
        internal struct GenericEditorClickButtonParams
        {
            public string action;
            public string tool;
            public string component;
            public string option;
            public string platform;
        }
    }

    internal static class GenericEditorClickCheckboxEvent
    {
        [Serializable]
        internal struct GenericEditorClickCheckboxParams
        {
            public string name;
            public string tool;
            public string component;
            public bool value;
            public string platform;
        }
    }

    internal static class GenericEditorClickMenuItemEvent
    {
        [Serializable]
        internal struct GenericEditorClickMenuItemParams
        {
            public string action;
            public string source;
            public string component;
            public string platform;
        }
    }

    internal static class GenericEditorEditFieldEvent
    {
        [Serializable]
        internal struct GenericEditorEditFieldParams
        {
            public string tool;
            public string component;
            public string name;
            public string platform;
        }
    }

    internal static class GenericEditorGameServiceEvent
    {
        [Serializable]
        internal struct GenericEditorGameServiceEventParams
        {
            public string action;
            public string component;
            public string package;
        }
    }

    internal static class GenericEditorSelectDropdownEvent
    {
        [Serializable]
        internal struct GenericEditorSelectDropdownParams
        {
            public string component;
            public string tool;
            public string name;
            public string value;
            public string platform;
        }
    }
}
