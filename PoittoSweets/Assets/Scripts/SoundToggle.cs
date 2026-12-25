using UnityEngine;
using UnityEngine.UI;

/// <summary>音楽または効果音の入り切りボタン</summary>
public class SoundToggle : MonoBehaviour
{
    [Tooltip("オン = 音楽、オフ = 効果音")]
    public bool music;
    public Sprite on, off;

    private void OnEnable() => Refresh();

    public void Toggle()
    {
        if (music) SoundSettings.MusicOn = !SoundSettings.MusicOn;
        else SoundSettings.EffectsOn = !SoundSettings.EffectsOn;
        Refresh();
        SoundPlayer.Star(); // 効果音を入れたことが、すぐわかるように
    }

    private void Refresh() => GetComponent<Image>().sprite = (music ? SoundSettings.MusicOn : SoundSettings.EffectsOn) ? on : off;
}
