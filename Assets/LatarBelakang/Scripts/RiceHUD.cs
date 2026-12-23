using UnityEngine;
using UnityEngine.UI;
using QuestState = LatarBelakang.RiceQuest.QuestState;

namespace LatarBelakang
{
    /// <summary>
    /// HUD quest panen berbasis UGUI Canvas (Screen Space - Camera) agar
    /// aman untuk VR/Cardboard: tidak dobel seperti OnGUI dan selalu
    /// mengikuti kamera. Isinya level, waktu, target, kualitas, toast,
    /// dan kartu hasil.
    /// </summary>
    [DisallowMultipleComponent]
    public class RiceHUD : MonoBehaviour
    {
        public Texture2D icon;
        public Sprite iconSprite;
        public Sprite roundedSprite;
        public Sprite outlineSprite;
        public Sprite circleSprite;

        public RiceCollection collection;
        public RiceQuest quest;

        [Header("Tampilan VR")]
        [Tooltip("Jarak canvas HUD dari kamera dalam meter.")]
        [Min(0.4f)] public float planeDistance = 1.2f;
        [Tooltip("Skala panel HUD (1 = ukuran normal).")]
        [Range(0.7f, 1.5f)] public float panelScale = 1f;

        public static readonly Color LimeColor = new Color(0.78f, 0.95f, 0.42f, 1f);
        static readonly Color GoldColor = new Color(1f, 0.82f, 0.25f, 1f);
        static readonly Color DangerColor = new Color(1f, 0.38f, 0.30f, 1f);
        static readonly Color WhiteColor = new Color(0.96f, 0.98f, 0.95f, 1f);
        static readonly Color MutedColor = new Color(0.80f, 0.86f, 0.80f, 0.85f);
        static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.84f);
        static readonly Color BarBackColor = new Color(1f, 1f, 1f, 0.14f);

        Canvas _canvas;
        RectTransform _panel;
        Image _accent;
        Image _iconImage;
        Text _levelText;
        Text _timerText;

        GameObject _runRoot;
        GameObject _hintRoot;

        Image _timeBarFill;
        Text _targetText;
        Text _percentText;
        Image _progressFill;

        Image _qualityGood;
        Image _qualityBad;
        Text _qualityText;
        Text _totalText;

        Text _hintTitle;
        Text _hintBody;

        CanvasGroup _toastGroup;
        Text _toastText;
        RectTransform _toastRoot;
        float _toastTimer;
        float _toastDuration = 2.4f;
        string _toastContent = string.Empty;
        Color _toastColor = WhiteColor;

        CanvasGroup _cardGroup;
        Image _cardAccent;
        Text _cardTitle;
        Text _cardBody;
        RectTransform _cardRoot;

        Font _font;
        Sprite _solidSprite;
        float _refreshTimer;
        bool _built;

        void Awake()
        {
            Resolve();
        }

        void OnEnable()
        {
            Resolve();
            EnsureUI();
            if (_canvas != null) _canvas.enabled = true;
            Refresh();
        }

        void OnDisable()
        {
            if (_canvas != null) _canvas.enabled = false;
        }

        void Start()
        {
            Resolve();
            EnsureUI();
            Refresh();
        }

        void Update()
        {
            Resolve();
            EnsureUI();
            if (_canvas == null) return;

            UpdateCamera();

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                Refresh();
            }

