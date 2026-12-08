using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TinyAlchemist.Config;
using TinyAlchemist.Core;
using TinyAlchemist.Models;
using TinyAlchemist.Services;
using TinyAlchemist.Systems;
using TinyAlchemist.UI.Layouts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace TinyAlchemist.UI
{
    /// <summary>
    /// Root scene orchestrator for Tiny Alchemist Store.
    /// Coordinates GameSessionManager state, input, audio/VFX, YouTube/Google Playables lifecycle,
    /// and delegates all UI building/rendering to the 10 modular screen layouts in TinyAlchemist.UI.Layouts.
    /// </summary>
    public class TinyAlchemistGameController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapOnSceneLoad()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.backgroundColor = new Color(0.24f, 0.12f, 0.38f, 1f);
                cam.clearFlags = CameraClearFlags.SolidColor;
            }

            if (FindAnyObjectByType<TinyAlchemistGameController>() == null)
            {
                GameObject host = new GameObject("TinyAlchemistGame");
                host.AddComponent<TinyAlchemistGameController>();
            }
        }

        public GameSessionManager Session { get; private set; }

        // Selected Formula Pair ([Ing A] + [Ing B])
        private string _selectedIngA = "sun_rose";
        private string _selectedIngB = "pink_pouch";

        // Brewing Minigame State (9-slot Arcane Timing Gauge)
        private bool _isBrewing;
        private float _needleNormalizedPos = 0.72f;
        private int _needleDirection = 1;
        private readonly List<float> _currentBrewStrikes = new List<float>(RequiredStrikesPerBrew);
        private const int RequiredStrikesPerBrew = 3;

        // UI & Telemetry State
        private Canvas _mainCanvas;
        private RectTransform _canvasRoot;
        private AppFlowState _flowState = AppFlowState.MainMenuLobby;
        private ShiftScreen _activeShiftScreen = ShiftScreen.Counter;
        private ActiveCustomerOrder _pinnedOrder;
        private bool _lastWasPortrait;
        private bool _showPerfBadge = false;
        private float _fpsSmoothed = 60f;
        private float _perfUpdateTimer;
        private float _toastTimer;
        private bool _uiBuilt;
        private bool _playablesReadyNotified;
        private StateChangeFlags _pendingDirtyFlags = StateChangeFlags.None;

        public AppFlowState FlowState => _flowState;
        public ShiftScreen ActiveShiftScreen => _activeShiftScreen;

        // Modular UI Layouts (12 Screens / Sub-views)
        private readonly HomeLobbyLayout _homeLobbyLayout = new HomeLobbyLayout();
        private readonly HudTopBarLayout _hudLayout = new HudTopBarLayout();
        private readonly AlchemyTableLayout _alchemyTableLayout = new AlchemyTableLayout();
        private readonly TimingBarLayout _timingBarLayout = new TimingBarLayout();
        private readonly FormulaBarLayout _formulaBarLayout = new FormulaBarLayout();
        private readonly CustomerCounterLayout _counterLayout = new CustomerCounterLayout();
        private readonly CrownQuestModalLayout _crownQuestModalLayout = new CrownQuestModalLayout();
        private readonly GrimoireModalLayout _grimoireModalLayout = new GrimoireModalLayout();
        private readonly StudioContractsModalLayout _studioModalLayout = new StudioContractsModalLayout();
        private readonly SettingsModalLayout _settingsModalLayout = new SettingsModalLayout();
        private readonly PauseShiftModalLayout _pauseModalLayout = new PauseShiftModalLayout();
        private readonly DaySummaryModalLayout _daySummaryModalLayout = new DaySummaryModalLayout();

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
#else
            Application.targetFrameRate = 60;
