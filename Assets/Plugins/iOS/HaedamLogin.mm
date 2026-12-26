// 애플 로그인 창과, 구글 로그인을 여는 사파리 창. 결과는 게임(Login.cs)으로 보낸다.
#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>

extern "C" UIWindow* UnityGetMainWindow(void);
extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);

static void Send(NSString* obj, const char* method, NSString* value) { UnitySendMessage(obj.UTF8String, method, value ? value.UTF8String : ""); }

@interface HaedamLogin : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding, ASWebAuthenticationPresentationContextProviding>
@property(nonatomic, copy) NSString* target;
@property(nonatomic, strong) ASAuthorizationController* apple;
@property(nonatomic, strong) ASWebAuthenticationSession* web;
@end

@implementation HaedamLogin
+ (HaedamLogin*)shared { static HaedamLogin* me; static dispatch_once_t once; dispatch_once(&once, ^{ me = [HaedamLogin new]; }); return me; }

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController*)c { return UnityGetMainWindow(); }
- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession*)s { return UnityGetMainWindow(); }

// 이름과 이메일은 요청하지 않는다
- (void)openApple {
    ASAuthorizationAppleIDRequest* r = [[ASAuthorizationAppleIDProvider new] createRequest];
    r.requestedScopes = @[];
    self.apple = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[ r ]];
    self.apple.delegate = self;
    self.apple.presentationContextProvider = self;
    [self.apple performRequests];
}
- (void)authorizationController:(ASAuthorizationController*)c didCompleteWithAuthorization:(ASAuthorization*)a {
    self.apple = nil;
    if (![a.credential isKindOfClass:ASAuthorizationAppleIDCredential.class]) { Send(self.target, "OnFail", @"type"); return; }
    ASAuthorizationAppleIDCredential* id = (ASAuthorizationAppleIDCredential*)a.credential;
    NSString* token = id.identityToken ? [[NSString alloc] initWithData:id.identityToken encoding:NSUTF8StringEncoding] : @"";
    NSString* code = id.authorizationCode ? [[NSString alloc] initWithData:id.authorizationCode encoding:NSUTF8StringEncoding] : @"";
    if (token.length == 0) Send(self.target, "OnFail", @"token"); else Send(self.target, "OnToken", [NSString stringWithFormat:@"%@\n%@", token, code]);
}
- (void)authorizationController:(ASAuthorizationController*)c didCompleteWithError:(NSError*)e {
    self.apple = nil;
    Send(self.target, "OnFail", e.code == ASAuthorizationErrorCanceled ? @"cancel" : [NSString stringWithFormat:@"apple %ld", (long)e.code]);
}

- (void)openWeb:(NSString*)url scheme:(NSString*)scheme {
    __weak HaedamLogin* me = self;
    self.web = [[ASWebAuthenticationSession alloc] initWithURL:[NSURL URLWithString:url] callbackURLScheme:scheme completionHandler:^(NSURL* back, NSError* e) {
        HaedamLogin* s = me; s.web = nil;
        dispatch_async(dispatch_get_main_queue(), ^{
            if (back) Send(s.target, "OnUrl", back.absoluteString);
            else Send(s.target, "OnFail", e.code == ASWebAuthenticationSessionErrorCodeCanceledLogin ? @"cancel" : [NSString stringWithFormat:@"web %ld", (long)e.code]);
        });
    }];
    self.web.presentationContextProvider = self;
    if (![self.web start]) { self.web = nil; Send(self.target, "OnFail", @"start"); }
}
@end

extern "C" {
void HaedamAppleLogin(const char* obj) {
    NSString* o = [NSString stringWithUTF8String:obj];
    dispatch_async(dispatch_get_main_queue(), ^{ HaedamLogin* l = HaedamLogin.shared; l.target = o; [l openApple]; });
}
void HaedamWebLogin(const char* obj, const char* url, const char* scheme) {
    NSString *o = [NSString stringWithUTF8String:obj], *u = [NSString stringWithUTF8String:url], *s = [NSString stringWithUTF8String:scheme];
    dispatch_async(dispatch_get_main_queue(), ^{ HaedamLogin* l = HaedamLogin.shared; l.target = o; [l openWeb:u scheme:s]; });
}
}
