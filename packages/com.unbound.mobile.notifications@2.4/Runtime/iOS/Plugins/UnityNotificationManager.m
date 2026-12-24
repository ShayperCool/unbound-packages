// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <UIKit/UIKit.h>
#import <UserNotifications/UserNotifications.h>
#if defined(UNITY_USES_LOCATION) && UNITY_USES_LOCATION
#import <CoreLocation/CoreLocation.h>
#endif
#import <stdlib.h>
#import <string.h>
#import "UnityNotificationManager.h"

static BOOL UnboundParseShowInForeground(id obj) {
    if ([obj isKindOfClass:[NSString class]]) {
        return [(NSString*)obj caseInsensitiveCompare:@"YES"] == NSOrderedSame
            || [(NSString*)obj caseInsensitiveCompare:@"true"] == NSOrderedSame
            || [(NSString*)obj isEqualToString:@"1"];
    }
    if ([obj isKindOfClass:[NSNumber class]]) {
        return [(NSNumber*)obj boolValue];
    }
    return NO;
}

static NSInteger UnboundParseInteger(id obj, NSInteger fallback) {
    if (obj != nil && [obj respondsToSelector:@selector(integerValue)]) {
        return [obj integerValue];
    }
    return fallback;
}

static UNNotificationPresentationOptions UnboundResolvePresentationOptions(NSInteger rawOptions) {
    if (rawOptions < 0) {
        if (@available(iOS 14.0, *)) {
            return UNNotificationPresentationOptionBadge
                | UNNotificationPresentationOptionSound
                | UNNotificationPresentationOptionList
                | UNNotificationPresentationOptionBanner;
        }
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
        return UNNotificationPresentationOptionBadge
            | UNNotificationPresentationOptionSound
            | UNNotificationPresentationOptionAlert;
#pragma clang diagnostic pop
    }
    return (UNNotificationPresentationOptions)rawOptions;
}

static void UnboundPopulateUserInfoStrings(NSDictionary* userInfo, UnboundNotificationData* outData) {
    if (userInfo == nil || outData == NULL) {
        return;
    }
    NSArray* allKeys = [userInfo allKeys];
    NSMutableArray<NSString*>* strKeys = [NSMutableArray array];
    NSMutableArray<NSString*>* strVals = [NSMutableArray array];
    for (id k in allKeys) {
        if ([k isKindOfClass:[NSString class]]) {
            id v = userInfo[k];
            if ([v isKindOfClass:[NSString class]]) {
                [strKeys addObject:(NSString*)k];
                [strVals addObject:(NSString*)v];
            }
        }
    }
    if (strKeys.count > 0) {
        int n = (int)strKeys.count;
        outData->userInfoKeys = (const char**)calloc((size_t)n, sizeof(char*));
        outData->userInfoValues = (const char**)calloc((size_t)n, sizeof(char*));
        outData->userInfoCount = n;
        for (int i = 0; i < n; i++) {
            outData->userInfoKeys[i] = UnboundCopyUtf8CString(strKeys[(NSUInteger)i]);
            outData->userInfoValues[i] = UnboundCopyUtf8CString(strVals[(NSUInteger)i]);
        }
    }
}

@implementation UnboundNotificationManager {
    UnboundAuthCompletionCallback _authCallback;
    UnboundNotificationReceivedCallback _receivedCallback;
    NSMutableArray<NSNumber*>* _pendingRemoteAuthRequestIds;
    UNNotificationRequest* _lastRespondedRequest;
    NSString* _lastRespondedActionId;
    NSString* _lastRespondedUserText;
}

+ (instancetype)sharedInstance {
    static UnboundNotificationManager* instance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        instance = [[UnboundNotificationManager alloc] init];
        instance->_pendingRemoteAuthRequestIds = [NSMutableArray array];
        instance.hasRemoteForegroundPresentationOptions = NO;
        instance.remoteForegroundPresentationOptions = -1;
        [UNUserNotificationCenter currentNotificationCenter].delegate = instance;
    });
    return instance;
}

- (void)setAuthCallback:(UnboundAuthCompletionCallback)authCallback
       receivedCallback:(UnboundNotificationReceivedCallback)receivedCallback {
    @synchronized(self) {
        _authCallback = authCallback;
        _receivedCallback = receivedCallback;
    }
}

