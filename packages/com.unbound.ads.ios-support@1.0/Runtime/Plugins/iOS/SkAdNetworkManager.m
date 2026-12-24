// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import "SkAdNetworkManager.h"
#import <dlfcn.h>
#import <objc/message.h>
#import <objc/runtime.h>

static NSString *const kUnboundStoreKitFrameworkRelPath =
    @"/System/Library/Frameworks/StoreKit.framework";

@implementation UnboundSkAdNetworkManager

+ (Class)resolveSkAdNetworkClass {
    Class skClass = NSClassFromString(@"SKAdNetwork");
    if (skClass != Nil) {
        return skClass;
    }

    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        NSString *binaryPath = [kUnboundStoreKitFrameworkRelPath stringByAppendingPathComponent:@"StoreKit"];
        if (dlopen([binaryPath UTF8String], RTLD_LAZY) != NULL) {
            return;
        }

        NSString *simRoot = NSProcessInfo.processInfo.environment[@"SIMULATOR_RUNTIME_ROOT"];
        if (simRoot.length > 0) {
            NSString *simBinary = [simRoot stringByAppendingPathComponent:binaryPath];
            if (dlopen([simBinary UTF8String], RTLD_LAZY) != NULL) {
                return;
            }
            NSBundle *simBundle = [NSBundle bundleWithPath:[simRoot stringByAppendingPathComponent:kUnboundStoreKitFrameworkRelPath]];
            if ([simBundle load]) {
                return;
            }
        }

        NSBundle *frameworkBundle = [NSBundle bundleWithPath:kUnboundStoreKitFrameworkRelPath];
        [frameworkBundle load];
    });

    return NSClassFromString(@"SKAdNetwork");
}

+ (void)registerAppForAdNetworkAttribution {
    Class skClass = [self resolveSkAdNetworkClass];
    SEL selector = NSSelectorFromString(@"registerAppForAdNetworkAttribution");
    if (skClass == Nil || ![skClass respondsToSelector:selector]) {
        return;
    }

    typedef void (*RegisterFn)(Class, SEL);
    RegisterFn fn = (RegisterFn)objc_msgSend;
    fn(skClass, selector);
}

+ (void)updateConversionValue:(NSInteger)conversionValue {
    Class skClass = [self resolveSkAdNetworkClass];
    SEL selector = NSSelectorFromString(@"updateConversionValue:");
    if (skClass == Nil || ![skClass respondsToSelector:selector]) {
        return;
    }

    typedef void (*UpdateValueFn)(Class, SEL, NSInteger);
    UpdateValueFn fn = (UpdateValueFn)objc_msgSend;
    fn(skClass, selector, conversionValue);
}

@end
