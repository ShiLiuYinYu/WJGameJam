using System.Collections.Generic;
using UnityEngine;
using WJ.Core;
using WJ.Data;

namespace WJ.Audio
{
    /// <summary>
    /// BGM / 音效播放与音量控制。跨场景常驻，音量由 <see cref="SettingsService"/> 统一驱动。
    /// 音频资源约定放在 <c>Assets/Resources/Audio/BGM/</c> 与 <c>Assets/Resources/Audio/SFX/</c> 下，
    /// 通过 Resources 路径加载并缓存；缺失资源时仅警告不报错。
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        /// <summary>封面场景 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string BgmCover = "Audio/BGM/Cover";

        /// <summary>主菜单 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string BgmMainMenu = "Audio/BGM/MainMenu";

        /// <summary>营业 / 商店 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string BgmGameplay = "Audio/BGM/Gameplay";

        /// <summary>结算场景 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string BgmSettlement = "Audio/BGM/Settlement";

        /// <summary>默认 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string DefaultBgmResourcePath = BgmCover;

        /// <summary>点击音效的 Resources 相对路径（不含扩展名）。</summary>
        public const string SfxClick = "Audio/SFX/Click";

        /// <summary>放置水果音效的 Resources 相对路径（不含扩展名）。</summary>
        public const string SfxPlaceFruit = "Audio/SFX/PlaceFruit";

        /// <summary>收钱音效的 Resources 相对路径（不含扩展名）。</summary>
        public const string SfxCollectMoney = "Audio/SFX/CollectMoney";

        /// <summary>付钱音效的 Resources 相对路径（不含扩展名）。</summary>
        public const string SfxPayMoney = "Audio/SFX/PayMoney";

        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

        /// <summary>BGM 播放源。</summary>
        public AudioSource BgmSource => bgmSource;

        /// <summary>音效播放源（以 PlayOneShot 支持叠加播放）。</summary>
        public AudioSource SfxSource => sfxSource;

        protected override void Awake()
        {
            base.Awake();

            // base.Awake 会销毁重复实例，此时直接返回，避免重复初始化。
            if (Instance != this)
            {
                return;
            }

            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }

            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }

            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            SettingsService.BgmVolumeChanged += ApplyBgmVolume;
            SettingsService.SfxVolumeChanged += ApplySfxVolume;
            ApplyBgmVolume(SettingsService.BgmVolume);
            ApplySfxVolume(SettingsService.SfxVolume);
        }

        protected override void OnDestroy()
        {
            SettingsService.BgmVolumeChanged -= ApplyBgmVolume;
            SettingsService.SfxVolumeChanged -= ApplySfxVolume;
            base.OnDestroy();
        }

        /// <summary>应用 BGM 音量（0~1）。</summary>
        public void ApplyBgmVolume(float volume)
        {
            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Clamp01(volume);
            }
        }

        /// <summary>应用音效音量（0~1）。</summary>
        public void ApplySfxVolume(float volume)
        {
            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(volume);
            }
        }

        /// <summary>播放指定 BGM（Resources 相对路径）。省略参数则播放默认曲目；已在播放同一曲目时不重头开始。</summary>
        public void PlayBgm(string resourcePath = DefaultBgmResourcePath)
        {
            if (bgmSource == null)
            {
                return;
            }

            var clip = LoadClip(resourcePath);
            if (clip == null)
            {
                return;
            }

            if (bgmSource.clip == clip && bgmSource.isPlaying)
            {
                return;
            }

            bgmSource.clip = clip;
            bgmSource.Play();
        }

        /// <summary>停止 BGM。</summary>
        public void StopBgm()
        {
            if (bgmSource != null)
            {
                bgmSource.Stop();
            }
        }

        /// <summary>播放一次性音效（Resources 相对路径），支持多个音效叠加播放。</summary>
        public void PlaySfx(string resourcePath)
        {
            if (sfxSource == null)
            {
                return;
            }

            var clip = LoadClip(resourcePath);
            if (clip == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip);
        }

        private AudioClip LoadClip(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
            {
                return null;
            }

            if (clipCache.TryGetValue(resourcePath, out var cached))
            {
                return cached;
            }

            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null)
            {
                // 骨架阶段允许缺失音频资源，仅提示不报错。
                Debug.LogWarning($"[AudioManager] 未找到音频资源：Assets/Resources/{resourcePath}");
                return null;
            }

            clipCache[resourcePath] = clip;
            return clip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStartBgm()
        {
            Instance.PlayBgm();
        }
    }
}