- (void)requestAuthorizationWithRequestId:(int)requestId
                                  options:(NSInteger)options
                        registerForRemote:(BOOL)registerRemote {
    UNAuthorizationOptions unOptions = (UNAuthorizationOptions)options;
    [[UNUserNotificationCenter currentNotificationCenter]
        requestAuthorizationWithOptions:unOptions
                      completionHandler:^(BOOL granted, NSError* _Nullable error) {
                          if (granted && registerRemote) {
                              if (requestId >= 0) {
                                  @synchronized(self) {
                                      [self->_pendingRemoteAuthRequestIds addObject:@(requestId)];
                                  }
                              }
                              dispatch_async(dispatch_get_main_queue(), ^{
                                  [[UIApplication sharedApplication] registerForRemoteNotifications];
                              });
                              return;
                          }
                          if (requestId < 0) {
                              return;
                          }
                          UnboundAuthCompletionCallback cb = NULL;
                          @synchronized(self) {
                              cb = self->_authCallback;
                          }
                          if (cb != NULL) {
                              const char* errStr = error != nil ? [error.localizedDescription UTF8String] : NULL;
                              cb(requestId, granted ? 1 : 0, errStr, NULL);
                          }
                      }];
}

- (void)handleDidRegisterForRemoteNotificationsWithDeviceToken:(NSData*)deviceToken {
    NSArray<NSNumber*>* reqIds = nil;
    UnboundAuthCompletionCallback cb = NULL;
    @synchronized(self) {
        if (_pendingRemoteAuthRequestIds.count > 0) {
            reqIds = [_pendingRemoteAuthRequestIds copy];
            [_pendingRemoteAuthRequestIds removeAllObjects];
        }
        cb = _authCallback;
    }
    if (cb == NULL || reqIds.count == 0) {
        return;
    }
    NSMutableString* hex = [NSMutableString stringWithCapacity:deviceToken.length * 2];
    const unsigned char* bytes = (const unsigned char*)deviceToken.bytes;
    for (NSUInteger i = 0; i < deviceToken.length; i++) {
        [hex appendFormat:@"%02x", bytes[i]];
    }
    const char* tokenStr = [hex UTF8String];
    for (NSNumber* reqId in reqIds) {
        cb([reqId intValue], 1, NULL, tokenStr);
    }
}

- (void)handleDidFailToRegisterForRemoteNotificationsWithError:(NSError*)error {
    NSArray<NSNumber*>* reqIds = nil;
    UnboundAuthCompletionCallback cb = NULL;
    @synchronized(self) {
        if (_pendingRemoteAuthRequestIds.count > 0) {
            reqIds = [_pendingRemoteAuthRequestIds copy];
            [_pendingRemoteAuthRequestIds removeAllObjects];
        }
        cb = _authCallback;
    }
    if (cb == NULL || reqIds.count == 0) {
        return;
    }
    const char* errStr = error != nil ? [error.localizedDescription UTF8String] : "Remote registration failed";
    for (NSNumber* reqId in reqIds) {
        cb([reqId intValue], 1, errStr, NULL);
    }
}

- (void)handleDidReceiveRemoteNotification:(NSDictionary*)userInfo {
    UnboundNotificationReceivedCallback cb = NULL;
    @synchronized(self) {
        cb = _receivedCallback;
    }
    if (cb == NULL) {
        return;
    }
    UnboundNotificationData data;
    memset(&data, 0, sizeof(data));
    data.identifier = UnboundCopyUtf8CString([[NSUUID UUID] UUIDString]);
    data.badge = -1;
    data.triggerType = 3; // Push
    data.foregroundPresentationOptions = 6;
    NSDictionary* aps = [userInfo[@"aps"] isKindOfClass:[NSDictionary class]] ? userInfo[@"aps"] : nil;
    if (aps != nil) {
        id alert = aps[@"alert"];
        if ([alert isKindOfClass:[NSString class]]) {
            data.body = UnboundCopyUtf8CString((NSString*)alert);
        } else if ([alert isKindOfClass:[NSDictionary class]]) {
            NSDictionary* alertDict = (NSDictionary*)alert;
            if ([alertDict[@"title"] isKindOfClass:[NSString class]]) {
                data.title = UnboundCopyUtf8CString(alertDict[@"title"]);
            }
            if ([alertDict[@"body"] isKindOfClass:[NSString class]]) {
                data.body = UnboundCopyUtf8CString(alertDict[@"body"]);
            }
            if ([alertDict[@"subtitle"] isKindOfClass:[NSString class]]) {
                data.subtitle = UnboundCopyUtf8CString(alertDict[@"subtitle"]);
            }
        }
        if ([aps[@"badge"] isKindOfClass:[NSNumber class]]) {
            data.badge = [aps[@"badge"] intValue];
        }
    }
    if ([userInfo[@"data"] isKindOfClass:[NSString class]]) {
        data.data = UnboundCopyUtf8CString(userInfo[@"data"]);
    }
    data.showInForeground = UnboundParseShowInForeground(userInfo[@"showInForeground"]) ? 1 : 0;
    data.foregroundPresentationOptions = (int)UnboundParseInteger(userInfo[@"showInForegroundPresentationOptions"], 6);
    UnboundPopulateUserInfoStrings(userInfo, &data);

    cb(&data, 1);
    UnboundFreeNotificationDataContents(&data);
}

