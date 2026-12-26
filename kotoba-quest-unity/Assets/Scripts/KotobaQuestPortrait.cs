using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layouts for a phone held upright. Wide screens (desktop, landscape window) keep the original layouts.
/// All positions are in canvas units: the safe area is at least 540 wide and 1096 tall.
/// </summary>
public sealed partial class KotobaQuest
{
    private const float PortraitWidth = 540f;
    private const float PortraitPageHeight = 1096f;
    private const float PortraitPanelTop = 66f;
    private const float PortraitDeskBottom = 515f;
    private const float PortraitFirstShelf = 532f;
    // The challenge leaves room above the shelves for the witch's outstretched hand.
    private const float PortraitChallengeFirstShelf = 604f;
    private const float PortraitRoomAspect = 1672f / 941f;

    private bool portrait, rebuildingScreen;
    private Vector2Int builtScreen;
    private Rect builtSafeArea;
    // Full canvas size, the part above the safe area (notch), and the safe area's height.
    private Vector2 portraitCanvas;
    private float portraitNotch, portraitPage;
    // The witch's arm cut out of ChallengeReach/Frame01..05, same size and position as those frames.
    private Texture2D[] challengeReachArms;

    private void RememberScreen()
    {
        builtScreen = new Vector2Int(Screen.width, Screen.height);
        builtSafeArea = Screen.safeArea;
        portrait = Screen.height > Screen.width;
    }

    private void UseScale(float width, float height)
    {
        if (!portrait)
        {
            scaler.referenceResolution = new Vector2(width, height);
            return;
        }

        var safe = Screen.safeArea;
        float safeHeight = safe.height > 0f ? safe.height : Screen.height;
        float referenceHeight = PortraitPageHeight * Screen.height / safeHeight;
        scaler.referenceResolution = new Vector2(PortraitWidth, referenceHeight);
        // Same result as CanvasScaler's Expand mode, known before the canvas is laid out.
        float unit = Mathf.Min(Screen.width / PortraitWidth, Screen.height / referenceHeight);
        portraitCanvas = new Vector2(Screen.width, Screen.height) / unit;
        portraitNotch = Mathf.Max(0f, Screen.height - safe.yMax) / unit;
        portraitPage = safeHeight / unit;
    }

    private void RebuildForScreenChange()
    {
        if (page == null || Screen.width == 0 || Screen.height == 0) return;
        if (builtScreen.x == Screen.width && builtScreen.y == Screen.height && builtSafeArea == Screen.safeArea) return;

        bool turned = Screen.height > Screen.width != portrait;
        // Typed text would be lost, and wide layouts already stretch by themselves.
        if (!turned && (!portrait || round.CurrentStage == KotobaRound.Stage.Vocabulary)) return;
        if (dragSource != null) return;
        if (round.CurrentStage == KotobaRound.Stage.Study
            && (studyFlyingTile >= 0 || studyResolving || studyBossBusy)) return;

        rebuildingScreen = true;
        try { ShowScreen(); }
        finally { rebuildingScreen = false; }
    }

    private void CropBackdropForPortrait(float aspectRatio, float focusX)
    {
        float height = Mathf.Max(portraitCanvas.y, portraitCanvas.x / aspectRatio);
        float width = height * aspectRatio;
        backdrop.anchorMin = backdrop.anchorMax = backdrop.pivot = new Vector2(.5f, .5f);
        backdrop.sizeDelta = new Vector2(width, height);
        backdrop.anchoredPosition = new Vector2((width - portraitCanvas.x) * (.5f - focusX), 0f);
    }

    private void AddPortraitButtonFace(RectTransform button)
    {
        var face = Filled(button, "Nền nút", Paper, 0, 0, 46, 46, true);
        face.pixelsPerUnitMultiplier = 12f / 23f;
        var rect = face.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.SetAsFirstSibling();
    }

