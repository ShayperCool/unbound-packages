// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <Foundation/Foundation.h>
#import <UserNotifications/UserNotifications.h>
#import "UnityNotificationData.h"

@interface UnboundNotificationManager : NSObject <UNUserNotificationCenterDelegate>

@property (nonatomic, assign) BOOL hasRemoteForegroundPresentationOptions;
@property (nonatomic, assign) NSInteger remoteForegroundPresentationOptions;

+ (instancetype)sharedInstance;

- (void)setAuthCallback:(UnboundAuthCompletionCallback)authCallback
       receivedCallback:(UnboundNotificationReceivedCallback)receivedCallback;
- (void)requestAuthorizationWithRequestId:(int)requestId
                                  options:(NSInteger)options
                        registerForRemote:(BOOL)registerRemote;
- (void)handleDidRegisterForRemoteNotificationsWithDeviceToken:(NSData*)deviceToken;
- (void)handleDidFailToRegisterForRemoteNotificationsWithError:(NSError*)error;
- (void)handleDidReceiveRemoteNotification:(NSDictionary*)userInfo;
- (BOOL)isRegisteredForRemoteNotifications;
- (void)unregisterForRemoteNotifications;
- (int)applicationBadge;
- (void)setApplicationBadge:(int)badge;
- (UnboundNotificationSettings)notificationSettings;
- (void)scheduleNotification:(const UnboundNotificationData*)data;
- (UnboundNotificationData*)copyScheduledNotificationsWithCount:(int*)outCount;
- (UnboundNotificationData*)copyDeliveredNotificationsWithCount:(int*)outCount;
- (void)removeScheduledNotification:(NSString*)identifier;
- (void)removeAllScheduledNotifications;
- (void)removeDeliveredNotification:(NSString*)identifier;
- (void)removeAllDeliveredNotifications;
- (void)setCategories:(const UnboundCategoryData*)categories count:(int)count;
- (void)openNotificationSettings;
- (UnboundNotificationData*)copyLastRespondedWithActionId:(char**)outActionId userText:(char**)outUserText;

@end
