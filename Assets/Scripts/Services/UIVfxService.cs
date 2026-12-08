using System;
using System.Collections.Generic;
using TinyAlchemist.Config;
using UnityEngine;
using UnityEngine.UI;

namespace TinyAlchemist.Services
{
    /// <summary>
    /// Object-pooled 2D UI VFX & Game-Feel manager (craft-game-floors VFX + Game Feel floors):
    /// - Ambient twilight dust/magic motes so the apothecary feels inhabited
    /// - Pooled palette-tinted bubble, sparkle, heart & celebration confetti sprite bursts
    /// - Parabolic flying-icon arcs (ingredients into cauldron, gold coins to HUD)
    /// - Unscaled full-screen milestone flash & floating feedback pills
    /// Zero GC allocations during gameplay and zero broken WebGL Unicode emojis.
    /// </summary>
    public class UIVfxService : MonoBehaviour
    {
        public static UIVfxService Instance { get; private set; }

        private sealed class ActiveParticle
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 AnchorPos;
            public Vector2 Velocity;
            public float Gravity;
            public float SpinSpeed;
            public float Elapsed;
            public float Lifetime;
            public float StartScale;
            public Color BaseColor;
        }

        private sealed class AmbientMote
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 BaseAnchor;
            public float Phase;
            public float Speed;
            public float DriftX;
            public float DriftY;
            public float BaseAlpha;
        }

        private RectTransform _vfxRoot;
        private Font _font;
        private Image _flashOverlay;
        private float _flashElapsed;
        private float _flashDuration;
        private float _flashPeakAlpha;
        private Color _flashColor;

        private Sprite _bubbleSprite;
        private Sprite _starSprite;
        private Sprite _heartSprite;

        private readonly Queue<RectTransform> _floatingTextPool = new Queue<RectTransform>();
        private readonly Queue<RectTransform> _particlePool = new Queue<RectTransform>();
        private readonly Queue<RectTransform> _flyingIconPool = new Queue<RectTransform>();
        private readonly List<ActiveParticle> _activeParticles = new List<ActiveParticle>(48);
        private readonly List<AmbientMote> _ambientMotes = new List<AmbientMote>(16);

        // Safety net: pooled flying icons / floating texts that never receive their tween-complete
        // callback (cancelled tween, destroyed host...) are force-hidden after their lifetime expires,
        // so a coin / ingredient icon can never stay stuck on screen.
        private struct TimedPooledItem
        {
            public RectTransform Rect;
            public float ExpireAt;
            public bool IsIcon;
        }
        private readonly List<TimedPooledItem> _timedPooled = new List<TimedPooledItem>(16);

        public int ActiveParticleCount => _activeParticles.Count;

        private void RegisterTimedPooled(RectTransform rt, float lifetime, bool isIcon)
        {
            _timedPooled.Add(new TimedPooledItem
            {
                Rect = rt,
                ExpireAt = Time.unscaledTime + lifetime + 0.6f,
                IsIcon = isIcon
            });
        }

        /// <summary>Returns true if the item was still tracked (i.e. not already swept by the safety net).</summary>
        private bool UnregisterTimedPooled(RectTransform rt)
        {
            for (int i = _timedPooled.Count - 1; i >= 0; i--)
            {
                if (_timedPooled[i].Rect == rt)
                {
                    _timedPooled.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private void SweepExpiredPooled()
        {
            if (_timedPooled.Count == 0) return;
            float now = Time.unscaledTime;
            for (int i = _timedPooled.Count - 1; i >= 0; i--)
            {
                TimedPooledItem item = _timedPooled[i];
                if (item.Rect == null)
                {
                    _timedPooled.RemoveAt(i);
                    continue;
                }
                if (now < item.ExpireAt) continue;

                item.Rect.gameObject.SetActive(false);
                if (item.IsIcon) _flyingIconPool.Enqueue(item.Rect);
                else _floatingTextPool.Enqueue(item.Rect);
                _timedPooled.RemoveAt(i);
            }
        }

        public void Initialize(RectTransform canvasRoot, Font defaultFont)
        {
            Instance = this;
            _font = defaultFont;
            if (_vfxRoot != canvasRoot)
            {
                _floatingTextPool.Clear();
                _particlePool.Clear();
                _flyingIconPool.Clear();
                _timedPooled.Clear();
                _activeParticles.Clear();
                _ambientMotes.Clear();
                _flashOverlay = null;
            }

            Transform existing = canvasRoot.Find("VfxOverlayLayer");
            if (existing != null)
            {
                _vfxRoot = existing as RectTransform;
            }
            else
            {
                GameObject layerGo = new GameObject("VfxOverlayLayer", typeof(RectTransform));
                layerGo.transform.SetParent(canvasRoot, false);
                _vfxRoot = layerGo.GetComponent<RectTransform>();
                _vfxRoot.anchorMin = Vector2.zero;
                _vfxRoot.anchorMax = Vector2.one;
                _vfxRoot.offsetMin = Vector2.zero;
                _vfxRoot.offsetMax = Vector2.zero;
            }

            _bubbleSprite = ProceduralArtService.GetCircleSprite("vfx_bubble_orb", 48, Color.white, Color.clear, 0);
            _starSprite = ProceduralArtService.GetUiIconSprite("ui_star_full") ?? _bubbleSprite;
            _heartSprite = ProceduralArtService.GetUiIconSprite("heart_v1_full") ?? _bubbleSprite;

            EnsureFlashOverlay();
            if (Application.isPlaying && _ambientMotes.Count == 0)
            {
                SpawnAmbientMotes(12);
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || _vfxRoot == null) return;
            float dt = Time.unscaledDeltaTime;

            SweepExpiredPooled();

            // 1. Update full-screen palette flash (OutCubic fade, unscaled)
            if (_flashOverlay != null && _flashDuration > 0f)
            {
                _flashElapsed += dt;
                float t = Mathf.Clamp01(_flashElapsed / _flashDuration);
                float inv = 1f - t;
                float easedAlpha = _flashPeakAlpha * (inv * inv * inv);
                _flashOverlay.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, easedAlpha);
                if (t >= 1f)
                {
                    _flashDuration = 0f;
                    _flashOverlay.gameObject.SetActive(false);
                }
            }

            // 2. Update pooled burst particles (shrink cleanly to 0 over lifetime)
            for (int i = _activeParticles.Count - 1; i >= 0; i--)
            {
                var p = _activeParticles[i];
                if (p.Rect == null)
                {
                    _activeParticles.RemoveAt(i);
                    continue;
                }

                p.Elapsed += dt;
                float t = Mathf.Clamp01(p.Elapsed / Mathf.Max(0.05f, p.Lifetime));
                p.Velocity.y -= p.Gravity * dt;
                p.AnchorPos += p.Velocity * dt;

                p.Rect.anchorMin = p.AnchorPos;
                p.Rect.anchorMax = p.AnchorPos;
                p.Rect.anchoredPosition = Vector2.zero;

                // Size-over-lifetime shrinks cleanly to zero so particles never pop out
                float scaleCurve = t < 0.18f ? Mathf.Lerp(0.35f, 1.0f, t / 0.18f) : Mathf.Lerp(1.0f, 0f, (t - 0.18f) / 0.82f);
                float s = p.StartScale * scaleCurve;
                p.Rect.localScale = new Vector3(s, s, 1f);
                if (Mathf.Abs(p.SpinSpeed) > 0.1f)
                {
                    p.Rect.Rotate(0f, 0f, p.SpinSpeed * dt);
                }
                if (p.Img != null)
                {
                    Color c = p.BaseColor;
                    c.a = p.BaseColor.a * (1f - t * t);
                    p.Img.color = c;
                }

                if (t >= 1f)
                {
                    p.Rect.gameObject.SetActive(false);
                    _particlePool.Enqueue(p.Rect);
                    _activeParticles.RemoveAt(i);
                }
            }

            // 3. Gently drift ambient twilight apothecary motes
            float now = Time.unscaledTime;
            for (int i = 0; i < _ambientMotes.Count; i++)
            {
                var m = _ambientMotes[i];
                if (m.Rect == null) continue;
                float x = m.BaseAnchor.x + Mathf.Sin(now * m.Speed + m.Phase) * m.DriftX;
                float y = m.BaseAnchor.y + Mathf.Cos(now * m.Speed * 0.72f + m.Phase) * m.DriftY;
                m.Rect.anchorMin = new Vector2(x, y);
                m.Rect.anchorMax = new Vector2(x, y);
                m.Rect.anchoredPosition = Vector2.zero;
                if (m.Img != null)
                {
                    float twinkle = 0.55f + 0.45f * Mathf.Sin(now * (m.Speed * 1.6f) + m.Phase * 2f);
                    Color c = m.Img.color;
                    c.a = m.BaseAlpha * twinkle;
                    m.Img.color = c;
                }
            }
        }

        public void PlayScreenFlash(Color tint, float peakAlpha = 0.26f, float duration = 0.14f)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;
            EnsureFlashOverlay();
            if (_flashOverlay == null) return;

            _flashColor = tint;
            _flashPeakAlpha = Mathf.Clamp(peakAlpha, 0.05f, 0.55f);
            _flashDuration = Mathf.Max(0.05f, duration);
            _flashElapsed = 0f;
            _flashOverlay.color = new Color(tint.r, tint.g, tint.b, _flashPeakAlpha);
            _flashOverlay.gameObject.SetActive(true);
            _flashOverlay.transform.SetAsLastSibling();
        }

        public void SpawnFloatingText(string text, Vector2 normalizedAnchorPos, Color textColor, int fontSize = 20)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;

            RectTransform item = GetOrCreatePooledText();
            item.gameObject.SetActive(true);
            item.SetAsLastSibling();
            item.anchorMin = normalizedAnchorPos;
            item.anchorMax = normalizedAnchorPos;

            Text label = item.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = text;
                label.color = textColor;
                label.fontSize = fontSize;
            }

            CanvasGroup cg = item.GetComponent<CanvasGroup>();
            RegisterTimedPooled(item, 0.90f, false);
            TinyTween.FloatAndFade(item, cg, Vector2.zero, new Vector2(0f, 68f), 0.90f, () =>
            {
                if (item != null && UnregisterTimedPooled(item))
                {
                    item.gameObject.SetActive(false);
                    _floatingTextPool.Enqueue(item);
                }
            });
        }

        public void SpawnCauldronBubbles(Vector2 normalizedOrigin, Color bubbleColor, int count = 6)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;
            Color bright = Color.Lerp(bubbleColor, TinyAlchemistPalette.PotionGlowPink, 0.35f);
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = new Vector2(UnityEngine.Random.Range(-0.05f, 0.05f), UnityEngine.Random.Range(-0.015f, 0.02f));
                Vector2 vel = new Vector2(UnityEngine.Random.Range(-0.05f, 0.05f), UnityEngine.Random.Range(0.11f, 0.22f));
                SpawnParticle(_bubbleSprite, normalizedOrigin + jitter, vel, 0.06f, 0f,
                    UnityEngine.Random.Range(0.45f, 0.72f), UnityEngine.Random.Range(0.55f, 1.05f),
                    i % 3 == 0 ? TinyAlchemistPalette.TextCreamLight : bright);
            }
        }

        public void SpawnSparkleBurst(Vector2 normalizedOrigin, Color primaryColor, int count = 10)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                float speed = UnityEngine.Random.Range(0.12f, 0.26f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * speed * 0.72f, Mathf.Sin(angle) * speed + 0.04f);
                Color col = i % 2 == 0 ? primaryColor : TinyAlchemistPalette.GoldCoin;
                SpawnParticle(_starSprite, normalizedOrigin, vel, 0.18f, UnityEngine.Random.Range(-180f, 180f),
                    UnityEngine.Random.Range(0.36f, 0.62f), UnityEngine.Random.Range(0.65f, 1.15f), col);
            }
        }

        public void SpawnHeartBurst(Vector2 normalizedOrigin, int count = 6)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = new Vector2(UnityEngine.Random.Range(-0.04f, 0.04f), UnityEngine.Random.Range(-0.01f, 0.02f));
                Vector2 vel = new Vector2(UnityEngine.Random.Range(-0.07f, 0.07f), UnityEngine.Random.Range(0.12f, 0.21f));
                SpawnParticle(_heartSprite, normalizedOrigin + jitter, vel, 0.08f, UnityEngine.Random.Range(-45f, 45f),
                    UnityEngine.Random.Range(0.55f, 0.85f), UnityEngine.Random.Range(0.70f, 1.10f), Color.white);
            }
        }

        public void SpawnConfettiBurst(Vector2 normalizedOrigin, int count = 24)
        {
            if (_vfxRoot == null || !Application.isPlaying) return;
            Color[] palette =
            {
                TinyAlchemistPalette.GoldCoin,
                TinyAlchemistPalette.PotionMagenta,
                TinyAlchemistPalette.ArcaneCyan,
                TinyAlchemistPalette.PanelLavender,
                TinyAlchemistPalette.EmeraldSuccess
            };
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(0.22f * Mathf.PI, 0.78f * Mathf.PI);
                float speed = UnityEngine.Random.Range(0.20f, 0.42f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * speed * 0.85f, Mathf.Sin(angle) * speed);
                Sprite sp = (i % 3 == 0) ? _starSprite : _bubbleSprite;
                SpawnParticle(sp, normalizedOrigin, vel, 0.48f, UnityEngine.Random.Range(-240f, 240f),
                    UnityEngine.Random.Range(0.75f, 1.15f), UnityEngine.Random.Range(0.60f, 1.05f),
                    palette[i % palette.Length]);
            }
        }

        public void SpawnFlyingIcon(Sprite iconSprite, Vector2 fromAnchor, Vector2 toAnchor, float arcHeightPx = 96f, float duration = 0.40f, Action onArrive = null)
        {
            if (_vfxRoot == null || iconSprite == null || !Application.isPlaying)
            {
                onArrive?.Invoke();
                return;
            }

            RectTransform rt = GetOrCreatePooledFlyingIcon();
            rt.gameObject.SetActive(true);
            rt.SetAsLastSibling();
            Image img = rt.GetComponent<Image>();
            img.sprite = iconSprite;
            img.color = Color.white;
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();

            RegisterTimedPooled(rt, duration, true);
            TinyTween.FlyArc(rt, cg, fromAnchor, toAnchor, arcHeightPx, duration, () =>
            {
                if (rt != null && UnregisterTimedPooled(rt))
                {
                    rt.gameObject.SetActive(false);
                    _flyingIconPool.Enqueue(rt);
                }
                onArrive?.Invoke();
            });
        }

        private void SpawnParticle(Sprite sprite, Vector2 origin, Vector2 velocity, float gravity, float spinSpeed, float lifetime, float startScale, Color color)
        {
            if (_activeParticles.Count >= 64) return;
            RectTransform rt = GetOrCreatePooledParticle();
            rt.gameObject.SetActive(true);
            rt.SetAsLastSibling();
            rt.anchorMin = origin;
            rt.anchorMax = origin;
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * startScale;

            Image img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;

            _activeParticles.Add(new ActiveParticle
            {
                Rect = rt,
                Img = img,
                AnchorPos = origin,
                Velocity = velocity,
                Gravity = gravity,
                SpinSpeed = spinSpeed,
                Elapsed = 0f,
                Lifetime = lifetime,
                StartScale = startScale,
                BaseColor = color
            });
        }

        private void SpawnAmbientMotes(int count)
        {
            Color[] moteColors =
            {
                TinyAlchemistPalette.GoldCoin,
                TinyAlchemistPalette.ArcaneCyan,
                TinyAlchemistPalette.PotionGlowPink
            };
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"AmbientMote_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_vfxRoot, false);
                go.transform.SetAsFirstSibling();
                RectTransform rt = go.GetComponent<RectTransform>();
                float sz = UnityEngine.Random.Range(8f, 16f);
                rt.sizeDelta = new Vector2(sz, sz);

                Image img = go.GetComponent<Image>();
                img.sprite = _bubbleSprite;
                img.raycastTarget = false;
                Color baseCol = moteColors[i % moteColors.Length];
                float baseAlpha = UnityEngine.Random.Range(0.18f, 0.36f);
                img.color = new Color(baseCol.r, baseCol.g, baseCol.b, baseAlpha);

                _ambientMotes.Add(new AmbientMote
                {
                    Rect = rt,
                    Img = img,
                    BaseAnchor = new Vector2(UnityEngine.Random.Range(0.18f, 0.82f), UnityEngine.Random.Range(0.50f, 0.90f)),
                    Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                    Speed = UnityEngine.Random.Range(0.45f, 0.95f),
                    DriftX = UnityEngine.Random.Range(0.015f, 0.035f),
                    DriftY = UnityEngine.Random.Range(0.012f, 0.028f),
                    BaseAlpha = baseAlpha
                });
            }
        }

        private void EnsureFlashOverlay()
        {
            if (_vfxRoot == null || _flashOverlay != null) return;
            GameObject go = new GameObject("MilestoneFlashOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_vfxRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _flashOverlay = go.GetComponent<Image>();
            _flashOverlay.color = Color.clear;
            _flashOverlay.raycastTarget = false;
            go.SetActive(false);
        }

        private RectTransform GetOrCreatePooledParticle()
        {
            while (_particlePool.Count > 0)
            {
                var pooled = _particlePool.Dequeue();
                if (pooled != null) return pooled;
            }
            GameObject go = new GameObject("PooledVfxParticle", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_vfxRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(26f, 26f);
            Image img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        private RectTransform GetOrCreatePooledFlyingIcon()
        {
            while (_flyingIconPool.Count > 0)
            {
                var pooled = _flyingIconPool.Dequeue();
                if (pooled != null) return pooled;
            }
            GameObject go = new GameObject("PooledFlyingIcon", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(_vfxRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(46f, 46f);
            Image img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        private RectTransform GetOrCreatePooledText()
        {
            while (_floatingTextPool.Count > 0)
            {
                var pooled = _floatingTextPool.Dequeue();
                if (pooled != null) return pooled;
            }

            GameObject go = new GameObject("PooledFloatingText", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            go.transform.SetParent(_vfxRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280, 40);

            Image bg = go.GetComponent<Image>();
            bg.sprite = ProceduralArtService.GetNineSlicePanelSprite("float_pill", 14,
                new Color(TinyAlchemistPalette.ShadowTwilight.r, TinyAlchemistPalette.ShadowTwilight.g, TinyAlchemistPalette.ShadowTwilight.b, 0.90f),
                TinyAlchemistPalette.InkPlum, 2);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(rt, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text txt = txtGo.GetComponent<Text>();
            txt.font = _font != null ? _font : Resources.Load<Font>("Fonts/Roboto-Bold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            return rt;
        }
    }
}
