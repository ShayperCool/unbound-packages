// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface UnboundSkAdNetworkManager : NSObject

+ (void)registerAppForAdNetworkAttribution;
+ (void)updateConversionValue:(NSInteger)conversionValue;

@end

NS_ASSUME_NONNULL_END
