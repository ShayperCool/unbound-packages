// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#import "UnityNotificationData.h"
#import <stdlib.h>
#import <string.h>

NSString* UnboundNSStringFromCString(const char* str) {
    if (str == NULL) {
        return @"";
    }
    NSString* result = [NSString stringWithUTF8String:str];
    return result != nil ? result : @"";
}

char* UnboundCopyUtf8CString(NSString* str) {
    if (str == nil) {
        return NULL;
    }
    const char* utf8 = [str UTF8String];
    if (utf8 == NULL) {
        return NULL;
    }
    size_t len = strlen(utf8) + 1;
    char* copy = (char*)malloc(len);
    if (copy != NULL) {
        memcpy(copy, utf8, len);
    }
    return copy;
}

void UnboundFreeNotificationDataContents(UnboundNotificationData* data) {
    if (data == NULL) {
        return;
    }
    free((void*)data->identifier);
    free((void*)data->title);
    free((void*)data->body);
    free((void*)data->subtitle);
    free((void*)data->categoryIdentifier);
    free((void*)data->threadIdentifier);
    free((void*)data->data);
    free((void*)data->soundName);

    if (data->userInfoKeys != NULL) {
        for (int i = 0; i < data->userInfoCount; i++) {
            free((void*)data->userInfoKeys[i]);
        }
        free((void*)data->userInfoKeys);
    }
    if (data->userInfoValues != NULL) {
        for (int i = 0; i < data->userInfoCount; i++) {
            free((void*)data->userInfoValues[i]);
        }
        free((void*)data->userInfoValues);
    }
    if (data->attachmentIds != NULL) {
        for (int i = 0; i < data->attachmentCount; i++) {
            free((void*)data->attachmentIds[i]);
        }
        free((void*)data->attachmentIds);
    }
    if (data->attachmentUrls != NULL) {
        for (int i = 0; i < data->attachmentCount; i++) {
            free((void*)data->attachmentUrls[i]);
        }
        free((void*)data->attachmentUrls);
    }
    memset(data, 0, sizeof(*data));
}
