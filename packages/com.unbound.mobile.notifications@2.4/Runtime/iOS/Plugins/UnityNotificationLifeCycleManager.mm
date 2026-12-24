// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <objc/runtime.h>
#import "UnityNotificationManager.h"

@interface UnboundNotificationLifeCycleObserver : NSObject
@end

@implementation UnboundNotificationLifeCycleObserver

+ (void)load {
    [[NSNotificationCenter defaultCenter]
        addObserver:self
           selector:@selector(onApplicationDidFinishLaunching:)
               name:UIApplicationDidFinishLaunchingNotification
             object:nil];
}

+ (void)onApplicationDidFinishLaunching:(NSNotification*)note {
    (void)note;
    UnboundNotificationManager* mgr = [UnboundNotificationManager sharedInstance];

    NSDictionary* info = [[NSBundle mainBundle] infoDictionary];
    NSNumber* remoteFg = info[@"UnboundNotificationRemoteFgPresentationOptions"];
    if ([remoteFg isKindOfClass:[NSNumber class]]) {
        mgr.hasRemoteForegroundPresentationOptions = YES;
        mgr.remoteForegroundPresentationOptions = [remoteFg integerValue];
    }

    [self hookAppDelegateForRemoteNotifications];

    NSNumber* reqOnLaunch = info[@"UnboundNotificationRequestAuthOnLaunch"];
    BOOL shouldRequest = reqOnLaunch != nil ? [reqOnLaunch boolValue] : NO;
    if (shouldRequest) {
        NSNumber* authOpts = info[@"UnboundNotificationDefaultAuthOptions"];
        NSInteger opts = authOpts != nil ? [authOpts integerValue] : 7;
        NSNumber* reqRemote = info[@"UnboundNotificationRequestRemoteOnLaunch"];
        BOOL registerRemote = reqRemote != nil ? [reqRemote boolValue] : NO;
        [mgr requestAuthorizationWithRequestId:-1 options:opts registerForRemote:registerRemote];
    }
}

+ (void)hookAppDelegateForRemoteNotifications {
    static BOOL hooked = NO;
    if (hooked) {
        return;
    }
    UIApplication* app = [UIApplication sharedApplication];
    id<UIApplicationDelegate> delegate = app.delegate;
    if (delegate == nil) {
        return;
    }
    hooked = YES;
    Class cls = [delegate class];
    BOOL addedAny = NO;

    // 1. didRegisterForRemoteNotificationsWithDeviceToken:
    SEL didRegSel = @selector(application:didRegisterForRemoteNotificationsWithDeviceToken:);
    Method origReg = class_getInstanceMethod(cls, didRegSel);
    if (origReg != NULL) {
        IMP origImp = method_getImplementation(origReg);
        IMP newImp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSData* token) {
            [[UnboundNotificationManager sharedInstance] handleDidRegisterForRemoteNotificationsWithDeviceToken:token];
            ((void (*)(id, SEL, UIApplication*, NSData*))origImp)(_self, didRegSel, a, token);
        });
        method_setImplementation(origReg, newImp);
    } else {
        IMP imp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSData* token) {
            (void)_self; (void)a;
            [[UnboundNotificationManager sharedInstance] handleDidRegisterForRemoteNotificationsWithDeviceToken:token];
        });
        if (class_addMethod(cls, didRegSel, imp, "v@:@@")) {
            addedAny = YES;
        }
    }

    // 2. didFailToRegisterForRemoteNotificationsWithError:
    SEL didFailSel = @selector(application:didFailToRegisterForRemoteNotificationsWithError:);
    Method origFail = class_getInstanceMethod(cls, didFailSel);
    if (origFail != NULL) {
        IMP origImp = method_getImplementation(origFail);
        IMP newImp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSError* err) {
            [[UnboundNotificationManager sharedInstance] handleDidFailToRegisterForRemoteNotificationsWithError:err];
            ((void (*)(id, SEL, UIApplication*, NSError*))origImp)(_self, didFailSel, a, err);
        });
        method_setImplementation(origFail, newImp);
    } else {
        IMP imp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSError* err) {
            (void)_self; (void)a;
            [[UnboundNotificationManager sharedInstance] handleDidFailToRegisterForRemoteNotificationsWithError:err];
        });
        if (class_addMethod(cls, didFailSel, imp, "v@:@@")) {
            addedAny = YES;
        }
    }

    // 3. didReceiveRemoteNotification:fetchCompletionHandler:
    SEL didRecvSel = @selector(application:didReceiveRemoteNotification:fetchCompletionHandler:);
    Method origRecv = class_getInstanceMethod(cls, didRecvSel);
    if (origRecv != NULL) {
        IMP origImp = method_getImplementation(origRecv);
        IMP newImp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSDictionary* userInfo, void (^handler)(UIBackgroundFetchResult)) {
            [[UnboundNotificationManager sharedInstance] handleDidReceiveRemoteNotification:userInfo];
            ((void (*)(id, SEL, UIApplication*, NSDictionary*, void (^)(UIBackgroundFetchResult)))origImp)(_self, didRecvSel, a, userInfo, handler);
        });
        method_setImplementation(origRecv, newImp);
    } else {
        IMP imp = imp_implementationWithBlock(^(id _self, UIApplication* a, NSDictionary* userInfo, void (^handler)(UIBackgroundFetchResult)) {
            (void)_self; (void)a;
            [[UnboundNotificationManager sharedInstance] handleDidReceiveRemoteNotification:userInfo];
            if (handler != nil) {
                handler(UIBackgroundFetchResultNewData);
            }
        });
        if (class_addMethod(cls, didRecvSel, imp, "v@:@@@")) {
            addedAny = YES;
        }
    }

    // Refresh UIKit's cached delegate selector flags if any method was dynamically added after setDelegate:.
    if (addedAny) {
        id<UIApplicationDelegate> strongDelegate = delegate;
        app.delegate = nil;
        app.delegate = strongDelegate;
    }
}

@end

extern "C" {

void _UnboundNotificationInitializeLifecycle(void) {
    [UnboundNotificationManager sharedInstance];
}

}
