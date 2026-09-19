using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Data;
using WJ.Gameplay;

namespace WJ.UI
{
    /// <summary>
    /// 存档读档面板（非独立场景，打开时以半透明黑色遮罩盖住当前界面）。
    /// 共 3 个槽位，槽位 0 为自动存档位（每天推进时由系统写入，不可手动覆盖 / 删除）。
    /// 点击已有存档读取，点击空槽新建，槽位右侧提供删除 / 覆盖按钮；所有操作前均弹确认窗。
    /// </summary>
    public class SaveLoadPanel : MonoBehaviour
    {
        [Header("槽位")]
        [SerializeField] private SaveSlotView[] slots = new SaveSlotView[0];

        [Header("返回按钮")]
        [SerializeField] private Button backButton;

        [Header("提示文本")]
        [SerializeField] private TextMeshProUGUI hintLabel;

        [Header("确认弹窗")]
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private TextMeshProUGUI confirmLabel;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        private Action loadCompletedCallback;
        private Action pendingConfirmAction;
        private bool initialized;
        private bool opened;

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

            if (backButton != null)
            {
                backButton.onClick.AddListener(Close);
            }

            if (confirmYesButton != null)
            {
                confirmYesButton.onClick.AddListener(OnConfirmYesClicked);
            }

            if (confirmNoButton != null)
            {
                confirmNoButton.onClick.AddListener(HideConfirm);
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].Initialize(i, OnSlotSelected, OnSlotDeleteRequested, OnSlotOverwriteRequested);
                }
            }

            HideConfirm();
        }

        /// <summary>
        /// 打开面板。
        /// </summary>
        /// <param name="onLoadCompleted">读档成功后回调（例如刷新主菜单显示）。</param>
        public void Open(Action onLoadCompleted)
        {
            EnsureInitialized();
            opened = true;
            loadCompletedCallback = onLoadCompleted;

            gameObject.SetActive(true);
            HideConfirm();
            RefreshSlots();
            SetHint("点击已有存档读取；点击空位新建；自动存档在推进到第二天时写入。");
        }

        /// <summary>关闭面板。</summary>
        public void Close()
        {
            HideConfirm();
            gameObject.SetActive(false);
        }

        private void RefreshSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    slots[i].Refresh(SaveSystem.GetSlotInfo(i));
                }
            }
        }

        private void OnSlotSelected(int slot)
        {
            SaveSlotInfo info = SaveSystem.GetSlotInfo(slot);

            // 自动槽只能由系统写入：空槽点击不新建（推进到第二天时自动写入）。
            if (info.IsAuto && info.IsEmpty)
            {
                SetHint("自动存档位由系统在推进到第二天时写入。");
                return;
            }

            if (info.IsEmpty)
            {
                ShowConfirm("是否在存档位 " + (slot + 1) + " 新建存档？", () => SaveToSlot(slot));
            }
            else
            {
                ShowConfirm("是否读取存档位 " + (slot + 1) + " 的存档？", () => LoadFromSlot(slot));
            }
        }

        private void OnSlotDeleteRequested(int slot)
        {
            ShowConfirm("是否删除存档位 " + (slot + 1) + " 的存档？", () => DeleteSlot(slot));
        }

        private void OnSlotOverwriteRequested(int slot)
        {
            ShowConfirm("是否用当前进度覆盖存档位 " + (slot + 1) + "？", () => SaveToSlot(slot));
        }

        private void SaveToSlot(int slot)
        {
            bool success = SaveSystem.Save(slot, PlayerProfile.CaptureSaveData());
            SetHint(success ? "已保存到存档位 " + (slot + 1) + "。" : "保存失败，请查看控制台日志。");
            RefreshSlots();
        }

        private void LoadFromSlot(int slot)
        {
            SaveData data = SaveSystem.Load(slot);
            if (data == null)
            {
                SetHint("读取失败，存档可能已损坏。");
                return;
            }

            PlayerProfile.ApplySaveData(data);
            loadCompletedCallback?.Invoke();
            Close();
        }

        private void DeleteSlot(int slot)
        {
            bool success = SaveSystem.Delete(slot);
            SetHint(success ? "已删除存档位 " + (slot + 1) + "。" : "删除失败，请查看控制台日志。");
            RefreshSlots();
        }

        private void ShowConfirm(string message, Action onConfirm)
        {
            pendingConfirmAction = onConfirm;

            if (confirmLabel != null)
            {
                confirmLabel.text = message;
            }

            if (confirmRoot != null)
            {
                confirmRoot.SetActive(true);
            }
        }

        private void HideConfirm()
        {
            pendingConfirmAction = null;

            if (confirmRoot != null)
            {
                confirmRoot.SetActive(false);
            }
        }

        private void OnConfirmYesClicked()
        {
            Action action = pendingConfirmAction;
            HideConfirm();
            action?.Invoke();
        }

        private void SetHint(string text)
        {
            if (hintLabel != null)
            {
                hintLabel.text = text;
            }
        }
    }
}
