// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import "TrackingAuthorizationManager.h"
#import <dlfcn.h>
#import <objc/message.h>
#import <objc/runtime.h>

static NSString *const kUnboundTrackingUsageDescriptionKey = @"NSUserTrackingUsageDescription";
static NSString *const kUnboundAppTrackingFrameworkRelPath =
    @"/System/Library/Frameworks/AppTrackingTransparency.framework";

@implementation UnboundTrackingAuthorizationManager

+ (Class)resolveTrackingManagerClass {
    Class managerClass = NSClassFromString(@"ATTrackingManager");
    if (managerClass != Nil) {
        return managerClass;
    }

    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        NSString *binaryPath = [kUnboundAppTrackingFrameworkRelPath stringByAppendingPathComponent:@"AppTrackingTransparency"];
        if (dlopen([binaryPath UTF8String], RTLD_LAZY) != NULL) {
            return;
        }

        NSString *simRoot = NSProcessInfo.processInfo.environment[@"SIMULATOR_RUNTIME_ROOT"];
        if (simRoot.length > 0) {
            NSString *simBinary = [simRoot stringByAppendingPathComponent:binaryPath];
            if (dlopen([simBinary UTF8String], RTLD_LAZY) != NULL) {
                return;
            }
            NSBundle *simBundle = [NSBundle bundleWithPath:[simRoot stringByAppendingPathComponent:kUnboundAppTrackingFrameworkRelPath]];
            if ([simBundle load]) {
                return;
            }
        }

        NSBundle *frameworkBundle = [NSBundle bundleWithPath:kUnboundAppTrackingFrameworkRelPath];
        [frameworkBundle load];
    });

    return NSClassFromString(@"ATTrackingManager");
}

+ (BOOL)hasTrackingUsageDescription {
    NSBundle *mainBundle = [NSBundle mainBundle];
    if (mainBundle == nil) {
        return NO;
    }
    return [mainBundle objectForInfoDictionaryKey:kUnboundTrackingUsageDescriptionKey] != nil;
}

+ (void)requestTrackingAuthorization {
    if (![self hasTrackingUsageDescription]) {
        return;
    }

    Class managerClass = [self resolveTrackingManagerClass];
    SEL selector = NSSelectorFromString(@"requestTrackingAuthorizationWithCompletionHandler:");
    if (managerClass == Nil || ![managerClass respondsToSelector:selector]) {
        return;
    }

    typedef void (*RequestTrackingFn)(Class, SEL, void (^)(NSUInteger));
    RequestTrackingFn fn = (RequestTrackingFn)objc_msgSend;
    fn(managerClass, selector, ^(NSUInteger status) {
        (void)status;
    });
}

+ (int)trackingAuthorizationStatus {
    if (![self hasTrackingUsageDescription]) {
        return 0;
    }

    Class managerClass = [self resolveTrackingManagerClass];
    SEL selector = NSSelectorFromString(@"trackingAuthorizationStatus");
    if (managerClass == Nil || ![managerClass respondsToSelector:selector]) {
        return 0;
    }

    typedef NSUInteger (*GetStatusFn)(Class, SEL);
    GetStatusFn fn = (GetStatusFn)objc_msgSend;
    return (int)fn(managerClass, selector);
}

@end
