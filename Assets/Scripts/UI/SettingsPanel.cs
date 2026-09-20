using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Data;

namespace WJ.UI
{
    /// <summary>
    /// 通用游戏设置面板：BGM 音量调节 + 一个由调用方决定的上下文操作按钮。
    /// 封面中操作为「退出游戏」，主菜单枢纽中为「返回主菜单」，营业场景中为「结束营业」。
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("BGM 音量")]
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private TextMeshProUGUI bgmValueLabel;

        [Header("音效音量")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI sfxValueLabel;

        [Header("上下文操作按钮")]
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionLabel;

        [Header("关闭按钮")]
        [SerializeField] private Button closeButton;

        private Action actionCallback;
        private bool initialized;
        private bool opened;

        /// <summary>面板关闭时触发（可用于恢复被暂停的计时）。</summary>
        public event Action Closed;

        /// <summary>面板是否处于打开状态。</summary>
        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            EnsureInitialized();

            // 场景中初始就是激活态时自动收起；由 Open() 触发的首次激活不收起。
            if (!opened)
            {
                gameObject.SetActive(false);
            }
        }

        private void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;

            if (bgmSlider != null)
            {
                bgmSlider.minValue = 0f;
                bgmSlider.maxValue = 1f;
                bgmSlider.wholeNumbers = false;
                bgmSlider.SetValueWithoutNotify(SettingsService.BgmVolume);
                bgmSlider.onValueChanged.AddListener(OnBgmSliderChanged);
            }

            if (sfxSlider != null)
            {
                sfxSlider.minValue = 0f;
                sfxSlider.maxValue = 1f;
                sfxSlider.wholeNumbers = false;
                sfxSlider.SetValueWithoutNotify(SettingsService.SfxVolume);
                sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
            }

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            if (actionButton != null)
            {
                actionButton.onClick.AddListener(OnActionClicked);
            }
        }

        /// <summary>
        /// 打开面板。
        /// </summary>
        /// <param name="actionText">上下文操作按钮文案（如「退出游戏」「结束营业」）。</param>
        /// <param name="onAction">点击上下文按钮后的回调。</param>
        public void Open(string actionText, Action onAction)
        {
            EnsureInitialized();
            opened = true;
            actionCallback = onAction;

            if (actionLabel != null)
            {
                actionLabel.text = actionText;
            }

            gameObject.SetActive(true);
            RefreshVolumeLabel(bgmValueLabel, SettingsService.BgmVolume);
            RefreshVolumeLabel(sfxValueLabel, SettingsService.SfxVolume);
        }

        /// <summary>关闭面板。</summary>
        public void Close()
        {
            gameObject.SetActive(false);

            if (Closed != null)
            {
                Closed();
            }
        }

        private void OnBgmSliderChanged(float value)
        {
            SettingsService.BgmVolume = value;
            RefreshVolumeLabel(bgmValueLabel, value);
        }

        private void OnSfxSliderChanged(float value)
        {
            SettingsService.SfxVolume = value;
            RefreshVolumeLabel(sfxValueLabel, value);
        }

        private static void RefreshVolumeLabel(TextMeshProUGUI label, float value)
        {
            if (label != null)
            {
                label.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void OnActionClicked()
        {
            Close();
            actionCallback?.Invoke();
        }
    }
}