- (BOOL)isRegisteredForRemoteNotifications {
    __block BOOL registered = NO;
    if ([NSThread isMainThread]) {
        registered = [[UIApplication sharedApplication] isRegisteredForRemoteNotifications];
    } else {
        dispatch_sync(dispatch_get_main_queue(), ^{
            registered = [[UIApplication sharedApplication] isRegisteredForRemoteNotifications];
        });
    }
    return registered;
}

- (void)unregisterForRemoteNotifications {
    dispatch_async(dispatch_get_main_queue(), ^{
        [[UIApplication sharedApplication] unregisterForRemoteNotifications];
    });
}

- (int)applicationBadge {
    __block int badge = 0;
    if ([NSThread isMainThread]) {
        badge = (int)[UIApplication sharedApplication].applicationIconBadgeNumber;
    } else {
        dispatch_sync(dispatch_get_main_queue(), ^{
            badge = (int)[UIApplication sharedApplication].applicationIconBadgeNumber;
        });
    }
    return badge;
}

- (void)setApplicationBadge:(int)badge {
    dispatch_async(dispatch_get_main_queue(), ^{
        [UIApplication sharedApplication].applicationIconBadgeNumber = badge;
    });
}

- (UnboundNotificationSettings)notificationSettings {
    __block UnboundNotificationSettings result;
    memset(&result, 0, sizeof(result));

    dispatch_semaphore_t sem = dispatch_semaphore_create(0);
    [[UNUserNotificationCenter currentNotificationCenter]
        getNotificationSettingsWithCompletionHandler:^(UNNotificationSettings* _Nonnull settings) {
            result.authorizationStatus = (int)settings.authorizationStatus;
            result.notificationCenterSetting = (int)settings.notificationCenterSetting;
            result.lockScreenSetting = (int)settings.lockScreenSetting;
            result.carPlaySetting = (int)settings.carPlaySetting;
            result.alertSetting = (int)settings.alertSetting;
            result.badgeSetting = (int)settings.badgeSetting;
            result.soundSetting = (int)settings.soundSetting;
            result.alertStyle = (int)settings.alertStyle;
            if (@available(iOS 11.0, *)) {
                result.showPreviewsSetting = (int)settings.showPreviewsSetting;
            }
            dispatch_semaphore_signal(sem);
        }];
    dispatch_semaphore_wait(sem, dispatch_time(DISPATCH_TIME_NOW, (int64_t)(2 * NSEC_PER_SEC)));
    return result;
}

