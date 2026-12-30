// HaedamAds.mm만 떼어 시뮬레이터에서 돌려 보는 작은 앱. 유니티 대신 받은 말을 화면과 기록에 적고, 광고가 준비되면 바로 연다
#import <UIKit/UIKit.h>
extern "C" { int HaedamAdInit(const char*); void HaedamAdShow(void); }
static UILabel* text; static UIViewController* root;
extern "C" UIViewController* UnityGetGLViewController(void) { return root; }
extern "C" void UnitySendMessage(const char* o, const char* m, const char* v) {
    NSLog(@"HAEDAM %s %s %s", o, m, v); text.text = [text.text stringByAppendingFormat:@"\n%s", v]; static BOOL once;
    if (!strcmp(v, "ready") && !once) { once = YES; dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 3 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{ HaedamAdShow(); }); }
}
@interface App : UIResponder <UIApplicationDelegate>
@property(nonatomic, strong) UIWindow* window;
@end
@implementation App
- (BOOL)application:(UIApplication*)a didFinishLaunchingWithOptions:(NSDictionary*)o {
    self.window = [[UIWindow alloc] initWithFrame:UIScreen.mainScreen.bounds]; root = [UIViewController new]; root.view.backgroundColor = UIColor.systemTealColor;
    text = [[UILabel alloc] initWithFrame:CGRectMake(20, 80, 340, 400)]; text.numberOfLines = 0; text.text = @"start"; text.accessibilityIdentifier = @"say"; [root.view addSubview:text]; self.window.rootViewController = root; [self.window makeKeyAndVisible];
    NSLog(@"HAEDAM init %d", HaedamAdInit("HaedamAds")); return YES;
}
@end
int main(int c, char** v) { @autoreleasepool { return UIApplicationMain(c, v, nil, NSStringFromClass(App.class)); } }
