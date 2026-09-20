using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WJ.UI
{
    /// <summary>
    /// 店铺升级确认弹窗：显示费用说明并提供「确认 / 取消」两个按钮。
    /// 与设置面板同样采用「首次由 Open() 激活才不走 Awake 收起」的约定。
    /// </summary>
    public class UpgradePanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI messageLabel;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private Action confirmAction;
        private bool initialized;
        private bool opened;

        /// <summary>弹窗是否处于打开状态。</summary>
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

            if (confirmButton != null)
            {
                confirmButton.onClick.AddListener(OnConfirmClicked);
            }

            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(Close);
            }
        }

        /// <summary>打开弹窗。</summary>
        /// <param name="message">提示文案。</param>
        /// <param name="onConfirm">点击「确认」后的回调。</param>
        public void Open(string message, Action onConfirm)
        {
            EnsureInitialized();
            opened = true;
            confirmAction = onConfirm;

            if (messageLabel != null)
            {
                messageLabel.text = message;
            }

            gameObject.SetActive(true);
        }

        /// <summary>关闭弹窗。</summary>
        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnConfirmClicked()
        {
            Close();

            if (confirmAction != null)
            {
                confirmAction();
            }
        }
    }
}