- (void)scheduleNotification:(const UnboundNotificationData*)data {
    if (data == NULL) {
        return;
    }

    UNMutableNotificationContent* content = [[UNMutableNotificationContent alloc] init];
    content.title = UnboundNSStringFromCString(data->title);
    content.body = UnboundNSStringFromCString(data->body);
    content.subtitle = UnboundNSStringFromCString(data->subtitle);
    if (data->badge >= 0) {
        content.badge = @(data->badge);
    }
    NSString* categoryId = UnboundNSStringFromCString(data->categoryIdentifier);
    if (categoryId.length > 0) {
        content.categoryIdentifier = categoryId;
    }
    NSString* threadId = UnboundNSStringFromCString(data->threadIdentifier);
    if (threadId.length > 0) {
        content.threadIdentifier = threadId;
    }

    NSMutableDictionary* userInfo = [NSMutableDictionary dictionary];
    if (data->userInfoCount > 0 && data->userInfoKeys != NULL && data->userInfoValues != NULL) {
        for (int i = 0; i < data->userInfoCount; i++) {
            NSString* key = UnboundNSStringFromCString(data->userInfoKeys[i]);
            NSString* val = UnboundNSStringFromCString(data->userInfoValues[i]);
            if (key.length > 0) {
                userInfo[key] = val;
            }
        }
    }
    userInfo[@"data"] = UnboundNSStringFromCString(data->data);
    userInfo[@"showInForeground"] = data->showInForeground ? @"YES" : @"NO";
    userInfo[@"showInForegroundPresentationOptions"] = [NSString stringWithFormat:@"%d", data->foregroundPresentationOptions];
    content.userInfo = userInfo;

    NSString* soundName = data->soundName != NULL ? UnboundNSStringFromCString(data->soundName) : nil;
    if (data->soundType == 4) {
        content.sound = nil;
    } else if (data->soundType == 1) {
        if (@available(iOS 12.0, *)) {
            if (soundName.length > 0) {
                content.sound = data->hasSoundVolume
                    ? [UNNotificationSound criticalSoundNamed:soundName withAudioVolume:data->soundVolume]
                    : [UNNotificationSound criticalSoundNamed:soundName];
            } else {
                content.sound = data->hasSoundVolume
                    ? [UNNotificationSound defaultCriticalSoundWithAudioVolume:data->soundVolume]
                    : [UNNotificationSound defaultCriticalSound];
            }
        } else {
            content.sound = [UNNotificationSound defaultSound];
        }
    } else if (data->soundType == 2 && soundName.length > 0) {
        if (@available(iOS 15.2, *)) {
            content.sound = [UNNotificationSound ringtoneSoundNamed:soundName];
        } else {
            content.sound = [UNNotificationSound soundNamed:soundName];
        }
    } else if (soundName.length > 0) {
        content.sound = [UNNotificationSound soundNamed:soundName];
    } else {
        content.sound = [UNNotificationSound defaultSound];
    }

    if (@available(iOS 15.0, *)) {
        switch (data->interruptionLevel) {
            case 1: content.interruptionLevel = UNNotificationInterruptionLevelCritical; break;
            case 2: content.interruptionLevel = UNNotificationInterruptionLevelPassive; break;
            case 3: content.interruptionLevel = UNNotificationInterruptionLevelTimeSensitive; break;
            default: content.interruptionLevel = UNNotificationInterruptionLevelActive; break;
        }
        content.relevanceScore = data->relevanceScore;
    }

    if (data->attachmentCount > 0 && data->attachmentIds != NULL && data->attachmentUrls != NULL) {
        NSMutableArray<UNNotificationAttachment*>* attachments = [NSMutableArray arrayWithCapacity:(NSUInteger)data->attachmentCount];
        for (int i = 0; i < data->attachmentCount; i++) {
            NSString* attId = UnboundNSStringFromCString(data->attachmentIds[i]);
            NSString* urlStr = UnboundNSStringFromCString(data->attachmentUrls[i]);
            NSURL* url = [NSURL URLWithString:urlStr];
            if (url == nil || url.scheme == nil) {
                url = [NSURL fileURLWithPath:urlStr];
            }
            if (url != nil) {
                NSError* attErr = nil;
                UNNotificationAttachment* att = [UNNotificationAttachment attachmentWithIdentifier:attId
                                                                                               URL:url
                                                                                           options:nil
                                                                                             error:&attErr];
                if (att != nil) {
                    [attachments addObject:att];
                }
            }
        }
        if (attachments.count > 0) {
            content.attachments = attachments;
        }
    }

    UNNotificationTrigger* trigger = nil;
    if (data->triggerType == 0 && data->timeIntervalSeconds > 0) {
        trigger = [UNTimeIntervalNotificationTrigger
            triggerWithTimeInterval:(NSTimeInterval)data->timeIntervalSeconds
                            repeats:(data->repeats != 0)];
    } else if (data->triggerType == 10) {
        NSDateComponents* comps = [[NSDateComponents alloc] init];
        if (data->year >= 0) comps.year = data->year;
        if (data->month >= 0) comps.month = data->month;
        if (data->day >= 0) comps.day = data->day;
        if (data->hour >= 0) comps.hour = data->hour;
        if (data->minute >= 0) comps.minute = data->minute;
        if (data->second >= 0) comps.second = data->second;
        if (data->utcTime != 0) {
            comps.timeZone = [NSTimeZone timeZoneWithAbbreviation:@"UTC"];
        }
        trigger = [UNCalendarNotificationTrigger triggerWithDateMatchingComponents:comps
                                                                           repeats:(data->repeats != 0)];
    }
#if defined(UNITY_USES_LOCATION) && UNITY_USES_LOCATION
    else if (data->triggerType == 20) {
        CLLocationCoordinate2D center = CLLocationCoordinate2DMake(data->latitude, data->longitude);
        NSString* regionId = UnboundNSStringFromCString(data->identifier);
        CLCircularRegion* region = [[CLCircularRegion alloc] initWithCenter:center
                                                                     radius:(CLLocationDistance)data->radius
                                                                 identifier:regionId];
        region.notifyOnEntry = (data->notifyOnEntry != 0);
        region.notifyOnExit = (data->notifyOnExit != 0);
        trigger = [UNLocationNotificationTrigger triggerWithRegion:region repeats:(data->repeats != 0)];
    }
#endif

    NSString* identifier = UnboundNSStringFromCString(data->identifier);
    UNNotificationRequest* request = [UNNotificationRequest requestWithIdentifier:identifier
                                                                          content:content
                                                                          trigger:trigger];
    [[UNUserNotificationCenter currentNotificationCenter] addNotificationRequest:request withCompletionHandler:nil];
}

