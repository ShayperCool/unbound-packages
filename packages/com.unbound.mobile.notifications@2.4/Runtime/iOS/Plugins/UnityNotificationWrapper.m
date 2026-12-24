// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <stdlib.h>
#import "UnityNotificationManager.h"

void _UnboundNotificationSetCallbacks(
    UnboundAuthCompletionCallback authCallback,
    UnboundNotificationReceivedCallback receivedCallback) {
    [[UnboundNotificationManager sharedInstance] setAuthCallback:authCallback
                                                receivedCallback:receivedCallback];
}

void _UnboundNotificationRequestAuthorization(int requestId, int options, int registerRemote) {
    [[UnboundNotificationManager sharedInstance] requestAuthorizationWithRequestId:requestId
                                                                           options:options
                                                                 registerForRemote:(registerRemote != 0)];
}

int _UnboundNotificationIsRegisteredForRemote(void) {
    return [[UnboundNotificationManager sharedInstance] isRegisteredForRemoteNotifications] ? 1 : 0;
}

void _UnboundNotificationUnregisterForRemote(void) {
    [[UnboundNotificationManager sharedInstance] unregisterForRemoteNotifications];
}

int _UnboundNotificationGetApplicationBadge(void) {
    return [[UnboundNotificationManager sharedInstance] applicationBadge];
}

void _UnboundNotificationSetApplicationBadge(int badge) {
    [[UnboundNotificationManager sharedInstance] setApplicationBadge:badge];
}

UnboundNotificationSettings _UnboundNotificationGetSettings(void) {
    return [[UnboundNotificationManager sharedInstance] notificationSettings];
}

void _UnboundNotificationSchedule(const UnboundNotificationData* data) {
    [[UnboundNotificationManager sharedInstance] scheduleNotification:data];
}

UnboundNotificationData* _UnboundNotificationGetScheduled(int* outCount) {
    return [[UnboundNotificationManager sharedInstance] copyScheduledNotificationsWithCount:outCount];
}

UnboundNotificationData* _UnboundNotificationGetDelivered(int* outCount) {
    return [[UnboundNotificationManager sharedInstance] copyDeliveredNotificationsWithCount:outCount];
}

void _UnboundNotificationFreeNotificationList(UnboundNotificationData* list, int count) {
    if (list == NULL) {
        return;
    }
    for (int i = 0; i < count; i++) {
        UnboundFreeNotificationDataContents(&list[i]);
    }
    free(list);
}

void _UnboundNotificationRemoveScheduled(const char* identifier) {
    [[UnboundNotificationManager sharedInstance] removeScheduledNotification:UnboundNSStringFromCString(identifier)];
}

void _UnboundNotificationRemoveAllScheduled(void) {
    [[UnboundNotificationManager sharedInstance] removeAllScheduledNotifications];
}

void _UnboundNotificationRemoveDelivered(const char* identifier) {
    [[UnboundNotificationManager sharedInstance] removeDeliveredNotification:UnboundNSStringFromCString(identifier)];
}

void _UnboundNotificationRemoveAllDelivered(void) {
    [[UnboundNotificationManager sharedInstance] removeAllDeliveredNotifications];
}

void _UnboundNotificationSetCategories(const UnboundCategoryData* categories, int count) {
    [[UnboundNotificationManager sharedInstance] setCategories:categories count:count];
}

void _UnboundNotificationOpenSettings(void) {
    [[UnboundNotificationManager sharedInstance] openNotificationSettings];
}

UnboundNotificationData* _UnboundNotificationGetLastResponded(char** outActionId, char** outUserText) {
    return [[UnboundNotificationManager sharedInstance] copyLastRespondedWithActionId:outActionId
                                                                             userText:outUserText];
}

void _UnboundNotificationFreeString(char* ptr) {
    free(ptr);
}
