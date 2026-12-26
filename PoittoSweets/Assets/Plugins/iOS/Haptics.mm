#import <UIKit/UIKit.h>

// 手に伝わる振動。Haptics.cs から呼ぶ。kind: 0 軽い / 1 ふつう / 2 重い / 3 成功 / 4 おしまい
extern "C" void PoittoHaptic(int kind, float strength)
{
    static UIImpactFeedbackGenerator* impacts[3];
    static UINotificationFeedbackGenerator* notice;
    if (notice == nil)
    {
        notice = [[UINotificationFeedbackGenerator alloc] init];
        UIImpactFeedbackStyle styles[3] = { UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy };
        for (int i = 0; i < 3; i++) impacts[i] = [[UIImpactFeedbackGenerator alloc] initWithStyle: styles[i]];
    }
    if (kind < 3)
    {
        [impacts[kind] impactOccurredWithIntensity: strength];
        [impacts[kind] prepare]; // 次を遅れなく鳴らす
    }
    else [notice notificationOccurred: kind == 3 ? UINotificationFeedbackTypeSuccess : UINotificationFeedbackTypeWarning];
}
