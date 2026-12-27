// 아이폰이 알려 주는 발열 상태. 0 보통, 1 조금 따뜻함, 2 뜨거움, 3 매우 뜨거움
#import <Foundation/Foundation.h>

extern "C" int HaedamHeat(void) { return (int)NSProcessInfo.processInfo.thermalState; }
