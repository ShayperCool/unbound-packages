// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface UnboundTrackingAuthorizationManager : NSObject

+ (void)requestTrackingAuthorization;
+ (int)trackingAuthorizationStatus;

@end

NS_ASSUME_NONNULL_END
