using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class KotobaQuest : MonoBehaviour
{
    private static readonly Color Ink = new Color32(39, 34, 66, 255);
    private static readonly Color Muted = new Color32(91, 81, 112, 255);
    private static readonly Color Purple = new Color32(83, 44, 146, 255);
    private static readonly Color Lilac = new Color32(237, 228, 251, 255);
    private static readonly Color Paper = new Color32(255, 252, 246, 255);
    private static readonly Color Line = new Color32(223, 209, 237, 255);
    private static readonly Color Green = new Color32(24, 101, 72, 255);
    private static readonly Color Coral = new Color32(154, 64, 49, 255);
    private static readonly Color Clay = new Color32(178, 68, 29, 255);
    private static readonly Color WarmTile = new Color32(255, 239, 217, 255);
    private static readonly Color WarmLine = new Color32(229, 207, 186, 255);
    private const string SoundKey = "Kotoba.Sound";
    private const string MusicKey = "Kotoba.Music";
    private const string MusicVolumeKey = "Kotoba.Volume.Music";
    private const string SoundVolumeKey = "Kotoba.Volume.Effects";
    private const string VoiceVolumeKey = "Kotoba.Volume.Pronunciation";

    private readonly KotobaRound round = new KotobaRound();
    private KotobaVocabulary vocabulary;
    private Texture2D uploadedPicture;
    private readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>();
    private readonly Color[] confettiColors = { Purple, new Color32(244, 160, 70, 255), new Color32(83, 187, 134, 255) };

    private RectTransform canvasRect, safeRect, page, backdrop, tray, answerRow, picture, fruit, ghost, readingHint;
    private Cell[] tiles, slots;
    private Button check, clear, pronunciation;
    private Text feedback, soundLabel, musicLabel;
    private Font font;
    private Sprite rounded, globe;
    private CanvasScaler scaler;
    private AudioSource speaker, music, voice;
    private AudioSource menuMusic, levelMusic;
    private AudioClip[] levelTracks;
    private int nextLevelTrack;
    private bool soundEnabled, musicEnabled;
    private float musicVolume, musicDuck = 1f;
    private AudioClip wordPronunciation;
    private Rect previousSafeArea;
    private Vector2Int previousScreen;
    private KotobaDrag dragSource;
    private int pointerId, dragTile, highlighted = -1;

    private sealed class Cell
    {
        public RectTransform Rect;
        public Image Face;
        public Image Snow;
        public Button Button;
        public Text Label;
    }

    private void Awake()
    {
        Application.runInBackground = true;
        vocabulary = new KotobaVocabulary();
        font = Resources.Load<Font>("KotobaFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded = MakeRoundedSprite();
        globe = MakeGlobeSprite();
        soundEnabled = PlayerPrefs.GetInt(SoundKey, 1) == 1;

        var camera = new GameObject("Game Camera", typeof(Camera)).GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(240, 233, 249, 255);
        camera.cullingMask = 0;
        gameObject.AddComponent<AudioListener>();
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(SoundVolumeKey, .7f));
        musicEnabled = PlayerPrefs.GetInt(MusicKey, 1) == 1;
        menuMusic = gameObject.AddComponent<AudioSource>();
        music = menuMusic;
        music.playOnAwake = false;
        music.loop = true;
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, .62f));
        music.mute = !musicEnabled;
        music.clip = Resources.Load<AudioClip>("Audio/PeachOrchardAtDawn");
        levelMusic = gameObject.AddComponent<AudioSource>();
        levelMusic.playOnAwake = false;
        levelMusic.loop = false;
        levelTracks = Resources.LoadAll<AudioClip>("Audio/Gameplay");
        nextLevelTrack = levelTracks.Length;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VoiceVolumeKey, .9f));
        ApplyMusicLevel();
        StartMusic();
        CreateCue("pick", 392);
        CreateCue("place", 523, 659);
        CreateCue("remove", 330, 262);
        CreateCue("next", 440, 587);
        CreateCue("correct", 523, 659, 784, 1047);
        CreateCue("wrong", 349, 262);

        var ui = new GameObject("Game Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasRect = (RectTransform)ui.transform;

        var background = Filled(canvasRect, "Backdrop", new Color32(240, 233, 249, 255), 0, 0, 0, 0);
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.offsetMin = Vector2.zero;
        background.rectTransform.offsetMax = Vector2.zero;
        safeRect = Rect(canvasRect, "Safe Area", 0, 0, 0, 0);
        RefreshSafeArea();
        FillParent(canvasRect, "Touch blossoms").gameObject.AddComponent<KotobaTouchBlossoms>();

        if (EventSystem.current == null)
        {
            var events = new GameObject("Touch and Mouse", typeof(EventSystem), typeof(StandaloneInputModule));
            events.GetComponent<EventSystem>().pixelDragThreshold = 7;
        }

        ShowScreen();
    }

    private void Update()
    {
        RefreshSafeArea();
        if (voice == null || music == null) return;
        bool reading = voice.isPlaying && voice.volume > 0f;
        musicDuck = Mathf.MoveTowards(musicDuck, reading ? .32f : 1f, Time.unscaledDeltaTime * (reading ? 8f : 2.5f));
        ApplyMusicLevel();
        if (music == levelMusic) StartMusic();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) PlayerPrefs.Save();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDrag();
    }

    private void RefreshSafeArea()
    {
        var screen = new Vector2Int(Screen.width, Screen.height);
        var safe = Screen.safeArea;
        if (screen.x == 0 || screen.y == 0 || (screen == previousScreen && safe == previousSafeArea)) return;
        previousScreen = screen;
        previousSafeArea = safe;
        safeRect.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
        safeRect.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
        safeRect.offsetMin = Vector2.zero;
        safeRect.offsetMax = Vector2.zero;
    }

    private void ShowScreen()
    {
        CancelDrag();
        voice.Stop();
        SwitchMusicForStage();
        if (uploadedPicture != null)
        {
            Destroy(uploadedPicture);
            uploadedPicture = null;
        }
        if (backdrop != null)
        {
            backdrop.gameObject.SetActive(false);
            Destroy(backdrop.gameObject);
            backdrop = null;
        }
        if (page != null)
        {
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }

        if (round.CurrentStage == KotobaRound.Stage.Home)
        {
            scaler.referenceResolution = new Vector2(1120, 650);
            page = FillParent(safeRect, "Home");
            ShowHome();
            return;
        }

        if (round.CurrentStage == KotobaRound.Stage.Menu || round.CurrentStage == KotobaRound.Stage.Vocabulary
            || round.CurrentStage == KotobaRound.Stage.Levels || round.CurrentStage == KotobaRound.Stage.Jlpt)
        {
            scaler.referenceResolution = round.CurrentStage == KotobaRound.Stage.Levels
                ? new Vector2(480, 700) : new Vector2(1120, 650);
            page = FillParent(safeRect, "Selection screen");
            bool levelMap = round.CurrentStage == KotobaRound.Stage.Levels;
            var background = Resources.Load<Texture2D>(levelMap ? "Backgrounds/LevelMapHinoki" : "Backgrounds/HomeOrchardPlate");
            if (background != null)
            {
                if (levelMap) ShowBackdrop(background, Color.white, (float)background.width / background.height);
                else ShowBackdrop(background, new Color(1f, .98f, .94f, .75f));
            }
            if (round.CurrentStage == KotobaRound.Stage.Menu) ShowMenu();
            else if (round.CurrentStage == KotobaRound.Stage.Jlpt) ShowJlptSelection();
            else if (round.CurrentStage == KotobaRound.Stage.Levels) ShowLevelMap();
            else ShowVocabulary();
            return;
        }

        if (round.CurrentStage == KotobaRound.Stage.Study)
        {
            scaler.referenceResolution = new Vector2(1120, 650);
            page = FillParent(safeRect, "Phòng học");
            ShowStudyRoom();
            return;
        }

        if (round.CurrentStage == KotobaRound.Stage.Adventure || round.CurrentStage == KotobaRound.Stage.Challenge)
        {
            scaler.referenceResolution = new Vector2(1120, 650);
            page = FillParent(safeRect, "Puzzle screen");
            var layout = Centered(page, "Landscape puzzle", 1040, 552);
            var wood = Resources.Load<Texture2D>("Backgrounds/LevelMapHinoki");
            if (wood != null) ShowBackdrop(wood, Color.white, (float)wood.width / wood.height);
            ShowRound(layout);
            StartCoroutine(Enter(layout.GetComponent<CanvasGroup>()));
            return;
        }

        scaler.referenceResolution = new Vector2(520, 820);
        page = FillParent(safeRect, "Summary screen");
        var summary = Centered(page, "Summary controls", 480, 748);

        var mark = Filled(summary, "Brand mark", Purple, 0, 0, 46, 46, true);
        Label(mark.rectTransform, "あ", Color.white, 26, 0, 0, 46, 46);
        Label(summary, "Kotoba Quest", Ink, 20, 58, 0, 200, 46, TextAnchor.MiddleLeft, true);
        var summarySettings = SettingsButton(summary, 416, -7);
        AttachAudioSettings(summary, summarySettings);
        AddLanguageButton(summary, 416, 59);

        var card = Filled(summary, "Game card", Paper, 0, 61, 480, 676, true).rectTransform;
        ShowSummary(card);

        StartCoroutine(Enter(card.gameObject.AddComponent<CanvasGroup>()));
    }

    private string T(string key) => KotobaLocalization.Get(key);
    private string F(string key, params object[] args) => KotobaLocalization.Format(key, args);

    // Noto Sans CJK JP draws Simplified Chinese with Japanese glyph shapes. If a font named
    // KotobaFontSC (e.g. Noto Sans SC) is placed in Assets/Resources, it is used for Chinese.
    private Font chineseFont;
    private bool chineseFontLoaded;

    private Font UiFont
    {
        get
        {
            if (KotobaLocalization.Current != KotobaLanguage.Chinese) return font;
            if (!chineseFontLoaded)
            {
                chineseFont = Resources.Load<Font>("KotobaFontSC");
                chineseFontLoaded = true;
            }
            return chineseFont != null ? chineseFont : font;
        }
    }

    private void BuildLanguageSelector(RectTransform parent, bool firstLaunch, UnityEngine.Events.UnityAction onChosen)
    {
        Label(parent, firstLaunch ? T("welcome") : T("language"), Ink, 29, 25, 18, 600, 44,
            TextAnchor.MiddleCenter, true);
        if (firstLaunch)
            Label(parent, T("welcome_hint"), Muted, 15, 25, 63, 600, 27, TextAnchor.MiddleCenter);

        float startY = firstLaunch ? 111f : 78f;
        for (int index = 0; index < 5; index++)
        {
            var language = (KotobaLanguage)index;
            int captured = index;
            var button = Action(parent, KotobaLocalization.Flag(language) + "  " + KotobaLocalization.NativeName(language),
                false, 70, startY + index * 58, 510, 49, () =>
                {
                    KotobaLocalization.Set((KotobaLanguage)captured);
                    onChosen?.Invoke();
                });
            button.image.color = language == KotobaLocalization.Current ? WarmTile : Lilac;
            button.GetComponentInChildren<Text>().fontSize = 21;
        }
    }

    private void ShowHome()
    {
        var treeTexture = Resources.Load<Texture2D>("Backgrounds/PeachTree");
        var orchard = treeTexture != null ? Resources.Load<Texture2D>("Backgrounds/HomeOrchardPlate") : null;
        bool layeredOrchard = orchard != null;
        if (!layeredOrchard) orchard = Resources.Load<Texture2D>("Backgrounds/HomeOrchard");
        if (orchard != null)
        {
            ShowBackdrop(orchard, Color.white);
            if (layeredOrchard)
            {
                var tree = FillParent(backdrop, "Peach tree wind pivot");
                tree.anchorMin = new Vector2(.495f, .166f);
                tree.anchorMax = new Vector2(1.115f, 1.032f);
                tree.pivot = new Vector2(.616f, .028f);
                tree.offsetMin = tree.offsetMax = Vector2.zero;
                var treeArt = tree.gameObject.AddComponent<RawImage>();
                treeArt.texture = treeTexture;
                treeArt.raycastTarget = false;
                tree.gameObject.AddComponent<PeachTreeMotion>();
            }
            FillParent(backdrop, "Floating leaves").gameObject.AddComponent<OrchardWind>();
            FillParent(backdrop, "Continuous peach blossom wind").gameObject.AddComponent<PeachBlossomWind>();
        }

        var home = FillParent(page, "Home controls");
        AddCornerAudioSettings(home);

        var panel = Centered(home, "Home title and start", 890, 420);
        var glow = Rect(panel, "Soft light behind title", -75, -92, 1040, 590).gameObject.AddComponent<RawImage>();
        glow.texture = CreateTitleGlow();
        glow.raycastTarget = false;

        var logoTexture = Resources.Load<Texture2D>("Brand/KotobaQuestLogo");
        if (logoTexture != null)
        {
            var logo = Rect(panel, "Kotoba Quest logo", 121, 70, 648, 216).gameObject.AddComponent<RawImage>();
            logo.texture = logoTexture;
            logo.raycastTarget = false;
        }
        else
        {
            Label(panel, "ことばクエスト", Ink, 57, 121, 103, 648, 82, TextAnchor.MiddleCenter, true);
            Label(panel, "Kotoba Quest", Ink, 29, 121, 182, 648, 45);
        }
        OrangeAction(panel, T("start"), 315, 294, () =>
        {
            round.ShowMenu();
            Play("next");
            ShowScreen();
        });
        StartCoroutine(Enter(panel.gameObject.AddComponent<CanvasGroup>()));
    }

    private Button SettingsButton(RectTransform parent, float x, float y)
    {
        var hitArea = Filled(parent, "Cài đặt", Color.clear, x, y, 64, 60);
        hitArea.raycastTarget = true;
        var gear = Rect(hitArea.rectTransform, "Bánh răng", 12, 10, 40, 40).gameObject.AddComponent<RawImage>();
        gear.texture = Resources.Load<Texture2D>("Brand/SettingsGear");
        gear.color = Ink;
        gear.raycastTarget = false;
        var outline = gear.gameObject.AddComponent<Outline>();
        outline.effectColor = Paper;
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        var button = hitArea.gameObject.AddComponent<Button>();
        button.targetGraphic = gear;
        return button;
    }

    private void AddCornerAudioSettings(RectTransform controls, bool canExitLevel = false)
    {
        var settings = SettingsButton(controls, 0, 0);
        var corner = (RectTransform)settings.transform;
        corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
        corner.anchoredPosition = new Vector2(-30, -24);
        AttachAudioSettings(controls, settings, canExitLevel);
        AddLanguageButton(controls, -30, -92, true);
    }

    // A separate globe makes language easy to find without opening audio settings.
    private void AddLanguageButton(RectTransform parent, float x, float y, bool anchoredTopRight = false)
    {
        // Keep the hit area, but no white square behind the globe icon.
        var hitArea = Filled(parent, "Ngôn ngữ", Color.clear, x, y, 58, 58);
        hitArea.raycastTarget = true;
        if (anchoredTopRight)
        {
            hitArea.rectTransform.anchorMin = hitArea.rectTransform.anchorMax = hitArea.rectTransform.pivot = Vector2.one;
            hitArea.rectTransform.anchoredPosition = new Vector2(x, y);
        }
        var icon = Rect(hitArea.rectTransform, "Biểu tượng quả địa cầu", 10, 10, 38, 38).gameObject.AddComponent<Image>();
        icon.sprite = globe;
        icon.color = Ink;
        icon.raycastTarget = false;
        var button = hitArea.gameObject.AddComponent<Button>();
        button.targetGraphic = hitArea;
        button.onClick.AddListener(ShowLanguagePicker);
    }

    private void AttachAudioSettings(RectTransform controls, Button settings, bool canExitLevel = false)
    {
        var controlsGroup = controls.gameObject.AddComponent<CanvasGroup>();
        var overlay = FillParent(page, "Settings overlay");
        var shade = overlay.gameObject.AddComponent<Image>();
        shade.color = new Color32(27, 17, 45, 170);
        float dialogHeight = canExitLevel ? 566 : 502;
        var dialog = Centered(overlay, "Audio settings", 470, dialogHeight);
        Filled(dialog, "Settings surface", Paper, 0, 0, 470, dialogHeight, true);
        Label(dialog, T("settings"), Ink, 30, 28, 8, 414, 44, TextAnchor.MiddleLeft, true);
        Label(dialog, T("settings_hint"), Muted, 13, 28, 53, 414, 20,
            TextAnchor.MiddleLeft);
        var musicRow = VolumeRow(dialog, T("music_volume"), 79, WarmTile, Clay, musicVolume, value =>
        {
            musicVolume = value;
            ApplyMusicLevel();
            PlayerPrefs.SetFloat(MusicVolumeKey, value);
        });
        var soundRow = VolumeRow(dialog, T("sound_volume"), 193, Lilac, Purple, speaker.volume, value =>
        {
            speaker.volume = value;
            ApplyMusicLevel();
            PlayerPrefs.SetFloat(SoundVolumeKey, value);
        });
        VolumeRow(dialog, T("voice_volume"), 307, WarmTile, Clay, voice.volume, value =>
        {
            voice.volume = value;
            ApplyMusicLevel();
            PlayerPrefs.SetFloat(VoiceVolumeKey, value);
        });
        var musicButton = Action(musicRow, musicEnabled ? T("on") : T("off"), true, 321, 9, 80, 37, ToggleMusic);
        musicButton.image.color = Clay;
        musicLabel = musicButton.GetComponentInChildren<Text>();
        soundLabel = Action(soundRow, soundEnabled ? T("on") : T("off"), true, 321, 9, 80, 37, ToggleSound)
            .GetComponentInChildren<Text>();
        if (canExitLevel) AddExitLevelConfirmation(overlay, dialog);
        var close = Action(dialog, T("close"), false, 28, dialogHeight - 71, 414, 48, () =>
        {
            PlayerPrefs.Save();
            overlay.gameObject.SetActive(false);
            controlsGroup.interactable = controlsGroup.blocksRaycasts = true;
            EventSystem.current.SetSelectedGameObject(settings.gameObject);
        });
        overlay.gameObject.SetActive(false);
        settings.onClick.AddListener(() =>
        {
            CancelDrag();
            controlsGroup.interactable = controlsGroup.blocksRaycasts = false;
            overlay.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(close.gameObject);
        });
    }

    private void ShowLanguagePicker()
    {
        var overlay = FillParent(page, "Language overlay");
        overlay.gameObject.AddComponent<Image>().color = new Color32(27, 17, 45, 170);
        var picker = Centered(overlay, "Language settings", 650, 400);
        Filled(picker, "Language surface", Paper, 0, 0, 650, 400, true);
        BuildLanguageSelector(picker, false, ShowScreen);
        Action(picker, T("close"), false, 220, 347, 210, 38, () => Destroy(overlay.gameObject));
    }

    private void AddExitLevelConfirmation(RectTransform overlay, RectTransform settingsDialog)
    {
        var confirmation = Centered(overlay, "Xác nhận thoát ải", 440, 190);
        Filled(confirmation, "Nền xác nhận", Paper, 0, 0, 440, 190, true);
        Label(confirmation, T("exit_question"), Ink, 23, 20, 18, 400, 44,
            TextAnchor.MiddleCenter, true);
        Label(confirmation, T("exit_hint"), Muted, 17, 20, 66, 400, 32);

        var exit = Action(settingsDialog, T("exit_level"), true, 28, 431, 414, 48, null);
        exit.image.color = Coral;
        var stay = Action(confirmation, T("stay"), false, 24, 119, 186, 48, () =>
        {
            confirmation.gameObject.SetActive(false);
            settingsDialog.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(exit.gameObject);
        });
        var leave = Action(confirmation, T("exit_level"), true, 230, 119, 186, 48, () =>
        {
            PlayerPrefs.Save();
            GoToLevelMap();
        });
        leave.image.color = Coral;
        stay.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = leave };
        leave.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = stay };
        confirmation.gameObject.SetActive(false);
        exit.onClick.AddListener(() =>
        {
            settingsDialog.gameObject.SetActive(false);
            confirmation.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(stay.gameObject);
        });
    }

    private RectTransform VolumeRow(RectTransform dialog, string name, float y, Color surface, Color accent,
        float initialValue, UnityEngine.Events.UnityAction<float> apply)
    {
        var row = Filled(dialog, name, surface, 28, y, 414, 103, true).rectTransform;
        Label(row, name, Ink, 20, 15, 8, 292, 39, TextAnchor.MiddleLeft, true);
        var percent = Label(row, VolumePercent(initialValue), Ink, 16, 333, 49, 67, 41);

        var touchArea = Filled(row, "Volume slider", Color.clear, 14, 49, 306, 41).rectTransform;
        touchArea.GetComponent<Image>().raycastTarget = true;
        var track = Filled(touchArea, "Track", new Color32(206, 187, 177, 255), 11, 16, 284, 9, true);
        var fill = FillParent(track.rectTransform, "Volume fill").gameObject.AddComponent<Image>();
        fill.color = accent;
        fill.raycastTarget = false;

        var travel = Rect(touchArea, "Thumb travel", 11, 0, 284, 41);
        var thumb = Filled(travel, "Thumb", accent, 0, 0, 23, 23, true);
        var thumbRect = thumb.rectTransform;
        thumbRect.anchorMin = thumbRect.anchorMax = new Vector2(0f, .5f);
        thumbRect.pivot = Vector2.one * .5f;
        thumbRect.anchoredPosition = Vector2.zero;
        thumbRect.sizeDelta = new Vector2(23f, 23f);
        thumb.raycastTarget = true;

        var slider = touchArea.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = thumbRect;
        slider.targetGraphic = thumb;
        slider.minValue = 0;
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(Mathf.Round(initialValue * 100f));
        slider.onValueChanged.AddListener(value =>
        {
            float level = value / 100f;
            apply(level);
            percent.text = VolumePercent(level);
        });
        return row;
    }

    private static string VolumePercent(float level) => $"{Mathf.RoundToInt(level * 100f)}%";

    private void ShowBackdrop(Texture2D texture, Color tint, float aspectRatio = 1672f / 941f)
    {
        backdrop = FillParent(canvasRect, "Screen background");
        backdrop.SetSiblingIndex(safeRect.GetSiblingIndex());
        var art = backdrop.gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.color = tint;
        art.raycastTarget = false;
        var crop = backdrop.gameObject.AddComponent<AspectRatioFitter>();
        crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        crop.aspectRatio = aspectRatio;
    }

    private static Texture2D CreateTitleGlow()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Warm title light",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var position = new Vector2(x, y) * (2f / (size - 1)) - Vector2.one;
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, 1f, position.magnitude));
            pixels[y * size + x] = new Color(1f, .95f, .83f, .84f * fade);
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private RectTransform FillParent(Transform parent, string name)
    {
        var panel = Rect(parent, name, 0, 0, 0, 0);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        return panel;
    }

    private RectTransform Centered(Transform parent, string name, float width, float height)
    {
        var panel = Rect(parent, name, 0, 0, width, height);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        return panel;
    }

    private void ShowSummary(RectTransform card)
    {
        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        bool fiveWords = round.Total == KotobaRound.StudyWordsPerLevel;
        Color accent = challenge ? LevelColors[KotobaRound.AdventureLevelsPerGroup] : Green;
        var cover = Filled(card, "Summary art", challenge ? Lilac : WarmTile, 20, 20, 440, 220, true).rectTransform;
        Label(cover, challenge ? $"{round.Score}/{round.Total}" : fiveWords ? $"{round.Total}/{round.Total}" : round.CurrentWord.Kana,
            accent, 60, 20, 16, 400, 178, TextAnchor.MiddleCenter, true);
        Label(card, challenge ? T("challenge_caps") : T("adventure_caps"),
            accent, 16, 20, 260, 440, 35, TextAnchor.MiddleCenter, true);
        Label(card, challenge ? (round.ChallengeFailed ? T("retry_caps") : T("victory_caps")) : F("level_complete", round.LevelIndex + 1),
            Ink, 35, 20, 306, 440, 60, TextAnchor.MiddleCenter, true);
        Label(card, challenge ? (round.ChallengeFailed ? T("challenge_failed")
                : F("challenge_won", round.Score))
            : fiveWords ? F("all_words_correct", round.Total)
                : $"{round.CurrentWord.Reading} · {round.CurrentWord.Meaning}", Muted, 20, 38, 390, 404, 95);

        int nextLevel = round.LevelIndex + 1;
        bool hasNextLevel = nextLevel < round.LevelCount;
        Action(card, hasNextLevel ? F("next_level", nextLevel + 1) : T("play_again"),
            true, 68, 566, 344, 59, () => PlayLevel(hasNextLevel ? nextLevel : round.LevelIndex));
        Action(card, T("choose_level"), false, 68, 634, 344, 37, GoToLevelMap);
    }

    private void ShowRound(RectTransform layout)
    {
        bool challenge = round.CurrentStage == KotobaRound.Stage.Challenge;
        Color accent = challenge ? Coral : Clay;
        var panelColor = new Color32(255, 247, 233, 255);
        Color surface = challenge ? new Color32(250, 230, 221, 255) : WarmTile;
        var header = Filled(layout, "Progress header", Paper, 0, 0, 1040, 74, true).rectTransform;
        string levelType = challenge ? T("level_challenge") : T("level_adventure");
        Label(header, F("level_header", round.LevelIndex + 1, levelType), Ink, 25, 24, 7, 330, 36,
            TextAnchor.MiddleLeft, true);
        if (challenge)
        {
            Label(header, F("question_n", round.Question + 1, round.Total), Ink, 18, 690, 8, 236, 30,
                TextAnchor.MiddleRight, true);
            const float trackWidth = 226;
            Filled(header, "Progress track", WarmLine, 700, 45, trackWidth, 8, true);
            float progress = (float)(round.Question + 1) / round.Total;
            Filled(header, "Current progress", accent, 700, 45, trackWidth * progress, 8, true);
        }
        Label(header, round.CurrentWord.IsCustom ? T("custom_word") : T("category_fruit"), Muted, 16,
            24, 42, 300, 24, TextAnchor.MiddleLeft);
        AttachAudioSettings(layout, SettingsButton(header, 960, 7), canExitLevel: true);

        var question = Filled(layout, "Question card", panelColor, 0, 92, 390, 460, true).rectTransform;
        Label(question, T("guess_picture"), Ink, 26, 20, 10, 350, 45, TextAnchor.MiddleCenter, true);
        const float pictureWidth = 354;
        const float pictureHeight = 300;
        const float imageSize = 242;
        picture = Filled(question, "Picture", surface, 18, 60, pictureWidth, pictureHeight, true).rectTransform;
        fruit = Rect(picture, "Ảnh câu hỏi", (pictureWidth - imageSize) / 2, (pictureHeight - imageSize) / 2,
            imageSize, imageSize);
        var art = fruit.gameObject.AddComponent<RawImage>();
        art.texture = LoadWordPicture(round.CurrentWord);
        if (round.CurrentWord.IsCustom && art.texture != null)
        {
            float scale = imageSize / Mathf.Max(art.texture.width, art.texture.height);
            fruit.sizeDelta = new Vector2(art.texture.width * scale, art.texture.height * scale);
            fruit.anchoredPosition += new Vector2((imageSize - fruit.sizeDelta.x) / 2f,
                -(imageSize - fruit.sizeDelta.y) / 2f);
        }
        art.raycastTarget = false;
        if (art.texture == null)
            Debug.LogWarning("Missing question image: " + round.CurrentWord.Image);
        wordPronunciation = Resources.Load<AudioClip>("Audio/Pronunciation/" + round.CurrentWord.Image);
        pronunciation = Action(question, T("listen"), false, 208, 385, 164, 52, PlayPronunciation);
        pronunciation.image.color = WarmLine;
        pronunciation.interactable = wordPronunciation != null;
        pronunciation.gameObject.SetActive(!challenge && wordPronunciation != null);
        float hintWidth = wordPronunciation == null ? pictureWidth : 175;
        readingHint = Filled(question, "Reading hint", WarmTile, 18, 374, hintWidth, 67, true).rectTransform;
        Label(readingHint, T("reading"), Muted, 14, 13, 4, hintWidth - 26, 22, TextAnchor.MiddleLeft);
        var reading = Label(readingHint, round.CurrentWord.Reading, accent, 23, 13, 25, hintWidth - 26, 38,
            TextAnchor.MiddleLeft, true);
        reading.resizeTextForBestFit = true;
        reading.resizeTextMinSize = 13;
        reading.resizeTextMaxSize = 23;
        readingHint.gameObject.SetActive(!challenge);
        StartCoroutine(FloatFruit(fruit));

        var answer = Filled(layout, "Answer card", panelColor, 408, 92, 632, 460, true).rectTransform;
        Label(answer, T("build_word"), Ink, 31, 23, 13, 586, 50, TextAnchor.MiddleLeft, true);
        Label(answer, T("build_hint"), Muted, 17, 24, 64, 584, 34,
            TextAnchor.MiddleLeft);

        answerRow = Filled(answer, "Vùng thả đáp án", new Color32(251, 243, 233, 255), 22, 109, 588, 105, true).rectTransform;
        slots = new Cell[round.Slots.Count];
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i] = NewCell(answerRow, 294 - (slots.Length * 94 - 12) / 2f + i * 94, 12, 82, 80, () =>
            {
                if (dragSource == null && round.Remove(index)) ChangeBoard("remove");
            });
            WireDrag(slots[i], index, true);
        }

        tray = Filled(answer, "Khay chữ", surface, 22, 232, 588, 96, true).rectTransform;
        tiles = new Cell[round.Letters.Count];
        float step = Mathf.Min(87, 566f / tiles.Length);
        float tileWidth = step - 9;
        for (int i = 0; i < tiles.Length; i++)
        {
            int index = i;
            float x = 294 - (tiles.Length * step - 9) / 2f + i * step;
            tiles[i] = NewCell(tray, x, 11, tileWidth, 72, () =>
            {
                if (dragSource == null) AddLetter(index);
            });
            WireDrag(tiles[i], index, false);
        }

        feedback = Label(answer, "", Green, 18, 22, 332, 588, 40, TextAnchor.MiddleCenter, true);
        clear = Action(answer, T("clear_letters"), false, 22, 382, 162, 57, () =>
        {
            if (dragSource != null) return;
            round.Clear();
            ChangeBoard("remove");
        });
        clear.image.color = WarmTile;
        check = Action(answer, T("check"), true, 201, 382, 409, 57, CheckOrAdvance);
        check.image.color = accent;
        check.GetComponentInChildren<Text>().fontSize = 21;
        RenderLetters();
    }

    private Texture2D LoadWordPicture(KotobaRound.Word word)
    {
        if (!word.IsCustom) return Resources.Load<Texture2D>("Fruit/" + word.Image);
        uploadedPicture = KotobaVocabulary.LoadImage(word.Image);
        return uploadedPicture;
    }

    private Cell NewCell(RectTransform parent, float x, float y, float width, float height,
        UnityEngine.Events.UnityAction onClick)
    {
        var bounds = Rect(parent, "Letter cell", x, y, width, height);
        var face = bounds.gameObject.AddComponent<Image>();
        face.sprite = rounded;
        face.type = Image.Type.Sliced;
        var button = bounds.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.transition = Selectable.Transition.None;
        if (onClick != null) button.onClick.AddListener(onClick);
        return new Cell
        {
            Rect = bounds, Face = face, Button = button,
            Label = Label(bounds, "", Ink, 34, 0, 0, width, height)
        };
    }

    private void WireDrag(Cell cell, int index, bool fromSlot)
    {
        var source = cell.Rect.gameObject.AddComponent<KotobaDrag>();
        source.Game = this;
        source.Index = index;
        source.FromSlot = fromSlot;
    }

    private void AddLetter(int index)
    {
        int slot = round.Add(index);
        if (slot < 0) return;
        ChangeBoard("place");
        StartCoroutine(Pulse(slots[slot].Rect));
    }

    private void ChangeBoard(string cue)
    {
        feedback.text = "";
        RenderLetters();
        Play(cue);
    }

    private void RenderLetters()
    {
        var selected = round.Slots;
        bool challenge = round.CurrentStage == KotobaRound.Stage.Challenge;
        bool study = round.CurrentStage == KotobaRound.Stage.Study;
        bool locked = round.Solved && !study;
        bool waitingForToss = study && (studyFlyingTile >= 0 || studyResolving || studyBossBusy);
        for (int i = 0; i < slots.Length; i++)
        {
            int tile = selected[i];
            slots[i].Label.text = tile < 0 ? "·" : round.Letters[tile].ToString();
            slots[i].Label.color = round.Solved ? Green : tile < 0 ? Muted : challenge ? Purple : Clay;
            slots[i].Face.color = round.Solved ? new Color32(220, 246, 225, 255)
                : tile < 0 ? (challenge ? Lilac : WarmLine)
                : challenge ? new Color32(221, 203, 248, 255) : new Color32(250, 209, 164, 255);
            if (study) StyleStudyIce(slots[i].Face, slots[i].Label, slots[i].Snow, tile);
            slots[i].Button.interactable = !locked && !waitingForToss && tile >= 0;
        }
        for (int i = 0; i < tiles.Length; i++)
        {
            bool available = !study || (i != studyFlyingTile && !round.IsStudyTileSpent(i));
            foreach (int index in selected) if (index == i) available = false;
            tiles[i].Label.text = available && !locked ? round.Letters[i].ToString() : "";
            tiles[i].Face.color = available && !locked ? Color.white : challenge ? Line : WarmLine;
            if (study)
            {
                tiles[i].Face.enabled = available;
                StyleStudyIce(tiles[i].Face, tiles[i].Label, tiles[i].Snow, i);
            }
            tiles[i].Button.interactable = available && !locked && !waitingForToss;
        }
        if (study) studyDrop.color = WarmLine;
        else
        {
            clear.interactable = !round.Solved && round.HasLetters;
            check.interactable = round.Complete || round.Solved;
        }
    }

    private void CheckOrAdvance()
    {
        if (dragSource != null) return;
        if (round.Solved)
        {
            round.Advance();
            if (round.CurrentStage == KotobaRound.Stage.Results && !IsLevelComplete(round.LevelIndex))
            {
                PlayerPrefs.SetInt(CompletedLevelKey + round.LevelIndex, 1);
                PlayerPrefs.Save();
            }
            Play("next");
            ShowScreen();
            return;
        }

        var outcome = round.Check();
        if (outcome == KotobaRound.Answer.Incomplete) return;
        if (outcome == KotobaRound.Answer.Retry)
        {
            feedback.color = Coral;
            feedback.text = T("wrong_retry");
            Play("wrong");
            StartCoroutine(Shake(answerRow));
            return;
        }

        feedback.color = Green;
        feedback.text = $"{T("correct")}   {round.CurrentWord.Kana}  ·  {round.CurrentWord.Meaning}";
        readingHint.gameObject.SetActive(true);
        pronunciation.gameObject.SetActive(wordPronunciation != null);
        RenderLetters();
        tray.gameObject.SetActive(false);
        clear.gameObject.SetActive(false);
        check.GetComponentInChildren<Text>().text = round.Question + 1 < round.Total ? T("next_question")
            : round.CurrentStage == KotobaRound.Stage.Challenge ? T("see_results") : T("finish_level");
        Play("correct");
        StartCoroutine(Pulse(answerRow));
        StartCoroutine(Celebrate());
    }

    internal void BeginDrag(KotobaDrag source, PointerEventData evt)
    {
        bool study = round.CurrentStage == KotobaRound.Stage.Study;
        if (dragSource != null || evt.button != PointerEventData.InputButton.Left
            || (study ? studyFlyingTile >= 0 || studyResolving || studyBossBusy : round.Solved)) return;
        int number = source.FromSlot ? round.Slots[source.Index] : source.Index;
        if (number < 0 || (!source.FromSlot && !tiles[number].Button.interactable)) return;
        if (study && !source.FromSlot && !CanLiftStudyTile(number)) return;

        dragSource = source;
        pointerId = evt.pointerId;
        dragTile = number;
        evt.eligibleForClick = false;
        var fromRect = (RectTransform)source.transform;
        Vector2 size = study ? Vector2.one * StudyIceSize : fromRect.rect.size;
        Color accent = round.CurrentStage == KotobaRound.Stage.Challenge ? Purple : Clay;
        var token = Filled(canvasRect, "Dragged letter", accent, 0, 0, size.x, size.y, true);
        ghost = token.rectTransform;
        ghost.anchorMin = ghost.anchorMax = new Vector2(.5f, .5f);
        ghost.pivot = new Vector2(.5f, .5f);
        ghost.localRotation = Quaternion.Euler(0, 0, -9);
        var lettering = Label(ghost, round.Letters[number].ToString(), Color.white, 34, 0, 0, size.x, size.y);
        if (study) StyleStudyIce(token, lettering, AddStudySnow(token), number);
        DimDraggedLetter(source);
        Play("pick");
        UpdateDrag(source, evt);
    }

    internal void UpdateDrag(KotobaDrag source, PointerEventData evt)
    {
        if (source != dragSource || pointerId != evt.pointerId) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, evt.position, null, out var local);
        ghost.anchoredPosition = local + new Vector2(0, evt.pointerId >= 0 ? 23 : 0);
        int target = FindTarget(source, evt.position);
        if (target == highlighted) return;

        RenderLetters();
        DimDraggedLetter(source);
        highlighted = target;
        if (target >= 0 && (round.CurrentStage != KotobaRound.Stage.Study
            || !source.FromSlot || round.Slots[target] < 0))
        {
            if (round.CurrentStage == KotobaRound.Stage.Study && !source.FromSlot)
                studyDrop.color = new Color32(246, 180, 112, 255);
            var targetFace = slots[target].Face;
            targetFace.color = round.CurrentStage == KotobaRound.Stage.Study
                ? Color.Lerp(targetFace.color, new Color32(103, 208, 255, 255), .24f)
                : round.CurrentStage == KotobaRound.Stage.Challenge
                    ? new Color32(191, 159, 235, 255) : new Color32(246, 180, 112, 255);
        }
    }

    private void DimDraggedLetter(KotobaDrag source)
    {
        var face = source.GetComponent<Image>();
        if (round.CurrentStage == KotobaRound.Stage.Study)
        {
            Color tint = StudyIceColor(dragTile);
            tint.a = .55f;
            face.color = tint;
            var sourceCell = source.FromSlot ? slots[source.Index] : tiles[source.Index];
            if (sourceCell.Snow != null) sourceCell.Snow.color = new Color(1f, 1f, 1f, tint.a);
        }
        else face.color = Line;
    }

    internal void EndDrag(KotobaDrag source, PointerEventData evt)
    {
        if (source != dragSource || pointerId != evt.pointerId) return;
        int target = FindTarget(source, evt.position);
        int tile = dragTile;
        CancelDrag();

        if (round.CurrentStage == KotobaRound.Stage.Study)
        {
            DropStudyLetter(tile, source, target, evt.position);
            return;
        }
        if (!source.FromSlot)
        {
            if (target >= 0) AddLetter(tile);
        }
        else if (target >= 0 && round.Move(source.Index, target))
        {
            ChangeBoard("place");
            StartCoroutine(Pulse(slots[target].Rect));
        }
        else if (target < 0 && RectTransformUtility.RectangleContainsScreenPoint(tray, evt.position) && round.Remove(source.Index))
        {
            ChangeBoard("remove");
        }
    }

    private int FindTarget(KotobaDrag source, Vector2 position)
    {
        if (!source.FromSlot)
        {
            bool overTarget = round.CurrentStage == KotobaRound.Stage.Study
                ? IsOverStudyMonkey(position) || FindStudyShelf(position, out _) == studyMonkeyShelf
                : RectTransformUtility.RectangleContainsScreenPoint(answerRow, position);
            return overTarget ? round.FirstEmpty : -1;
        }

        for (int i = 0; i < slots.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].Rect, position)) return i;
        return -1;
    }

    private void CancelDrag()
    {
        if (dragSource == null) return;
        Destroy(ghost.gameObject);
        dragSource = null;
        ghost = null;
        highlighted = -1;
        RenderLetters();
    }

    private RectTransform Rect(Transform parent, string objectName, float x, float y, float width, float height)
    {
        var rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private Image Filled(Transform parent, string objectName, Color color, float x, float y,
        float width, float height, bool soft = false)
    {
        var image = Rect(parent, objectName, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (soft)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private Text Label(Transform parent, string value, Color color, int size, float x, float y,
        float width, float height, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
    {
        var label = Rect(parent, "Text", x, y, width, height).gameObject.AddComponent<Text>();
        label.font = UiFont;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = alignment;
        label.color = color;
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private const float OrangeButtonWidth = 260;
    private const float OrangeButtonHeight = 68;
    private const float OrangeButtonDepth = 5;

    private Button OrangeAction(Transform parent, string title, float x, float y,
        UnityEngine.Events.UnityAction onClick, float width = OrangeButtonWidth)
    {
        var shadow = Filled(parent, title + " depth", new Color32(129, 49, 22, 230), x,
            y + OrangeButtonDepth, width, OrangeButtonHeight, true);
        shadow.pixelsPerUnitMultiplier = .35f;
        var button = Action(parent, title, true, x, y, width, OrangeButtonHeight, onClick);
        button.image.color = new Color32(188, 73, 23, 255);
        button.image.pixelsPerUnitMultiplier = .35f;
        var colors = button.colors;
        colors.highlightedColor = new Color32(255, 234, 200, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(230, 191, 160, 255);
        button.colors = colors;
        button.GetComponentInChildren<Text>().fontSize = 26;
        return button;
    }

    private Button Action(Transform parent, string title, bool primary, float x, float y,
        float width, float height, UnityEngine.Events.UnityAction onClick)
    {
        var face = Filled(parent, title, primary ? Purple : Lilac, x, y, width, height, true);
        face.raycastTarget = true;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.highlightedColor = new Color32(235, 224, 252, 255);
        colors.pressedColor = new Color32(209, 190, 236, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(1, 1, 1, .56f);
        button.colors = colors;
        if (onClick != null) button.onClick.AddListener(onClick);
        Label(face.rectTransform, title, primary ? Color.white : Purple, 17, 4, 0, width - 8,
            height, TextAnchor.MiddleCenter, true);
        return button;
    }

    private static Sprite MakeRoundedSprite()
    {
        const int size = 32;
        const int radius = 12;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Rounded UI panel",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size * .5f) - (size * .5f - radius));
            float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size * .5f) - (size * .5f - radius));
            float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
            pixels[y * size + x] = new Color(1, 1, 1, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), Vector2.one / 2f, 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    // Original, small line-art globe for the language control. It is drawn at
    // runtime so no third-party icon asset or licence is needed.
    private static Sprite MakeGlobeSprite()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Kotoba Quest language globe",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = (x + .5f - size * .5f) / (size * .42f);
            float py = (y + .5f - size * .5f) / (size * .42f);
            float radius = Mathf.Sqrt(px * px + py * py);
            bool onLine = Mathf.Abs(radius - 1f) < .055f;
            float edge = Mathf.Sqrt(Mathf.Max(0f, 1f - py * py));
            onLine |= Mathf.Abs(py) < .05f || Mathf.Abs(py - .52f) < .05f || Mathf.Abs(py + .52f) < .05f;
            onLine |= Mathf.Abs(px) < .05f;
            onLine |= Mathf.Abs(Mathf.Abs(px) - edge * .52f) < .05f;
            bool inside = radius <= 1.05f && Mathf.Abs(py) <= 1.05f;
            pixels[y * size + x] = inside && onLine ? Color.white : Color.clear;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), Vector2.one * .5f, 100f);
    }

    private void StartMusic()
    {
        if (music.isPlaying) return;
        if (music == levelMusic)
        {
            if (music.clip == null || music.clip.loadState != AudioDataLoadState.Loading)
                PlayNextLevelTrack();
        }
        else if (music.clip != null) music.Play();
    }

    private void SwitchMusicForStage()
    {
        var stage = round.CurrentStage;
        bool inLevel = stage == KotobaRound.Stage.Study || stage == KotobaRound.Stage.Adventure
            || stage == KotobaRound.Stage.Challenge || stage == KotobaRound.Stage.Results;
        var next = inLevel && levelTracks.Length > 0 ? levelMusic : menuMusic;
        if (music == next) return;

        music.Stop();
        if (music == levelMusic)
        {
            levelMusic.clip = null;
            nextLevelTrack = levelTracks.Length;
        }
        music = next;
        music.mute = !musicEnabled;
        ApplyMusicLevel();
        StartMusic();
    }

    private void PlayNextLevelTrack()
    {
        if (nextLevelTrack == levelTracks.Length)
        {
            for (int i = levelTracks.Length - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (levelTracks[i], levelTracks[other]) = (levelTracks[other], levelTracks[i]);
            }

            if (levelTracks.Length > 1 && levelTracks[0] == levelMusic.clip)
            {
                int other = Random.Range(1, levelTracks.Length);
                (levelTracks[0], levelTracks[other]) = (levelTracks[other], levelTracks[0]);
            }
            nextLevelTrack = 0;
        }

        levelMusic.clip = levelTracks[nextLevelTrack++];
        levelMusic.Play();
    }

    private void ApplyMusicLevel()
    {
        const float relativeLimit = .35f;
        float ceiling = .28f;
        if (soundEnabled && speaker.volume > 0f)
            ceiling = Mathf.Min(ceiling, speaker.volume * relativeLimit);
        if (voice.volume > 0f)
            ceiling = Mathf.Min(ceiling, voice.volume * relativeLimit);
        music.volume = musicVolume * ceiling * musicDuck;
    }

    private void ToggleMusic()
    {
        musicEnabled = !musicEnabled;
        PlayerPrefs.SetInt(MusicKey, musicEnabled ? 1 : 0);
        PlayerPrefs.Save();
        musicLabel.text = musicEnabled ? T("on") : T("off");
        music.mute = !musicEnabled;
        if (musicEnabled) StartMusic();
    }

    private void ToggleSound()
    {
        soundEnabled = !soundEnabled;
        ApplyMusicLevel();
        PlayerPrefs.SetInt(SoundKey, soundEnabled ? 1 : 0);
        PlayerPrefs.Save();
        soundLabel.text = soundEnabled ? T("on") : T("off");
        if (soundEnabled) Play("place");
        else speaker.Stop();
    }

    private void PlayPronunciation()
    {
        if (wordPronunciation == null || voice.volume <= 0f) return;
        voice.Stop();
        voice.clip = wordPronunciation;
        musicDuck = .32f;
        ApplyMusicLevel();
        voice.Play();
    }

    private void Play(string cue)
    {
        if (soundEnabled) speaker.PlayOneShot(cues[cue]);
    }

    private void CreateCue(string cue, params float[] frequencies)
    {
        const int rate = 44100;
        const float gap = .072f;
        const float note = .175f;
        var samples = new float[Mathf.CeilToInt(((frequencies.Length - 1) * gap + note) * rate)];
        for (int n = 0; n < frequencies.Length; n++)
        {
            int start = Mathf.RoundToInt(n * gap * rate);
            for (int i = 0; i < Mathf.FloorToInt(note * rate) && start + i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float attack = Mathf.Min(1f, t / .012f);
                float decay = Mathf.Pow(1f - t / note, 2);
                samples[start + i] += .21f * Mathf.Sin(2f * Mathf.PI * frequencies[n] * t) * attack * decay;
            }
        }
        var clip = AudioClip.Create(cue, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        cues.Add(cue, clip);
    }

    private static IEnumerator Enter(CanvasGroup group)
    {
        const float duration = .22f;
        for (float time = 0; time < duration && group != null; time += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(.45f, 1, time / duration);
            yield return null;
        }
        if (group != null) group.alpha = 1;
    }

    private IEnumerator FloatFruit(RectTransform art)
    {
        Vector2 origin = art.anchoredPosition;
        for (float time = 0; art != null && !round.Solved; time += Time.unscaledDeltaTime)
        {
            art.anchoredPosition = origin + Vector2.up * (5f * Mathf.Sin(time * 2.6f));
            art.localRotation = Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(time * 2.6f));
            yield return null;
        }
        if (art != null)
        {
            art.anchoredPosition = origin;
            art.localRotation = Quaternion.identity;
        }
    }

    private static IEnumerator Pulse(RectTransform target)
    {
        const float duration = .25f;
        for (float time = 0; time < duration && target != null; time += Time.unscaledDeltaTime)
        {
            target.localScale = Vector3.one * (1 + .11f * Mathf.Sin(Mathf.PI * time / duration));
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }

    private static IEnumerator Shake(RectTransform target)
    {
        const float duration = .34f;
        Vector2 origin = target.anchoredPosition;
        for (float time = 0; time < duration && target != null; time += Time.unscaledDeltaTime)
        {
            float ratio = time / duration;
            target.anchoredPosition = origin + Vector2.right * (9 * Mathf.Sin(ratio * Mathf.PI * 4) * (1 - ratio));
            yield return null;
        }
        if (target != null) target.anchoredPosition = origin;
    }

    private IEnumerator Celebrate()
    {
        const float duration = .65f;
        var board = picture;
        board.GetComponent<Image>().color = new Color32(214, 242, 220, 255);
        StartCoroutine(Pulse(fruit));
        var bits = new Image[12];
        for (int i = 0; i < bits.Length; i++)
        {
            bits[i] = Filled(board, "Confetti", confettiColors[i % confettiColors.Length], 215, 109, 8, 12, true);
        }

        for (float time = 0; time < duration && board != null; time += Time.unscaledDeltaTime)
        {
            float p = time / duration;
            for (int i = 0; i < bits.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / bits.Length;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                bits[i].rectTransform.anchoredPosition = new Vector2(215, -109)
                    + direction * (22 + 113 * p) + Vector2.down * (40 * p * p);
                bits[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i * 19 + 170 * p);
                var color = confettiColors[i % confettiColors.Length];
                color.a = 1 - p;
                bits[i].color = color;
            }
            yield return null;
        }
        foreach (var bit in bits) if (bit != null) Destroy(bit.gameObject);
    }
}
