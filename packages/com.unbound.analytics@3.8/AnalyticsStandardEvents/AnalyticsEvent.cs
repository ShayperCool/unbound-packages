// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Text;

namespace UnityEngine.Analytics
{
    public static class AnalyticsEvent
    {
        private const string k_SdkVersion = "1.1.1";

        private static bool s_DebugMode;
        private static Action<IDictionary<string, object>> s_RegisteredCallbacks;

        [ThreadStatic]
        private static Dictionary<string, object> t_ScratchPayload;

        [ThreadStatic]
        private static bool t_ScratchInUse;

        public static string sdkVersion => k_SdkVersion;

        public static bool debugMode
        {
            get => s_DebugMode;
            set => s_DebugMode = value;
        }

        public static void Register(Action<IDictionary<string, object>> action)
        {
            if (action != null)
                s_RegisteredCallbacks += action;
        }

        public static void Unregister(Action<IDictionary<string, object>> action)
        {
            if (action != null)
                s_RegisteredCallbacks -= action;
        }

        public static AnalyticsResult Custom(string eventName, IDictionary<string, object> eventData = null)
        {
            ValidateRequiredString(eventName, nameof(eventName));

            var callbacks = s_RegisteredCallbacks;
            if (callbacks == null && eventData == null && !s_DebugMode)
                return Analytics.CustomEvent(eventName);

            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult CustomEvent(IDictionary<string, object> eventData = null)
        {
            return Custom(string.Empty, eventData);
        }

        // --- Onboarding ---

        public static AnalyticsResult FirstInteraction(string actionId = null, IDictionary<string, object> eventData = null)
        {
            var callbacks = s_RegisteredCallbacks;
            if (callbacks == null && eventData == null && string.IsNullOrEmpty(actionId) && !s_DebugMode)
                return Analytics.CustomEvent("first_interaction");

            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                if (!string.IsNullOrEmpty(actionId))
                    payload["action_id"] = actionId;
                return DispatchPrepared("first_interaction", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult TutorialStart(string tutorialId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchOptionalSingleString("tutorial_start", "tutorial_id", tutorialId, eventData);
        }

        public static AnalyticsResult TutorialStep(int stepIndex, string tutorialId = null, IDictionary<string, object> eventData = null)
        {
            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["step_index"] = stepIndex;
                if (!string.IsNullOrEmpty(tutorialId))
                    payload["tutorial_id"] = tutorialId;
                return DispatchPrepared("tutorial_step", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult TutorialComplete(string tutorialId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchOptionalSingleString("tutorial_complete", "tutorial_id", tutorialId, eventData);
        }

        public static AnalyticsResult TutorialSkip(string tutorialId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchOptionalSingleString("tutorial_skip", "tutorial_id", tutorialId, eventData);
        }

        // --- Progression ---

        public static AnalyticsResult GameStart(IDictionary<string, object> eventData = null)
        {
            return DispatchParameterless("game_start", eventData);
        }

        public static AnalyticsResult GameOver(string name = null, IDictionary<string, object> eventData = null)
        {
            return DispatchOptionalSingleString("game_over", "level_name", name, eventData);
        }

        public static AnalyticsResult GameOver(int index, string name = null, IDictionary<string, object> eventData = null)
        {
            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["level_index"] = index;
                if (!string.IsNullOrEmpty(name))
                    payload["level_name"] = name;
                return DispatchPrepared("game_over", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult LevelStart(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_start", "level_index", index, eventData);
        }

        public static AnalyticsResult LevelStart(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_start", "level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelStart(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_start", "level_name", "level_index", name, index, eventData);
        }

        public static AnalyticsResult LevelComplete(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_complete", "level_index", index, eventData);
        }

        public static AnalyticsResult LevelComplete(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_complete", "level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelComplete(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_complete", "level_name", "level_index", name, index, eventData);
        }

        public static AnalyticsResult LevelFail(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_fail", "level_index", index, eventData);
        }

        public static AnalyticsResult LevelFail(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_fail", "level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelFail(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_fail", "level_name", "level_index", name, index, eventData);
        }

        public static AnalyticsResult LevelQuit(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_quit", "level_index", index, eventData);
        }

        public static AnalyticsResult LevelQuit(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_quit", "level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelQuit(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_quit", "level_name", "level_index", name, index, eventData);
        }

        public static AnalyticsResult LevelSkip(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_skip", "level_index", index, eventData);
        }

        public static AnalyticsResult LevelSkip(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_skip", "level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelSkip(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_skip", "level_name", "level_index", name, index, eventData);
        }

        public static AnalyticsResult LevelUp(int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelIndex("level_up", "new_level_index", index, eventData);
        }

        public static AnalyticsResult LevelUp(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("level_up", "new_level_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult LevelUp(string name, int index, IDictionary<string, object> eventData = null)
        {
            return DispatchLevelNameAndIndex("level_up", "new_level_name", "new_level_index", name, index, eventData);
        }

        // --- Application ---

        public static AnalyticsResult ScreenVisit(string screenName, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("screen_visit", "screen_name", screenName, nameof(screenName), eventData);
        }

        public static AnalyticsResult ScreenVisit(ScreenName screenName, IDictionary<string, object> eventData = null)
        {
            return DispatchSingleNonEmptyString("screen_visit", "screen_name", StandardEnumLookup.Format(screenName), eventData);
        }

        public static AnalyticsResult CutsceneStart(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("cutscene_start", "scene_name", name, nameof(name), eventData);
        }

        public static AnalyticsResult CutsceneSkip(string name, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("cutscene_skip", "scene_name", name, nameof(name), eventData);
        }

        // --- Engagement ---

        public static AnalyticsResult AchievementStep(int stepIndex, string achievementId, IDictionary<string, object> eventData = null)
        {
            ValidateRequiredString(achievementId, nameof(achievementId));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["step_index"] = stepIndex;
                payload["achievement_id"] = achievementId;
                return DispatchPrepared("achievement_step", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult AchievementUnlocked(string achievementId, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("achievement_unlocked", "achievement_id", achievementId, nameof(achievementId), eventData);
        }

        public static AnalyticsResult ChatMessageSent(IDictionary<string, object> eventData = null)
        {
            return DispatchParameterless("chat_message_sent", eventData);
        }

        public static AnalyticsResult PushNotificationEnable(IDictionary<string, object> eventData = null)
        {
            return DispatchParameterless("push_notification_enable", eventData);
        }

        public static AnalyticsResult PushNotificationClick(string message_id, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("push_notification_click", "message_id", message_id, nameof(message_id), eventData);
        }

        public static AnalyticsResult UserSignup(string authorizationNetwork, IDictionary<string, object> eventData = null)
        {
            return DispatchRequiredSingleString("user_signup", "authorization_network", authorizationNetwork, nameof(authorizationNetwork), eventData);
        }

        public static AnalyticsResult UserSignup(AuthorizationNetwork authorizationNetwork, IDictionary<string, object> eventData = null)
        {
            return DispatchSingleNonEmptyString("user_signup", "authorization_network", StandardEnumLookup.Format(authorizationNetwork), eventData);
        }

        public static AnalyticsResult SocialShare(string shareType, string socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share", shareType, socialNetwork, senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShare(string shareType, SocialNetwork socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share", shareType, StandardEnumLookup.Format(socialNetwork), senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShare(ShareType shareType, string socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share", StandardEnumLookup.Format(shareType), socialNetwork, senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShare(ShareType shareType, SocialNetwork socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share", StandardEnumLookup.Format(shareType), StandardEnumLookup.Format(socialNetwork), senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShareAccept(string shareType, string socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share_accept", shareType, socialNetwork, senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShareAccept(string shareType, SocialNetwork socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share_accept", shareType, StandardEnumLookup.Format(socialNetwork), senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShareAccept(ShareType shareType, string socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share_accept", StandardEnumLookup.Format(shareType), socialNetwork, senderId, recipientId, eventData);
        }

        public static AnalyticsResult SocialShareAccept(ShareType shareType, SocialNetwork socialNetwork, string senderId = null, string recipientId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchSocial("social_share_accept", StandardEnumLookup.Format(shareType), StandardEnumLookup.Format(socialNetwork), senderId, recipientId, eventData);
        }

        // --- Monetization ---

        public static AnalyticsResult AdOffer(bool rewarded, string network = null, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_offer", rewarded, network, placementId, eventData);
        }

        public static AnalyticsResult AdOffer(bool rewarded, AdvertisingNetwork network, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_offer", rewarded, StandardEnumLookup.Format(network), placementId, eventData);
        }

        public static AnalyticsResult AdStart(bool rewarded, string network = null, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_start", rewarded, network, placementId, eventData);
        }

        public static AnalyticsResult AdStart(bool rewarded, AdvertisingNetwork network, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_start", rewarded, StandardEnumLookup.Format(network), placementId, eventData);
        }

        public static AnalyticsResult AdComplete(bool rewarded, string network = null, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_complete", rewarded, network, placementId, eventData);
        }

        public static AnalyticsResult AdComplete(bool rewarded, AdvertisingNetwork network, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_complete", rewarded, StandardEnumLookup.Format(network), placementId, eventData);
        }

        public static AnalyticsResult AdSkip(bool rewarded, string network = null, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_skip", rewarded, network, placementId, eventData);
        }

        public static AnalyticsResult AdSkip(bool rewarded, AdvertisingNetwork network, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("ad_skip", rewarded, StandardEnumLookup.Format(network), placementId, eventData);
        }

        public static AnalyticsResult PostAdAction(bool rewarded, string network = null, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("post_ad_action", rewarded, network, placementId, eventData);
        }

        public static AnalyticsResult PostAdAction(bool rewarded, AdvertisingNetwork network, string placementId = null, IDictionary<string, object> eventData = null)
        {
            return DispatchAd("post_ad_action", rewarded, StandardEnumLookup.Format(network), placementId, eventData);
        }

        public static AnalyticsResult IAPTransaction(
            string transactionContext,
            float price,
            string itemId,
            string itemType = null,
            string level = null,
            string transactionId = null,
            IDictionary<string, object> eventData = null)
        {
            ValidateRequiredString(transactionContext, nameof(transactionContext));
            ValidateRequiredString(itemId, nameof(itemId));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["transaction_context"] = transactionContext;
                payload["price"] = price;
                payload["item_id"] = itemId;
                if (!string.IsNullOrEmpty(itemType))
                    payload["item_type"] = itemType;
                if (!string.IsNullOrEmpty(level))
                    payload["level"] = level;
                if (!string.IsNullOrEmpty(transactionId))
                    payload["transaction_id"] = transactionId;
                return DispatchPrepared("iap_transaction", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        public static AnalyticsResult ItemAcquired(
            AcquisitionType currencyType,
            string transactionContext,
            float amount,
            string itemId,
            float balance,
            string itemType = null,
            string level = null,
            string transactionId = null,
            IDictionary<string, object> eventData = null)
        {
            return DispatchItem("item_acquired", currencyType, transactionContext, amount, itemId, true, balance, itemType, level, transactionId, eventData);
        }

        public static AnalyticsResult ItemAcquired(
            AcquisitionType currencyType,
            string transactionContext,
            float amount,
            string itemId,
            string itemType = null,
            string level = null,
            string transactionId = null,
            IDictionary<string, object> eventData = null)
        {
            return DispatchItem("item_acquired", currencyType, transactionContext, amount, itemId, false, 0f, itemType, level, transactionId, eventData);
        }

        public static AnalyticsResult ItemSpent(
            AcquisitionType currencyType,
            string transactionContext,
            float amount,
            string itemId,
            float balance,
            string itemType = null,
            string level = null,
            string transactionId = null,
            IDictionary<string, object> eventData = null)
        {
            return DispatchItem("item_spent", currencyType, transactionContext, amount, itemId, true, balance, itemType, level, transactionId, eventData);
        }

        public static AnalyticsResult ItemSpent(
            AcquisitionType currencyType,
            string transactionContext,
            float amount,
            string itemId,
            string itemType = null,
            string level = null,
            string transactionId = null,
            IDictionary<string, object> eventData = null)
        {
            return DispatchItem("item_spent", currencyType, transactionContext, amount, itemId, false, 0f, itemType, level, transactionId, eventData);
        }

        public static AnalyticsResult StoreOpened(StoreType storeType, IDictionary<string, object> eventData = null)
        {
            return DispatchSingleNonEmptyString("store_opened", "type", StandardEnumLookup.Format(storeType), eventData);
        }

        public static AnalyticsResult StoreItemClick(
            StoreType storeType,
            string itemId,
            string itemName = null,
            IDictionary<string, object> eventData = null)
        {
            ValidateRequiredString(itemId, nameof(itemId));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["type"] = StandardEnumLookup.Format(storeType);
                payload["item_id"] = itemId;
                if (!string.IsNullOrEmpty(itemName))
                    payload["item_name"] = itemName;
                return DispatchPrepared("store_item_click", payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        // --- Internal Helpers ---

        private static void ValidateRequiredString(string value, string paramName)
        {
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("Required analytics parameter cannot be null or empty.", paramName);
        }

        private static Dictionary<string, object> AcquirePayload(
            IDictionary<string, object> callerEventData,
            bool hasCallbacks,
            out bool usingScratch)
        {
            Dictionary<string, object> dict;
            if (!hasCallbacks && !t_ScratchInUse)
            {
                dict = t_ScratchPayload;
                if (dict == null)
                {
                    dict = new Dictionary<string, object>(8);
                    t_ScratchPayload = dict;
                }
                else
                {
                    dict.Clear();
                }
                t_ScratchInUse = true;
                usingScratch = true;
            }
            else
            {
                int capacity = callerEventData != null ? callerEventData.Count + 4 : 4;
                dict = new Dictionary<string, object>(capacity);
                usingScratch = false;
            }

            if (callerEventData != null && callerEventData.Count > 0)
            {
                if (callerEventData is Dictionary<string, object> concrete)
                {
                    foreach (var kv in concrete)
                        dict[kv.Key] = kv.Value;
                }
                else
                {
                    foreach (var kv in callerEventData)
                        dict[kv.Key] = kv.Value;
                }
            }

            return dict;
        }

        private static void ReleasePayload(Dictionary<string, object> payload, bool usingScratch)
        {
            if (usingScratch)
            {
                payload.Clear();
                t_ScratchInUse = false;
            }
        }

        private static AnalyticsResult DispatchPrepared(
            string eventName,
            Dictionary<string, object> payload,
            Action<IDictionary<string, object>> callbacks)
        {
            if (callbacks != null)
                callbacks(payload);

            AnalyticsResult result = payload.Count == 0
                ? Analytics.CustomEvent(eventName)
                : Analytics.CustomEvent(eventName, payload);

            if (s_DebugMode)
                LogDebugEvent(eventName, payload, result);

            return result;
        }

        private static AnalyticsResult DispatchParameterless(string eventName, IDictionary<string, object> eventData)
        {
            var callbacks = s_RegisteredCallbacks;
            if (callbacks == null && eventData == null && !s_DebugMode)
                return Analytics.CustomEvent(eventName);

            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchOptionalSingleString(
            string eventName,
            string key,
            string value,
            IDictionary<string, object> eventData)
        {
            var callbacks = s_RegisteredCallbacks;
            if (callbacks == null && eventData == null && string.IsNullOrEmpty(value) && !s_DebugMode)
                return Analytics.CustomEvent(eventName);

            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                if (!string.IsNullOrEmpty(value))
                    payload[key] = value;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchRequiredSingleString(
            string eventName,
            string key,
            string value,
            string paramName,
            IDictionary<string, object> eventData)
        {
            ValidateRequiredString(value, paramName);
            return DispatchSingleNonEmptyString(eventName, key, value, eventData);
        }

        private static AnalyticsResult DispatchSingleNonEmptyString(
            string eventName,
            string key,
            string value,
            IDictionary<string, object> eventData)
        {
            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload[key] = value;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchLevelIndex(
            string eventName,
            string indexKey,
            int index,
            IDictionary<string, object> eventData)
        {
            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload[indexKey] = index;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchLevelNameAndIndex(
            string eventName,
            string nameKey,
            string indexKey,
            string name,
            int index,
            IDictionary<string, object> eventData)
        {
            ValidateRequiredString(name, nameof(name));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload[nameKey] = name;
                payload[indexKey] = index;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchSocial(
            string eventName,
            string shareType,
            string socialNetwork,
            string senderId,
            string recipientId,
            IDictionary<string, object> eventData)
        {
            ValidateRequiredString(shareType, nameof(shareType));
            ValidateRequiredString(socialNetwork, nameof(socialNetwork));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["share_type"] = shareType;
                payload["social_network"] = socialNetwork;
                if (!string.IsNullOrEmpty(senderId))
                    payload["sender_id"] = senderId;
                if (!string.IsNullOrEmpty(recipientId))
                    payload["recipient_id"] = recipientId;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchAd(
            string eventName,
            bool rewarded,
            string network,
            string placementId,
            IDictionary<string, object> eventData)
        {
            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["rewarded"] = rewarded;
                if (!string.IsNullOrEmpty(network))
                    payload["network"] = network;
                if (!string.IsNullOrEmpty(placementId))
                    payload["placement_id"] = placementId;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static AnalyticsResult DispatchItem(
            string eventName,
            AcquisitionType currencyType,
            string transactionContext,
            float amount,
            string itemId,
            bool includeBalance,
            float balance,
            string itemType,
            string level,
            string transactionId,
            IDictionary<string, object> eventData)
        {
            ValidateRequiredString(transactionContext, nameof(transactionContext));
            ValidateRequiredString(itemId, nameof(itemId));

            var callbacks = s_RegisteredCallbacks;
            bool usingScratch;
            Dictionary<string, object> payload = AcquirePayload(eventData, callbacks != null, out usingScratch);
            try
            {
                payload["currency_type"] = StandardEnumLookup.Format(currencyType);
                payload["transaction_context"] = transactionContext;
                payload["amount"] = amount;
                payload["item_id"] = itemId;
                if (includeBalance)
                    payload["balance"] = balance;
                if (!string.IsNullOrEmpty(itemType))
                    payload["item_type"] = itemType;
                if (!string.IsNullOrEmpty(level))
                    payload["level"] = level;
                if (!string.IsNullOrEmpty(transactionId))
                    payload["transaction_id"] = transactionId;
                return DispatchPrepared(eventName, payload, callbacks);
            }
            finally
            {
                ReleasePayload(payload, usingScratch);
            }
        }

        private static void LogDebugEvent(string eventName, Dictionary<string, object> payload, AnalyticsResult result)
        {
            var sb = new StringBuilder(64);
            sb.Append("AnalyticsEvent [").Append(eventName).Append("] -> ").Append(result);
            if (payload.Count > 0)
            {
                sb.Append(" {");
                bool first = true;
                foreach (var kv in payload)
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(kv.Key).Append('=').Append(kv.Value);
                }
                sb.Append('}');
            }
            Debug.Log(sb.ToString());
        }
    }
}
