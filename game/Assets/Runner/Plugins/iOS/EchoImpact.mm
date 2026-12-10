#import <UIKit/UIKit.h>

// UIKit owns the actuator and respects system haptic preferences. All state lives on the main queue.
static UIImpactFeedbackGenerator *drivers[5];
static UISelectionFeedbackGenerator *selection;
static NSUInteger generation;
static void strike(NSInteger style, CGFloat power) {
    if (@available(iOS 13.0, *)) {
        if (!drivers[style]) drivers[style]=[[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
        [drivers[style] impactOccurredWithIntensity:MIN(1.0,power)];
        [drivers[style] prepare];
    } else {
        style=MIN(style,2);
        if (!drivers[style]) drivers[style]=[[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
        [drivers[style] impactOccurred];
        [drivers[style] prepare];
    }
}
extern "C" void EchoImpact(int kind,int strength) {
    dispatch_async(dispatch_get_main_queue(), ^{
        NSUInteger token=++generation;
        if(kind<1 || kind>10 || strength==0 || UIApplication.sharedApplication.applicationState!=UIApplicationStateActive)return;
        if(kind==1 && strength==2){
            if(!selection)selection=[UISelectionFeedbackGenerator new];
            [selection selectionChanged];[selection prepare];return;
        }
        const CGFloat weight[]={0,.32,.61,.8,.91,.65,.43,1,1,.78,.57};
        const NSInteger styles[]={0,0,0,3,4,1,4,2,2,1,0};
        const int gap[]={0,0,0,0,0,63,0,0,92,116,76};
        CGFloat scale=strength==1?.46:strength==2?.78:1;
        strike(styles[kind],weight[kind]*scale);
        if(!gap[kind])return;
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW,(int64_t)gap[kind]*NSEC_PER_MSEC),dispatch_get_main_queue(), ^{
            if(token!=generation || UIApplication.sharedApplication.applicationState!=UIApplicationStateActive)return;
            strike(kind==9?2:kind==5?3:0,scale*(kind==9?.97:kind==10?.74:.46));
        });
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
