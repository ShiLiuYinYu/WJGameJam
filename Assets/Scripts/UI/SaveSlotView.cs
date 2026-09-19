using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WJ.Data;

namespace WJ.UI
{
    /// <summary>
    /// 存档读档界面中的单个槽位行：展示存档名称（现实时间 + 天数），并承载读取 / 删除 / 覆盖操作。
    /// 自动存档槽（槽位 0）隐藏删除与覆盖按钮，只能由系统写入。
    /// </summary>
    public class SaveSlotView : MonoBehaviour
    {
        [Header("整行按钮")]
        [SerializeField] private Button mainButton;

        [Header("文本")]
        [SerializeField] private TextMeshProUGUI titleLabel;
        [SerializeField] private TextMeshProUGUI subtitleLabel;

        [Header("操作按钮")]
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button overwriteButton;

        private int slotIndex;
        private Action<int> selectCallback;
        private Action<int> deleteCallback;
        private Action<int> overwriteCallback;
        private bool bound;

        /// <summary>绑定槽位序号与各操作回调（只执行一次，可重复调用以更新回调）。</summary>
        public void Initialize(int index, Action<int> onSelect, Action<int> onDelete, Action<int> onOverwrite)
        {
            slotIndex = index;
            selectCallback = onSelect;
            deleteCallback = onDelete;
            overwriteCallback = onOverwrite;

            if (bound)
            {
                return;
            }

            bound = true;

            if (mainButton != null)
            {
                mainButton.onClick.AddListener(OnSelectClicked);
            }

            if (deleteButton != null)
            {
                deleteButton.onClick.AddListener(OnDeleteClicked);
            }

            if (overwriteButton != null)
            {
                overwriteButton.onClick.AddListener(OnOverwriteClicked);
            }
        }

        /// <summary>按槽位信息刷新显示。</summary>
        public void Refresh(SaveSlotInfo info)
        {
            bool isAuto = info != null && info.IsAuto;
            bool isEmpty = info == null || info.IsEmpty;

            if (titleLabel != null)
            {
                if (isEmpty)
                {
                    titleLabel.text = isAuto ? "自动存档位（空）" : "空存档位";
                }
                else
                {
                    string prefix = isAuto ? "[自动] " : string.Empty;
                    titleLabel.text = prefix + info.SavedAt;
                }
            }

            if (subtitleLabel != null)
            {
                if (isEmpty)
                {
                    subtitleLabel.text = isAuto ? "系统在推进到第二天时写入" : "点击新建存档";
                }
                else
                {
                    subtitleLabel.text = "第 " + info.Day + " 天";
                }
            }

            // 自动槽只能由系统写入：不提供手动覆盖 / 删除按钮。
            if (deleteButton != null)
            {
                deleteButton.gameObject.SetActive(!isEmpty && !isAuto);
            }

            if (overwriteButton != null)
            {
                overwriteButton.gameObject.SetActive(!isEmpty && !isAuto);
            }
        }

        private void OnSelectClicked()
        {
            selectCallback?.Invoke(slotIndex);
        }

        private void OnDeleteClicked()
        {
            deleteCallback?.Invoke(slotIndex);
        }

        private void OnOverwriteClicked()
        {
            overwriteCallback?.Invoke(slotIndex);
        }
    }
}