#endif
        }

        private void Start()
        {
            InitializeSessionAndUI();

            if (!_playablesReadyNotified && Application.isPlaying)
            {
                _playablesReadyNotified = true;
                StartCoroutine(NotifyPlayablesReadySequence());
            }
        }

        private IEnumerator NotifyPlayablesReadySequence()
        {
            // Certification rule: guarantee at least one rendered frame before firstFrameReady(),
            // and invoke firstFrameReady() strictly before gameReady().
            yield return new WaitForEndOfFrame();
            PlatformService.Instance?.NotifyFirstFrameReady();
            yield return null;
            PlatformService.Instance?.NotifyGameReady();
        }

        /// <summary>
        /// Called by Editor preview tools (e.g., TinyAlchemistSceneSetup) to construct and render
        /// the full canvas hierarchy deterministically inside Edit Mode.
        /// </summary>
        public void InitializeForEditorPreview()
        {
            _flowState = AppFlowState.MainMenuLobby;
            _activeShiftScreen = ShiftScreen.Counter;
            _pinnedOrder = null;
            _isBrewing = false;
            _currentBrewStrikes.Clear();
            _uiBuilt = false;
            InitializeSessionAndUI();
        }

        public void OnStartOrResumeShiftClicked()
        {
            if (Session == null) return;
            if (Session.CurrentShift == null || !Session.CurrentShift.isActive)
            {
                Session.StartDayShift();
            }

            _flowState = AppFlowState.ActiveShift;
            _activeShiftScreen = ShiftScreen.Counter;
            _pinnedOrder = Session.ActiveOrders.FirstOrDefault();
            ApplyFlowAndScreenVisibility();
            RefreshAllUI();

            // On Day 2+ (after Day 1 welcome banner hides), show concise shift start toast
            if (Session.IsFeatureUnlocked(StudioFeatureId.CrownQuests))
            {
                bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                int quota = Session.CurrentShift != null ? Session.CurrentShift.targetCustomers : 3;
                ShowToast(vi
                    ? $"Mở cửa Ngày {Session.State.currentDay} • Mục tiêu: {quota} khách hàng!"
                    : $"Day {Session.State.currentDay} Open • Goal: {quota} visitors!", 3.2f);
            }
            else
            {
                _toastTimer = 0f;
                _hudLayout.HideToastIfIdle();
            }
        }

        public void ReturnToOutsideLobby()
        {
            CancelActiveBrewIfNeeded();
            _pauseModalLayout.SetActive(false);
            _flowState = AppFlowState.MainMenuLobby;
            if (Session != null) SaveService.Save(Session.State, forceCloudSync: true);
            ApplyFlowAndScreenVisibility();
            RefreshAllUI();
        }

        public void SwitchShiftScreen(ShiftScreen screen)
        {
            if (_isBrewing && screen != ShiftScreen.Brewing)
            {
                CancelActiveBrewIfNeeded();
            }

            _activeShiftScreen = screen;
            ApplyFlowAndScreenVisibility();
            RefreshAllUI();
        }

        private void CancelActiveBrewIfNeeded()
        {
            if (!_isBrewing) return;
            _isBrewing = false;
            _currentBrewStrikes.Clear();
            _timingBarLayout.ResetStrikePips();
            _timingBarLayout.SetPrompt(LocalizationService.Get("hud.strike_prompt", "Hit the Pink Sparkle Zone 3x when Brewing!"));
            _alchemyTableLayout.SetBrewButtonText(LocalizationService.Get("hud.tap_brew", "TAP TO BREW"));
        }

        private void ApplyFlowAndScreenVisibility()
        {
            bool inLobby = _flowState == AppFlowState.MainMenuLobby;
            bool inShift = !inLobby;
            bool isBrew = inShift && _activeShiftScreen == ShiftScreen.Brewing;

            _homeLobbyLayout.SetVisible(inLobby);
            _hudLayout.SetFlowState(_flowState);
            _alchemyTableLayout.SetBrewingScreenVisible(isBrew);
            _formulaBarLayout.SetVisible(isBrew);
            _timingBarLayout.SetVisible(isBrew);
            _counterLayout.SetShiftVisibility(inShift, _activeShiftScreen);
        }

        /// <summary>
        /// Opens or closes the 2x2 Royal Crown Quest Board modal (used both at runtime and by Editor preview tools).
        /// </summary>
        public void SetCrownQuestModalOpen(bool open)
        {
            _crownQuestModalLayout.SetActive(open);
            if (open && Session != null)
            {
                _crownQuestModalLayout.Refresh(Session);
            }
        }

        public void ShowToast(string message, float duration = 4.5f)
        {
            _toastTimer = duration;
            _hudLayout.SetToast(message);
        }

        private void InitializeSessionAndUI()
        {
            EnsureSessionInitialized();
            EnsureCanvasAndLayoutsBuilt();
            EnsureServicesExist();
            SubscribeGlobalEvents();
            RefreshAllUI();

            if (_toastTimer <= 0f)
            {
                _hudLayout.HideToastIfIdle();
            }
        }

        private void EnsureSessionInitialized()
        {
            if (Session == null)
            {
                SaveDataV1 saved = SaveService.Load();
                Session = saved != null ? new GameSessionManager(saved) : new GameSessionManager();
                Session.OnStateChanged -= OnSessionStateChanged;
                Session.OnStateChanged += OnSessionStateChanged;
            }
            Session.EnsureGardenAndDecorInitialized();
        }

        private void EnsureCanvasAndLayoutsBuilt()
        {
            if (_uiBuilt && _mainCanvas != null && _canvasRoot != null) return;

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = transform.GetChild(i);
                if (ch.name == "TinyAlchemistCanvas")
                {
                    if (Application.isPlaying) Destroy(ch.gameObject);
                    else DestroyImmediate(ch.gameObject);
                }
            }

            GameObject canvasGo = new GameObject("TinyAlchemistCanvas");
            canvasGo.transform.SetParent(transform, false);

            _mainCanvas = canvasGo.AddComponent<Canvas>();
            _mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _mainCanvas.sortingOrder = 10;

            ResponsiveLayout.RefreshOrientation();
            _lastWasPortrait = ResponsiveLayout.IsPortrait;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ResponsiveLayout.ReferenceResolution;
            scaler.matchWidthOrHeight = ResponsiveLayout.MatchWidthOrHeight;

            canvasGo.AddComponent<GraphicRaycaster>();
            _canvasRoot = canvasGo.GetComponent<RectTransform>();

            BuildAllLayouts(_canvasRoot);
            _uiBuilt = true;
        }

        private void BuildAllLayouts(RectTransform root)
        {
            // Base atelier scene (back to front ordering — WallBg & Tablecloth shared behind Lobby and Shift)
            _alchemyTableLayout.Build(
                root,
                onOpenGrimoireClicked: OpenGrimoireModal,
                onCauldronClicked: OnBrewOrStrikeClicked,
                onTransmutePadClicked: OnTransmutationPadClicked,
                onIngredientChipClicked: OnIngredientClicked,
                onPinnedOrderClicked: OnPinnedOrderStripClicked);

            _timingBarLayout.Build(root, OnBrewOrStrikeClicked);

            _counterLayout.Build(
                root,
                onSwitchShiftScreen: SwitchShiftScreen,
                onBrewForOrder: OnBrewForCustomerOrder,
                onCustomerServed: OnShiftCustomerServed,
                onOpenCrownQuests: () => SetCrownQuestModalOpen(true),
                onCatClicked: OnCatFamiliarClicked);

            _formulaBarLayout.Build(
                root,
                onCycleFormulaClicked: OnCycleRecommendedRecipeClicked,
                onQuickBrewClicked: OnQuickBrewClicked,
                onResultPreviewClicked: OpenGrimoireModal);

            // Outside Main Menu / Shop Lobby Screen (Default entry view)
            _homeLobbyLayout.Build(
                root,
                onStartShiftClicked: OnStartOrResumeShiftClicked,
                onSelectDifficulty: OnSelectShiftDifficulty,
                onOpenStudioTab: OpenStudioModalTab,
                onOpenCrownQuests: () => SetCrownQuestModalOpen(true),
                onOpenGrimoire: OpenGrimoireModal,
                onOpenSettings: OpenSettingsModal,
                onToggleLanguage: OnToggleLanguageClicked,
                onToggleAudio: OnToggleAudioClicked,
                onLockedFeatureClicked: OnLockedFeatureClicked);

            // Compact Shift Top HUD + Shared Floating Toast Snackbar
            _hudLayout.Build(
                root,
                onQuickGrimoireClicked: OpenGrimoireModal,
                onPauseClicked: OpenPauseModal);

            _hudLayout.SetPerfBadgeVisible(_showPerfBadge);

            // Overlay Modals (directly under TinyAlchemistCanvas for deterministic path resolution)
            _crownQuestModalLayout.Build(root, OnClaimObjective);
            _grimoireModalLayout.Build(root, OnLoadRecipeFromGrimoire, ShowToast);
            _studioModalLayout.Build(root, Session, ShowToast, HandleSubModalStateChanged, GetSelectedHerbSeedId);
            _settingsModalLayout.Build(
                root,
                onClose: () => _settingsModalLayout.SetActive(false),
                onToggleAudio: OnToggleAudioClicked,
                onToggleBgm: OnToggleBgmClicked,
                onToggleLanguage: OnToggleLanguageClicked,
                onToggleFps: OnToggleFpsBadgeClicked,
                onResetSave: OnResetSaveClicked);
            _pauseModalLayout.Build(
                root,
                onResume: () => { },
                onOpenSettings: OpenSettingsModal,
                onCloseShopEarly: OnEndDayClicked,
                onReturnToLobby: ReturnToOutsideLobby);
            _daySummaryModalLayout.Build(
                root,
                onCollectPotion: OnCollectBrewedPotion,
                onGoServeAfterBrew: OnGoServeAfterBrew,
                onReturnToLobbyAfterSummary: ReturnToOutsideLobby,
                onStartNextShiftAfterSummary: OnStartNextShiftFromSummary);

            ApplyFlowAndScreenVisibility();
        }

        private void EnsureServicesExist()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                esGo.AddComponent<InputSystemUIInputModule>();