- (void)fillNotificationData:(UnboundNotificationData*)outData fromRequest:(UNNotificationRequest*)request {
    memset(outData, 0, sizeof(*outData));
    UNNotificationContent* content = request.content;
    outData->identifier = UnboundCopyUtf8CString(request.identifier);
    outData->title = UnboundCopyUtf8CString(content.title);
    outData->body = UnboundCopyUtf8CString(content.body);
    outData->subtitle = UnboundCopyUtf8CString(content.subtitle);
    outData->badge = content.badge != nil ? [content.badge intValue] : -1;
    outData->categoryIdentifier = UnboundCopyUtf8CString(content.categoryIdentifier);
    outData->threadIdentifier = UnboundCopyUtf8CString(content.threadIdentifier);

    NSDictionary* userInfo = content.userInfo;
    if (userInfo != nil) {
        if ([userInfo[@"data"] isKindOfClass:[NSString class]]) {
            outData->data = UnboundCopyUtf8CString(userInfo[@"data"]);
        }
        outData->showInForeground = UnboundParseShowInForeground(userInfo[@"showInForeground"]) ? 1 : 0;
        outData->foregroundPresentationOptions = (int)UnboundParseInteger(userInfo[@"showInForegroundPresentationOptions"], 6);
        UnboundPopulateUserInfoStrings(userInfo, outData);
    } else {
        outData->foregroundPresentationOptions = 6;
    }

    if (content.attachments.count > 0) {
        int n = (int)content.attachments.count;
        outData->attachmentIds = (const char**)calloc((size_t)n, sizeof(char*));
        outData->attachmentUrls = (const char**)calloc((size_t)n, sizeof(char*));
        outData->attachmentCount = n;
        for (int i = 0; i < n; i++) {
            UNNotificationAttachment* att = content.attachments[(NSUInteger)i];
            outData->attachmentIds[i] = UnboundCopyUtf8CString(att.identifier);
            outData->attachmentUrls[i] = UnboundCopyUtf8CString(att.URL.absoluteString);
        }
    }

    if (@available(iOS 15.0, *)) {
        switch (content.interruptionLevel) {
            case UNNotificationInterruptionLevelCritical: outData->interruptionLevel = 1; break;
            case UNNotificationInterruptionLevelPassive: outData->interruptionLevel = 2; break;
            case UNNotificationInterruptionLevelTimeSensitive: outData->interruptionLevel = 3; break;
            default: outData->interruptionLevel = 0; break;
        }
        outData->relevanceScore = content.relevanceScore;
    }

    UNNotificationTrigger* trigger = request.trigger;
    outData->triggerType = -1;
    outData->year = -1;
    outData->month = -1;
    outData->day = -1;
    outData->hour = -1;
    outData->minute = -1;
    outData->second = -1;

    if ([trigger isKindOfClass:[UNTimeIntervalNotificationTrigger class]]) {
        UNTimeIntervalNotificationTrigger* ti = (UNTimeIntervalNotificationTrigger*)trigger;
        outData->triggerType = 0;
        outData->timeIntervalSeconds = (int)ti.timeInterval;
        outData->repeats = ti.repeats ? 1 : 0;
    } else if ([trigger isKindOfClass:[UNCalendarNotificationTrigger class]]) {
        UNCalendarNotificationTrigger* cal = (UNCalendarNotificationTrigger*)trigger;
        NSDateComponents* comps = cal.dateComponents;
        outData->triggerType = 10;
        if (comps.year != NSDateComponentUndefined) outData->year = (int)comps.year;
        if (comps.month != NSDateComponentUndefined) outData->month = (int)comps.month;
        if (comps.day != NSDateComponentUndefined) outData->day = (int)comps.day;
        if (comps.hour != NSDateComponentUndefined) outData->hour = (int)comps.hour;
        if (comps.minute != NSDateComponentUndefined) outData->minute = (int)comps.minute;
        if (comps.second != NSDateComponentUndefined) outData->second = (int)comps.second;
        outData->utcTime = (comps.timeZone != nil && comps.timeZone.secondsFromGMT == 0) ? 1 : 0;
        outData->repeats = cal.repeats ? 1 : 0;
    }
#if defined(UNITY_USES_LOCATION) && UNITY_USES_LOCATION
    else if ([trigger isKindOfClass:[UNLocationNotificationTrigger class]]) {
        UNLocationNotificationTrigger* loc = (UNLocationNotificationTrigger*)trigger;
        outData->triggerType = 20;
        if ([loc.region isKindOfClass:[CLCircularRegion class]]) {
            CLCircularRegion* reg = (CLCircularRegion*)loc.region;
            outData->latitude = reg.center.latitude;
            outData->longitude = reg.center.longitude;
            outData->radius = (float)reg.radius;
            outData->notifyOnEntry = reg.notifyOnEntry ? 1 : 0;
            outData->notifyOnExit = reg.notifyOnExit ? 1 : 0;
        }
        outData->repeats = loc.repeats ? 1 : 0;
    }
#endif
    else if ([trigger isKindOfClass:[UNPushNotificationTrigger class]]) {
        outData->triggerType = 3;
    }
}