    private static void AnchorTop(RectTransform rect, float x, float y)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
    }

    private void ShowPortraitJlptSelection()
    {
        var controls = FillParent(page, "Chọn cấp độ JLPT");
        var layout = Centered(controls, "Các cấp độ JLPT", 508, 740);

        Text Outlined(string value, int size, float y, float height)
        {
            var label = Label(layout, value, Clay, size, 0, y, 508, height, TextAnchor.MiddleCenter, true);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
            var edge = label.gameObject.AddComponent<Outline>();
            edge.effectColor = Paper;
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            return label;
        }

        Outlined(T("select_jlpt"), 34, 0, 54);
        Outlined("N5  →  N1", 21, 56, 34);
        var notice = Outlined(T("select_level_hint"), 21, 684, 48);
        for (int i = 0; i < 5; i++)
        {
            int level = 5 - i;
            bool open = level == 5;
            var button = OrangeAction(layout, "", 54, 122 + i * 110, () =>
            {
                Play("next");
                if (open)
                {
                    round.LoadLevels(vocabulary.Words());
                    ShowScreen();
                }
                else notice.text = F("jlpt_preparing", level);
            }, 400f);
            button.name = "JLPT N" + level;
            if (!open) button.image.color = new Color32(176, 128, 104, 255);
            Label(button.transform, "N" + level, Color.white, 34, 30, 0, 120, OrangeButtonHeight,
                TextAnchor.MiddleLeft, true);
            Label(button.transform, open ? T("start_learning") : T("coming_soon"), Color.white, 18,
                150, 0, 220, OrangeButtonHeight, TextAnchor.MiddleRight, true);
        }

        var back = Action(controls, "←", true, 16, 4, 60, 52, GoToMenu);
        back.name = "Quay lại";
        back.image.color = Clay;
        back.GetComponentInChildren<Text>().fontSize = 34;
        AddCornerAudioSettings(controls);
        StartCoroutine(Enter(controls.GetComponent<CanvasGroup>()));
    }

    private void ShowPortraitStudyRoom(bool challenge)
    {
        challengeWitch = null;
        backdrop = FillParent(canvasRect, "Screen background");
        backdrop.SetSiblingIndex(safeRect.GetSiblingIndex());
        var wall = backdrop.gameObject.AddComponent<RawImage>();
        wall.raycastTarget = false;
        KotobaStudyGuide guide = null;
        if (challenge)
        {
            wall.color = new Color32(14, 9, 10, 255);
            ShowPortraitGate();
        }
        else
        {
            // Dark wood behind the shelves; the study fills the top of the screen down to the desk.
            wall.texture = Resources.Load<Texture2D>("Backgrounds/LevelMapHinoki");
            wall.uvRect = new Rect(.34f, 0f, .31f, 1f);
            wall.color = new Color32(118, 84, 92, 255);
            guide = ShowPortraitDesk();
        }

        var controls = FillParent(page, "Điều hướng phòng học");
        if (!challenge)
        {
            var title = Label(controls, round.IsReview ? T(round.ReviewKey) : F("level_short", round.LevelIndex + 1), Paper, 24, 22, 6, 320, 46,
                TextAnchor.MiddleLeft, true);
            var edge = title.gameObject.AddComponent<Outline>();
            edge.effectColor = StudyWordInk;
            edge.effectDistance = new Vector2(1.5f, -1.5f);
        }

        var letterShelves = new List<RectTransform>(KotobaRound.StudyShelfCount);
        var monkeyShelf = ShowPortraitShelves(controls, letterShelves, challenge);
        ShowStudyPuzzle(controls, monkeyShelf, letterShelves, guide);
        AddCornerAudioSettings(controls, canExitLevel: true);
    }

    private KotobaStudyGuide ShowPortraitDesk()
    {
        // The desk is slightly right of the picture's centre; shift the room so the desk is centred.
        const float deskCenter = .533f;
        float height = portraitNotch + PortraitDeskBottom;
        float width = height * PortraitRoomAspect;
        var room = Rect(backdrop, "Phòng học phía trên", 0, 0, width, height);
        AnchorTop(room, (.5f - deskCenter) * width, 0f);
        var art = room.gameObject.AddComponent<RawImage>();
        art.texture = Resources.Load<Texture2D>("Backgrounds/StudyRoom");
        art.raycastTarget = false;

        var seat = FillParent(room, "Góc học của cậu thiếu niên");
        var character = seat.gameObject.AddComponent<RawImage>();
        character.texture = Resources.Load<Texture2D>("Brand/StudyGuideChibi");
        character.raycastTarget = false;
        if (character.texture == null)
        {
            character.enabled = false;
            return null;
        }
        var guide = seat.gameObject.AddComponent<KotobaStudyGuide>();
        guide.FitCompactRoom(deskCenter, 208f / height);
        return guide;
    }

    private void ShowPortraitGate()
    {
        float width = portraitCanvas.x * 1.6f;
        float height = width / PortraitRoomAspect;
        float top = portraitNotch + 118f;
        var gate = Rect(backdrop, "Phù thủy sau cổng", 0, 0, width, height);
        AnchorTop(gate, 0f, top);
        gate.gameObject.AddComponent<RawImage>();
        ShowChallengeWitch(gate);

        // Continue the gate's planks down to the bottom edge.
        float remaining = portraitCanvas.y - top - height + 2f;
        if (remaining <= 0f || challengeWitch == null) return;
        var planks = Rect(backdrop, "Phần cổng kéo dài", 0, 0, width, remaining);
        AnchorTop(planks, 0f, top + height - 1f);
        var art = planks.gameObject.AddComponent<RawImage>();
        art.texture = challengeWitch.texture;
        art.uvRect = new Rect(0f, .004f, 1f, .05f);
        art.raycastTarget = false;
    }

    private RawImage AddWitchArm()
    {
        if (challengeReachArms == null)
        {
            challengeReachArms = Resources.LoadAll<Texture2D>("Backgrounds/ChallengeReachHand");
            System.Array.Sort(challengeReachArms, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        if (challengeReachArms.Length == 0 || studyQuestionLayer == null) return null;

        var gate = challengeWitch.rectTransform;
        var arm = Rect(studyControls, "Tay phù thủy trước kệ", 0, 0, gate.rect.width, gate.rect.height);
        arm.pivot = gate.pivot;
        arm.position = gate.position;
        // Above the shelves and blocks, below the question panel.
        arm.SetSiblingIndex(studyQuestionLayer.GetSiblingIndex());
        var art = arm.gameObject.AddComponent<RawImage>();
        art.raycastTarget = false;
        art.enabled = false;
        return art;
    }

    private RectTransform ShowPortraitShelves(RectTransform controls, List<RectTransform> letterShelves, bool challenge)
    {
        const float length = .85f;
        const float seatY = .72f;
        var woodSlab = Resources.Load<Texture2D>("Brand/StudyWoodSlab");
        var slabFrame = new Rect(.013f, .310f, .975f, .333f);
        var layer = FillParent(controls, "Ván gỗ đỡ khối chữ");

        float monkeySeat = challenge ? 456f : 448f;
        if (challenge)
        {
            // There is no desk in front of the gate, so the monkey gets a small ledge of its own.
            var ledge = Rect(layer, "Ván gỗ cho khỉ ngồi", -8, 0, 132, 20);
            ledge.pivot = new Vector2(0f, seatY);
            ledge.anchoredPosition = new Vector2(-8f, -monkeySeat);
            var ledgeArt = ledge.gameObject.AddComponent<RawImage>();
            ledgeArt.texture = woodSlab;
            ledgeArt.uvRect = new Rect(.62f, slabFrame.y, .368f, slabFrame.height);
            ledgeArt.raycastTarget = false;
        }

        // The monkey and the drop area share the desk (or the top of the gate) as an unseen shelf.
        var monkeyShelf = Rect(layer, "Chỗ khỉ ngồi", 0, 0, 0, 4);
        monkeyShelf.anchorMin = new Vector2(0f, 1f);
        monkeyShelf.anchorMax = Vector2.one;
        monkeyShelf.pivot = new Vector2(.5f, seatY);
        monkeyShelf.anchoredPosition = new Vector2(0f, -monkeySeat);

        float firstShelf = challenge ? PortraitChallengeFirstShelf : PortraitFirstShelf;
        float step = (portraitPage - firstShelf - (challenge ? 26f : 32f)) / (KotobaRound.StudyShelfCount - 1);
        for (int index = 0; index < KotobaRound.StudyShelfCount; index++)
        {
            bool left = index % 2 == 0;
            var shelf = Rect(layer, $"Ván gỗ {(left ? "trái" : "phải")} {index + 1}", 0, 0, 0, 0);
            shelf.anchorMin = new Vector2(left ? -.012f : 1.012f - length, 1f);
            shelf.anchorMax = new Vector2(left ? length - .012f : 1.012f, 1f);
            shelf.pivot = new Vector2(left ? 0f : 1f, seatY);
            shelf.anchoredPosition = new Vector2(0f, -(firstShelf + index * step));

            var art = shelf.gameObject.AddComponent<RawImage>();
            art.texture = woodSlab;
            art.raycastTarget = false;
            art.uvRect = left ? slabFrame : new Rect(slabFrame.xMax, slabFrame.y, -slabFrame.width, slabFrame.height);
            var fit = shelf.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = challenge ? 20f : 12f;
            letterShelves.Add(shelf);
        }
        return monkeyShelf;
    }

    private void BuildPortraitQuestion(bool challenge)
    {
        const float panelWidth = 508f;
        float panelHeight = challenge ? 128f : 176f;
        var word = round.CurrentWord;
        var panel = Filled(studyQuestionLayer, "Khung gợi ý và đáp án", Clay,
            0, 0, panelWidth, panelHeight, true).rectTransform;
        AnchorTop(panel, 0f, PortraitPanelTop);
        Filled(panel, "Nền khung chung", challenge ? Paper : StudyPanelFill,
            2, 2, panelWidth - 4f, panelHeight - 4f, true);

        if (challenge)
        {
            AddStudyPicture(panel, word, 24f, 26f, 76f);
            Filled(panel, "Vạch ngăn gợi ý và đáp án", StudyDivider, 118f, 22f, 1.5f, panelHeight - 44f);
            AddStudySlots(panel, 312f, panelHeight / 2f, 364f, 58f);
        }
        else
        {
            const float textX = 108f;
            AddStudyPicture(panel, word, 24f, 12f, 68f);
            string hiragana = string.Concat(System.Linq.Enumerable.Select(word.Kana,
                letter => letter >= 'ァ' && letter <= 'ヶ' ? (char)(letter - 0x60) : letter));
            bool hasKanji = !string.IsNullOrEmpty(word.Kanji);
            var main = Label(panel, hasKanji ? word.Kanji : hiragana, StudyWordInk, 30, textX, 9, 376, 46,
                TextAnchor.MiddleLeft, true);
            if (hasKanji)
            {
                float readingX = textX + main.preferredWidth + 14f;
                Label(panel, hiragana, Clay, 19, readingX, 14, panelWidth - 20f - readingX, 40,
                    TextAnchor.MiddleLeft);
            }
            var meaning = Label(panel, word.Meaning, StudySoftInk, 18, textX, 54, 376, 30, TextAnchor.MiddleLeft);
            meaning.resizeTextForBestFit = true;
            meaning.resizeTextMinSize = 11;
            meaning.resizeTextMaxSize = 18;
            Filled(panel, "Vạch ngăn gợi ý và đáp án", StudyDivider, 24f, 90f, panelWidth - 48f, 1.5f);
            AddStudySlots(panel, panelWidth / 2f, 133f, 460f, 66f);
        }

        AddStudyCounter(panel, panelWidth);
        AddStudyFeedback(panel, panelWidth, panelHeight);
        // The hint crosses the character's hair here, so it needs a stronger edge than on wide screens.
        feedback.rectTransform.sizeDelta = new Vector2(480f, 32f);
        feedback.rectTransform.anchoredPosition = new Vector2(14f, -panelHeight - 4f);
        feedback.fontSize = 20;
        foreach (var edge in feedback.GetComponents<Outline>()) edge.effectDistance = new Vector2(2f, -2f);
        var secondEdge = feedback.gameObject.AddComponent<Outline>();
        secondEdge.effectColor = Paper;
        secondEdge.effectDistance = new Vector2(1.5f, 1.5f);
        if (challenge) ShowChallengeHealth(studyQuestionLayer);
    }

    private void ShowPortraitChallengeHealth(RectTransform parent)
    {
        // Left part of the top row; the settings and language buttons take the rest.
        var health = Rect(parent, "Thanh trạng thái thách đấu", 14, 9, 396, 46);
        var surface = health.gameObject.AddComponent<Image>();
        surface.sprite = rounded;
        surface.type = Image.Type.Sliced;
        surface.color = new Color32(60, 28, 42, 240);
        surface.raycastTarget = false;
        if (challengeClockSprite == null) challengeClockSprite = CreateChallengeIcon(false);
        if (challengeHeartSprite == null) challengeHeartSprite = CreateChallengeIcon(true);
        challengeClockIcon = Icon(health, "Đồng hồ", challengeClockSprite, Paper, 12, 13, 20, 20);
        challengeTimeLabel = Label(health, "", Paper, 18, 37, 7, 62, 32, TextAnchor.MiddleLeft, true);
        challengeHeartIcons = new Image[3];
        for (int i = 0; i < challengeHeartIcons.Length; i++)
            challengeHeartIcons[i] = Icon(health, "Mạng " + (i + 1), challengeHeartSprite,
                new Color32(255, 91, 108, 255), 104 + i * 23, 13, 20, 20);
        challengeHealthLabel = null;
        challengeHealthSegments = new Image[KotobaRound.AdventureLevelsPerGroup];
        for (int i = 0; i < challengeHealthSegments.Length; i++)
        {
            var socket = Filled(health, "Mốc máu " + (i + 1), new Color32(78, 37, 47, 255),
                182 + i * 51, 13, 47, 20, true);
            challengeHealthSegments[i] = Filled(socket.transform, "Máu còn lại", new Color32(235, 43, 69, 255),
                2, 2, 43, 16, true);
        }
        RefreshChallengeHealth();
    }
}
