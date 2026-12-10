#import <UIKit/UIKit.h>

extern "C" void EchoImpact(int intensity) {
    dispatch_async(dispatch_get_main_queue(), ^{
        static UIImpactFeedbackGenerator *generators[3];
        const NSInteger i = MIN(2, MAX(0, intensity));
        if (!generators[i]) {
            generators[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)i];
        }
        [generators[i] impactOccurred];
        [generators[i] prepare];
    });
}

#import <Security/Security.h>
#import <GameKit/GameKit.h>
#include "UnityInterface.h"

extern "C" const char *EchoAccess(const char *key,const char *value,int write) {
    NSMutableDictionary *query=[@{(__bridge id)kSecClass:(__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService:@"com.complexsource.echoheist.crew",
        (__bridge id)kSecAttrAccount:[NSString stringWithUTF8String:key]} mutableCopy];
    if(write){
        SecItemDelete((__bridge CFDictionaryRef)query);
        if(value[0]){
            query[(__bridge id)kSecValueData]=[NSData dataWithBytes:value length:strlen(value)];
            query[(__bridge id)kSecAttrAccessible]=(__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
            SecItemAdd((__bridge CFDictionaryRef)query,NULL);
        }
        return strdup("");
    }
    query[(__bridge id)kSecReturnData]=@YES;
    CFTypeRef result=NULL;
    if(SecItemCopyMatching((__bridge CFDictionaryRef)query,&result)!=errSecSuccess)return strdup("");
    NSString *token=[[NSString alloc] initWithData:CFBridgingRelease(result) encoding:NSUTF8StringEncoding];
    return strdup(token.UTF8String?:"");
}

extern "C" void EchoShare(const char *value){
    NSString *text=[NSString stringWithUTF8String:value];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *host=UnityGetGLViewController();
        UIActivityViewController *sheet=[[UIActivityViewController alloc] initWithActivityItems:@[text] applicationActivities:nil];
        sheet.popoverPresentationController.sourceView=host.view;
        sheet.popoverPresentationController.sourceRect=CGRectMake(CGRectGetMidX(host.view.bounds),CGRectGetMidY(host.view.bounds),1,1);
        [host presentViewController:sheet animated:YES completion:nil];
    });
}

extern "C" void EchoGameCenter(const char *value){
    NSArray *ids=[[NSString stringWithUTF8String:value] componentsSeparatedByString:@","];
    dispatch_async(dispatch_get_main_queue(), ^{
        void (^send)(void)=^{
            NSMutableArray *items=[NSMutableArray array];
            for(NSString *name in ids){
                GKAchievement *a=[[GKAchievement alloc] initWithIdentifier:name];
                a.percentComplete=100;[items addObject:a];
            }
            [GKAchievement reportAchievements:items withCompletionHandler:nil];
        };
        if(GKLocalPlayer.localPlayer.isAuthenticated){send();return;}
        GKLocalPlayer.localPlayer.authenticateHandler=^(UIViewController *controller,NSError *error){
            if(controller)[UnityGetGLViewController() presentViewController:controller animated:YES completion:nil];
            else if(GKLocalPlayer.localPlayer.isAuthenticated)send();
        };
    });
}
