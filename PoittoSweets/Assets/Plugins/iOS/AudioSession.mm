#import <AVFoundation/AVFoundation.h>

// 消音（マナーモード）中でも、音量を上げれば鳴るようにする。ほかのアプリの音楽は止めない。AudioSession.cs から呼ぶ
extern "C" bool PoittoPlayInSilentMode()
{
    AVAudioSession* s = [AVAudioSession sharedInstance];
    if ([s.category isEqualToString: AVAudioSessionCategoryPlayback] && (s.categoryOptions & AVAudioSessionCategoryOptionMixWithOthers)) return true;
    NSError* error = nil;
    [s setCategory: AVAudioSessionCategoryPlayback withOptions: AVAudioSessionCategoryOptionMixWithOthers error: &error];
    if (error == nil) [s setActive: YES error: &error];
    if (error != nil) NSLog(@"[AudioSession] 設定できませんでした: %@", error);
    return error == nil;
}

// ほかのアプリが音楽を鳴らしているか（自分の音は含まない）。Music.cs から呼ぶ
extern "C" bool PoittoOtherMusicPlaying()
{
    return [AVAudioSession sharedInstance].secondaryAudioShouldBeSilencedHint;
}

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
