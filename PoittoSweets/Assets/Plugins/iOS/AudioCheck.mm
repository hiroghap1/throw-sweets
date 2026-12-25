#import <AVFoundation/AVFoundation.h>

// iPhone 側の音の設定（種類・音量・出力先）を 1 行にして返す。AudioCheck.cs から呼ぶ
extern "C" const char* PoittoAudioSession()
{
    AVAudioSession* s = [AVAudioSession sharedInstance];
    NSMutableArray* outs = [NSMutableArray array];
    for (AVAudioSessionPortDescription* p in s.currentRoute.outputs) [outs addObject: p.portType];
    NSString* text = [NSString stringWithFormat: @"種類=%@ 本体の音量=%.2f 出力先=%@ ほかのアプリの音=%d",
        s.category, s.outputVolume, [outs componentsJoinedByString: @","], s.isOtherAudioPlaying];
    return strdup(text.UTF8String);
}
