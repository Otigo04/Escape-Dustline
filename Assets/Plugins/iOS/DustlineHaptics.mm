#import <UIKit/UIKit.h>

// A single light or medium tap of the Taptic Engine (Scripts/Core/Haptics.cs).
extern "C" void DustlineHapticTap(int strong)
{
    UIImpactFeedbackStyle style = strong ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    [generator impactOccurred];
}
