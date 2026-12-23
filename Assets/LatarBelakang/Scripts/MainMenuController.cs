using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace LatarBelakang
{
    /// <summary>
    /// Menu utama sinematik + panduan stik dan kamera VR.
    /// Background memakai render POV kamera atas dari scene, konten rata kiri.
    /// Pemain tidak bisa bergerak sampai menekan MULAI JELAJAH.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public class MainMenuController : MonoBehaviour
    {
        enum Page
        {
            Home,
            Stick,
            Vr
        }

        class MenuButton
        {
            public RectTransform root;
            public Button button;
            public Image border;
            public Image background;
            public Image glow;
            public Text label;
            public bool primary;
        }

        class Badge
        {
            public RectTransform root;
            public Image circle;
            public Text label;
        }

        [Header("Referensi (kosong = cari otomatis)")]
        public PlayerInputReader input;
        public SmoothLookController look;
        public CardboardBridge cardboard;
        public TractorRideSystem ride;
        public CangkulViewmodel cangkul;
        public RiceHUD riceHud;
        public InputDebugHUD debugHud;

        [Header("Gambar")]
        public Sprite menuBackground;
        public Sprite gamepadGuide;
        public Sprite headsetGuide;
        public Sprite roundedSprite;
        public Sprite outlineSprite;
        public Sprite circleSprite;
        public Sprite glowSprite;

        [Header("Menu")]
        public bool showOnStart = true;
        [Tooltip("Jarak panel UI dari kamera (meter).")]
        public float planeDistance = 1.5f;

        [Header("Teks")]
        public string gameTitle = "Jelajah";
        public string gameTitleLine2 = "Persawahan";
        public string gameSubtitle =
            "Kendarai traktor, kelilingi sawah, dan kumpulkan karung beras dalam pengalaman virtual bergaya low poly.";

        const float NavThreshold = 0.65f;
        const float NavRepeatDelay = 0.18f;

        static readonly Color Lime = new Color(0.78f, 0.95f, 0.42f, 1f);
        static readonly Color LimeBright = new Color(0.87f, 1f, 0.56f, 1f);
        static readonly Color LimeDarkText = new Color(0.055f, 0.085f, 0.035f, 1f);
        static readonly Color WhiteText = new Color(0.96f, 0.98f, 0.95f, 1f);
        static readonly Color MutedText = new Color(0.80f, 0.86f, 0.80f, 0.85f);
        static readonly Color GhostBorder = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color GhostFill = new Color(0.02f, 0.04f, 0.03f, 0.22f);

        static readonly Vector2[] GamepadBadgePositions =
        {
            new Vector2(0.315f, 0.625f), // 1 stik kiri
            new Vector2(0.585f, 0.515f), // 2 stik kanan
            new Vector2(0.752f, 0.550f), // 3 A
            new Vector2(0.720f, 0.675f), // 4 X
            new Vector2(0.275f, 0.735f), // 5 LB/LT
            new Vector2(0.490f, 0.585f)  // 6 Select/Start
        };

        readonly List<MenuButton> _visible = new List<MenuButton>(2);

        Page _page = Page.Home;
        bool _open;
        bool _started;
        int _selected;
        int _navDirection;
        float _navCooldown;
        float _confirmCooldown;
        float _reopenCooldown;
        float _introTime;
        float _contentFade = 1f;
        float _backgroundTime;
        float _footerTimer;

        Canvas _canvas;
        CanvasGroup _canvasGroup;
        RectTransform _contentRoot;
        CanvasGroup _pageGroup;
        Font _font;
        Sprite _solidSprite;
        Sprite _leftFadeSprite;
        Sprite _bottomFadeSprite;

        Image _background;
        RectTransform _homeRoot;
        RectTransform _guideRoot;

        Image _badgeDot;
        Text _badgeText;
        Text _titleLine1;
        Text _titleLine2;
        Text _subtitle;
        Text _footer;

        Text _guideTitle;
        Text _guideSubtitle;
        Text _guideText;
        Image _guideImage;
        Image _guideGlow;
        Text _guideCaption;
        readonly Badge[] _badges = new Badge[6];

        MenuButton _btnStart;
        MenuButton _btnGuide;
        MenuButton _btnBack;
        MenuButton _btnNext;

        // ---------------------------------------------------------------- lifecycle

        void Awake()
        {
            ResolveReferences();
            BuildUI();

            if (showOnStart)
            {
                OpenMenu();
            }
            else
            {
                _canvas.enabled = false;
                _started = true;
            }
        }

        void Update()
        {
            if (_open)
            {
                KeepMenuState();
                UpdateStatus();
                UpdateAnimation();

                if (Time.unscaledTime < _confirmCooldown) return;

                HandleNavigation();

                if (BackPressed())
                {
                    BackPage();
                    return;
                }

                if (ConfirmPressed())
                {
                    _confirmCooldown = Time.unscaledTime + 0.2f;
                    ActivateSelected();
                }
            }
            else if (_started)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame
                    && Time.unscaledTime >= _reopenCooldown
                    && !NpcDialogue.AnyTalking)
                    OpenMenu();
            }
        }

        void ResolveReferences()
        {
            if (input == null) input = FindObjectOfType<PlayerInputReader>();
            if (look == null) look = FindObjectOfType<SmoothLookController>();
            if (cardboard == null) cardboard = FindObjectOfType<CardboardBridge>();
            if (ride == null) ride = FindObjectOfType<TractorRideSystem>();
            if (cangkul == null) cangkul = FindObjectOfType<CangkulViewmodel>(true);
            if (riceHud == null) riceHud = FindObjectOfType<RiceHUD>(true);
            if (debugHud == null) debugHud = FindObjectOfType<InputDebugHUD>(true);
        }

        void KeepMenuState()
        {
            if (input != null) input.inputBlocked = true;
            if (riceHud != null && riceHud.enabled) riceHud.enabled = false;
            if (cangkul != null) cangkul.SetVisible(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void UpdateAnimation()
        {
            float dt = Time.unscaledDeltaTime;

            if (_introTime < 1f)
            {
                _introTime = Mathf.Min(1f, _introTime + dt / 0.32f);
                float k = Mathf.SmoothStep(0f, 1f, _introTime);
                _canvasGroup.alpha = k;
                if (_contentRoot != null)
                    _contentRoot.anchoredPosition = new Vector2((1f - k) * -42f, 0f);
            }

            if (_contentFade < 1f)
            {
                _contentFade = Mathf.Min(1f, _contentFade + dt / 0.18f);
                if (_pageGroup != null) _pageGroup.alpha = Mathf.SmoothStep(0f, 1f, _contentFade);
            }

            _backgroundTime += dt;
            if (_background != null)
            {
                float zoom = 1.025f + Mathf.Sin(_backgroundTime * 0.055f) * 0.014f;
                _background.rectTransform.localScale = Vector3.one * zoom;
            }

            for (int i = 0; i < _visible.Count; i++)
            {
                var entry = _visible[i];
                if (entry == null || entry.glow == null) continue;
                bool selected = i == _selected;
                float pulse = 0.24f + Mathf.Sin(Time.unscaledTime * 3.0f) * 0.08f;
                entry.glow.color = new Color(0.82f, 1f, 0.48f, selected ? pulse : 0f);
            }
        }

        // ---------------------------------------------------------------- flow

        void OpenMenu()
        {
            _open = true;
            _page = Page.Home;
            _selected = 0;
            _canvas.enabled = true;

            if (input != null) input.inputBlocked = true;
            if (riceHud != null) riceHud.enabled = false;
            if (cangkul != null) cangkul.SetVisible(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _confirmCooldown = Time.unscaledTime + 0.3f;
            _reopenCooldown = Time.unscaledTime + 0.3f;
            _introTime = 0f;
            _contentFade = 1f;
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            if (_contentRoot != null) _contentRoot.anchoredPosition = new Vector2(-42f, 0f);
            if (_pageGroup != null) _pageGroup.alpha = 1f;

            ShowPage(_page);
            UpdateStatus();
        }

        void ResumeGame()
        {
            _open = false;
            _started = true;
            if (_canvas != null) _canvas.enabled = false;

            if (input != null)
            {
                input.inputBlocked = false;
                input.ClearGameplayEdges();
            }

            if (look != null) look.ResetYaw();

            if (cardboard != null && InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid)
                cardboard.Recenter();

            if (riceHud != null) riceHud.enabled = true;
            if (cangkul != null) cangkul.SetVisible(ride == null || !ride.IsRiding);

            _confirmCooldown = Time.unscaledTime + 0.3f;
            _reopenCooldown = Time.unscaledTime + 0.35f;
            SetCursorForGameplay();
        }

        void BackPage()
        {
            if (_page == Page.Vr) GoPage(Page.Stick);
            else if (_page == Page.Stick) GoPage(Page.Home);
            else if (_started) ResumeGame();
        }

        void GoPage(Page page)
        {
            _page = page;
            _selected = page == Page.Home ? 0 : 1;
            _contentFade = 0f;
            if (_pageGroup != null) _pageGroup.alpha = 0f;
            ShowPage(page);
        }

        void ActivateSelected()
        {
            if (_selected < 0 || _selected >= _visible.Count) return;
            _visible[_selected].button.onClick.Invoke();
        }

        // ---------------------------------------------------------------- input

        void HandleNavigation()
        {
            if (_visible.Count == 0) return;

            Vector2 move = input != null ? input.Move : Vector2.zero;
            float ax = Mathf.Abs(move.x);
            float ay = Mathf.Abs(move.y);

            int direction = 0;
            if (ax > NavThreshold && ax >= ay) direction = move.x > 0f ? 1 : -1;
            else if (ay > NavThreshold) direction = move.y > 0f ? -1 : 1;

            if (direction == 0)
            {
                _navDirection = 0;
                return;
            }

            if (direction == _navDirection || Time.unscaledTime < _navCooldown) return;

            _selected = (_selected + direction + _visible.Count) % _visible.Count;
            _navDirection = direction;
            _navCooldown = Time.unscaledTime + NavRepeatDelay;
            UpdateButtonVisuals();
        }

        bool ConfirmPressed()
        {
            if (input != null && input.JumpPressed) return true;

            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return true;

            if (cardboard != null && cardboard.TriggerPressedThisFrame) return true;

            return false;
        }

        bool BackPressed()
        {
            var pad = Gamepad.current;
            if (pad != null && pad.buttonEast.wasPressedThisFrame) return true;

            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
                return true;

            if (input != null && input.InteractPressed) return true;

            return false;
        }

        // ---------------------------------------------------------------- UI

        void BuildUI()
        {
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);

            if (FindObjectOfType<EventSystem>() == null)
            {
                var eventSystemGo = new GameObject("Menu_EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                var eventSystem = eventSystemGo.GetComponent<EventSystem>();
                eventSystem.sendNavigationEvents = false;
            }

            var canvasGo = new GameObject("Canvas_Menu",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            var camera = Camera.main;
            if (camera != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = camera;
                _canvas.planeDistance = planeDistance;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 200;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _solidSprite = MakeSolidSprite();
            _leftFadeSprite = MakeHorizontalFadeSprite(0.95f);
            _bottomFadeSprite = MakeVerticalFadeSprite(0.76f);

            // background full-bleed
            if (menuBackground != null)
            {
                _background = NewImage("Background", _canvas.transform, menuBackground, Color.white, false);
                Stretch(_background.rectTransform, -60f, -60f, 60f, 60f);
                _background.type = Image.Type.Simple;
                _background.preserveAspect = false;
            }
            else
            {
                _background = NewImage("Background", _canvas.transform, _solidSprite,
                    new Color(0.04f, 0.10f, 0.06f, 1f), false);
                Stretch(_background.rectTransform);
            }

            var tint = NewImage("Tint", _canvas.transform, _solidSprite,
                new Color(0.010f, 0.030f, 0.018f, 0.42f), false);
            Stretch(tint.rectTransform);

            var leftFade = NewImage("LeftFade", _canvas.transform, _leftFadeSprite,
                Color.white, false);
            Stretch(leftFade.rectTransform);

            var bottomFade = NewImage("BottomFade", _canvas.transform, _bottomFadeSprite,
                Color.white, false);
            Stretch(bottomFade.rectTransform);

            var topFade = NewImage("TopFade", _canvas.transform, _bottomFadeSprite,
                new Color(1f, 1f, 1f, 0.55f), false);
            topFade.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            Stretch(topFade.rectTransform);

            _contentRoot = NewRect("Content", _canvas.transform);
            Stretch(_contentRoot, 0f, 0f, 0f, 0f);
            _pageGroup = _contentRoot.gameObject.AddComponent<CanvasGroup>();

            BuildHome();
            BuildGuide();
            BuildButtons();
            BuildBadge();

            _footer = NewText("Footer", _canvas.transform, 17, MutedText,
                TextAnchor.LowerLeft, FontStyle.Normal);
            SetRect(_footer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(96f, 42f), new Vector2(1400f, 28f));
        }

        void BuildBadge()
        {
            var pill = NewImage("BadgePill", _canvas.transform, roundedSprite,
                new Color(0.02f, 0.05f, 0.03f, 0.82f), false);
            SetRect(pill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(92f, -74f), new Vector2(390f, 46f));

            _badgeDot = NewImage("Dot", pill.rectTransform, circleSprite, Lime, false);
            SetRect(_badgeDot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(9f, 9f));

            _badgeText = NewText("Text", pill.rectTransform, 17, WhiteText,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            SetRect(_badgeText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(-56f, 0f));
        }

        void BuildHome()
        {
            _homeRoot = NewRect("Home", _contentRoot);
            Stretch(_homeRoot, 0f, 0f, 0f, 0f);

            _titleLine1 = NewText("Title1", _homeRoot, 96, WhiteText,
                TextAnchor.UpperLeft, FontStyle.Bold);
            SetRect(_titleLine1.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(92f, -150f), new Vector2(1100f, 114f));
            _titleLine1.text = gameTitle;

            _titleLine2 = NewText("Title2", _homeRoot, 96, WhiteText,
                TextAnchor.UpperLeft, FontStyle.Bold);
            SetRect(_titleLine2.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(92f, -250f), new Vector2(1200f, 114f));
            _titleLine2.text = gameTitleLine2;

            _subtitle = NewText("Subtitle", _homeRoot, 26, WhiteText,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetRect(_subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(96f, -392f), new Vector2(780f, 110f));
            _subtitle.lineSpacing = 1.25f;
            _subtitle.text = gameSubtitle;
        }

        void BuildGuide()
        {
            _guideRoot = NewRect("Guide", _contentRoot);
            Stretch(_guideRoot, 0f, 0f, 0f, 0f);
            _guideRoot.gameObject.SetActive(false);

            _guideTitle = NewText("Title", _guideRoot, 60, WhiteText,
                TextAnchor.UpperLeft, FontStyle.Bold);
            SetRect(_guideTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(92f, -158f), new Vector2(900f, 80f));

            _guideSubtitle = NewText("Subtitle", _guideRoot, 24, MutedText,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetRect(_guideSubtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(96f, -226f), new Vector2(760f, 36f));

            _guideText = NewText("Text", _guideRoot, 22, WhiteText,
                TextAnchor.UpperLeft, FontStyle.Normal);
            SetRect(_guideText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(96f, -287f), new Vector2(770f, 480f));
            _guideText.lineSpacing = 1.16f;

            _guideGlow = NewImage("IllustrationGlow", _guideRoot, glowSprite,
                new Color(0.78f, 0.95f, 0.42f, 0.16f), false);
            var glowRect = _guideGlow.rectTransform;
            SetRect(glowRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-40f, 10f), new Vector2(1010f, 800f));

            var imageRoot = NewRect("Illustration", _guideRoot);
            SetRect(imageRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-96f, 18f), new Vector2(860f, 630f));

            _guideImage = NewImage("Image", imageRoot, gamepadGuide, Color.white, false);
            _guideImage.preserveAspect = true;
            Stretch(_guideImage.rectTransform);

            for (int i = 0; i < _badges.Length; i++)
                _badges[i] = NewBadge(i + 1, imageRoot);

            _guideCaption = NewText("Caption", _guideRoot, 17, MutedText,
                TextAnchor.LowerRight, FontStyle.Normal);
            SetRect(_guideCaption.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-100f, 112f), new Vector2(820f, 26f));
        }

        void BuildButtons()
        {
            _btnStart = NewButton("Button_Mulai", "MULAI JELAJAH  \u2192", _contentRoot, 27, true);
            SetRect(_btnStart.root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(96f, 190f), new Vector2(400f, 78f));
            _btnStart.button.onClick.AddListener(ResumeGame);

            _btnGuide = NewButton("Button_Panduan", "PANDUAN", _contentRoot, 24, false);
            SetRect(_btnGuide.root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(522f, 190f), new Vector2(240f, 78f));
            _btnGuide.button.onClick.AddListener(delegate { GoPage(Page.Stick); });

            _btnBack = NewButton("Button_Kembali", "<  KEMBALI", _contentRoot, 22, false);
            SetRect(_btnBack.root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(96f, 86f), new Vector2(250f, 64f));
            _btnBack.button.onClick.AddListener(BackPage);

            _btnNext = NewButton("Button_Lanjut", "LANJUT  \u2192", _contentRoot, 23, true);
            SetRect(_btnNext.root, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(366f, 86f), new Vector2(320f, 64f));
            _btnNext.button.onClick.AddListener(NextPage);
        }

        void ShowPage(Page page)
        {
            _page = page;
            _contentFade = 0f;
            if (_pageGroup != null) _pageGroup.alpha = 0f;

            bool home = page == Page.Home;
            _homeRoot.gameObject.SetActive(home);
            _guideRoot.gameObject.SetActive(!home);

            if (home)
            {
                _badgeText.text = "PROTOTIPE VR  \u00b7  SAWAH";
                SetButtonLabel(_btnStart, _started ? "LANJUTKAN  \u2192" : "MULAI JELAJAH  \u2192");
                SetButtonLabel(_btnGuide, "PANDUAN");
                SetActive(_btnStart, true);
                SetActive(_btnGuide, true);
                SetActive(_btnBack, false);
                SetActive(_btnNext, false);
                _visible.Clear();
                _visible.Add(_btnStart);
                _visible.Add(_btnGuide);
                SetGuideIllustration(null, null, null);
            }
            else if (page == Page.Stick)
            {
                _badgeText.text = "PANDUAN  01 / 02";
                _guideTitle.text = "Stik & Tombol";
                _guideSubtitle.text = "Kendali pemain dan traktor.";
                _guideText.text =
                    "<color=#C7F26B><b>1</b></color>  <b>Stik kiri</b>\n" +
                    "     Jalan, gas-mundur, dan belok traktor.\n\n" +
                    "<color=#C7F26B><b>2</b></color>  <b>Stik kanan</b>\n" +
                    "     Putar pandangan dengan halus.\n\n" +
                    "<color=#C7F26B><b>3</b></color>  <b>A / Cross</b>\n" +
                    "     Lompat saat berjalan atau mengendarai traktor.\n\n" +
                    "<color=#C7F26B><b>4</b></color>  <b>X / Square</b>\n" +
                    "     Naik atau turun traktor.\n\n" +
                    "<color=#C7F26B><b>5</b></color>  <b>LB / LT / L3</b>\n" +
                    "     Lari lebih cepat.\n\n" +
                    "<color=#C7F26B><b>6</b></color>  <b>Select / Start</b>\n" +
                    "     Tahan 0,8 detik untuk recenter pandangan.";
                SetButtonLabel(_btnBack, "<  KEMBALI");
                SetButtonLabel(_btnNext, "LANJUT  \u2192");
                SetActive(_btnStart, false);
                SetActive(_btnGuide, false);
                SetActive(_btnBack, true);
                SetActive(_btnNext, true);
                _visible.Clear();
                _visible.Add(_btnBack);
                _visible.Add(_btnNext);
                SetGuideIllustration(gamepadGuide, GamepadBadgePositions,
                    "Kontrol gamepad \u2014 angka cocok dengan daftar.");
            }
            else
            {
                _badgeText.text = "PANDUAN  02 / 02";
                _guideTitle.text = "Kamera VR";
                _guideSubtitle.text = "Visualisasi headset dan pengaturan pandangan.";
                _guideText.text =
                    "<color=#C7F26B><b>1</b></color>  <b>Gerakkan kepala</b>\n" +
                    "     Lihat sekeliling; kamera mengikuti HMD.\n\n" +
                    "<color=#C7F26B><b>2</b></color>  <b>Stik kanan</b>\n" +
                    "     Putar pandangan tanpa memutar kepala.\n\n" +
                    "<color=#C7F26B><b>3</b></color>  <b>Select / Start</b>\n" +
                    "     Tahan 0,8 detik untuk recenter.\n\n" +
                    "<color=#C7F26B><b>4</b></color>  <b>Select + Start</b>\n" +
                    "     Tahan 1,5 detik untuk scan QR lensa Cardboard.\n\n" +
                    "<color=#C7F26B><b>CATATAN</b></color>\n" +
                    "     Tombol viewer Cardboard juga bisa recenter. Jika gambar\n" +
                    "     dobel, atur lensa atau scan QR box.";
                SetButtonLabel(_btnBack, "<  KEMBALI");
                SetButtonLabel(_btnNext, "MULAI JELAJAH  \u2192");
                SetActive(_btnStart, false);
                SetActive(_btnGuide, false);
                SetActive(_btnBack, true);
                SetActive(_btnNext, true);
                _visible.Clear();
                _visible.Add(_btnBack);
                _visible.Add(_btnNext);
                SetGuideIllustration(headsetGuide, null,
                    "VR BOX \u2014 visualisasi headset Cardboard.");
            }

            UpdateFooter();
            _selected = Mathf.Clamp(_selected, 0, Mathf.Max(0, _visible.Count - 1));
            UpdateButtonVisuals();
        }

        void SetGuideIllustration(Sprite sprite, Vector2[] badgePositions, string caption)
        {
            if (_guideImage != null)
            {
                _guideImage.sprite = sprite;
                _guideImage.enabled = sprite != null;
            }
            if (_guideGlow != null) _guideGlow.enabled = sprite != null;
            if (_guideCaption != null) _guideCaption.text = caption ?? string.Empty;

            for (int i = 0; i < _badges.Length; i++)
            {
                var badge = _badges[i];
                bool show = badgePositions != null && i < badgePositions.Length;
                if (badge == null) continue;
                badge.root.gameObject.SetActive(show);
                if (!show) continue;

                var pos = badgePositions[i];
                badge.root.anchorMin = badge.root.anchorMax = pos;
                badge.root.anchoredPosition = Vector2.zero;
                badge.label.text = (i + 1).ToString();
            }
        }

        void UpdateButtonVisuals()
        {
            for (int i = 0; i < _visible.Count; i++)
            {
                var entry = _visible[i];
                if (entry == null) continue;
                bool selected = i == _selected;

                if (entry.primary)
                {
                    entry.background.color = selected ? LimeBright : Lime;
                    entry.border.color = new Color(1f, 1f, 1f, 0.12f);
                    entry.label.color = LimeDarkText;
                }
                else
                {
                    entry.background.color = selected
                        ? new Color(0.10f, 0.16f, 0.10f, 0.82f)
                        : GhostFill;
                    entry.border.color = selected ? Lime : GhostBorder;
                    entry.label.color = selected ? LimeBright : WhiteText;
                }

                entry.root.localScale = selected ? Vector3.one * 1.025f : Vector3.one;
                if (entry.glow != null)
                    entry.glow.color = selected
                        ? new Color(0.82f, 1f, 0.48f, 0.24f)
                        : new Color(0.82f, 1f, 0.48f, 0f);
            }
        }

        void UpdateStatus()
        {
            _footerTimer -= Time.unscaledDeltaTime;
            if (_footerTimer > 0f) return;
            _footerTimer = 0.5f;
            UpdateFooter();
        }

        void UpdateFooter()
        {
            if (_footer == null) return;

            string source = input != null ? input.SourceName : "Tidak ada input";
            if (_page == Page.Home)
                _footer.text = string.Format(
                    "Dirancang untuk Cardboard + gamepad   \u00b7   Input: {0}", source);
            else
                _footer.text = string.Format(
                    "A / Cross : lanjut   \u00b7   B / Esc : kembali   \u00b7   Input: {0}", source);
        }

        void SetCursorForGameplay()
        {
            bool hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
            bool lockCursor = !Application.isMobilePlatform && !hmd && input != null && input.HasMouse;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        void NextPage()
        {
            if (_page == Page.Stick) GoPage(Page.Vr);
            else if (_page == Page.Vr) ResumeGame();
        }

        // ---------------------------------------------------------------- UI helpers

        Image NewImage(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) image.type = Image.Type.Sliced;
            return image;
        }

        Text NewText(string name, Transform parent, int fontSize, Color color,
            TextAnchor alignment, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        MenuButton NewButton(string name, string label, Transform parent, int fontSize, bool primary)
        {
            var root = NewRect(name, parent);

            var glow = NewImage("Glow", root, glowSprite, new Color(0.82f, 1f, 0.48f, 0f), false);
            Stretch(glow.rectTransform, -26f, -22f, 26f, 22f);

            var border = NewImage("Border", root, outlineSprite != null ? outlineSprite : roundedSprite,
                primary ? new Color(1f, 1f, 1f, 0.14f) : GhostBorder, false);
            border.fillCenter = false;
            Stretch(border.rectTransform);

            var background = NewImage("Background", root, roundedSprite,
                primary ? Lime : GhostFill, true);
            Stretch(background.rectTransform, 3f, 3f, -3f, -3f);

            var text = NewText("Label", root, fontSize,
                primary ? LimeDarkText : WhiteText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.text = label;
            Stretch(text.rectTransform);

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            return new MenuButton
            {
                root = root,
                button = button,
                border = border,
                background = background,
                glow = glow,
                label = text,
                primary = primary
            };
        }

        Badge NewBadge(int number, Transform parent)
        {
            var root = NewRect("Badge_" + number, parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(44f, 44f);

            var circle = NewImage("Circle", root, circleSprite, Lime, false);
            Stretch(circle.rectTransform);

            var label = NewText("Number", root, 22, LimeDarkText,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            label.text = number.ToString();
            Stretch(label.rectTransform);

            root.gameObject.SetActive(false);
            return new Badge { root = root, circle = circle, label = label };
        }

        void SetButtonLabel(MenuButton entry, string label)
        {
            if (entry != null && entry.label != null) entry.label.text = label;
        }

        void SetActive(MenuButton entry, bool active)
        {
            if (entry != null && entry.root != null)
                entry.root.gameObject.SetActive(active);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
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

        static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        static Sprite MakeSolidSprite()
        {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeHorizontalFadeSprite(float maxAlpha)
        {
            const int width = 256;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width];
            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float alpha = Mathf.SmoothStep(maxAlpha, 0f, t);
                pixels[x] = new Color32(0, 0, 0, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeVerticalFadeSprite(float maxAlpha)
        {
            const int height = 256;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (float)(height - 1);
                float alpha = Mathf.SmoothStep(maxAlpha, 0f, t);
                pixels[y] = new Color32(0, 0, 0, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f));
        }
    }
}
