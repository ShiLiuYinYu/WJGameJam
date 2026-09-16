using UnityEngine;
using WJ.Core;
using WJ.Data;

namespace WJ.Audio
{
    /// <summary>
    /// BGM 播放与音量控制。跨场景常驻，音量由 <see cref="SettingsService"/> 统一驱动。
    /// 音频资源约定放在 <c>Assets/Resources/Audio/BGM/</c> 下，通过 Resources 路径加载。
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        /// <summary>默认 BGM 的 Resources 相对路径（不含扩展名）。</summary>
        public const string DefaultBgmResourcePath = "Audio/BGM/main";

        [SerializeField] private AudioSource bgmSource;

        /// <summary>BGM 播放源。</summary>
        public AudioSource BgmSource => bgmSource;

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

            SettingsService.BgmVolumeChanged += ApplyVolume;
            ApplyVolume(SettingsService.BgmVolume);
        }

        protected override void OnDestroy()
        {
            SettingsService.BgmVolumeChanged -= ApplyVolume;
            base.OnDestroy();
        }

        /// <summary>应用 BGM 音量（0~1）。</summary>
        public void ApplyVolume(float volume)
        {
            if (bgmSource != null)
            {
                bgmSource.volume = Mathf.Clamp01(volume);
            }
        }

        /// <summary>播放指定 BGM（Resources 相对路径）。省略参数则播放默认曲目。</summary>
        public void PlayBgm(string resourcePath = DefaultBgmResourcePath)
        {
            if (bgmSource == null)
            {
                return;
            }

            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null)
            {
                // 骨架阶段允许缺失 BGM 资源，仅提示不报错。
                Debug.LogWarning($"[AudioManager] 未找到 BGM 资源：Assets/Resources/{resourcePath}");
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStartBgm()
        {
            Instance.PlayBgm();
        }
    }
}
