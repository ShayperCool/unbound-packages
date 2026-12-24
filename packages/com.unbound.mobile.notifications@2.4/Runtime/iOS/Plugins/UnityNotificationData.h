// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <Foundation/Foundation.h>

typedef struct UnboundNotificationData {
    const char* identifier;
    const char* title;
    const char* body;
    const char* subtitle;
    int badge;
    const char* categoryIdentifier;
    const char* threadIdentifier;
    const char* data;
    int showInForeground;
    int foregroundPresentationOptions;
    int triggerType;
    int timeIntervalSeconds;
    int repeats;
    int year;
    int month;
    int day;
    int hour;
    int minute;
    int second;
    int utcTime;
    double latitude;
    double longitude;
    float radius;
    int notifyOnEntry;
    int notifyOnExit;
    int soundType;
    const char* soundName;
    float soundVolume;
    int hasSoundVolume;
    int interruptionLevel;
    double relevanceScore;
    const char** userInfoKeys;
    const char** userInfoValues;
    int userInfoCount;
    const char** attachmentIds;
    const char** attachmentUrls;
    int attachmentCount;
} UnboundNotificationData;

typedef struct UnboundActionData {
    const char* id;
    const char* title;
    int options;
    const char* systemImageName;
    const char* templateImageName;
    int isTextInput;
    const char* textInputButtonTitle;
    const char* textInputPlaceholder;
} UnboundActionData;

typedef struct UnboundCategoryData {
    const char* id;
    int options;
    const char* hiddenPreviewsBodyPlaceholder;
    const char* summaryFormat;
    const UnboundActionData* actions;
    int actionCount;
    const char** intentIdentifiers;
    int intentCount;
} UnboundCategoryData;

typedef struct UnboundNotificationSettings {
    int authorizationStatus;
    int notificationCenterSetting;
    int lockScreenSetting;
    int carPlaySetting;
    int alertSetting;
    int badgeSetting;
    int soundSetting;
    int alertStyle;
    int showPreviewsSetting;
} UnboundNotificationSettings;

typedef void (*UnboundAuthCompletionCallback)(int requestId, int granted, const char* error, const char* deviceToken);
typedef void (*UnboundNotificationReceivedCallback)(const UnboundNotificationData* notification, int isRemote);

NSString* UnboundNSStringFromCString(const char* str);
char* UnboundCopyUtf8CString(NSString* str);
void UnboundFreeNotificationDataContents(UnboundNotificationData* data);
