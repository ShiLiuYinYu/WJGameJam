using UnityEngine;
using UnityEngine.UI;
using WJ.Audio;
using WJ.Data;

namespace WJ.UI
{
    /// <summary>
    /// 按钮点击音效：由场景生成工具自动挂到所有按钮上，点击（<c>onClick</c>）时播放一次点击音效。
    /// 音量走 <see cref="SettingsService.SfxVolume"/>，经 <see cref="AudioManager"/> 统一应用。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonClickSfx : MonoBehaviour
    {
        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(PlayClick);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(PlayClick);
            }
        }

        private void PlayClick()
        {
            AudioManager.Instance.PlaySfx(AudioManager.SfxClick);
        }
    }
}