- (UnboundNotificationData*)copyScheduledNotificationsWithCount:(int*)outCount {
    __block NSArray<UNNotificationRequest*>* requests = nil;
    dispatch_semaphore_t sem = dispatch_semaphore_create(0);
    [[UNUserNotificationCenter currentNotificationCenter]
        getPendingNotificationRequestsWithCompletionHandler:^(NSArray<UNNotificationRequest*>* _Nonnull pending) {
            requests = pending;
            dispatch_semaphore_signal(sem);
        }];
    dispatch_semaphore_wait(sem, dispatch_time(DISPATCH_TIME_NOW, (int64_t)(2 * NSEC_PER_SEC)));

    int count = (int)requests.count;
    if (outCount != NULL) *outCount = count;
    if (count <= 0) return NULL;

    UnboundNotificationData* list = (UnboundNotificationData*)calloc((size_t)count, sizeof(UnboundNotificationData));
    for (int i = 0; i < count; i++) {
        [self fillNotificationData:&list[i] fromRequest:requests[(NSUInteger)i]];
    }
    return list;
}

- (UnboundNotificationData*)copyDeliveredNotificationsWithCount:(int*)outCount {
    __block NSArray<UNNotification*>* delivered = nil;
    dispatch_semaphore_t sem = dispatch_semaphore_create(0);
    [[UNUserNotificationCenter currentNotificationCenter]
        getDeliveredNotificationsWithCompletionHandler:^(NSArray<UNNotification*>* _Nonnull notifications) {
            delivered = notifications;
            dispatch_semaphore_signal(sem);
        }];
    dispatch_semaphore_wait(sem, dispatch_time(DISPATCH_TIME_NOW, (int64_t)(2 * NSEC_PER_SEC)));

    int count = (int)delivered.count;
    if (outCount != NULL) *outCount = count;
    if (count <= 0) return NULL;

    UnboundNotificationData* list = (UnboundNotificationData*)calloc((size_t)count, sizeof(UnboundNotificationData));
    for (int i = 0; i < count; i++) {
        [self fillNotificationData:&list[i] fromRequest:delivered[(NSUInteger)i].request];
    }
    return list;
}

