using System;
using System.Runtime.InteropServices;
using TinyAlchemist.Models;
using UnityEngine;

namespace TinyAlchemist.Services
{
    public static class SaveService
    {
        public const string PlayerPrefsKey = "tiny_alchemist_save_v1";
        public const int CurrentSaveVersion = 1;

        private static string _lastSavedJson;
#if UNITY_WEBGL && !UNITY_EDITOR
        private static float _lastCloudSaveTime = -10f;
        // True when a save was written locally but skipped by the 1.5s cloud throttle.
        private static bool _cloudDirty;
        [DllImport("__Internal")]
        private static extern void YTPlayables_SaveData(string jsonStr);
#endif

        public static string SerializeSaveData(SaveDataV1 data)
        {
            if (data == null) data = new SaveDataV1();
            data.version = CurrentSaveVersion;
            return JsonUtility.ToJson(data, false);
        }

        public static SaveDataV1 DeserializeAndMigrate(string rawJson, out bool wasMigratedOrRepaired)
        {
            wasMigratedOrRepaired = false;
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                wasMigratedOrRepaired = true;
                return null;
            }

            try
            {
                SaveDataV1 parsed = JsonUtility.FromJson<SaveDataV1>(rawJson);
                if (parsed == null)
                {
                    wasMigratedOrRepaired = true;
                    return null;
                }

                // Version migration & sanity repair
                if (parsed.version < CurrentSaveVersion)
                {
                    parsed.version = CurrentSaveVersion;
                    wasMigratedOrRepaired = true;
                }

                if (parsed.currentDay < 1)
                {
                    parsed.currentDay = 1;
                    wasMigratedOrRepaired = true;
                }

                if (parsed.currentChapter < 1 || parsed.currentChapter > 10)
                {
                    parsed.currentChapter = Mathf.Clamp(parsed.currentChapter, 1, 10);
                    wasMigratedOrRepaired = true;
                }

                if (parsed.gold < 0)
                {
                    parsed.gold = 0;
                    wasMigratedOrRepaired = true;
                }

                if (parsed.reputation < 0)
                {
                    parsed.reputation = 0;
                    wasMigratedOrRepaired = true;
                }

                return parsed;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Invalid save JSON encountered, falling back safely: {ex.Message}");
                wasMigratedOrRepaired = true;
                return null;
            }
        }

        public static void Save(SaveDataV1 data, bool forceCloudSync = false)
        {
            string json = SerializeSaveData(data);
            bool cloudPending = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            cloudPending = _cloudDirty;
#endif
            if (!forceCloudSync && !cloudPending && string.Equals(json, _lastSavedJson, StringComparison.Ordinal))
            {
                return;
            }
            _lastSavedJson = json;

            PlayerPrefs.SetString(PlayerPrefsKey, json);
            PlayerPrefs.Save();

#if UNITY_WEBGL && !UNITY_EDITOR
            float now = Time.realtimeSinceStartup;
            if (forceCloudSync || now - _lastCloudSaveTime >= 1.5f)
            {
                _lastCloudSaveTime = now;
                _cloudDirty = false;
                try
                {
                    YTPlayables_SaveData(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveService] WebGL bridge save warning: {ex.Message}");
                }
            }
            else
            {
                // Throttled: remember it so TickPendingCloudSave() uploads it shortly instead of
                // dropping it (the identical-JSON early-out above would otherwise swallow it forever).
                _cloudDirty = true;
            }
#endif
        }

        /// <summary>
        /// Uploads a cloud save that was skipped by the throttle. Cheap; call every frame.
        /// No-op outside WebGL / YouTube Playables.
        /// </summary>
        public static void TickPendingCloudSave()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!_cloudDirty || string.IsNullOrEmpty(_lastSavedJson)) return;
            float now = Time.realtimeSinceStartup;
            if (now - _lastCloudSaveTime < 1.5f) return;

            _lastCloudSaveTime = now;
            _cloudDirty = false;
            try
            {
                YTPlayables_SaveData(_lastSavedJson);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] WebGL bridge save warning: {ex.Message}");
            }
#endif
        }

        public static SaveDataV1 Load()
        {
            if (!PlayerPrefs.HasKey(PlayerPrefsKey))
            {
                return null;
            }

            string raw = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            return DeserializeAndMigrate(raw, out _);
        }

        public static void ClearSave()
        {
            _lastSavedJson = null;
            PlayerPrefs.DeleteKey(PlayerPrefsKey);
            PlayerPrefs.Save();
        }
    }
}

