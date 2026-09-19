using System;
using UnityEngine;

namespace WJ.Data
{
    /// <summary>
    /// 玩家设置读写服务（BGM 音量、音效音量）。
    /// 采用 PlayerPrefs 做轻量持久化；后续如需扩展更多设置项，在此统一收口。
    /// </summary>
    public static class SettingsService
    {
        /// <summary>BGM 音量 PlayerPrefs 键名。</summary>
        public const string KeyBgmVolume = "wj.settings.bgmVolume";

        /// <summary>音效音量 PlayerPrefs 键名。</summary>
        public const string KeySfxVolume = "wj.settings.sfxVolume";

        /// <summary>BGM 音量默认值（0~1）。</summary>
        public const float DefaultBgmVolume = 0.8f;

        /// <summary>音效音量默认值（0~1）。</summary>
        public const float DefaultSfxVolume = 0.8f;

        /// <summary>BGM 音量变化事件，参数为 0~1 的音量值。</summary>
        public static event Action<float> BgmVolumeChanged;

        /// <summary>音效音量变化事件，参数为 0~1 的音量值。</summary>
        public static event Action<float> SfxVolumeChanged;

        private static float bgmVolume = -1f;
        private static float sfxVolume = -1f;

        /// <summary>BGM 音量（0~1），赋值时自动持久化并广播 <see cref="BgmVolumeChanged"/>。</summary>
        public static float BgmVolume
        {
            get
            {
                if (bgmVolume < 0f)
                {
                    bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVolume, DefaultBgmVolume));
                }

                return bgmVolume;
            }
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(bgmVolume, clamped))
                {
                    return;
                }

                bgmVolume = clamped;
                PlayerPrefs.SetFloat(KeyBgmVolume, clamped);
                PlayerPrefs.Save();
                BgmVolumeChanged?.Invoke(clamped);
            }
        }

        /// <summary>音效音量（0~1），赋值时自动持久化并广播 <see cref="SfxVolumeChanged"/>。</summary>
        public static float SfxVolume
        {
            get
            {
                if (sfxVolume < 0f)
                {
                    sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVolume, DefaultSfxVolume));
                }

                return sfxVolume;
            }
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(sfxVolume, clamped))
                {
                    return;
                }

                sfxVolume = clamped;
                PlayerPrefs.SetFloat(KeySfxVolume, clamped);
                PlayerPrefs.Save();
                SfxVolumeChanged?.Invoke(clamped);
            }
        }

        /// <summary>恢复默认设置（BGM 与音效音量）。</summary>
        public static void ResetToDefault()
        {
            BgmVolume = DefaultBgmVolume;
            SfxVolume = DefaultSfxVolume;
        }
    }
}