#else
                esGo.AddComponent<StandaloneInputModule>();
#endif
                if (Application.isPlaying) DontDestroyOnLoad(esGo);
            }

            if (ProceduralAudioService.Instance == null)
            {
                GameObject audioGo = new GameObject("ProceduralAudioService");
                audioGo.AddComponent<ProceduralAudioService>();
                if (Application.isPlaying) DontDestroyOnLoad(audioGo);
            }

            if (PlatformService.Instance == null)
            {
                GameObject platGo = new GameObject("PlatformService");
                platGo.AddComponent<PlatformService>();
                if (Application.isPlaying) DontDestroyOnLoad(platGo);
            }

            if (_canvasRoot != null)
            {
                UIVfxService vfx = UIVfxService.Instance != null ? UIVfxService.Instance : (GetComponent<UIVfxService>() ?? gameObject.AddComponent<UIVfxService>());
                vfx.Initialize(_canvasRoot, TinyUIFactory.DefaultFont);
            }
        }

        private void SubscribeGlobalEvents()
        {
            LocalizationService.OnLanguageChanged -= OnLanguageChanged;
            LocalizationService.OnLanguageChanged += OnLanguageChanged;

            if (PlatformService.Instance != null)
            {
                PlatformService.Instance.OnCloudSaveReceived -= HandleCloudSaveReceived;
                PlatformService.Instance.OnCloudSaveReceived += HandleCloudSaveReceived;
                PlatformService.Instance.OnPauseStateChanged -= HandlePlayablesPauseChanged;
                PlatformService.Instance.OnPauseStateChanged += HandlePlayablesPauseChanged;
            }
        }

        private void OnDestroy()
        {
            if (Session != null)
            {
                Session.OnStateChanged -= OnSessionStateChanged;
            }
            LocalizationService.OnLanguageChanged -= OnLanguageChanged;

            if (PlatformService.Instance != null)
            {
                PlatformService.Instance.OnCloudSaveReceived -= HandleCloudSaveReceived;
                PlatformService.Instance.OnPauseStateChanged -= HandlePlayablesPauseChanged;
            }
        }

        // Autosave when the app is backgrounded / loses focus / quits. Previously progress was only
        // saved on a few explicit actions (and on the YouTube Playables pause event), so closing the
        // window or switching apps on mobile / desktop mid-shift lost recent progress.
        private void SaveNow()
        {
            if (Session != null && Session.State != null)
            {
                SaveService.Save(Session.State, forceCloudSync: true);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveNow();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SaveNow();
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>
        /// Esc closes the top-most popup. With no popup open during a shift (and not mid-brew) it opens Pause.
        /// The day-summary / potion-result popup is left alone because it drives the serve flow.
        /// </summary>
        private void HandleEscapeKey()
        {
            if (_settingsModalLayout.IsOpen) { _settingsModalLayout.SetActive(false); return; }
            if (_crownQuestModalLayout.IsOpen) { SetCrownQuestModalOpen(false); return; }
            if (_grimoireModalLayout.IsOpen) { _grimoireModalLayout.SetActive(false); return; }
            if (_studioModalLayout.IsOpen) { _studioModalLayout.SetActive(false); return; }
            if (_pauseModalLayout.IsOpen) { _pauseModalLayout.SetActive(false); return; }

            if (_daySummaryModalLayout.IsOpen) return;
            if (_flowState == AppFlowState.ActiveShift && !_isBrewing)
            {
                OpenPauseModal();
            }
        }

        private void HandlePlayablesPauseChanged(bool paused)
        {
            if (paused && Session != null)
            {
                SaveService.Save(Session.State, forceCloudSync: true);
            }
        }

        private void Update()
        {
            if (Session == null || Session.State == null) return;

            bool isPaused = PlatformService.Instance != null && PlatformService.Instance.IsPaused;

            // Update FPS / Memory badge on a lightweight timer to avoid per-frame string allocations
            if (_showPerfBadge)
            {
                float dt = Time.unscaledDeltaTime;
                if (dt > 0.0001f)
                {
                    _fpsSmoothed = Mathf.Lerp(_fpsSmoothed, 1f / dt, Mathf.Clamp01(dt * 5f));
                }
                _perfUpdateTimer += dt;
                if (_perfUpdateTimer >= 0.45f)
                {
                    _perfUpdateTimer = 0f;
                    long memMb = Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L);
                    _hudLayout.UpdatePerfBadge(_fpsSmoothed, memMb);
                }
            }

            // Smoothly animate HUD gold/reputation count-up roll (unscaled so UI never snaps)
            _hudLayout.TickCounters(Time.unscaledDeltaTime);

            // Transient Toast Countdown -> Cleanly hide toast bar when done so gameplay stays uncluttered!
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f)
                {
                    _hudLayout.HideToastIfIdle();
                }
            }

            // Live orientation change detection (Portrait Mobile <-> Landscape Desktop)
            if (Application.isPlaying && !ResponsiveLayout.ForcedPortraitForTest.HasValue)
            {
                bool nowPortrait = Screen.width < Screen.height;
                if (nowPortrait != _lastWasPortrait)
                {
                    RebuildResponsiveUI(showLanguageToast: false);
                    return;
                }
            }

            SaveService.TickPendingCloudSave();

            if (isPaused) return;

            if (WasEscapePressedThisFrame())
            {
                HandleEscapeKey();
            }

            // Keyboard Shortcut (Space) for Cauldron Start / Strike (only on Active Shift Brewing Lab screen)
            bool spacePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                spacePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.Space))
            {
                spacePressed = true;
            }
