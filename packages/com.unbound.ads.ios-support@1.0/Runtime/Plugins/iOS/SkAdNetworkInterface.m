// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import "SkAdNetworkManager.h"

void InterfaceSkAdNetworkRegisterAppForNetworkAttribution(void) {
    [UnboundSkAdNetworkManager registerAppForAdNetworkAttribution];
}

void InterfaceSkAdNetworkUpdateConversionValue(int conversionValue) {
    [UnboundSkAdNetworkManager updateConversionValue:(NSInteger)conversionValue];
}
