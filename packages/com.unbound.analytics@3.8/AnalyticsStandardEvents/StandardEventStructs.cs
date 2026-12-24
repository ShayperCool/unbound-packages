// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace UnityEngine.Analytics
{
    [StandardEventName("achievement_step", "Engagement", "Recorded when a step of a multi-part achievement finishes.")]
    public struct AchievementStep
    {
        [RequiredParameter("step_index", "Zero- or one-based order of the completed achievement step.")]
        public int stepIndex;

        [RequiredParameter("achievement_id", "Unique identifier for the achievement.")]
        public string achievementId;
    }

    [StandardEventName("achievement_unlocked", "Engagement", "Recorded when an achievement is unlocked.")]
    public struct AchievementUnlocked
    {
        [RequiredParameter("achievement_id", "Unique identifier for the unlocked achievement.")]
        public string achievementId;
    }

    [StandardEventName("ad_complete", "Monetization", "Recorded when an advertisement finishes playing without being skipped.")]
    public struct AdComplete
    {
        [RequiredParameter("rewarded", "True when the ad grants a player reward.")]
        public bool rewarded;

        [CustomizableEnum(true)]
        [OptionalParameter("network", "Ad network or mediation provider name.")]
        public AdvertisingNetwork network;

        [OptionalParameter("placement_id", "Identifier for the ad placement.")]
        public string placementId;
    }

    [StandardEventName("ad_offer", "Monetization", "Recorded when the player is offered an advertisement.")]
    public struct AdOffer
    {
        [RequiredParameter("rewarded", "True when the offered ad grants a player reward.")]
        public bool rewarded;

        [CustomizableEnum(true)]
        [OptionalParameter("network", "Ad network or mediation provider name.")]
        public AdvertisingNetwork network;

        [OptionalParameter("placement_id", "Identifier for the ad placement.")]
        public string placementId;
    }

    [StandardEventName("ad_skip", "Monetization", "Recorded when the player skips an advertisement during playback.")]
    public struct AdSkip
    {
        [RequiredParameter("rewarded", "True when the skipped ad offered a player reward.")]
        public bool rewarded;

        [CustomizableEnum(true)]
        [OptionalParameter("network", "Ad network or mediation provider name.")]
        public AdvertisingNetwork network;

        [OptionalParameter("placement_id", "Identifier for the ad placement.")]
        public string placementId;
    }

    [StandardEventName("ad_start", "Monetization", "Recorded when advertisement playback begins.")]
    public struct AdStart
    {
        [RequiredParameter("rewarded", "True when the ad grants a player reward.")]
        public bool rewarded;

        [CustomizableEnum(true)]
        [OptionalParameter("network", "Ad network or mediation provider name.")]
        public AdvertisingNetwork network;

        [OptionalParameter("placement_id", "Identifier for the ad placement.")]
        public string placementId;
    }

    [StandardEventName("chat_message_sent", "Engagement", "Recorded when a player sends an in-game chat message.")]
    public struct ChatMessageSent
    {
    }

    [StandardEventName("", "", "User-defined custom analytics event.")]
    public struct CustomEvent
    {
    }

    [StandardEventName("cutscene_skip", "Application", "Recorded when the player skips a cutscene.")]
    public struct CutsceneSkip
    {
        [RequiredParameter("scene_name", "Name of the skipped cutscene.")]
        public string name;
    }

    [StandardEventName("cutscene_start", "Application", "Recorded when a cutscene begins playing.")]
    public struct CutsceneStart
    {
        [RequiredParameter("scene_name", "Name of the cutscene being played.")]
        public string name;
    }

    [StandardEventName("first_interaction", "Onboarding", "Recorded on the player's first voluntary interaction after install.")]
    public struct FirstInteraction
    {
        [OptionalParameter("action_id", "Identifier for the first interaction action.")]
        public string actionId;
    }

    [StandardEventName("game_over", "Progression", "Recorded when a gameplay session ends.")]
    public struct GameOver
    {
        [OptionalParameter("level_index", "Numeric index of the level where gameplay ended.")]
        public int index;

        [OptionalParameter("level_name", "Name of the level where gameplay ended.")]
        public string name;
    }

    [StandardEventName("game_start", "Progression", "Recorded when a gameplay session begins.")]
    public struct GameStart
    {
    }

    [StandardEventName("iap_transaction", "Monetization", "Recorded when a player completes a real-money in-app purchase.")]
    public struct IAPTransaction
    {
        [RequiredParameter("transaction_context", "Context in which the purchase occurred.")]
        public string transactionContext;

        [RequiredParameter("price", "Purchase price.")]
        public float price;

        [RequiredParameter("item_id", "Unique identifier for the purchased item.")]
        public string itemId;

        [OptionalParameter("item_type", "Category of the purchased item.")]
        public string itemType;

        [OptionalParameter("level", "Level identifier where the purchase occurred.")]
        public string level;

        [OptionalParameter("transaction_id", "Unique identifier grouping this transaction.")]
        public string transactionId;
    }

    [StandardEventName("item_acquired", "Monetization", "Recorded when a player acquires an in-game item or currency.")]
    public struct ItemAcquired
    {
        [RequiredParameter("currency_type", "Whether the acquisition used premium or soft currency.")]
        public AcquisitionType currencyType;

        [RequiredParameter("transaction_context", "Context in which the item was acquired.")]
        public string transactionContext;

        [RequiredParameter("amount", "Quantity of the item acquired.")]
        public float amount;

        [RequiredParameter("item_id", "Unique identifier for the acquired item.")]
        public string itemId;

        [OptionalParameter("balance", "Player balance of the item after acquisition.")]
        public float balance;

        [OptionalParameter("item_type", "Category of the acquired item.")]
        public string itemType;

        [OptionalParameter("level", "Level identifier where the item was acquired.")]
        public string level;

        [OptionalParameter("transaction_id", "Unique identifier grouping this transaction.")]
        public string transactionId;
    }

    [StandardEventName("item_spent", "Monetization", "Recorded when a player spends an in-game item or currency.")]
    public struct ItemSpent
    {
        [RequiredParameter("currency_type", "Whether the spent item uses premium or soft currency.")]
        public AcquisitionType currencyType;

        [RequiredParameter("transaction_context", "Context in which the item was spent.")]
        public string transactionContext;

        [RequiredParameter("amount", "Quantity of the item spent.")]
        public float amount;

        [RequiredParameter("item_id", "Unique identifier for the spent item.")]
        public string itemId;

        [OptionalParameter("balance", "Player balance of the item after spending.")]
        public float balance;

        [OptionalParameter("item_type", "Category of the spent item.")]
        public string itemType;

        [OptionalParameter("level", "Level identifier where the item was spent.")]
        public string level;

        [OptionalParameter("transaction_id", "Unique identifier grouping this transaction.")]
        public string transactionId;
    }

    [StandardEventName("level_complete", "Progression", "Recorded when the player completes a level.")]
    public struct LevelComplete
    {
        [RequiredParameter("level_index", "Numeric order of the level.", "level")]
        public int index;

        [RequiredParameter("level_name", "Name of the level.", "level")]
        public string name;
    }

    [StandardEventName("level_fail", "Progression", "Recorded when the player fails a level.")]
    public struct LevelFail
    {
        [RequiredParameter("level_index", "Numeric order of the level.", "level")]
        public int index;

        [RequiredParameter("level_name", "Name of the level.", "level")]
        public string name;
    }

    [StandardEventName("level_quit", "Progression", "Recorded when the player quits a level before finishing.")]
    public struct LevelQuit
    {
        [RequiredParameter("level_index", "Numeric order of the level.", "level")]
        public int index;

        [RequiredParameter("level_name", "Name of the level.", "level")]
        public string name;
    }

    [StandardEventName("level_skip", "Progression", "Recorded when the player skips a level.")]
    public struct LevelSkip
    {
        [RequiredParameter("level_index", "Numeric order of the level.", "level")]
        public int index;

        [RequiredParameter("level_name", "Name of the level.", "level")]
        public string name;
    }

    [StandardEventName("level_start", "Progression", "Recorded when the player starts a level.")]
    public struct LevelStart
    {
        [RequiredParameter("level_index", "Numeric order of the level.", "level")]
        public int index;

        [RequiredParameter("level_name", "Name of the level.", "level")]
        public string name;
    }

    [StandardEventName("level_up", "Progression", "Recorded when the player advances to a new rank or level.")]
    public struct LevelUp
    {
        [RequiredParameter("new_level_index", "New numeric rank or level.", "level")]
        public int index;

        [RequiredParameter("new_level_name", "New rank or level name.", "level")]
        public string name;
    }

    [StandardEventName("post_ad_action", "Monetization", "Recorded on the first action taken after an ad offer or view.")]
    public struct PostAdAction
    {
        [RequiredParameter("rewarded", "True when the ad offered a player reward.")]
        public bool rewarded;

        [CustomizableEnum(true)]
        [OptionalParameter("network", "Ad network or mediation provider name.")]
        public AdvertisingNetwork network;

        [OptionalParameter("placement_id", "Identifier for the ad placement.")]
        public string placementId;
    }

    [StandardEventName("push_notification_click", "Engagement", "Recorded when the player interacts with a push notification.")]
    public struct PushNotificationClick
    {
        [RequiredParameter("message_id", "Identifier for the notification message.")]
        public string message_id;
    }

    [StandardEventName("push_notification_enable", "Engagement", "Recorded when the player enables push notifications.")]
    public struct PushNotificationEnable
    {
    }

    [StandardEventName("screen_visit", "Application", "Recorded when the player opens a UI screen or menu.")]
    public struct ScreenVisit
    {
        [CustomizableEnum(true)]
        [RequiredParameter("screen_name", "Identifier for the visited screen.")]
        public ScreenName screenName;
    }

    [StandardEventName("social_share", "Engagement", "Recorded when the player shares content through a social network.")]
    public struct SocialShare
    {
        [CustomizableEnum(true)]
        [RequiredParameter("share_type", "Type of content or media shared.")]
        public ShareType shareType;

        [CustomizableEnum(true)]
        [RequiredParameter("social_network", "Social platform used for sharing.")]
        public SocialNetwork socialNetwork;

        [OptionalParameter("sender_id", "Identifier for the sharing player.")]
        public string senderId;

        [OptionalParameter("recipient_id", "Identifier for the recipient.")]
        public string recipientId;
    }

    [StandardEventName("social_share_accept", "Engagement", "Recorded when a player accepts shared social content.")]
    public struct SocialShareAccept
    {
        [CustomizableEnum(true)]
        [RequiredParameter("share_type", "Type of content or media accepted.")]
        public ShareType shareType;

        [CustomizableEnum(true)]
        [RequiredParameter("social_network", "Social platform used for sharing.")]
        public SocialNetwork socialNetwork;

        [OptionalParameter("sender_id", "Identifier for the sharing player.")]
        public string senderId;

        [OptionalParameter("recipient_id", "Identifier for the accepting recipient.")]
        public string recipientId;
    }

    [StandardEventName("store_item_click", "Monetization", "Recorded when a player selects an item in a store.")]
    public struct StoreItemClick
    {
        [RequiredParameter("type", "Whether the store uses soft or premium currency.")]
        public StoreType storeType;

        [RequiredParameter("item_id", "Unique identifier for the selected item.")]
        public string itemId;

        [OptionalParameter("item_name", "Display name of the selected item.")]
        public string itemName;
    }

    [StandardEventName("store_opened", "Monetization", "Recorded when a player opens an in-game store.")]
    public struct StoreOpened
    {
        [RequiredParameter("type", "Whether the store uses soft or premium currency.")]
        public StoreType storeType;
    }

    [StandardEventName("tutorial_complete", "Onboarding", "Recorded when the player completes a tutorial.")]
    public struct TutorialComplete
    {
        [OptionalParameter("tutorial_id", "Identifier for the completed tutorial.")]
        public string tutorialId;
    }

    [StandardEventName("tutorial_skip", "Onboarding", "Recorded when the player skips a tutorial.")]
    public struct TutorialSkip
    {
        [OptionalParameter("tutorial_id", "Identifier for the skipped tutorial.")]
        public string tutorialId;
    }

    [StandardEventName("tutorial_start", "Onboarding", "Recorded when the player starts a tutorial.")]
    public struct TutorialStart
    {
        [OptionalParameter("tutorial_id", "Identifier for the started tutorial.")]
        public string tutorialId;
    }

    [StandardEventName("tutorial_step", "Onboarding", "Recorded when the player completes a tutorial step.")]
    public struct TutorialStep
    {
        [RequiredParameter("step_index", "Numeric order of the completed tutorial step.")]
        public int stepIndex;

        [OptionalParameter("tutorial_id", "Identifier for the tutorial.")]
        public string tutorialId;
    }

    [StandardEventName("user_signup", "Engagement", "Recorded when a player creates an account or signs up.")]
    public struct UserSignup
    {
        [CustomizableEnum(true)]
        [RequiredParameter("authorization_network", "Authentication provider used for signup.")]
        public AuthorizationNetwork authorizationNetwork;
    }
}
