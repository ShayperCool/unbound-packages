// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import "TrackingAuthorizationManager.h"

void InterfaceTrackingAuthorizationRequest(void) {
    [UnboundTrackingAuthorizationManager requestTrackingAuthorization];
}

int InterfaceGetTrackingAuthorizationStatus(void) {
    return [UnboundTrackingAuthorizationManager trackingAuthorizationStatus];
}