#endif
            if (spacePressed && _flowState == AppFlowState.ActiveShift && _activeShiftScreen == ShiftScreen.Brewing && !IsAnyModalOpen())
            {
                OnBrewOrStrikeClicked();
            }

            // Oscillate Arcane Timing Needle while brewing (scaled by Shift Difficulty Mode!)
            if (_isBrewing)
            {
                int spoonLv = Session.GetUpgradeLevel(UpgradeType.StirringSpoon);
                float baseSpeed = Mathf.Max(0.75f, 1.42f - (spoonLv - 1) * 0.08f);
                float speed = baseSpeed * Session.GetShiftNeedleSpeedMultiplier();
                _needleNormalizedPos += _needleDirection * speed * Time.deltaTime;
                if (_needleNormalizedPos >= 1f)
                {
                    _needleNormalizedPos = 1f;
                    _needleDirection = -1;
                }
                else if (_needleNormalizedPos <= 0f)
                {
                    _needleNormalizedPos = 0f;
                    _needleDirection = 1;
                }
                _timingBarLayout.UpdateNeedlePosition(_needleNormalizedPos);
            }

            // Idle animations (Lobby showcase / Cat breathing / Cauldron glow bob)
            _homeLobbyLayout.TickIdleAnimations(Time.time);
            _alchemyTableLayout.TickIdleAnimations(Time.time, _isBrewing);
            _counterLayout.TickIdleAnimations(Time.time);

            // Customer Patience & Shift Quota Completion (ONLY ticks while Active Shift is live & unpaused!)
            if (_flowState == AppFlowState.ActiveShift && !IsAnyModalOpen())
            {
                if (Session.TickCustomerPatience(Time.deltaTime, out string rotatedMsg))
                {
                    if (!string.IsNullOrEmpty(rotatedMsg)) ShowToast(rotatedMsg, 3.5f);
                    if (_pinnedOrder != null && !Session.ActiveOrders.Contains(_pinnedOrder))
                    {
                        _pinnedOrder = Session.ActiveOrders.FirstOrDefault();
                    }
                    RefreshUIByFlags(StateChangeFlags.CustomerOrders);
                    if (Session.CurrentShift != null && Session.CurrentShift.IsShiftQuotaComplete)
                    {
                        OnEndDayClicked();
                    }
                }
                else
                {
                    _counterLayout.TickPatienceBars(Session);
                }
            }

            // Flush any deferred state refreshes triggered externally within the frame
            if (_pendingDirtyFlags != StateChangeFlags.None)
            {
                StateChangeFlags flags = _pendingDirtyFlags;
                _pendingDirtyFlags = StateChangeFlags.None;
                RefreshUIByFlags(flags);
            }
        }

        // =====================================================================
        // UI REFRESH ORCHESTRATION
        // =====================================================================

        public void RefreshAllUI()
        {
            RefreshUIByFlags(StateChangeFlags.All);
        }

        public void RefreshUIByFlags(StateChangeFlags flags)
        {
            if (Session == null || Session.State == null || !_uiBuilt) return;

            if ((flags & StateChangeFlags.Currencies) != 0)
            {
                _hudLayout.UpdateValues(Session);
                _homeLobbyLayout.Refresh(Session);
                _alchemyTableLayout.UpdateDecorTheme(Session.GetActiveDecorTheme());
                _alchemyTableLayout.UpdateProgressiveUnlocks(Session);
                _counterLayout.UpdateDockBadgesAndUnlocks(Session);

                int playablesScore = Session.State.reputation * 100 + Session.State.gold + Session.State.totalPotionsSold * 50;
                PlatformService.Instance?.SendScoreToPlayables(playablesScore);
            }

            if ((flags & StateChangeFlags.Ingredients) != 0)
            {
                ActiveCustomerOrder activeOrd = _pinnedOrder ?? Session.ActiveOrders.FirstOrDefault();
                RecipeDef suggested = Session.FindBestKnownRecipeForCustomer(activeOrd);
                _alchemyTableLayout.UpdateIngredientCounts(Session, _selectedIngA, _selectedIngB, suggested);
                _homeLobbyLayout.Refresh(Session);
            }

            if ((flags & StateChangeFlags.FormulaPreview) != 0)
            {
                RefreshFormulaAndGrimoirePreview();
            }

            if ((flags & (StateChangeFlags.CustomerOrders | StateChangeFlags.PotionShelf)) != 0)
            {
                _counterLayout.UpdateOrders(Session, ShowToast);
                _counterLayout.UpdateDockBadgesAndUnlocks(Session);
                RefreshFormulaAndGrimoirePreview();
            }

            if ((flags & StateChangeFlags.PotionShelf) != 0)
            {
                _counterLayout.UpdateShelf(Session, ShowToast);
                _counterLayout.UpdateDockBadgesAndUnlocks(Session);
            }

            if (_crownQuestModalLayout.IsOpen && (flags & StateChangeFlags.Objectives) != 0)
            {
                _crownQuestModalLayout.Refresh(Session);
            }

            if (_grimoireModalLayout.IsOpen)
            {
                _grimoireModalLayout.Refresh(Session);
            }

            if (_studioModalLayout.IsOpen)
            {
                _studioModalLayout.RefreshContent();
            }
        }

        private void RefreshFormulaAndGrimoirePreview()
        {
            IngredientDef defA = GameContentDatabase.GetIngredient(_selectedIngA) ?? GameContentDatabase.Ingredients[0];
            IngredientDef defB = GameContentDatabase.GetIngredient(_selectedIngB) ?? GameContentDatabase.Ingredients[4];
            RecipeDef matched = GameContentDatabase.FindMatchingRecipe(defA.id, defB.id);
            ActiveCustomerOrder activeOrd = _pinnedOrder ?? Session?.ActiveOrders?.FirstOrDefault();

            _formulaBarLayout.UpdateFormula(defA, defB, matched, Session, activeOrd);
            _alchemyTableLayout.UpdateDeskPreviewAndLiquid(defA, defB, matched, Session);
            _alchemyTableLayout.UpdatePinnedOrder(activeOrd, Session, matched);
            if (Session != null)
            {
                RecipeDef suggested = Session.FindBestKnownRecipeForCustomer(activeOrd);
                _alchemyTableLayout.UpdateIngredientCounts(Session, defA.id, defB.id, suggested);
            }
        }

        private void OnPinnedOrderStripClicked()
        {
            if (_isBrewing || Session == null || Session.ActiveOrders == null || Session.ActiveOrders.Count == 0) return;

            ActiveCustomerOrder target = _pinnedOrder != null && Session.ActiveOrders.Contains(_pinnedOrder)
                ? _pinnedOrder
                : Session.ActiveOrders[0];

            RecipeDef matchedCur = GameContentDatabase.FindMatchingRecipe(_selectedIngA, _selectedIngB);
            if (matchedCur != null && matchedCur.potionType == target.requestedType && Session.ActiveOrders.Count > 1)
            {
                // Already matched this order -> cycle to the next waiting customer!
                int idx = Session.ActiveOrders.IndexOf(target);
                target = Session.ActiveOrders[(idx + 1) % Session.ActiveOrders.Count];
                _pinnedOrder = target;
            }
            else
            {
                _pinnedOrder = target;
            }

            RecipeDef suggested = Session.FindBestKnownRecipeForCustomer(target);
            if (suggested != null)
            {
                _selectedIngA = suggested.ingredientA;
                _selectedIngB = suggested.ingredientB;
                bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                ShowToast(vi
                    ? $"Đã nạp công thức '{suggested.displayName}' cho đơn {target.requestedType}!"
                    : $"Loaded '{suggested.displayName}' for {target.requestedType} order!", 3.2f);
            }
            RefreshFormulaAndGrimoirePreview();
        }

        // =====================================================================
        // INTERACTION & GAMEPLAY HANDLERS
        // =====================================================================

        private void OnIngredientClicked(string ingredientId)
        {
            if (_isBrewing || Session == null) return;

            IngredientDef def = GameContentDatabase.GetIngredient(ingredientId);
            if (def == null) return;

            if (def.unlockChapter > Session.State.currentChapter)
            {
                ProceduralAudioService.Instance?.Play("burn");
                ShowToast($"[Locked] {def.displayName} unlocks in Chapter {def.unlockChapter}!", 3f);
                return;
            }

            bool isPortrait = ResponsiveLayout.IsPortrait;
            Vector2 bowlOrigin = new Vector2(0.50f, isPortrait ? 0.22f : 0.20f);
            Vector2 cauldronTarget = isPortrait ? new Vector2(0.39f, 0.46f) : new Vector2(0.49f, 0.40f);

            if (Session.GetIngredientCount(ingredientId) <= 0)
            {
                if (Session.TryBuyIngredient(ingredientId, 2, out string buyMsg))
                {
                    ProceduralAudioService.Instance?.Play("coin");
                    ShowToast(buyMsg);
                    UIVfxService.Instance?.SpawnFloatingText($"+2 {ShortName(def.displayName)}", bowlOrigin + new Vector2(0f, 0.05f), TinyAlchemistPalette.EmeraldSuccess, 18);
                }
                else
                {
                    ProceduralAudioService.Instance?.Play("burn");
                    ShowToast(buyMsg);
                }
                return;
            }

            ProceduralAudioService.Instance?.Play("pop");
            _selectedIngA = _selectedIngB;
            _selectedIngB = ingredientId;
            Session.AdvanceTutorialStepIfMatched(0, out _);

            Sprite ingSp = ProceduralArtService.GetIngredientIconSprite(def.iconStyle, def.primaryColor, def.secondaryColor);
            Color splashColor = def.primaryColor;
            UIVfxService.Instance?.SpawnFlyingIcon(ingSp, bowlOrigin, cauldronTarget, 92f, 0.34f, () =>
            {
                UIVfxService.Instance?.SpawnCauldronBubbles(cauldronTarget, splashColor, 5);
                if (_alchemyTableLayout.CauldronRect != null)
                {
                    TinyTween.PunchScale(_alchemyTableLayout.CauldronRect, 0.09f, 0.18f);
                }
            });
            RefreshFormulaAndGrimoirePreview();
        }

        private void OnBrewOrStrikeClicked()
        {
            if (Session == null) return;

            if (!_isBrewing)
            {
                if (!Session.CanBrew(_selectedIngA, _selectedIngB, out string reason))
                {
                    var avail = GameContentDatabase.Ingredients
                        .Where(i => i.unlockChapter <= Session.State.currentChapter && Session.GetIngredientCount(i.id) > 0)
                        .ToList();
                    if (avail.Count >= 2)
                    {
                        _selectedIngA = avail[0].id;
                        _selectedIngB = avail[1].id;
                        RefreshFormulaAndGrimoirePreview();
                    }
                    else if (Session.EnsureNoSoftlock(out string softMsg))
                    {
                        ShowToast(softMsg);
                        return;
                    }
                    else
                    {
                        ProceduralAudioService.Instance?.Play("burn");
                        ShowToast(reason);
                        return;
                    }
                }

                _isBrewing = true;
                _currentBrewStrikes.Clear();
                _timingBarLayout.ResetStrikePips();
                _needleNormalizedPos = 0.12f;
                _needleDirection = 1;
                ProceduralAudioService.Instance?.Play("pop", 1.0f);
                bool viStart = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                _timingBarLayout.SetPrompt(viStart
                    ? $"Nhịp 1/{RequiredStrikesPerBrew}: Bấm khi kim vào ô hồng Sparkle!"
                    : $"Strike 1/{RequiredStrikesPerBrew}: Tap when needle hits Pink Sparkle!");
                _alchemyTableLayout.SetBrewButtonText(viStart ? "NHỊP (1/3)" : "STRIKE (1/3)");
                return;
            }

            float strikePos = _needleNormalizedPos;
            _currentBrewStrikes.Add(strikePos);
            int strikeIdx = _currentBrewStrikes.Count;
            int hitSlot = CraftingSystem.GetSlotIndexFromNormalizedPosition(strikePos);
            TimingSlotType slotType = CraftingSystem.GetSlotType(hitSlot);
            float comboPitch = 1.0f + (strikeIdx - 1) * 0.12f;
            bool pMode = ResponsiveLayout.IsPortrait;
            Vector2 needleAnchor = new Vector2(Mathf.Lerp(pMode ? 0.14f : 0.34f, pMode ? 0.86f : 0.66f, strikePos), pMode ? 0.62f : 0.64f);
            Vector2 strikeTextAnchor = new Vector2(0.50f, pMode ? 0.56f : 0.56f);
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;

            if (slotType == TimingSlotType.Sparkle)
            {
                ProceduralAudioService.Instance?.Play("sparkle", comboPitch);
                bool bullseye = hitSlot == CraftingSystem.CenterSparkleSlot;
                string txt = bullseye
                    ? (vi ? "HOÀN HẢO!" : "PERFECT!")
                    : (vi ? "CHUẨN SPARKLE!" : "SPARKLE HIT!");
                UIVfxService.Instance?.SpawnFloatingText(txt, strikeTextAnchor, TinyAlchemistPalette.PotionGlowPink, bullseye ? 24 : 21);
                UIVfxService.Instance?.SpawnSparkleBurst(needleAnchor, bullseye ? TinyAlchemistPalette.GoldCoin : TinyAlchemistPalette.PotionMagenta, bullseye ? 14 : 9);
                TinyTween.ShakeRect(_timingBarLayout.Root, bullseye ? 6f : 4f, 0.12f);
                if (_alchemyTableLayout.CauldronRect != null) TinyTween.PunchScale(_alchemyTableLayout.CauldronRect, 0.12f, 0.20f);
            }
            else if (slotType == TimingSlotType.Overheat)
            {
                ProceduralAudioService.Instance?.Play("burn", 0.92f);
                UIVfxService.Instance?.SpawnFloatingText(vi ? "QUÁ NHIỆT!" : "OVERHEAT!", strikeTextAnchor, TinyAlchemistPalette.CrimsonGem, 22);
                UIVfxService.Instance?.SpawnCauldronBubbles(needleAnchor, TinyAlchemistPalette.CrimsonGem, 6);
                TinyTween.ShakeRect(_timingBarLayout.Root, 10f, 0.18f);
            }
            else
            {
                ProceduralAudioService.Instance?.Play("pop", comboPitch);
                UIVfxService.Instance?.SpawnFloatingText(vi ? "Nhịp Ổn" : "Warm Hit", strikeTextAnchor, TinyAlchemistPalette.TextCreamLight, 19);
                UIVfxService.Instance?.SpawnCauldronBubbles(needleAnchor, TinyAlchemistPalette.PanelLavender, 4);
            }

            _timingBarLayout.PunchSlot(hitSlot);
            _timingBarLayout.SetStrikePipResult(strikeIdx - 1, slotType, hitSlot == CraftingSystem.CenterSparkleSlot);

            if (_currentBrewStrikes.Count < RequiredStrikesPerBrew)
            {
                int nextNum = _currentBrewStrikes.Count + 1;
                string zoneTag = hitSlot == CraftingSystem.CenterSparkleSlot
                    ? (vi ? "HOÀN HẢO!" : "BULLSEYE!")
                    : (slotType == TimingSlotType.Sparkle
                        ? "SPARKLE!"
                        : (slotType == TimingSlotType.Overheat ? (vi ? "QUÁ NHIỆT!" : "OVERHEAT!") : (vi ? "Ổn" : "Warm Hit")));
                _timingBarLayout.SetPrompt(vi
                    ? $"{zoneTag} — Nhịp {nextNum}/{RequiredStrikesPerBrew}!"
                    : $"{zoneTag} — Now Strike {nextNum}/{RequiredStrikesPerBrew}!");
                _alchemyTableLayout.SetBrewButtonText(vi
                    ? $"NHỊP ({nextNum}/{RequiredStrikesPerBrew})"
                    : $"STRIKE ({nextNum}/{RequiredStrikesPerBrew})");
                return;
            }

            _isBrewing = false;
            CraftedPotion crafted = Session.CompleteBrew(_selectedIngA, _selectedIngB, _currentBrewStrikes, out string feedback);
            _currentBrewStrikes.Clear();
            _timingBarLayout.ResetStrikePips();
            _timingBarLayout.SetPrompt(LocalizationService.Get("hud.strike_prompt", "Hit the Pink Sparkle Zone 3x when Brewing!"));
            _alchemyTableLayout.SetBrewButtonText(LocalizationService.Get("hud.tap_brew", "TAP TO BREW"));

            if (crafted != null)
            {
                Vector2 cauldronPos = ResponsiveLayout.IsPortrait ? new Vector2(0.39f, 0.48f) : new Vector2(0.49f, 0.41f);
                bool grandCelebrate = crafted.qualityScore >= 80 || crafted.isNewDiscovery || crafted.isPersonalRecord;
                ProceduralAudioService.Instance?.Play(crafted.qualityScore >= 70 ? "fanfare" : "sparkle");
                UIVfxService.Instance?.SpawnCauldronBubbles(cauldronPos, _alchemyTableLayout.GetCauldronLiquidColor(), 10);
                if (grandCelebrate)
                {
                    UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.GoldCoin, 0.24f, 0.14f);
                    UIVfxService.Instance?.SpawnConfettiBurst(new Vector2(0.50f, 0.52f), 26);
                }
                else
                {
                    UIVfxService.Instance?.SpawnSparkleBurst(cauldronPos + new Vector2(0f, 0.05f), _alchemyTableLayout.GetCauldronLiquidColor(), 10);
                }
                ShowToast(feedback, 5.5f);
                SaveService.Save(Session.State);
                RefreshAllUI();
                bool hasWaitingCustomer = _flowState == AppFlowState.ActiveShift && Session.ActiveOrders.Count > 0;
                _daySummaryModalLayout.ShowPotionResult(crafted, hasWaitingCustomer);
            }
            else
            {
                ProceduralAudioService.Instance?.Play("burn");
                ShowToast(feedback, 4f);
                RefreshAllUI();
            }
        }

        private void OnQuickBrewClicked()
        {
            if (_isBrewing || Session == null) return;

            CraftedPotion quickPot = Session.TryQuickBrewFormula(_selectedIngA, _selectedIngB, out string msg);
            if (quickPot != null)
            {
                ProceduralAudioService.Instance?.Play("fanfare");
                UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.ArcaneCyan, 0.20f, 0.12f);
                UIVfxService.Instance?.SpawnFloatingText($"QUICK BREW ({quickPot.qualityScore}/100)!", new Vector2(0.50f, 0.46f), TinyAlchemistPalette.ArcaneCyan, 20);
                UIVfxService.Instance?.SpawnCauldronBubbles(new Vector2(0.50f, 0.28f), _alchemyTableLayout.GetCauldronLiquidColor(), 8);
                UIVfxService.Instance?.SpawnSparkleBurst(new Vector2(0.50f, 0.36f), TinyAlchemistPalette.GoldCoin, 12);
                ShowToast($"Quick-Brewed: {msg}", 5f);
                SaveService.Save(Session.State);
                RefreshAllUI();
                bool hasWaitingCustomer = _flowState == AppFlowState.ActiveShift && Session.ActiveOrders.Count > 0;
                _daySummaryModalLayout.ShowPotionResult(quickPot, hasWaitingCustomer);
            }
            else
            {
                ProceduralAudioService.Instance?.Play("burn");
                ShowToast(msg, 4.5f);
            }
        }

        private void OnTransmutationPadClicked()
        {
            if (_isBrewing)
            {
                OnBrewOrStrikeClicked();
                return;
            }
            if (Session == null) return;

            if (Session.TryTransmuteOrEnchantOnPad(out string msg))
            {
                Vector2 padVfx = ResponsiveLayout.IsPortrait ? new Vector2(0.80f, 0.48f) : new Vector2(0.82f, 0.44f);
                ProceduralAudioService.Instance?.Play("fanfare");
                ShowToast(msg, 5.5f);
                UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.ArcaneCyan, 0.22f, 0.14f);
                UIVfxService.Instance?.SpawnFloatingText("ARCANE TRANSMUTE!", padVfx + new Vector2(0f, 0.06f), TinyAlchemistPalette.ArcaneCyan, 20);
                UIVfxService.Instance?.SpawnSparkleBurst(padVfx, TinyAlchemistPalette.ArcaneCyan, 14);
                SaveService.Save(Session.State);
                RefreshAllUI();
            }
            else
            {
                ProceduralAudioService.Instance?.Play("click");
                ShowToast(msg, 4.5f);
            }
        }

        private void OnCycleRecommendedRecipeClicked()
        {
            if (_isBrewing || Session == null) return;
            ProceduralAudioService.Instance?.Play("click");

            var craftable = GameContentDatabase.Recipes.Where(r =>
                Session.GetIngredientCount(r.ingredientA) > 0 &&
                Session.GetIngredientCount(r.ingredientB) > 0).ToList();

            if (craftable.Count > 0)
            {
                int curIdx = craftable.FindIndex(r =>
                    (r.ingredientA == _selectedIngA && r.ingredientB == _selectedIngB) ||
                    (r.ingredientA == _selectedIngB && r.ingredientB == _selectedIngA));
                var pick = craftable[(curIdx + 1) % craftable.Count];
                _selectedIngA = pick.ingredientA;
                _selectedIngB = pick.ingredientB;
                ShowToast($"Selected formula: {pick.displayName} ({pick.ingredientA} + {pick.ingredientB})");
            }
            else
            {
                if (Session.EnsureNoSoftlock(out string msg) && !string.IsNullOrEmpty(msg))
                {
                    ShowToast(msg);
                }
            }

            RefreshFormulaAndGrimoirePreview();
        }

        private void OnCatFamiliarClicked()
        {
            if (Session == null) return;
            if (Session.FeedFamiliar(out string msg))
            {
                Vector2 catVfx = ResponsiveLayout.IsPortrait ? new Vector2(0.24f, 0.80f) : new Vector2(0.22f, 0.79f);
                ProceduralAudioService.Instance?.Play("purr");
                ShowToast($"{msg}  |  {Session.GetFamiliarPerkSummary()}", 5.5f);
                UIVfxService.Instance?.SpawnHeartBurst(catVfx, 7);
                UIVfxService.Instance?.SpawnFloatingText($"Purr~ Lv.{Session.GetFamiliarPerkTier()}!", catVfx + new Vector2(0f, 0.04f), TinyAlchemistPalette.PotionGlowPink, 19);
                SaveService.Save(Session.State);
                RefreshUIByFlags(StateChangeFlags.Currencies | StateChangeFlags.Objectives);
            }
            else
            {
                ProceduralAudioService.Instance?.Play("click");
                ShowToast(msg, 3.5f);
            }
        }

        private void OnEndDayClicked()
        {
            if (Session == null) return;
            CancelActiveBrewIfNeeded();

            DayEndSummaryReport report = Session.CompleteCurrentShiftAndAdvanceDay(out string summaryMessage);
            _pinnedOrder = null;
            SaveService.Save(Session.State, forceCloudSync: true);
            RefreshAllUI();
            ProceduralAudioService.Instance?.Play("fanfare");

            if (report != null)
            {
                if (report.shiftStarsEarned >= 2)
                {
                    UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.GoldCoin, 0.24f, 0.14f);
                    UIVfxService.Instance?.SpawnConfettiBurst(new Vector2(0.50f, 0.56f), 26);
                }
                _toastTimer = 0f;
                _hudLayout.HideToastIfIdle();
                _daySummaryModalLayout.ShowDaySummary(report);
            }
        }

        private void OnSelectShiftDifficulty(ShiftDifficultyMode mode)
        {
            if (Session == null) return;
            Session.SetPreferredDifficulty(mode);
            SaveService.Save(Session.State);
            _homeLobbyLayout.Refresh(Session);
        }

        private void OnLockedFeatureClicked(StudioFeatureId feature)
        {
            bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
            string req = GameSessionManager.GetFeatureUnlockRequirementText(feature, vi);
            ShowToast(vi ? $"Tính năng chưa mở — {req} để sử dụng!" : $"Feature Locked — {req} to unlock!", 3.5f);
        }

        private void OnBrewForCustomerOrder(ActiveCustomerOrder order)
        {
            if (Session == null) return;
            _pinnedOrder = order;
            if (order != null)
            {
                RecipeDef suggested = Session.FindBestKnownRecipeForCustomer(order);
                if (suggested != null)
                {
                    _selectedIngA = suggested.ingredientA;
                    _selectedIngB = suggested.ingredientB;
                    bool vi = LocalizationService.CurrentLanguage == GameLanguage.Vietnamese;
                    ShowToast(vi
                        ? $"Đã nạp gợi ý '{suggested.displayName}' cho đơn {order.requestedType}!"
                        : $"Loaded suggested '{suggested.displayName}' for {order.requestedType} order!", 3.5f);
                }
            }
            SwitchShiftScreen(ShiftScreen.Brewing);
        }

        private void OnShiftCustomerServed()
        {
            if (Session == null) return;
            if (_pinnedOrder != null && !Session.ActiveOrders.Contains(_pinnedOrder))
            {
                _pinnedOrder = Session.ActiveOrders.FirstOrDefault();
            }
            SaveService.Save(Session.State);
            RefreshAllUI();

            if (Session.CurrentShift != null && Session.CurrentShift.IsShiftQuotaComplete)
            {
                OnEndDayClicked();
            }
        }

        private void OpenPauseModal()
        {
            if (Session == null) return;
            _pauseModalLayout.Open(Session);
        }

        private void OnCollectBrewedPotion()
        {
            _daySummaryModalLayout.Hide();
            RefreshAllUI();
        }

        private void OnGoServeAfterBrew()
        {
            _daySummaryModalLayout.Hide();
            if (_flowState == AppFlowState.ActiveShift)
            {
                SwitchShiftScreen(ShiftScreen.Counter);
            }
            else
            {
                RefreshAllUI();
            }
        }

        private void OnStartNextShiftFromSummary()
        {
            _daySummaryModalLayout.Hide();
            OnStartOrResumeShiftClicked();
        }

        private void OnClaimObjective(string objId)
        {
            if (Session == null) return;
            if (Session.TryClaimObjective(objId, out string rewardSummary))
            {
                ProceduralAudioService.Instance?.Play("fanfare");
                UIVfxService.Instance?.PlayScreenFlash(TinyAlchemistPalette.GoldCoin, 0.24f, 0.14f);
                UIVfxService.Instance?.SpawnConfettiBurst(new Vector2(0.50f, 0.52f), 26);
                Sprite coinSp = ProceduralArtService.GetUiIconSprite("ui_coin");
                UIVfxService.Instance?.SpawnFlyingIcon(coinSp, new Vector2(0.50f, 0.50f), new Vector2(0.08f, 0.94f), 80f, 0.45f);
                ShowToast(rewardSummary, 4.5f);
                SaveService.Save(Session.State);
                RefreshAllUI();
                _crownQuestModalLayout.Refresh(Session);
            }
            else
            {
                ProceduralAudioService.Instance?.Play("burn");
                ShowToast(rewardSummary, 3f);
            }
        }

        private void OnLoadRecipeFromGrimoire(RecipeDef recipe)
        {
            if (recipe == null) return;
            _selectedIngA = recipe.ingredientA;
            _selectedIngB = recipe.ingredientB;
            _grimoireModalLayout.SetActive(false);
            if (_flowState == AppFlowState.ActiveShift)
            {
                SwitchShiftScreen(ShiftScreen.Brewing);
            }
            else
            {
                RefreshFormulaAndGrimoirePreview();
            }
            ShowToast($"Loaded formula: {recipe.displayName}!", 3.5f);
        }

        private void OpenGrimoireModal()
        {
            if (Session == null) return;
            _grimoireModalLayout.SetActive(true);
            _grimoireModalLayout.Refresh(Session);
        }

        private void OpenStudioModalTab(int tabIndex)
        {
            if (Session == null) return;
            _studioModalLayout.OpenTab(tabIndex);
        }

        private void OpenSettingsModal()
        {
            _settingsModalLayout.SetActive(true);
        }

        private void HandleSubModalStateChanged()
        {
            if (Session != null) SaveService.Save(Session.State);
            RefreshAllUI();
        }

        private void OnToggleAudioClicked()
        {
            if (PlatformService.Instance != null)
            {
                bool nextMuted = !PlatformService.Instance.IsAudioMuted;
                PlatformService.Instance.SetMuted(nextMuted);
                ShowToast(nextMuted ? "Audio Muted" : "Audio Enabled", 2.5f);
            }
            else
            {
                bool nextMuted = AudioListener.volume > 0.001f;
                AudioListener.volume = nextMuted ? 0f : 1f;
                ShowToast(nextMuted ? "Audio Muted" : "Audio Enabled", 2.5f);
            }
            _homeLobbyLayout.Refresh(Session);
        }

        private void OnToggleBgmClicked()
        {
            var audio = ProceduralAudioService.Instance;
            if (audio == null) return;
            bool nextEnabled = !audio.IsBgmEnabled;
            audio.SetBgmEnabled(nextEnabled);
            ShowToast(nextEnabled ? "Cozy Lullaby BGM Enabled" : "BGM Paused", 2.5f);
        }

        private void OnToggleLanguageClicked()
        {
            LocalizationService.ToggleLanguage();
        }

        private void OnToggleFpsBadgeClicked()
        {
            _showPerfBadge = !_showPerfBadge;
            _hudLayout.SetPerfBadgeVisible(_showPerfBadge);
            ShowToast(_showPerfBadge ? "Perf Badge Visible" : "Perf Badge Hidden", 2.5f);
        }

        private void OnResetSaveClicked()
        {
            if (Session == null) return;
            SaveService.ClearSave();
            Session.StartNewGame();
            Session.EnsureGardenAndDecorInitialized(true);
            _selectedIngA = "sun_rose";
            _selectedIngB = "pink_pouch";
            _pinnedOrder = null;
            CancelActiveBrewIfNeeded();
            _settingsModalLayout.SetActive(false);
            _pauseModalLayout.SetActive(false);
            _flowState = AppFlowState.MainMenuLobby;
            _activeShiftScreen = ShiftScreen.Counter;
            SaveService.Save(Session.State, forceCloudSync: true);
            ApplyFlowAndScreenVisibility();
            RefreshAllUI();
            ProceduralAudioService.Instance?.Play("sparkle");
            ShowToast("Started a Fresh Alchemist Journey (Day 1)!", 4.5f);
        }

        private void OnLanguageChanged()
        {
            RebuildResponsiveUI(showLanguageToast: true);
        }

        private void RebuildResponsiveUI(bool showLanguageToast)
        {
            bool keepSettingsOpen = _settingsModalLayout.IsOpen;
            bool keepCrownOpen = _crownQuestModalLayout.IsOpen;
            bool keepGrimoireOpen = _grimoireModalLayout.IsOpen;
            bool keepStudioOpen = _studioModalLayout.IsOpen;
            bool keepPauseOpen = _pauseModalLayout.IsOpen;

            if (_uiBuilt)
            {
                _uiBuilt = false;
                EnsureCanvasAndLayoutsBuilt();
                EnsureServicesExist();
            }

            RefreshAllUI();

            if (keepSettingsOpen) _settingsModalLayout.SetActive(true);
            else if (keepCrownOpen) SetCrownQuestModalOpen(true);
            else if (keepGrimoireOpen) OpenGrimoireModal();
            else if (keepStudioOpen) _studioModalLayout.SetActive(true);
            else if (keepPauseOpen) _pauseModalLayout.Open(Session);

            if (showLanguageToast)
            {
                ShowToast(LocalizationService.CurrentLanguage == GameLanguage.Vietnamese
                    ? "Ngôn ngữ: Tiếng Việt!"
                    : "Language: English!", 3f);
            }
        }

        private void HandleCloudSaveReceived(string rawJson)
        {
            if (Session == null || string.IsNullOrEmpty(rawJson)) return;
            SaveDataV1 migrated = SaveService.DeserializeAndMigrate(rawJson, out _);
            if (migrated != null)
            {
                Session.LoadFromSaveData(migrated);
                RefreshAllUI();
                ShowToast("Cloud save synced!", 3.5f);
            }
        }

        private void OnSessionStateChanged()
        {
            _pendingDirtyFlags |= StateChangeFlags.All;
        }

        // =====================================================================
        // HELPERS
        // =====================================================================

        private string GetSelectedHerbSeedId()
        {
            IngredientDef a = GameContentDatabase.GetIngredient(_selectedIngA);
            if (a != null && a.category == IngredientCategory.Herb && Session.GetIngredientCount(a.id) > 0)
            {
                return a.id;
            }
            IngredientDef b = GameContentDatabase.GetIngredient(_selectedIngB);
            if (b != null && b.category == IngredientCategory.Herb && Session.GetIngredientCount(b.id) > 0)
            {
                return b.id;
            }
            return string.Empty;
        }

        private bool IsAnyModalOpen()
        {
            return _crownQuestModalLayout.IsOpen ||
                   _grimoireModalLayout.IsOpen ||
                   _studioModalLayout.IsOpen ||
                   _settingsModalLayout.IsOpen ||
                   _pauseModalLayout.IsOpen ||
                   _daySummaryModalLayout.IsOpen;
        }

        private string GetDefaultGuideBannerText()
        {
            if (Session?.State == null) return "Ready to brew!";
            if (Session.State.tutorialStep == 0)
                return LocalizationService.Get("tut.step1");
            if (Session.State.tutorialStep == 1)
                return LocalizationService.Get("tut.step2");
            if (Session.State.tutorialStep == 2)
                return LocalizationService.Get("tut.step3");

            var mod = Session.GetCurrentDailyModifier();
            if (mod != null)
            {
                return $"{mod.title}: {mod.description}  |  RP: {Session.State.researchPoints}";
            }
            return LocalizationService.Get("hud.default_tip", "Tip: Combine ingredients in the 3 bowls & hit the Pink Sparkle tiles on the Timing Bar!");
        }

        private static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            int idx = full.IndexOf(' ');
            if (idx > 0 && idx < full.Length - 1) return full.Substring(idx + 1);
            return full;
        }
    }
}
