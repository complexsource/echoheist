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
