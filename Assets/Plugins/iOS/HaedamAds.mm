// 아이폰의 보상 광고. 광고 한 개를 미리 받아 두고, 보여 준 결과를 게임(Ads.cs)으로 보낸다. 안드로이드의 RewardAd.java와 같은 일을 한다.
// 구글 광고 도구와 광고 ID는 서명할 때 GitHub의 맥에서 넣는다. 도구가 없는 빌드에서는 광고 단추가 보이지 않는다.
// 추적 허용은 묻지 않는다. 대신 늘 맞춤형이 아닌 광고만 받는다.
#import <UIKit/UIKit.h>

#if __has_include(<GoogleMobileAds/GoogleMobileAds.h>)
#import <GoogleMobileAds/GoogleMobileAds.h>

extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);
extern "C" UIViewController* UnityGetGLViewController(void);

@interface HaedamAds : NSObject <GADFullScreenContentDelegate>
@property(nonatomic, copy) NSString* target;
@property(nonatomic, copy) NSString* unit;
@property(nonatomic, strong) GADRewardedAd* ad;
@property(nonatomic, strong) GADRewardedAd* now;
@property(nonatomic, strong) NSDate* got;
@property(nonatomic) BOOL loading, want, earned;
@end

@implementation HaedamAds
+ (HaedamAds*)me { static HaedamAds* a; static dispatch_once_t once; dispatch_once(&once, ^{ a = [HaedamAds new]; }); return a; }

- (void)send:(const char*)value { UnitySendMessage(self.target.UTF8String, "OnAd", value); }

- (void)start {
    GADMobileAds* g = GADMobileAds.sharedInstance;
    // 전체 이용가 게임에 맞는 광고만
    g.requestConfiguration.maxAdContentRating = GADMaxAdContentRatingParentalGuidance;
    // 광고가 소리 설정을 바꿔서, 돌아온 뒤 게임 소리가 끊기는 일을 막는다
    g.audioVideoManager.audioSessionIsApplicationManaged = YES;
    [g startWithCompletionHandler:^(GADInitializationStatus* status) { dispatch_async(dispatch_get_main_queue(), ^{ [self load]; }); }];
}

- (void)load {
    // 받은 지 한 시간이 지난 광고는 쓸 수 없다
    if (self.ad && -self.got.timeIntervalSinceNow > 55 * 60) self.ad = nil;
    if (self.loading || self.ad) return;
    self.loading = YES;
    GADRequest* r = [GADRequest request];
    GADExtras* e = [GADExtras new]; e.additionalParameters = @{@"npa" : @"1"}; [r registerAdNetworkExtras:e];
    [GADRewardedAd loadWithAdUnitID:self.unit request:r completionHandler:^(GADRewardedAd* ad, NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.loading = NO;
            if (!ad || error) { self.ad = nil; NSLog(@"해담호 광고: 못 받음 %@", error.localizedDescription); if (self.want) { self.want = NO; [self send:"none"]; } return; }
            self.ad = ad; self.got = [NSDate date]; [self send:"ready"]; if (self.want) [self open];
        });
    }];
}

- (void)show { self.want = YES; [self load]; if (self.ad) [self open]; }

- (void)open {
    self.want = NO; self.earned = NO; self.now = self.ad; self.ad = nil; self.now.fullScreenContentDelegate = self;
    [self send:"shown"];
    [self.now presentFromRootViewController:UnityGetGLViewController() userDidEarnRewardHandler:^{ self.earned = YES; }];
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad { self.now = nil; [self send:self.earned ? "done" : "skip"]; [self load]; }
- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError*)error { NSLog(@"해담호 광고: 못 보여 줌 %@", error.localizedDescription); self.now = nil; [self send:"none"]; [self load]; }
@end

extern "C" {
// 광고를 쓸 수 있으면 1. ID가 안 적힌 빌드에서 광고 도구를 켜면 앱이 꺼지므로 먼저 확인한다
int HaedamAdInit(const char* target) {
    NSBundle* b = NSBundle.mainBundle; NSString* app = [b objectForInfoDictionaryKey:@"GADApplicationIdentifier"]; NSString* unit = [b objectForInfoDictionaryKey:@"HaedamRewardAd"];
    if (app.length == 0 || unit.length == 0) return 0;
    HaedamAds* a = HaedamAds.me; a.target = [NSString stringWithUTF8String:target]; a.unit = unit;
    dispatch_async(dispatch_get_main_queue(), ^{ [a start]; }); return 1;
}
void HaedamAdShow(void) { dispatch_async(dispatch_get_main_queue(), ^{ [HaedamAds.me show]; }); }
void HaedamAdCancel(void) { dispatch_async(dispatch_get_main_queue(), ^{ HaedamAds.me.want = NO; }); }
}
#else
extern "C" {
int HaedamAdInit(const char* target) { return 0; }
void HaedamAdShow(void) {}
void HaedamAdCancel(void) {}
}
#endif
