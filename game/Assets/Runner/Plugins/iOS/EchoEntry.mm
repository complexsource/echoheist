#import <UIKit/UIKit.h>
#include "UnityInterface.h"
#include <string.h>

// Unity polls only while an entry dialog is open. UIKit delivers its answer on the main thread.
static NSString *entryAnswer;
static void finishEntry(NSString *value) {
    @synchronized (UIAlertController.class) { entryAnswer = [value copy]; }
}

extern "C" const char *EchoReadEntry() {
    @synchronized (UIAlertController.class) {
        if (!entryAnswer) return nullptr;
        const char *result = strdup(entryAnswer.UTF8String ?: "");
        entryAnswer = nil;
        return result;
    }
}

extern "C" void EchoAsk(const char *action, const char *label, const char *initial) {
    NSString *kind = [NSString stringWithUTF8String:action];
    NSString *title = [NSString stringWithUTF8String:label];
    NSString *value = [NSString stringWithUTF8String:initial];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *host = UnityGetGLViewController();
        if (!host.view.window || host.presentedViewController) { finishEntry(@""); return; }
        BOOL birth = [kind isEqualToString:@"dob"];
        BOOL age = [kind isEqualToString:@"age"];
        BOOL email = [kind isEqualToString:@"email"] || [kind isEqualToString:@"profileEmail"];
        BOOL name = [kind isEqualToString:@"fullName"] || [kind isEqualToString:@"name"];
        BOOL handle = [kind isEqualToString:@"username"] || [kind isEqualToString:@"friend"];
        UIAlertController *alert = [UIAlertController alertControllerWithTitle:title
            message:birth ? @"Enter your birth date as YYYY-MM-DD." : nil preferredStyle:UIAlertControllerStyleAlert];
        alert.overrideUserInterfaceStyle = UIUserInterfaceStyleDark;
        alert.view.tintColor = [UIColor colorWithRed:0.31 green:0.91 blue:0.81 alpha:1.0];
        [alert addTextFieldWithConfigurationHandler:^(UITextField *field) {
            field.accessibilityIdentifier = @"echo.profile.entry";
            field.accessibilityLabel = title;
            field.text = value;
            field.placeholder = birth ? @"YYYY-MM-DD" : title;
            field.returnKeyType = UIReturnKeyDone;
            field.autocorrectionType = UITextAutocorrectionTypeNo;
            field.autocapitalizationType = name ? UITextAutocapitalizationTypeWords : UITextAutocapitalizationTypeNone;
            field.secureTextEntry = !(birth || age || email || name || handle);
            if (age) field.keyboardType = UIKeyboardTypeNumberPad;
            else if (birth) field.keyboardType = UIKeyboardTypeNumbersAndPunctuation;
            else if (email) { field.keyboardType = UIKeyboardTypeEmailAddress; field.textContentType = UITextContentTypeEmailAddress; }
            else if (name) field.textContentType = UITextContentTypeName;
            else if (field.secureTextEntry) field.textContentType = UITextContentTypeOneTimeCode;
        }];
        [alert addAction:[UIAlertAction actionWithTitle:@"Cancel" style:UIAlertActionStyleCancel
            handler:^(UIAlertAction *action) { finishEntry(@""); }]];
        __weak UITextField *field = alert.textFields.firstObject;
        UIAlertAction *done = [UIAlertAction actionWithTitle:@"Done" style:UIAlertActionStyleDefault
            handler:^(UIAlertAction *action) { finishEntry(field.text ?: @""); }];
        [alert addAction:done];
        alert.preferredAction = done;
        [host presentViewController:alert animated:YES completion:nil];
    });
}