- (void)removeScheduledNotification:(NSString*)identifier {
    if (identifier == nil) return;
    [[UNUserNotificationCenter currentNotificationCenter] removePendingNotificationRequestsWithIdentifiers:@[identifier]];
}

- (void)removeAllScheduledNotifications {
    [[UNUserNotificationCenter currentNotificationCenter] removeAllPendingNotificationRequests];
}

- (void)removeDeliveredNotification:(NSString*)identifier {
    if (identifier == nil) return;
    [[UNUserNotificationCenter currentNotificationCenter] removeDeliveredNotificationsWithIdentifiers:@[identifier]];
}

- (void)removeAllDeliveredNotifications {
    [[UNUserNotificationCenter currentNotificationCenter] removeAllDeliveredNotifications];
}

- (void)setCategories:(const UnboundCategoryData*)categories count:(int)count {
    NSMutableSet<UNNotificationCategory*>* set = [NSMutableSet setWithCapacity:(NSUInteger)(count > 0 ? count : 0)];
    for (int i = 0; i < count; i++) {
        const UnboundCategoryData* cat = &categories[i];
        NSMutableArray<UNNotificationAction*>* actions = [NSMutableArray arrayWithCapacity:(NSUInteger)cat->actionCount];
        for (int a = 0; a < cat->actionCount; a++) {
            const UnboundActionData* act = &cat->actions[a];
            NSString* actId = UnboundNSStringFromCString(act->id);
            NSString* actTitle = UnboundNSStringFromCString(act->title);
            UNNotificationActionOptions actOpts = (UNNotificationActionOptions)act->options;
            UNNotificationAction* unAct = nil;

            if (@available(iOS 15.0, *)) {
                UNNotificationActionIcon* icon = nil;
                if (act->systemImageName != NULL) {
                    icon = [UNNotificationActionIcon iconWithSystemImageName:UnboundNSStringFromCString(act->systemImageName)];
                } else if (act->templateImageName != NULL) {
                    icon = [UNNotificationActionIcon iconWithTemplateImageName:UnboundNSStringFromCString(act->templateImageName)];
                }
                if (act->isTextInput) {
                    unAct = [UNTextInputNotificationAction actionWithIdentifier:actId
                                                                          title:actTitle
                                                                        options:actOpts
                                                                           icon:icon
                                                           textInputButtonTitle:UnboundNSStringFromCString(act->textInputButtonTitle)
                                                           textInputPlaceholder:UnboundNSStringFromCString(act->textInputPlaceholder)];
                } else {
                    unAct = [UNNotificationAction actionWithIdentifier:actId title:actTitle options:actOpts icon:icon];
                }
            } else {
                if (act->isTextInput) {
                    unAct = [UNTextInputNotificationAction actionWithIdentifier:actId
                                                                          title:actTitle
                                                                        options:actOpts
                                                           textInputButtonTitle:UnboundNSStringFromCString(act->textInputButtonTitle)
                                                           textInputPlaceholder:UnboundNSStringFromCString(act->textInputPlaceholder)];
                } else {
                    unAct = [UNNotificationAction actionWithIdentifier:actId title:actTitle options:actOpts];
                }
            }
            if (unAct != nil) {
                [actions addObject:unAct];
            }
        }

        NSMutableArray<NSString*>* intents = [NSMutableArray arrayWithCapacity:(NSUInteger)cat->intentCount];
        for (int j = 0; j < cat->intentCount; j++) {
            [intents addObject:UnboundNSStringFromCString(cat->intentIdentifiers[j])];
        }

        NSString* catId = UnboundNSStringFromCString(cat->id);
        UNNotificationCategoryOptions catOpts = (UNNotificationCategoryOptions)cat->options;
        UNNotificationCategory* unCat = nil;
        if (@available(iOS 12.0, *)) {
            NSString* placeholder = cat->hiddenPreviewsBodyPlaceholder != NULL
                ? UnboundNSStringFromCString(cat->hiddenPreviewsBodyPlaceholder) : @"";
            NSString* summary = cat->summaryFormat != NULL
                ? UnboundNSStringFromCString(cat->summaryFormat) : nil;
            unCat = [UNNotificationCategory categoryWithIdentifier:catId
                                                           actions:actions
                                                 intentIdentifiers:intents
                                     hiddenPreviewsBodyPlaceholder:placeholder
                                             categorySummaryFormat:summary
                                                           options:catOpts];
        } else {
            unCat = [UNNotificationCategory categoryWithIdentifier:catId
                                                           actions:actions
                                                 intentIdentifiers:intents
                                                           options:catOpts];
        }
        if (unCat != nil) {
            [set addObject:unCat];
        }
    }
    [[UNUserNotificationCenter currentNotificationCenter] setNotificationCategories:set];
}

