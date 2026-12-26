/// <summary>音楽・効果音・振動の入り切り。端末に保存する</summary>
public static class SoundSettings
{
    public static bool MusicOn
    {
        get => Progress.Load("music_on", 1) == 1;
        set
        {
            Progress.Save("music_on", value ? 1 : 0);
            Music.ApplySettings();
        }
    }

    public static bool EffectsOn
    {
        get => Progress.Load("effects_on", 1) == 1;
        set
        {
            Progress.Save("effects_on", value ? 1 : 0);
            SoundPlayer.ApplySettings();
        }
    }

    public static bool VibrationOn
    {
        get => Progress.Load("vibration_on", 1) == 1;
        set
        {
            Progress.Save("vibration_on", value ? 1 : 0);
            if (value) Haptics.Impact(0.6f); // 入れたことが手でわかるように
        }
    }
}
