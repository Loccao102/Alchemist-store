using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace TinyAlchemist.Services
{
    /// <summary>
    /// Google / YouTube Playables SDK (ytgame v1) & WebGL Lifecycle Adapter.
    /// Handles firstFrameReady, gameReady, cloud saveData/loadData, engagement.sendScore,
    /// system.onPause/onResume (with OnDemandRendering battery optimization),
    /// system.onAudioEnabledChange, and system.getLanguage.
    /// </summary>
    public class PlatformService : MonoBehaviour
    {
        public static PlatformService Instance { get; private set; }

        public bool IsPaused { get; private set; }
        public bool IsAudioMuted { get; private set; }
        public int HighestSubmittedScore { get; private set; }

        public event Action<bool> OnPauseStateChanged;
        public event Action<bool> OnAudioMuteChanged;
        public event Action<string> OnCloudSaveReceived;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int YTPlayables_IsSdkAvailable();

        [DllImport("__Internal")]
        private static extern void YTPlayables_FirstFrameReady();

        [DllImport("__Internal")]
        private static extern void YTPlayables_GameReady();

        [DllImport("__Internal")]
        private static extern void YTPlayables_SendScore(int scoreVal);

        [DllImport("__Internal")]
        private static extern void YTPlayables_InitCallbacks(string gameObjectName);
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool IsRunningInPlayablesEnvironment()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { return YTPlayables_IsSdkAvailable() == 1; } catch { return false; }
#else
            return false;
#endif
        }

        public void NotifyFirstFrameReady()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { YTPlayables_FirstFrameReady(); } catch { }
#endif
        }

        public void NotifyGameReady()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                YTPlayables_InitCallbacks(gameObject.name);
                YTPlayables_GameReady();
            }
            catch { }
#endif
        }

        /// <summary>
        /// Submits the player's Alchemist Score to YouTube Playables (ytgame.engagement.sendScore)
        /// only when a new high score is reached to avoid redundant bridge calls.
        /// </summary>
        public void SendScoreToPlayables(int score)
        {
            if (score <= HighestSubmittedScore) return;
            HighestSubmittedScore = score;
#if UNITY_WEBGL && !UNITY_EDITOR
            try { YTPlayables_SendScore(score); } catch { }
#endif
        }

        public void SetMuted(bool muted)
        {
            IsAudioMuted = muted;
            AudioListener.volume = muted ? 0f : 1f;
            OnAudioMuteChanged?.Invoke(muted);
        }

        // Called from YouTubePlayablesBridge.jslib via SendMessage
        public void OnPlayablesPause(string _)
        {
            IsPaused = true;
            Time.timeScale = 0f;
            // Battery & CPU optimization on WebGL/mobile when paused by YouTube Playables overlay
            OnDemandRendering.renderFrameInterval = 6;
            OnPauseStateChanged?.Invoke(true);
        }

        // Called from YouTubePlayablesBridge.jslib via SendMessage
        public void OnPlayablesResume(string _)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            OnDemandRendering.renderFrameInterval = 1;
            OnPauseStateChanged?.Invoke(false);
        }

        // Called from YouTubePlayablesBridge.jslib via SendMessage
        public void OnPlayablesAudioChanged(string enabledFlag)
        {
            bool enabled = enabledFlag == "1";
            SetMuted(!enabled);
        }

        // Called from YouTubePlayablesBridge.jslib via SendMessage
        public void OnPlayablesLanguageDetected(string langCode)
        {
            if (string.IsNullOrEmpty(langCode)) return;
            string lower = langCode.ToLowerInvariant();
            LocalizationService.SetLanguage(lower.StartsWith("vi") ? GameLanguage.Vietnamese : GameLanguage.English);
        }

        // Called from YouTubePlayablesBridge.jslib via SendMessage
        public void OnPlayablesDataLoaded(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                OnCloudSaveReceived?.Invoke(json);
            }
        }
    }
}
