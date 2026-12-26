using UnityEngine;
using UnityEngine.UI;

/// <summary>音楽・効果音・振動の入り切りボタン</summary>
public class SoundToggle : MonoBehaviour
{
    public enum Kind { Music, Effects, Vibration }

    public Kind kind;
    public Sprite on, off;

    private void OnEnable() => Refresh();

    private bool On
    {
        get => kind switch { Kind.Music => SoundSettings.MusicOn, Kind.Effects => SoundSettings.EffectsOn, _ => SoundSettings.VibrationOn };
        set
        {
            if (kind == Kind.Music) SoundSettings.MusicOn = value;
            else if (kind == Kind.Effects) SoundSettings.EffectsOn = value;
            else SoundSettings.VibrationOn = value;
        }
    }

    public void Toggle()
    {
        On = !On;
        Refresh();
    }

    private void Refresh() => GetComponent<Image>().sprite = On ? on : off;
}
