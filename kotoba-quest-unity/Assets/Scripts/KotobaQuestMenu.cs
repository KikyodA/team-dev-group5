using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class KotobaQuest
{
    private void GoToMenu()
    {
        round.ShowMenu();
        Play("next");
        ShowScreen();
    }

    private void ShowMenu()
    {
        const float secondButtonTop = OrangeButtonHeight + 34;
        var controls = FillParent(page, "Main menu controls");
        const float thirdButtonTop = secondButtonTop * 2;
        const float fourthButtonTop = secondButtonTop * 3;
        var layout = Centered(controls, "Main menu", OrangeButtonWidth,
            fourthButtonTop + OrangeButtonHeight + OrangeButtonDepth);
        OrangeAction(layout, T("adventure"), 0, 0, () =>
        {
            round.ShowJlpt();
            Play("next");
            ShowScreen();
        });
        OrangeAction(layout, T("add_words"), 0, secondButtonTop, () =>
        {
            round.ShowVocabulary();
            Play("next");
            ShowScreen();
        });
        OrangeAction(layout, T("stats"), 0, thirdButtonTop, () =>
        {
            round.ShowStats();
            Play("next");
            ShowScreen();
        });
        OrangeAction(layout, T("my_level"), 0, fourthButtonTop, () =>
        {
            round.ShowMyLevel();
            Play("next");
            ShowScreen();
        });
        AddCornerAudioSettings(controls);
        StartCoroutine(Enter(controls.GetComponent<CanvasGroup>()));
    }

    private void GoToJlptSelection()
    {
        round.ShowJlpt();
        Play("next");
        ShowScreen();
    }

    private void ShowJlptSelection()
    {
        if (portrait)
        {
            ShowPortraitJlptSelection();
            return;
        }
        var controls = FillParent(page, "Chọn cấp độ JLPT");
        var layout = Centered(controls, "Các cấp độ JLPT", 900, 320);
        var heading = Label(layout, T("select_jlpt"), Clay, 36,
            0, 0, 900, 56, TextAnchor.MiddleCenter, true);
        var outline = heading.gameObject.AddComponent<Outline>();
        outline.effectColor = Paper;
        outline.effectDistance = new Vector2(2, -2);
        Label(layout, "N5  →  N1", Clay, 21, 0, 60, 900, 36,
            TextAnchor.MiddleCenter, true);

        var notice = Label(layout, T("select_level_hint"), Clay, 22,
            0, 256, 900, 52, TextAnchor.MiddleCenter, true);
        var noticeOutline = notice.gameObject.AddComponent<Outline>();
        noticeOutline.effectColor = Paper;
        noticeOutline.effectDistance = new Vector2(1, -1);
        for (int i = 0; i < 5; i++)
        {
            int level = 5 - i;
            var holder = Rect(layout, "Cấp độ N" + level, i * 180, 124, 164, 104);
            var button = OrangeAction(holder, "N" + level, 0, 0, () =>
            {
                Play("next");
                if (level == 5)
                {
                    round.LoadLevels(vocabulary.Words());
                    ShowScreen();
                }
                else
                {
                    notice.text = F("jlpt_preparing", level);
                }
            }, 164f);
            button.name = "JLPT N" + level;
            Label(layout, level == 5 ? T("start_learning") : T("coming_soon"), Clay, 17,
                i * 180, 222, 164, 28, TextAnchor.MiddleCenter, true);
        }
        var back = Action(controls, "←", true, 24, 24, 64, 60, GoToMenu);
        back.name = "Quay lại";
        back.image.color = Clay;
        back.GetComponentInChildren<Text>().fontSize = 40;
        AddCornerAudioSettings(controls);
        StartCoroutine(Enter(controls.GetComponent<CanvasGroup>()));
    }

    private static readonly Color32[] LevelColors =
    {
        new Color32(30, 151, 235, 255),
        new Color32(30, 151, 235, 255),
        new Color32(30, 151, 235, 255),
        new Color32(30, 151, 235, 255),
        new Color32(236, 65, 73, 255)
    };
    private static readonly Color32 CompletedLevelColor = new Color32(255, 196, 43, 255);
    private static readonly Color32 CompletedPathColor = new Color32(255, 211, 71, 255);

    private const string CompletedLevelKey = "Kotoba.Level.Completed.";

    private static bool IsLevelComplete(int index) => PlayerPrefs.GetInt(CompletedLevelKey + index) == 1;

    private void ShowLevelMap()
    {
        const float tileSize = 86;
        const float spacing = 152;
        const float topPadding = 64;
        const float bottomPadding = 150;
        const float footerHeight = 84;
        var controls = FillParent(page, "Level map");
        ShowLevelMapGroove(controls);
        var viewport = FillParent(controls, "Vùng cuộn ải");
        viewport.offsetMin = new Vector2(0, footerHeight);
        viewport.offsetMax = new Vector2(0, -78);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;
        float contentHeight = topPadding + spacing * (round.LevelCount - 1) + bottomPadding;
        var path = Rect(viewport, "Đường vượt ải", 0, 0, 0, contentHeight);
        path.anchorMin = path.anchorMax = new Vector2(.5f, 1);
        scroll.content = path;

        float firstLevelY = contentHeight - bottomPadding;
        int completed = 0;
        int selected = -1;
        var tiles = new Image[round.LevelCount];
        Text playLevelLabel = null;

        // Draw completed-path segments first, so the stage tiles sit above them.
        // A red challenge tile always remains red; completed normal stages turn gold.
        for (int index = 0; index < round.LevelCount - 1; index++)
        {
            if (!IsLevelComplete(index)) continue;
            float y = firstLevelY - spacing * index - tileSize / 2f;
            var pathLine = Filled(path, "Đường nối ải đã hoàn thành", CompletedPathColor,
                -8, y + tileSize - 4, 16, spacing - tileSize + 8, true);
            pathLine.rectTransform.SetAsFirstSibling();
        }

        void SelectLevel(int index)
        {
            if (selected >= 0) tiles[selected].enabled = false;
            selected = index;
            tiles[selected].enabled = true;
            playLevelLabel.text = KotobaRound.IsChallengeLevel(index)
                ? F("map_challenge_caps", index + 1) : F("map_level_caps", index + 1);
        }

        int firstUnfinished = -1;
        for (int index = 0; index < round.LevelCount; index++)
        {
            int level = index;
            float y = firstLevelY - spacing * index - tileSize / 2;
            bool complete = IsLevelComplete(index);
            if (complete) completed++;
            else if (firstUnfinished < 0) firstUnfinished = index;

            var rim = Filled(path, "Viền ải", new Color32(254, 195, 65, 255), -48, y - 5, 96, 99, true);
            tiles[index] = rim;
            rim.enabled = false;
            Filled(path, "Đế ô ải", new Color32(93, 50, 29, 210), -43, y + 7, tileSize, tileSize, true);
            var button = Action(path, (index + 1).ToString(), true, -43, y, tileSize, tileSize, () => SelectLevel(level));
            bool challenge = KotobaRound.IsChallengeLevel(index);
            Color tileColor = challenge ? LevelColors[KotobaRound.AdventureLevelsPerGroup]
                : complete ? CompletedLevelColor : LevelColors[0];
            button.image.color = tileColor;
            var face = button.image.rectTransform;
            var shine = Filled(face, "Ánh sáng ô ải", Color.Lerp(tileColor, Color.white, .30f),
                5, 4, tileSize - 10, 19, true);
            shine.rectTransform.SetAsFirstSibling();
            var number = button.GetComponentInChildren<Text>();
            number.fontSize = 33;
            var shadow = number.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(24, 46, 75, 190);
            shadow.effectDistance = new Vector2(1, -2);
            if (complete) Label(face, "✓", Color.white, 17, 59, 3, 20, 23);
        }

        var play = Rect(controls, "Nút chơi", -135, 0, 270, 90);
        play.anchorMin = play.anchorMax = new Vector2(.5f, 0);
        play.anchoredPosition = new Vector2(-135, footerHeight + 112);
        Filled(play, "Viền vàng", new Color32(243, 168, 35, 255), 0, 4, 270, 88, true);
        Filled(play, "Đế nút chơi", new Color32(15, 103, 51, 255), 6, 6, 258, 79, true);
        var playButton = Action(play, T("play_caps"), true, 6, 0, 258, 77, () => PlayLevel(selected));
        playButton.image.color = new Color32(19, 151, 66, 255);
        var playTitle = playButton.GetComponentInChildren<Text>();
        playTitle.fontSize = 36;
        playTitle.rectTransform.sizeDelta = new Vector2(250, 53);
        playLevelLabel = Label(playButton.transform, "", new Color32(255, 237, 129, 255), 17,
            0, 46, 258, 28, TextAnchor.MiddleCenter, true);
        SelectLevel(firstUnfinished < 0 ? round.LevelCount - 1 : firstUnfinished);

        void CenterSelected()
        {
            Canvas.ForceUpdateCanvases();
            float height = viewport.rect.height;
            float overflow = contentHeight - height;
            if (overflow <= 0) return;
            float target = firstLevelY - spacing * selected - Mathf.Max(height * .48f, 45);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / overflow);
        }

        var footer = FillParent(controls, "Điều hướng");
        footer.anchorMax = new Vector2(1, 0);
        footer.offsetMax = new Vector2(0, footerHeight);
        var horizontal = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
        horizontal.spacing = 2;
        horizontal.childControlWidth = horizontal.childControlHeight = true;
        AddMapTab(footer, T("home"), false, () =>
        {
            round.ShowHome();
            Play("next");
            ShowScreen();
        });
        AddMapTab(footer, T("adventure"), true, CenterSelected);
        AddMapTab(footer, T("review_level"), false, PlayReview);
        AddMapTab(footer, T("add_words"), false, () =>
        {
            round.ShowVocabulary();
            Play("next");
            ShowScreen();
        });

        var back = Action(controls, "←", true, 24, 10, 64, 60, GoToJlptSelection);
        back.name = "Quay lại";
        back.image.color = Clay;
        back.GetComponentInChildren<Text>().fontSize = 40;

        var progress = Label(controls, F("progress", completed, round.LevelCount), Ink, 19,
            0, 12, 240, 54, TextAnchor.MiddleCenter, true);
        progress.rectTransform.anchorMin = progress.rectTransform.anchorMax = new Vector2(.5f, 1);
        progress.rectTransform.anchoredPosition = new Vector2(-120, -12);
        AddCornerAudioSettings(controls);
        CenterSelected();
        StartCoroutine(Enter(controls.GetComponent<CanvasGroup>()));
    }

    private void ShowStudyRoom()
    {
        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        if (portrait)
        {
            ShowPortraitStudyRoom(challenge);
            return;
        }
        var room = Resources.Load<Texture2D>(challenge ? "Backgrounds/ChallengeGateEmpty" : "Backgrounds/StudyRoom");
        if (room != null) ShowBackdrop(room, Color.white, (float)room.width / room.height);
        KotobaStudyGuide guide = null;
        challengeWitch = null;
        if (challenge)
        {
            ShowChallengeWitch(backdrop);
        }
        else
        {
            var scene = backdrop != null ? backdrop : page;
            var sprite = FillParent(scene, "Góc học của cậu thiếu niên");
            var character = sprite.gameObject.AddComponent<RawImage>();
            character.texture = Resources.Load<Texture2D>("Brand/StudyGuideChibi");
            character.raycastTarget = false;
            if (character.texture != null)
                guide = sprite.gameObject.AddComponent<KotobaStudyGuide>();
            else character.enabled = false;
        }

        var controls = FillParent(page, "Điều hướng phòng học");
        if (challenge)
        {
            var title = Filled(controls, "Biển ải thách đấu", Paper, 0, 0, 150, 29, true).rectTransform;
            title.anchorMin = title.anchorMax = title.pivot = new Vector2(.5f, 1f);
            title.anchoredPosition = new Vector2(0f, -247f);
            challengeTitle = title.gameObject;
            Label(title, F("challenge_n_caps", round.LevelIndex + 1), Clay, 17, 0, 0, 150, 29,
                TextAnchor.MiddleCenter, true);
        }
        if (round.IsReview)
        {
            var sign = Filled(controls, "Review sign", Paper, 0, 0, 220, 28, true).rectTransform;
            sign.anchorMin = sign.anchorMax = sign.pivot = new Vector2(.5f, 1f);
            sign.anchoredPosition = new Vector2(0f, -4f);
            AddResultText(sign, T(round.ReviewKey), 16, Clay, 6, 0, 208, 28, true);
        }
        var letterShelves = new List<RectTransform>(KotobaRound.StudyShelfCount);
        var monkeyShelf = ShowStudyShelves(controls, letterShelves);
        if (monkeyShelf != null) ShowStudyPuzzle(controls, monkeyShelf, letterShelves, guide);
        else ShowStudyPicture(controls);
        AddCornerAudioSettings(controls, canExitLevel: true);
    }

    private RectTransform ShowStudyShelves(RectTransform controls, List<RectTransform> letterShelves)
    {
        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        var woodSlab = Resources.Load<Texture2D>("Brand/StudyWoodSlab");
        if (woodSlab == null) return null;
        var sprigs = Resources.Load<Texture2D>("Brand/StudyBranchSprigs");
        var twigArt = Resources.Load<Texture2D>("Brand/StudyBranches");

        var slabFrame = new Rect(.013f, .310f, .975f, .333f);
        const float slabHeightScale = 1.22f;
        const float seatY = .72f;
        const int shelvesPerSide = 4;
        float lowestShelfY = challenge ? .035f : .055f;
        var layer = FillParent(controls, "Ván gỗ đỡ khối chữ");
        RectTransform monkeyShelf = null;

        for (int side = 0; side < 2; side++)
        {
            bool left = side == 0;
            float highestShelfY = challenge ? (left ? .56f : .52f) : (left ? .75f : .71f);
            int firstTwigRow = left ? 0 : 1;
            for (int index = 0; index < shelvesPerSide; index++)
            {
                float heightOnScreen = Mathf.Lerp(highestShelfY, lowestShelfY, index / (shelvesPerSide - 1f));
                float length = challenge ? .395f : Random.Range(.37f, .385f);
                var shelf = Rect(layer, $"Ván gỗ {(left ? "trái" : "phải")} {index + 1}", 0, 0, 0, 0);
                shelf.anchorMin = new Vector2(left ? -.025f : 1.025f - length, heightOnScreen);
                shelf.anchorMax = new Vector2(left ? length - .025f : 1.025f, heightOnScreen);
                shelf.pivot = new Vector2(left ? 0f : 1f, seatY);
                shelf.anchoredPosition = Vector2.zero;

                var art = shelf.gameObject.AddComponent<RawImage>();
                art.texture = woodSlab;
                art.raycastTarget = false;
                art.uvRect = left ? slabFrame : new Rect(slabFrame.xMax, slabFrame.y,
                    -slabFrame.width, slabFrame.height);
                var fit = shelf.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                fit.aspectRatio = woodSlab.width * slabFrame.width
                    / (woodSlab.height * slabFrame.height * slabHeightScale);

                if (!challenge && sprigs != null)
                {
                    if (twigArt != null && (index == firstTwigRow || index == shelvesPerSide - 2))
                        AddShelfTwig(shelf, twigArt, sprigs, left);
                    AddShelfSprig(shelf, sprigs, left, Random.Range(.13f, .23f), .11f, true, true);
                    AddShelfSprig(shelf, sprigs, left, Random.Range(.12f, .23f), .94f, false, false);
                    AddShelfSprig(shelf, sprigs, left, Random.Range(.89f, .95f), .26f, true, true);
                }

                if (left && index == 0) monkeyShelf = shelf;
                else letterShelves.Add(shelf);
            }
        }
        return monkeyShelf;
    }

    private void AddShelfTwig(RectTransform shelf, Texture2D texture, Texture2D sprigs, bool left)
    {
        var frame = new Rect(.014f, .161f, .972f, .754f);
        float width = Random.Range(92f, 119f);
        float height = width * texture.height * frame.height / (texture.width * frame.width);
        float root = Random.Range(.29f, .42f);
        var twig = Rect(shelf, "Nhánh lá dưới ván", 0, 0, width, height);
        twig.anchorMin = twig.anchorMax = new Vector2(left ? root : 1f - root, .15f);
        twig.pivot = new Vector2(left ? 0f : 1f, .24f);
        twig.anchoredPosition = Vector2.zero;
        float angle = Random.Range(19f, 28f);
        twig.localRotation = Quaternion.Euler(0f, 0f, left ? -angle : angle);

        var art = twig.gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.uvRect = left ? frame : new Rect(frame.xMax, frame.y, -frame.width, frame.height);
        art.raycastTarget = false;

        AddShelfSprig(twig, sprigs, left, .43f, .72f, false, true);
        AddShelfSprig(twig, sprigs, left, .79f, .13f, true, true);
    }

    private static readonly Rect BranchLeafFrame = new Rect(.094f, .118f, .350f, .314f);
    private static readonly Rect[] BranchFlowerFrames =
    {
        new Rect(.096f, .582f, .334f, .324f),
        new Rect(.546f, .582f, .344f, .324f),
        new Rect(.550f, .118f, .343f, .314f)
    };

    private void AddShelfSprig(RectTransform shelf, Texture2D atlas, bool left, float along, float y,
        bool below, bool leavesOnly)
    {
        Rect frame = leavesOnly ? BranchLeafFrame : BranchFlowerFrames[Random.Range(0, BranchFlowerFrames.Length)];
        float size = Random.Range(23f, 44f);
        float x = left ? along : 1f - along;
        var sprig = Rect(shelf, leavesOnly ? "Cụm lá" : "Cụm hoa", 0, 0, size, size * frame.height / frame.width);
        sprig.anchorMin = sprig.anchorMax = new Vector2(x, y);
        sprig.pivot = new Vector2(.5f, .05f);
        sprig.anchoredPosition = Vector2.zero;
        float lean = left ? -25f : 25f;
        float angle = (below ? 180f : 0f) + lean + Random.Range(-22f, 22f);
        sprig.localRotation = Quaternion.Euler(0f, 0f, angle);
        var art = sprig.gameObject.AddComponent<RawImage>();
        art.texture = atlas;
        art.uvRect = frame;
        art.raycastTarget = false;
        if (leavesOnly) StartCoroutine(SwayStudyLeaves(sprig, angle));
    }

    private static IEnumerator SwayStudyLeaves(RectTransform leaves, float restingAngle)
    {
        float phase = Random.Range(0f, 2f * Mathf.PI);
        float speed = Random.Range(1.3f, 2.1f);
        float amplitude = Random.Range(4f, 7f);
        while (leaves != null && leaves.gameObject.activeInHierarchy)
        {
            float wind = Time.unscaledTime * speed + phase;
            float angle = restingAngle + amplitude * Mathf.Sin(wind) + Mathf.Sin(wind * 2.3f);
            leaves.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
    }

    private void ShowStudyPicture(RectTransform controls)
    {
        const float width = 144;
        const float height = 112;
        const float inset = 9;
        var frame = Filled(controls, "Khung ảnh phòng học", new Color32(148, 81, 43, 255),
            0, 0, width, height, true).rectTransform;
        frame.anchorMin = frame.anchorMax = new Vector2(.5f, 1f);
        frame.pivot = new Vector2(.5f, 1f);
        frame.anchoredPosition = new Vector2(0f, -16f);
        Filled(frame, "Nền ảnh", Paper, 3, 3, width - 6, height - 6, true);
        var counter = Filled(frame, "Tiến độ từ vựng", Clay, width + 9, 2, 48, 29, true).rectTransform;
        Label(counter, $"{round.Question + 1}/{round.Total}", Paper, 15, 0, 0, 48, 29, TextAnchor.MiddleCenter, true);

        var texture = LoadWordPicture(round.CurrentWord);
        if (texture == null)
        {
            Label(frame, T("no_image"), Muted, 15, 0, 0, width, height);
            return;
        }

        float fit = Mathf.Min((width - 2 * inset) / texture.width, (height - 2 * inset) / texture.height);
        var picture = Centered(frame, "Ảnh của ải", texture.width * fit, texture.height * fit);
        var image = picture.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
    }

    private void ShowLevelMapGroove(RectTransform controls)
    {
        const float width = 405;
        const float left = -width / 2;
        float overscan = canvasRect.rect.height;

        void DrawLayer(string name, Color color, float x, float layerWidth)
        {
            var layer = Filled(controls, name, color, 0, 0, 0, 0).rectTransform;
            layer.anchorMin = new Vector2(.5f, 0);
            layer.anchorMax = new Vector2(.5f, 1);
            layer.offsetMin = new Vector2(x, -overscan);
            layer.offsetMax = new Vector2(x + layerWidth, overscan);
        }

        DrawLayer("Mép gỗ bắt sáng", new Color32(255, 236, 191, 205), left, width);
        DrawLayer("Bóng mép rãnh", new Color32(100, 51, 24, 150), left, width - 5);
        DrawLayer("Đáy rãnh gỗ", new Color32(98, 50, 25, 102), left + 7, width - 17);
        DrawLayer("Mặt rãnh gỗ", new Color32(246, 166, 85, 80), left + 14, width - 30);
    }

    private void AddMapTab(RectTransform footer, string title, bool active, UnityEngine.Events.UnityAction onClick)
    {
        var tab = Action(footer, title, true, 0, 0, 160, 84, onClick);
        tab.image.color = active ? new Color32(70, 91, 221, 255) : new Color32(72, 65, 137, 255);
        var label = tab.GetComponentInChildren<Text>();
        label.fontSize = 22;
        var textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
    }

    private void PlayLevel(int index)
    {
        round.ShowStudy(index);
        Play("next");
        ShowScreen();
    }

    private void GoToLevelMap()
    {
        round.ShowLevels();
        Play("next");
        ShowScreen();
    }

    private Button AddMenuHeader(RectTransform layout, string heading, string backLabel,
        UnityEngine.Events.UnityAction navigateBack, string extraLabel = null)
    {
        bool extra = extraLabel != null;
        if (portrait)
        {
            var bar = Filled(layout, "Menu header", Paper, 0, 0, 508, 72, true).rectTransform;
            Action(bar, backLabel, false, 12, 13, 104, 46, navigateBack);
            var title = Label(bar, heading, Ink, 24, 124, 10, extra ? 108 : 236, 52, TextAnchor.MiddleLeft, true);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 14;
            title.resizeTextMaxSize = 24;
            AttachAudioSettings(layout, SettingsButton(bar, 440, 6));
            AddLanguageButton(bar, 380, 7);
            return extra ? Action(bar, extraLabel, false, 236, 13, 140, 46, null) : null;
        }
        var header = Filled(layout, "Menu header", Paper, 0, 0, 1040, 78, true).rectTransform;
        Action(header, backLabel, false, 17, 16, 142, 46, navigateBack);
        Label(header, heading, Ink, 30, 178, 13, extra ? 480 : 620, 53, TextAnchor.MiddleLeft, true);
        AttachAudioSettings(layout, SettingsButton(header, 960, 9));
        AddLanguageButton(header, 894, 9);
        return extra ? Action(header, extraLabel, false, 680, 16, 200, 46, null) : null;
    }

    private void ShowVocabulary()
    {
        // Upright phones stack the picture card under the word card.
        float formWidth = portrait ? 508 : 585;
        float pictureWidth = portrait ? 508 : 437;
        float fieldWidth = formWidth - 50;
        float previewWidth = pictureWidth - 44;
        var layout = Centered(page, "Add vocabulary", portrait ? 508 : 1040, portrait ? 1026 : 558);
        var myWords = AddMenuHeader(layout, T("add_words"), T("back"), GoToMenu,
            F("my_words", vocabulary.Words().Count()));
        var form = Filled(layout, "Word details", Paper, 0, portrait ? 86 : 96, formWidth, 462, true).rectTransform;
        var illustration = Filled(layout, "Word image", Paper,
            portrait ? 0 : 603, portrait ? 562 : 96, pictureWidth, 462, true).rectTransform;
        Label(form, T("word_japanese"), Ink, 18, 25, 10, fieldWidth - 18, 28, TextAnchor.MiddleLeft, true);
        Label(form, T("word_kanji"), Ink, 18, 25, 89, fieldWidth - 18, 28, TextAnchor.MiddleLeft, true);
        Label(form, T("word_romaji"), Ink, 18, 25, 168, fieldWidth - 18, 28, TextAnchor.MiddleLeft, true);
        Label(form, T("word_meaning"), Ink, 18, 25, 247, fieldWidth - 18, 28, TextAnchor.MiddleLeft, true);
        var kana = MakeTextField(form, T("example_kana"), 25, 40, fieldWidth, 44, 12);
        var kanji = MakeTextField(form, T("example_kanji"), 25, 119, fieldWidth, 44, 8);
        var reading = MakeTextField(form, T("example_reading"), 25, 198, fieldWidth, 44, 30);
        var meaning = MakeTextField(form, T("example_meaning"), 25, 277, fieldWidth, 44, 48);
        var feedback = Label(form, "", Muted, 15, 25, 325, fieldWidth, 50, TextAnchor.MiddleLeft);
        byte[] imageBytes = null;
        string editingId = null;

        Label(illustration, T("illustration"), Ink, 23, 23, 15, previewWidth - 2, 40, TextAnchor.MiddleLeft, true);
        var frame = Filled(illustration, "Image preview frame", WarmTile, 22, 63, previewWidth, 236, true).rectTransform;
        var empty = Label(frame, T("image_limits"), Muted, 16, 15, 15, previewWidth - 30, 206);
        var previewRect = Centered(frame, "Image preview", previewWidth - 30, 212);
        var preview = previewRect.gameObject.AddComponent<RawImage>();
        preview.raycastTarget = false;
        preview.enabled = false;
        var imagePath = MakeTextField(illustration, T("image_path"), 22, 315, previewWidth, 47, 0);

        void ShowPicture(Texture2D texture)
        {
            if (uploadedPicture != null) Destroy(uploadedPicture);
            uploadedPicture = texture;
            preview.texture = texture;
            preview.enabled = texture != null;
            empty.enabled = texture == null;
            if (texture == null) return;
            float factor = Mathf.Min((previewWidth - 30f) / texture.width, 212f / texture.height);
            previewRect.sizeDelta = new Vector2(texture.width * factor, texture.height * factor);
        }

        void ChooseImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            if (!KotobaVocabulary.TryReadImage(path, out var bytes, out var texture, out var message))
            {
                feedback.text = message;
                feedback.color = Coral;
                return;
            }

            imageBytes = bytes;
            ShowPicture(texture);
            feedback.text = T("image_chosen");
            feedback.color = Green;
        }

        var choose = Action(illustration, T("choose_file"), false, 22, 379, (previewWidth - 15) / 2f, 54,
            () => ShowImageBrowser(ChooseImage));
        choose.image.color = Lilac;
        Action(illustration, T("use_path"), false,
            22 + (previewWidth + 15) / 2f, 379, (previewWidth - 15) / 2f, 54, () => ChooseImage(imagePath.text));

        Button save = null, cancel = null;

        // Switches the form between adding a new word and editing an existing one.
        void SetEditing(KotobaRound.Word word)
        {
            editingId = word?.Image;
            kana.text = word?.Kana ?? "";
            kanji.text = word?.Kanji ?? "";
            reading.text = word?.Reading ?? "";
            meaning.text = word?.Meaning ?? "";
            imagePath.text = "";
            imageBytes = null;
            ShowPicture(word == null ? null : KotobaVocabulary.LoadImage(word.Image));
            feedback.text = "";
            bool editing = word != null;
            var rect = (RectTransform)save.transform;
            float saveWidth = editing ? (fieldWidth - 15) * .65f : fieldWidth;
            rect.sizeDelta = new Vector2(saveWidth, 54);
            var title = save.GetComponentInChildren<Text>();
            title.text = T(editing ? "save_changes" : "save_word");
            title.rectTransform.sizeDelta = new Vector2(saveWidth - 8, 54);
            cancel.gameObject.SetActive(editing);
        }

        void RefreshCount()
            => myWords.GetComponentInChildren<Text>().text = F("my_words", vocabulary.Words().Count());

        save = Action(form, T("save_word"), true, 25, 379, fieldWidth, 54, () =>
        {
            bool saved = vocabulary.TrySave(kana.text, reading.text, meaning.text, imageBytes, out var message,
                editingId, kanji.text);
            if (saved)
            {
                Play("correct");
                SetEditing(null);
                RefreshCount();
            }
            feedback.text = message;
            feedback.color = saved ? Green : Coral;
        });
        save.image.color = Clay;
        float cancelWidth = (fieldWidth - 15) * .35f;
        cancel = Action(form, T("cancel_edit"), false, 25 + fieldWidth - cancelWidth, 379, cancelWidth, 54,
            () => SetEditing(null));
        cancel.gameObject.SetActive(false);

        myWords.onClick.AddListener(() => ShowMyWords(SetEditing, word =>
        {
            if (editingId == word.Image) SetEditing(null);
            RefreshCount();
        }));
        StartCoroutine(Enter(layout.GetComponent<CanvasGroup>()));
    }

    private InputField MakeTextField(RectTransform parent, string hint, float x, float y, float width, float height, int limit)
    {
        var face = Filled(parent, hint, new Color32(250, 238, 224, 255), x, y, width, height, true);
        face.raycastTarget = true;
        var value = Label(face.rectTransform, "", Ink, 22, 13, 0, width - 26, height, TextAnchor.MiddleLeft);
        var placeholder = Label(face.rectTransform, hint, Muted, 18, 13, 0, width - 26, height, TextAnchor.MiddleLeft);
        var field = face.gameObject.AddComponent<InputField>();
        field.targetGraphic = face;
        field.textComponent = value;
        field.placeholder = placeholder;
        field.characterLimit = limit;
        field.lineType = InputField.LineType.SingleLine;
        return field;
    }
}
