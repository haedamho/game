// 진동. 번호는 Buzz.cs의 Feel과 같다. 아이폰 설정에서 진동을 꺼 두었으면 울리지 않는다.
#import <UIKit/UIKit.h>

static void Tap(UIImpactFeedbackStyle style, double after) {
    UIImpactFeedbackGenerator* g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    [g prepare];
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(after * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [g impactOccurred]; });
}

static void Tell(UINotificationFeedbackType type) {
    UINotificationFeedbackGenerator* g = [[UINotificationFeedbackGenerator alloc] init];
    [g notificationOccurred:type];
}

extern "C" void HaedamBuzz(int kind) {
    const UIImpactFeedbackStyle heavy = UIImpactFeedbackStyleHeavy;
    switch (kind) {
        case 0: Tap(heavy, 0); Tap(heavy, 0.12); Tap(heavy, 0.24); break;      // 입질
        case 1: Tap(UIImpactFeedbackStyleMedium, 0); break;                    // 걸림
        case 2: Tell(UINotificationFeedbackTypeSuccess); break;                // 잡음
        case 3: Tell(UINotificationFeedbackTypeSuccess); Tap(heavy, 0.35); Tap(heavy, 0.50); break; // 귀한 물고기
        case 4: Tap(heavy, 0); Tap(heavy, 0.10); Tap(heavy, 0.20); Tap(heavy, 0.40); break;         // 대성공
        case 5: Tell(UINotificationFeedbackTypeSuccess); break;                // 성공
        case 6: Tell(UINotificationFeedbackTypeWarning); break;                // 실패
        case 7: Tell(UINotificationFeedbackTypeError); break;                  // 단계 하락
    }
}