- (void)openNotificationSettings {
    dispatch_async(dispatch_get_main_queue(), ^{
        NSURL* url = [NSURL URLWithString:UIApplicationOpenSettingsURLString];
        if (url != nil && [[UIApplication sharedApplication] canOpenURL:url]) {
            [[UIApplication sharedApplication] openURL:url options:@{} completionHandler:nil];
        }
    });
}

- (UnboundNotificationData*)copyLastRespondedWithActionId:(char**)outActionId userText:(char**)outUserText {
    UNNotificationRequest* req = nil;
    NSString* actionId = nil;
    NSString* userText = nil;
    @synchronized(self) {
        req = _lastRespondedRequest;
        actionId = _lastRespondedActionId;
        userText = _lastRespondedUserText;
    }
    if (outActionId != NULL) *outActionId = UnboundCopyUtf8CString(actionId);
    if (outUserText != NULL) *outUserText = UnboundCopyUtf8CString(userText);
    if (req == nil) return NULL;

    UnboundNotificationData* outData = (UnboundNotificationData*)calloc(1, sizeof(UnboundNotificationData));
    [self fillNotificationData:outData fromRequest:req];
    return outData;
}

- (void)userNotificationCenter:(UNUserNotificationCenter*)center
       willPresentNotification:(UNNotification*)notification
         withCompletionHandler:(void (^)(UNNotificationPresentationOptions options))completionHandler {
    BOOL isRemote = [notification.request.trigger isKindOfClass:[UNPushNotificationTrigger class]];
    NSDictionary* userInfo = notification.request.content.userInfo;
    UNNotificationPresentationOptions opts = UNNotificationPresentationOptionNone;

    if (isRemote && self.hasRemoteForegroundPresentationOptions) {
        opts = UnboundResolvePresentationOptions(self.remoteForegroundPresentationOptions);
    } else if (UnboundParseShowInForeground(userInfo[@"showInForeground"])) {
        NSInteger raw = UnboundParseInteger(userInfo[@"showInForegroundPresentationOptions"], 0);
        opts = UnboundResolvePresentationOptions(raw);
    }

    UnboundNotificationReceivedCallback cb = NULL;
    @synchronized(self) {
        cb = _receivedCallback;
    }
    if (cb != NULL) {
        UnboundNotificationData data;
        [self fillNotificationData:&data fromRequest:notification.request];
        cb(&data, isRemote ? 1 : 0);
        UnboundFreeNotificationDataContents(&data);
    }

    completionHandler(opts);
}

- (void)userNotificationCenter:(UNUserNotificationCenter*)center
didReceiveNotificationResponse:(UNNotificationResponse*)response
         withCompletionHandler:(void (^)(void))completionHandler {
    NSString* actionId = response.actionIdentifier;
    NSString* userText = nil;
    if ([response isKindOfClass:[UNTextInputNotificationResponse class]]) {
        userText = ((UNTextInputNotificationResponse*)response).userText;
    }

    @synchronized(self) {
        _lastRespondedRequest = response.notification.request;
        _lastRespondedActionId = actionId;
        _lastRespondedUserText = userText;
    }

    BOOL isRemote = [response.notification.request.trigger isKindOfClass:[UNPushNotificationTrigger class]];
    UnboundNotificationReceivedCallback cb = NULL;
    @synchronized(self) {
        cb = _receivedCallback;
    }
    if (cb != NULL) {
        UnboundNotificationData data;
        [self fillNotificationData:&data fromRequest:response.notification.request];
        cb(&data, isRemote ? 1 : 0);
        UnboundFreeNotificationDataContents(&data);
    }

    completionHandler();
}

@end