            UpdateToast(Time.unscaledDeltaTime);
        }

        void Resolve()
        {
            if (collection == null) collection = RiceCollection.Instance;
            if (quest == null) quest = RiceQuest.Instance;
            if (quest == null) quest = FindObjectOfType<RiceQuest>(true);
            if (quest != null) quest.hud = this;
        }

        // ------------------------------------------------------------ public API

        public void ShowToast(string text, Color color, float duration = 2.4f)
        {
            if (string.IsNullOrEmpty(text)) return;

            _toastContent = text;
            _toastColor = color;
            _toastDuration = Mathf.Max(0.6f, duration);
            _toastTimer = _toastDuration;

            if (_toastGroup != null)
            {
                _toastGroup.gameObject.SetActive(true);
                _toastGroup.alpha = 1f;
                _toastText.text = _toastContent;
                _toastText.color = _toastColor;
            }
        }

        public void ShowCollectionToast(int good, int rotten)
        {
            string text = string.Empty;

            if (good > 0)
                text += string.Format("<color=#C7F26B>+{0} SIAP PANEN</color>", good);
            if (rotten > 0)
            {
                if (text.Length > 0) text += "    ";
                text += string.Format("<color=#FF7A66>+{0} BUSUK</color>", rotten);
            }

            if (text.Length > 0) ShowToast(text, WhiteColor, 2.4f);
        }

        // ------------------------------------------------------------ UI build

        void EnsureUI()
        {
            if (_built) return;
            _built = true;
            BuildUI();
        }

        void BuildUI()
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);

            _solidSprite = MakeSolidSprite();

            var canvasGo = new GameObject("Canvas_RiceHUD",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            var cam = Camera.main;
            if (cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = planeDistance;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 150;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildPanel(canvasGo.transform);
            BuildToast(canvasGo.transform);
            BuildCard(canvasGo.transform);

            _canvas.enabled = enabled;
        }

        void BuildPanel(Transform parent)
        {
            _panel = NewRect("HUD_Panel", parent);
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, 1f);
            _panel.pivot = new Vector2(1f, 1f);
            _panel.anchoredPosition = new Vector2(-24f, -24f);
            _panel.sizeDelta = new Vector2(560f, 300f);

            var background = NewImage("Background", _panel, roundedSprite, PanelColor);
            Stretch(background.rectTransform);

            _accent = NewImage("Accent", _panel, null, LimeColor);
            var accentRect = _accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(5f, 0f);

            _iconImage = NewImage("Icon", _panel, ResolveIconSprite(), Color.white);
            SetTopLeft(_iconImage.rectTransform, new Vector2(18f, -14f), new Vector2(44f, 44f));
            _iconImage.preserveAspect = true;

            _levelText = NewText("Level", _panel, 22, LimeColor,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeft(_levelText.rectTransform, new Vector2(72f, -16f), new Vector2(330f, 34f));

            _timerText = NewText("Timer", _panel, 42, WhiteColor,
                TextAnchor.MiddleRight, FontStyle.Bold);
            SetTopRight(_timerText.rectTransform, new Vector2(-20f, -6f), new Vector2(230f, 54f));

            // ---- sedang bermain ----
            _runRoot = NewRect("RunGroup", _panel).gameObject;
            Stretch(((RectTransform)_runRoot.transform));

            var timeBack = NewImage("TimeBarBack", _runRoot.transform, null, BarBackColor);
            SetTopLeft(timeBack.rectTransform, new Vector2(18f, -64f), new Vector2(524f, 10f));

            _timeBarFill = NewImage("TimeBarFill", timeBack.rectTransform, null, LimeColor);
            Stretch(_timeBarFill.rectTransform);
            SetFill(_timeBarFill, 0);

            var targetLabel = NewText("TargetLabel", _runRoot.transform, 16, MutedColor,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetTopLeft(targetLabel.rectTransform, new Vector2(18f, -84f), new Vector2(300f, 22f));
            targetLabel.text = "PANEN SIAP";

            _targetText = NewText("Target", _runRoot.transform, 34, WhiteColor,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeft(_targetText.rectTransform, new Vector2(18f, -104f), new Vector2(300f, 48f));

            _percentText = NewText("Percent", _runRoot.transform, 24, LimeColor,
                TextAnchor.MiddleRight, FontStyle.Bold);
            SetTopRight(_percentText.rectTransform, new Vector2(-20f, -110f), new Vector2(170f, 36f));

            var progressBack = NewImage("ProgressBack", _runRoot.transform, null, BarBackColor);
            SetTopLeft(progressBack.rectTransform, new Vector2(18f, -164f), new Vector2(524f, 8f));

            _progressFill = NewImage("ProgressFill", progressBack.rectTransform, null, LimeColor);
            Stretch(_progressFill.rectTransform);
            SetFill(_progressFill, 0);

            var qualityBack = NewImage("QualityBack", _runRoot.transform, null, BarBackColor);
            SetTopLeft(qualityBack.rectTransform, new Vector2(18f, -190f), new Vector2(524f, 10f));

            _qualityGood = NewImage("QualityGood", qualityBack.rectTransform, null, LimeColor);
            Stretch(_qualityGood.rectTransform);
            SetFill(_qualityGood, 0);

            _qualityBad = NewImage("QualityBad", qualityBack.rectTransform, null, DangerColor);
            Stretch(_qualityBad.rectTransform);
            SetFill(_qualityBad, 0f, true);

            _qualityText = NewText("QualityText", _runRoot.transform, 16, MutedColor,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetTopLeft(_qualityText.rectTransform, new Vector2(18f, -204f), new Vector2(524f, 22f));

            // ---- petunjuk / selesai ----
            _hintRoot = NewRect("HintGroup", _panel).gameObject;
            Stretch(((RectTransform)_hintRoot.transform));

            _hintTitle = NewText("HintTitle", _hintRoot.transform, 26, WhiteColor,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeft(_hintTitle.rectTransform, new Vector2(18f, -84f), new Vector2(524f, 38f));

            _hintBody = NewText("HintBody", _hintRoot.transform, 19, MutedColor,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetTopLeft(_hintBody.rectTransform, new Vector2(18f, -128f), new Vector2(524f, 108f));
            _hintBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _hintBody.verticalOverflow = VerticalWrapMode.Overflow;

            _totalText = NewText("Total", _panel, 16, MutedColor,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetTopLeft(_totalText.rectTransform, new Vector2(18f, -248f), new Vector2(524f, 22f));

            _panel.localScale = Vector3.one * panelScale;
        }

        void BuildToast(Transform parent)
        {
            var root = NewRect("HUD_Toast", parent);
            _toastRoot = root;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, 170f);
            root.sizeDelta = new Vector2(780f, 70f);

            var background = NewImage("Background", root, roundedSprite,
                new Color(0f, 0f, 0f, 0.80f));
            Stretch(background.rectTransform);

            _toastText = NewText("Text", root, 26, WhiteColor,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(_toastText.rectTransform, 20f, 6f, -20f, -6f);

            _toastGroup = root.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            root.gameObject.SetActive(false);
        }

        void BuildCard(Transform parent)
        {
            var root = NewRect("HUD_Card", parent);
            _cardRoot = root;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(900f, 300f);

            var background = NewImage("Background", root, roundedSprite,
                new Color(0.01f, 0.035f, 0.02f, 0.94f));
            Stretch(background.rectTransform);

            _cardAccent = NewImage("Accent", root, null, LimeColor);
            var accentRect = _cardAccent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(0f, 5f);

            _cardTitle = NewText("Title", root, 56, WhiteColor,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRect = _cardTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -26f);
            titleRect.sizeDelta = new Vector2(-48f, 80f);

            _cardBody = NewText("Body", root, 26, WhiteColor,
                TextAnchor.MiddleCenter, FontStyle.Normal);
            var bodyRect = _cardBody.rectTransform;
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(40f, 28f);
            bodyRect.offsetMax = new Vector2(-40f, -110f);
            _cardBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _cardBody.verticalOverflow = VerticalWrapMode.Overflow;

            _cardGroup = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ refresh

        void Refresh()
        {
            if (!_built || _panel == null || quest == null) return;

            if (_canvas != null) _canvas.planeDistance = planeDistance;
            _panel.localScale = Vector3.one * panelScale;
            if (_toastRoot != null) _toastRoot.localScale = Vector3.one * panelScale;
            if (_cardRoot != null) _cardRoot.localScale = Vector3.one * panelScale;

            bool hint = quest.State == QuestState.WaitingForNpc
                        || quest.State == QuestState.Complete;

            if (_runRoot != null) _runRoot.SetActive(!hint);
            if (_hintRoot != null) _hintRoot.SetActive(hint);
            if (_timerText != null) _timerText.gameObject.SetActive(!hint);

            if (_accent != null) _accent.color = AccentColor();

            if (quest.State == QuestState.WaitingForNpc)
            {
                _levelText.text = "QUEST PANEN";
                _levelText.color = LimeColor;

                _hintTitle.text = "Temui Pak Tani";
                _hintTitle.color = WhiteColor;
                _hintBody.text =
                    "Tekan X / Square untuk memulai panen berlevel.\n\n" +
                    "Setiap petak: 1 karung acak, sekitar 80% siap panen dan 20% busuk.";
                _hintBody.color = MutedColor;
            }
            else if (quest.State == QuestState.Complete)
            {
                _levelText.text = "QUEST SELESAI";
                _levelText.color = GoldColor;

                float quality = quest.TotalQualityPercent;
                _hintTitle.text = "Semua level tercapai";
                _hintTitle.color = GoldColor;
                _hintBody.text = string.Format(
                    "Siap panen: {0} karung\nBusuk: {1} karung\nRasio akhir: {2:0}% / {3:0}%",
                    quest.TotalGood, quest.TotalRotten, quality, 100f - quality);
                _hintBody.color = WhiteColor;
            }
            else
            {
                _levelText.text = string.Format("LEVEL {0} / {1}",
                    quest.LevelNumber, quest.LevelCount);
                _levelText.color = LimeColor;

                _timerText.text = FormatTime(quest.TimeRemaining);
                _timerText.color = quest.TimeRemaining <= 10f ? DangerColor : WhiteColor;

                float timeK = Mathf.Clamp01(quest.TimeRemaining / quest.TimeLimit);
                SetFill(_timeBarFill, timeK);
                _timeBarFill.color = timeK > 0.5f
                    ? LimeColor
                    : (timeK > 0.2f ? GoldColor : DangerColor);

                _targetText.text = string.Format("{0} / {1}",
                    quest.LevelGood, quest.TargetGood);
                _targetText.color = WhiteColor;

                _percentText.text = string.Format("{0:0}%", quest.Progress01 * 100f);
                SetFill(_progressFill, quest.Progress01);

                bool hasData = quest.LevelGraded > 0;
                float good = hasData ? quest.LevelQualityPercent : 80f;
                float bad = hasData ? quest.LevelRottenPercent : 20f;

                SetFill(_qualityGood, good / 100f);
                SetFill(_qualityBad, bad / 100f, true);

                _qualityText.text = hasData
                    ? string.Format("SIAP {0:0}%  ·  BUSUK {1:0}%", good, bad)
                    : "TARGET 80% SIAP  ·  20% BUSUK";
                _qualityText.color = MutedColor;
            }

            int total = collection != null ? collection.karung : 0;
            int rotten = collection != null ? collection.rotten : 0;
            _totalText.text = string.Format("TOTAL KARUNG {0}  ·  {1} BUSUK", total, rotten);

            RefreshCard();
        }

        void RefreshCard()
        {
            if (_cardGroup == null) return;

            bool show = quest != null && quest.CardVisible;
            if (_cardGroup.gameObject.activeSelf != show)
                _cardGroup.gameObject.SetActive(show);
            if (!show) return;

            string title;
            string body;
            Color accent;

            if (quest.State == QuestState.Success)
            {
                title = "PANEN BERHASIL";
                accent = LimeColor;

                if (quest.CurrentLevelIndex + 1 < quest.LevelCount)
                {
                    body = string.Format(
                        "Level {0} selesai dengan {1} karung siap panen.\nLevel {2} dimulai sebentar lagi...",
                        quest.LevelNumber, quest.LevelGood, quest.LevelNumber + 1);
                }
                else
                {
                    body = string.Format(
                        "Level {0} selesai dengan {1} karung siap panen.",
                        quest.LevelNumber, quest.LevelGood);
                }
            }
            else if (quest.State == QuestState.Failed)
            {
                title = "WAKTU HABIS";
                accent = DangerColor;
                body = string.Format(
                    "Target {0} karung siap panen belum tercapai.\nLevel {1} diulang...",
                    quest.TargetGood, quest.LevelNumber);
            }
            else
            {
                title = "PANEN BESAR SELESAI";
                accent = GoldColor;
                float quality = quest.TotalQualityPercent;
                body = string.Format(
                    "Total siap panen: {0} karung\nTotal busuk: {1} karung\nKualitas akhir: {2:0}% siap / {3:0}% busuk",
                    quest.TotalGood, quest.TotalRotten, quality, 100f - quality);
            }

            _cardAccent.color = accent;
            _cardTitle.color = accent;
            _cardTitle.text = title;
            _cardBody.text = body;
        }

        Color AccentColor()
        {
            if (quest == null) return LimeColor;

            switch (quest.State)
            {
                case QuestState.Failed:
                    return DangerColor;
                case QuestState.Complete:
                    return GoldColor;
                default:
                    return LimeColor;
            }
        }

        // ------------------------------------------------------------ toast

        void UpdateToast(float deltaTime)
        {
            if (_toastTimer <= 0f || _toastGroup == null) return;

            _toastTimer -= deltaTime;

            float elapsed = _toastDuration - _toastTimer;
            float alpha = Mathf.Clamp01(elapsed / 0.15f)
                          * Mathf.Clamp01(_toastTimer / 0.45f);
            _toastGroup.alpha = alpha;

            if (_toastTimer <= 0f)
            {
                _toastGroup.alpha = 0f;
                _toastGroup.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ helpers

        void UpdateCamera()
        {
            if (_canvas == null || _canvas.worldCamera != null) return;

            var cam = Camera.main;
            if (cam == null) return;

            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = planeDistance;
        }

        void EnsureIconSprite()
        {
            if (iconSprite != null || icon == null) return;

            iconSprite = Sprite.Create(icon,
                new Rect(0f, 0f, icon.width, icon.height),
                new Vector2(0.5f, 0.5f));
        }

        Sprite ResolveIconSprite()
        {
            EnsureIconSprite();
            return iconSprite;
        }

        Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.sprite = sprite != null ? sprite : _solidSprite;
            image.color = color;
            image.raycastTarget = false;

            if (sprite != null && sprite.border.sqrMagnitude > 0f)
                image.type = Image.Type.Sliced;

            return image;
        }

        Text NewText(string name, Transform parent, int size, Color color,
            TextAnchor anchor, FontStyle style)
        {
            var go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }

        static void SetFill(Image image, float amount, bool fromRight = false)
        {
            if (image == null) return;

            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = fromRight ? 1 : 0;
            image.fillAmount = Mathf.Clamp01(amount);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void SetTopRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        static Sprite MakeSolidSprite()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }

        static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return string.Format("{0:00}:{1:00}", total / 60, total % 60);
        }
    }
}
