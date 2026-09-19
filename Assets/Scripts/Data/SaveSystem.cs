using System;
using System.IO;
using UnityEngine;

namespace WJ.Data
{
    /// <summary>
    /// 存档读写服务：把 <see cref="SaveData"/> 以 JSON 落盘到 <see cref="Application.persistentDataPath"/>。
    /// 与设置（<see cref="SettingsService"/>）分文件管理，清存档不影响音量。
    /// 共 3 个槽位，槽位 0 为自动存档位（由系统在推进到第二天时写入，不可手动覆盖 / 删除）。
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>存档槽位总数。</summary>
        public const int SlotCount = 3;

        /// <summary>自动存档槽位序号。</summary>
        public const int AutoSlotIndex = 0;

        /// <summary>当前存档格式版本号。</summary>
        public const int CurrentVersion = 1;

        private const string SaveFolderName = "saves";
        private const string SlotFileNameFormat = "slot{0}.json";
        private const string TimeFormat = "yyyy-MM-dd HH:mm";

        /// <summary>存档目录（<c>persistentDataPath/saves</c>）。</summary>
        public static string GetSlotDirectory()
        {
            return Path.Combine(Application.persistentDataPath, SaveFolderName);
        }

        /// <summary>某个槽位的存档文件完整路径。</summary>
        public static string GetSlotPath(int slot)
        {
            return Path.Combine(GetSlotDirectory(), string.Format(SlotFileNameFormat, slot));
        }

        /// <summary>槽位序号是否合法。</summary>
        public static bool IsValidSlot(int slot)
        {
            return slot >= 0 && slot < SlotCount;
        }

        /// <summary>槽位是否存在存档文件。</summary>
        public static bool HasSave(int slot)
        {
            return IsValidSlot(slot) && File.Exists(GetSlotPath(slot));
        }

        /// <summary>
        /// 把数据写入指定槽位，写入前统一盖上当前系统时间戳与版本号。
        /// </summary>
        /// <returns>是否写入成功。</returns>
        public static bool Save(int slot, SaveData data)
        {
            if (!IsValidSlot(slot) || data == null)
            {
                Debug.LogWarning("[SaveSystem] 存档参数无效，已忽略。slot=" + slot);
                return false;
            }

            data.version = CurrentVersion;
            data.savedAt = DateTime.Now.ToString(TimeFormat);

            try
            {
                Directory.CreateDirectory(GetSlotDirectory());
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(GetSlotPath(slot), json);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SaveSystem] 写入存档失败：slot=" + slot + " " + exception.Message);
                return false;
            }
        }

        /// <summary>读取指定槽位的存档；不存在或损坏时返回 null。</summary>
        public static SaveData Load(int slot)
        {
            return TryRead(slot, out SaveData data) ? data : null;
        }

        /// <summary>删除指定槽位的存档文件。</summary>
        /// <returns>是否删除成功（文件本就不存在视为成功）。</returns>
        public static bool Delete(int slot)
        {
            if (!IsValidSlot(slot))
            {
                return false;
            }

            string path = GetSlotPath(slot);
            if (!File.Exists(path))
            {
                return true;
            }

            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SaveSystem] 删除存档失败：slot=" + slot + " " + exception.Message);
                return false;
            }
        }

        /// <summary>读取指定槽位的展示信息（用于存档读档界面）。</summary>
        public static SaveSlotInfo GetSlotInfo(int slot)
        {
            var info = new SaveSlotInfo
            {
                SlotIndex = slot,
                IsAuto = slot == AutoSlotIndex,
                IsEmpty = true,
            };

            if (TryRead(slot, out SaveData data))
            {
                info.IsEmpty = false;
                info.SavedAt = data.savedAt;
                info.Day = data.day;
            }

            return info;
        }

        private static bool TryRead(int slot, out SaveData data)
        {
            data = null;

            if (!IsValidSlot(slot))
            {
                return false;
            }

            string path = GetSlotPath(slot);
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                data = JsonUtility.FromJson<SaveData>(json);
                return data != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[SaveSystem] 读取存档失败：slot=" + slot + " " + exception.Message);
                return false;
            }
        }
    }
}
