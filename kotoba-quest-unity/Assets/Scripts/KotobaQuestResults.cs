using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The screen after a level: words to look back on, a win over the witch, or a loss.</summary>
public sealed partial class KotobaQuest
{
    private static readonly Color ResultCard = new Color32(255, 250, 240, 255);
    private static readonly Color ResultTile = new Color32(255, 241, 222, 255);
    private static readonly Color ResultTrack = new Color32(240, 222, 200, 255);
    private static readonly Color ResultGold = new Color32(255, 196, 43, 255);
    private static readonly Color ResultGreen = new Color32(56, 140, 80, 255);
    private static readonly Color ResultWitch = new Color32(154, 40, 60, 255);

    private readonly List<Texture2D> resultPictures = new List<Texture2D>();
    private Sprite ribbonTail, resultHeart;

    private void ShowResults()
    {
        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        bool lost = challenge && round.ChallengeFailed;
        if (lost) ShowLostBackdrop();
        else
        {
            var orchard = Resources.Load<Texture2D>("Backgrounds/HomeOrchard");
            if (orchard != null) ShowBackdrop(orchard, new Color(1f, .98f, .94f, .78f), focusX: .62f);
        }

        var controls = FillParent(page, "Kết quả");
        // Positions below are measured on this stage: 540 x 1096 upright, 1120 x 650 wide.
        var stage = Centered(controls, "Khung kết quả", portrait ? 540 : 1120, portrait ? PortraitPageHeight : 650);
        if (lost) ShowLostResult(controls, stage);
        else
        {
            ShowHappyGuide(controls, stage);
            bool missedButton = challenge && round.LevelMistakes > 0;
            var card = AddResultCard(stage, portrait ? 24 : 470, portrait ? 270 : missedButton ? 50 : 80,
                portrait ? 492 : 600, portrait ? 790 : missedButton ? 560 : 500);
            if (challenge) FillVictoryCard(card);
            else FillWordsCard(card);
            if (!round.IsReview)
                AddLevelProgress(card, portrait ? 482 : challenge ? 264 : 250, challenge || portrait);
            AddWinButtons(card, portrait ? 580 : 322);
            if (missedButton) AddMissedButton(card, portrait ? 736 : 484);
            var confetti = FillParent(stage, "Pháo giấy");
            StartCoroutine(RainConfetti(confetti, portrait ? new Vector2(540, 262) : new Vector2(460, 420)));
        }
        AddCornerAudioSettings(controls);
        StartCoroutine(Enter(controls.GetComponent<CanvasGroup>()));
    }

    private void FillWordsCard(RectTransform card)
    {
        float width = card.sizeDelta.x;
        AddRibbon(card, round.IsReview ? T(round.ReviewKey) : F("level_complete", round.LevelIndex + 1), 400, new Color32(188, 73, 23, 255),
            new Color32(129, 49, 22, 255));
        string summary = round.LevelMistakes == 0 ? F("all_words_correct", round.Total)
            : F("level_mistakes", round.LevelMistakes, round.MissedWords.Count);
        AddResultText(card, summary, 17, StudySoftInk, 0, 48, width, 30);
        // In an extra level with more words than fit here, the missed ones come first.
        var words = round.IsReview
            ? System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderByDescending(round.PlayedWords,
                word => round.WrongInLevel(word.Kana)))
            : round.PlayedWords;
        int shown = Mathf.Min(words.Count, KotobaRound.StudyWordsPerLevel);
        for (int i = 0; i < shown; i++)
        {
            var row = portrait
                ? AddWordRow(card, words[i], 24, 96 + i * 72, 444)
                : AddWordRow(card, words[i], 26 + i % 2 * 280, 86 + i / 2 * 72, 268);
            StartCoroutine(PopIn(row, .10f + i * .09f));
        }
    }

    private RectTransform AddWordRow(RectTransform card, KotobaRound.Word word, float x, float y, float width)
    {
        var row = Filled(card, "Từ " + word.Kana, ResultTile, x, y, width, 63, true).rectTransform;
        AddResultPicture(row, word, 13, 8, 47);
        bool hasKanji = !string.IsNullOrEmpty(word.Kanji);
        var main = Label(row, hasKanji ? word.Kanji : word.Kana, StudyWordInk, 21, 74, 4, width - 116, 33,
            TextAnchor.MiddleLeft, true);
        if (hasKanji)
        {
            float readingX = 74 + main.preferredWidth + 10f;
            var reading = AddResultText(row, word.Kana, 14, Clay, readingX, 9, width - 40 - readingX, 24);
            reading.alignment = TextAnchor.MiddleLeft;
        }
        var meaning = AddResultText(row, word.Jlpt.Length > 0 ? word.Jlpt + " · " + word.Meaning : word.Meaning, 14, StudySoftInk, 74, 35, width - 116, 23);
        meaning.alignment = TextAnchor.MiddleLeft;
        int wrong = round.WrongInLevel(word.Kana);
        if (wrong == 0) Label(row, "✓", ResultGreen, 22, width - 42, 14, 32, 35, TextAnchor.MiddleCenter, true);
        else AddResultText(row, F("stats_wrong_count", wrong), 14, Coral, width - 50, 18, 46, 28, true);
        return row;
    }

    private void FillVictoryCard(RectTransform card)
    {
        float width = card.sizeDelta.x;
        AddRibbon(card, T("victory_caps"), 400, new Color32(219, 152, 20, 255), new Color32(160, 100, 10, 255));
        AddResultText(card, F("witch_beaten", round.LevelIndex + 1), 17, StudySoftInk, 0, portrait ? 48 : 44, width, 30);

        if (resultHeart == null) resultHeart = CreateChallengeIcon(true, 128);
        float heartSize = portrait ? 78 : 46;
        float heartGap = portrait ? 98 : 54;
        float heartX = portrait ? (width - 2 * heartGap - heartSize) / 2f : 32;
        float heartY = portrait ? 92 : 82;
        int lives = Mathf.Clamp(challengeLives, 0, 3);
        for (int i = 0; i < 3; i++)
        {
            var heart = Icon(card, "Mạng " + (i + 1), resultHeart,
                i < lives ? new Color32(226, 44, 68, 255) : new Color32(228, 222, 216, 255),
                heartX + i * heartGap, heartY, heartSize, heartSize);
            StartCoroutine(PopIn(heart.rectTransform, .15f + i * .14f));
        }
        AddResultText(card, F("result_lives", lives), 16, Clay, portrait ? 0 : 20, portrait ? 180 : 134,
            portrait ? width : 180, 28, true);

        var stats = portrait
            ? Filled(card, "Thống kê", ResultTile, 24, 220, 444, 96, true).rectTransform
            : Filled(card, "Thống kê", ResultTile, 220, 76, 354, 88, true).rectTransform;
        float half = stats.sizeDelta.x / 2f;
        AddResultText(stats, $"{round.Score}/{round.Total}", 29, ResultGreen, 0, 8, half, 46, true);
        AddResultText(stats, T("result_first_try"), 14, StudySoftInk, 6, 54, half - 12, 26);
        AddResultText(stats, round.ChallengeGroupsCompleted.ToString(), 29, Clay, half, 8, half, 46, true);
        AddResultText(stats, T("result_groups"), 14, StudySoftInk, half + 6, 54, half - 12, 26);
        Filled(stats, "Vạch", StudyDivider, half, 14, 1.5f, stats.sizeDelta.y - 28);

        var words = round.PlayedWords;
        const int columns = 10;
        float step = (width - 56f) / columns;
        for (int i = 0; i < words.Count && i < columns * 2; i++)
            AddResultPicture(card, words[i], 28 + i % columns * step + (step - 36) / 2f,
                (portrait ? 336 : 176) + i / columns * (portrait ? 52 : 42), 36);
    }

    private void ShowLostResult(RectTransform controls, RectTransform stage)
    {
        // Her body stays behind the edge she leans on and only the hands come in front,
        // so no gap shows. She stays still: moving hands looked detached from the card.
        AddLaughingWitch(portrait ? stage : controls, false);
        RectTransform card;
        if (portrait) card = AddResultCard(stage, 24, 300, 492, 690);
        else
        {
            var wall = Filled(controls, "Tường phù thủy", new Color32(52, 24, 38, 255), 0, 0, 520, 116, true);
            wall.rectTransform.anchorMin = wall.rectTransform.anchorMax = new Vector2(.5f, 0f);
            wall.rectTransform.pivot = new Vector2(.5f, 0f);
            wall.rectTransform.anchoredPosition = new Vector2(-320f, -14f);
            stage.SetAsLastSibling();
            card = AddResultCard(stage, 470, 80, 600, 500);
        }
        card.GetComponent<Image>().color = new Color32(255, 246, 240, 255);
        AddLaughingWitch(portrait ? stage : controls, true);

        float width = card.sizeDelta.x;
        var ribbon = AddRibbon(card, T("witch_won"), 390, new Color32(122, 34, 66, 255), new Color32(80, 18, 42, 255));
        if (portrait) ribbon.anchoredPosition += new Vector2(0f, -74f);
        float guideHeight = portrait ? 168 : 138;
        AddGuide(card, 2, (width - guideHeight * 636f / 700f) / 2f, portrait ? 120 : 40, guideHeight);

        int finished = Mathf.Clamp(round.Question + (round.Solved ? 1 : 0), 0, round.Total);
        float boxTop = portrait ? 286 : 176;
        var box = Filled(card, "Tiến độ", new Color32(250, 229, 224, 255), (width - 420) / 2f, boxTop, 420, 94, true).rectTransform;
        AddResultText(box, F("result_words", finished, round.Total), 25, ResultWitch, 0, 8, 420, 42, true);
        AddBar(box, 30, 60, 360, (float)finished / Mathf.Max(1, round.Total), new Color32(238, 205, 200, 255),
            new Color32(214, 60, 80, 255));
        AddResultText(card, T("result_fail_hint"), 16, new Color32(120, 80, 80, 255), 20, boxTop + 104, width - 40, 28);

        float left = (width - 400) / 2f;
        float buttons = portrait ? 456 : 318;
        var retry = OrangeAction(card, T("try_again"), left, buttons, () => PlayLevel(round.LevelIndex), 400);
        retry.image.color = new Color32(178, 40, 66, 255);
        AddQuietButton(card, T("choose_level"), left, buttons + 92, 400, GoToLevelMap);
        if (round.LevelMistakes > 0)
        {
            if (!portrait) card.sizeDelta = new Vector2(card.sizeDelta.x, 540);
            AddMissedButton(card, buttons + 160);
        }
    }

    // Height of ChallengeWitchHands.png compared with the whole drawing (326 of 724 pixels).
    private const float HandsHeight = 326f / 724f;

    private void AddLaughingWitch(RectTransform parent, bool handsOnly)
    {
        var texture = Resources.Load<Texture2D>("Brand/ChallengeWitch");
        var hands = Resources.Load<Texture2D>("Brand/ChallengeWitchHands");
        if (texture == null || (handsOnly && hands == null)) return;
        var holder = portrait ? Rect(parent, "Phù thủy cười", 20, 26, 500, 1000f / 3f)
            : Rect(parent, "Phù thủy cười", 0, 0, 480, 320);
        if (!portrait)
        {
            holder.anchorMin = holder.anchorMax = new Vector2(.5f, 0f);
            holder.pivot = new Vector2(.5f, 0f);
            holder.anchoredPosition = new Vector2(-320f, 44f);
        }

        var part = FillParent(holder, handsOnly ? "Bàn tay" : "Thân");
        var art = part.gameObject.AddComponent<RawImage>();
        art.raycastTarget = false;
        if (handsOnly)
        {
            // Both hands cut out of the lower part of the same drawing.
            part.anchorMax = new Vector2(1f, HandsHeight);
            art.texture = hands;
        }
        else
        {
            // The second drawing in the sheet: laughing.
            art.texture = texture;
            art.uvRect = new Rect(.5f, 0f, .5f, 1f);
        }
    }

    private void ShowLostBackdrop()
    {
        backdrop = FillParent(canvasRect, "Screen background");
        backdrop.SetSiblingIndex(safeRect.GetSiblingIndex());
        var dark = backdrop.gameObject.AddComponent<Image>();
        dark.color = new Color32(20, 11, 18, 255);
        dark.raycastTarget = false;
        var glow = Rect(backdrop, "Ánh đỏ", 0, 0, 900, 760);
        glow.anchorMin = glow.anchorMax = new Vector2(portrait ? .5f : .24f, portrait ? .86f : .45f);
        glow.pivot = new Vector2(.5f, .5f);
        glow.anchoredPosition = Vector2.zero;
        var light = glow.gameObject.AddComponent<RawImage>();
        light.texture = CreateTitleGlow();
        light.color = new Color(.62f, .10f, .26f, .9f);
        light.raycastTarget = false;
    }

    private void ShowHappyGuide(RectTransform controls, RectTransform stage)
    {
        if (portrait)
        {
            const float height = 262f;
            var guide = AddGuide(stage, 1, 270 - height * 636f / 700f / 2f, 12, height);
            StartCoroutine(Sway(guide, 2.4f, 5f));
            return;
        }
        // Stands on the bottom edge of the screen, whatever its height.
        var large = AddGuide(controls, 1, 0, 0, 510);
        large.anchorMin = large.anchorMax = large.pivot = new Vector2(.5f, 0f);
        large.anchoredPosition = new Vector2(-320f, -4f);
        StartCoroutine(Sway(large, 2.4f, 0f));
    }

    private RectTransform AddGuide(RectTransform parent, int pose, float x, float y, float height)
    {
        const float cell = 1f / 3f;
        const float gutter = 44f / 2172f;
        var guide = Rect(parent, "Cậu thiếu niên", x, y, height * 636f / 700f, height);
        var art = guide.gameObject.AddComponent<RawImage>();
        art.texture = Resources.Load<Texture2D>("Brand/StudyGuideChibi");
        art.uvRect = new Rect(pose * cell + gutter, 14f / 724f, cell - 2 * gutter, 700f / 724f);
        art.raycastTarget = false;
        art.enabled = art.texture != null;
        return guide;
    }

    private RectTransform AddResultCard(RectTransform stage, float x, float y, float width, float height)
    {
        for (int i = 3; i > 0; i--)
        {
            var shade = Filled(stage, "Bóng thẻ", new Color32(60, 25, 10, 26), x - i * 3, y + 4, width + i * 6,
                height + i * 5, true);
            shade.pixelsPerUnitMultiplier = 12f / 30f;
        }
        var card = Filled(stage, "Thẻ kết quả", ResultCard, x, y, width, height, true);
        card.pixelsPerUnitMultiplier = 12f / 28f;
        return card.rectTransform;
    }

    /// <summary>A title ribbon straddling the card's top edge.</summary>
    private RectTransform AddRibbon(RectTransform card, string title, float width, Color color, Color tailColor)
    {
        if (ribbonTail == null) ribbonTail = MakeRibbonTail();
        float x = (card.sizeDelta.x - width) / 2f;
        var ribbon = Rect(card, "Ruy băng", x, -30, width, 58);
        for (int side = 0; side < 2; side++)
        {
            var tail = Filled(ribbon, "Đuôi ruy băng", tailColor, side == 0 ? -30 : width - 16, 13, 46, 54);
            tail.sprite = ribbonTail;
            if (side == 1)
            {
                tail.rectTransform.pivot = new Vector2(.5f, 1f);
                tail.rectTransform.anchoredPosition = new Vector2(width - 16 + 23, -13);
                tail.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }
        Filled(ribbon, "Mặt ruy băng", color, 0, 0, width, 58, true);
        AddResultText(ribbon, title, 26, Color.white, 14, 6, width - 28, 44, true);
        return ribbon;
    }

    private static Sprite MakeRibbonTail()
    {
        const int width = 46, height = 54, notch = 16;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Ribbon tail", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            // The outer edge is cut into a V.
            float cut = notch * (1f - Mathf.Abs(y + .5f - height * .5f) / (height * .5f));
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(x + .5f - cut)));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100f);
    }

    private Text AddResultText(RectTransform parent, string value, int size, Color color, float x, float y,
        float width, float height, bool bold = false)
    {
        var label = Label(parent, value, color, size, x, y, width, height, TextAnchor.MiddleCenter, bold);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = Mathf.Min(size, 9);
        label.resizeTextMaxSize = size;
        return label;
    }

    private void AddResultPicture(RectTransform parent, KotobaRound.Word word, float x, float y, float size)
    {
        Filled(parent, "Picture frame", Paper, x - 2f, y - 2f, size + 4f, size + 4f, true);
        Texture2D texture;
        if (word.IsCustom)
        {
            texture = KotobaVocabulary.LoadImage(word.Image);
            if (texture != null) resultPictures.Add(texture);
        }
        else texture = Resources.Load<Texture2D>("Fruit/" + word.Image);
        if (texture == null) return;
        float fit = size / Mathf.Max(texture.width, texture.height);
        float width = texture.width * fit, height = texture.height * fit;
        var art = Rect(parent, "Ảnh " + word.Kana, x + (size - width) / 2f, y + (size - height) / 2f, width, height)
            .gameObject.AddComponent<RawImage>();
        art.texture = texture;
        art.raycastTarget = false;
    }

    private void ClearResultPictures()
    {
        foreach (var picture in resultPictures)
            if (picture != null) Destroy(picture);
        resultPictures.Clear();
    }

    private void AddLevelProgress(RectTransform card, float y, bool fullWidth)
    {
        int completed = 0;
        for (int i = 0; i < round.LevelCount; i++)
            if (IsLevelComplete(i)) completed++;
        float width = fullWidth ? 400 : 268;
        float x = fullWidth ? (card.sizeDelta.x - 400) / 2f : 306;
        AddBar(card, x, y, width, (float)completed / Mathf.Max(1, round.LevelCount), ResultTrack, ResultGold);
        AddResultText(card, F("progress", completed, round.LevelCount), 15, StudySoftInk, x, y + 18, width, 26);
    }

    private void AddBar(RectTransform parent, float x, float y, float width, float amount, Color track, Color fill)
    {
        const float height = 14f;
        var back = Filled(parent, "Thanh tiến độ", track, x, y, width, height, true);
        back.pixelsPerUnitMultiplier = 12f / 7f;
        if (amount <= 0f) return;
        var front = Filled(back.rectTransform, "Phần đã xong", fill, 0, 0,
            Mathf.Max(height, width * Mathf.Clamp01(amount)), height, true);
        front.pixelsPerUnitMultiplier = 12f / 7f;
    }

    private void AddWinButtons(RectTransform card, float y)
    {
        if (round.IsMyLevel)
        {
            float x = (card.sizeDelta.x - 400) / 2f;
            OrangeAction(card, T("play_again"), x, y, PlayMyLevel, 400);
            AddQuietButton(card, T("choose_words"), x, y + 92, 400, () =>
            {
                round.ShowMyLevel();
                Play("next");
                ShowScreen();
            });
            return;
        }
        if (round.IsReview)
        {
            float start = (card.sizeDelta.x - 400) / 2f;
            bool more = ReviewWords().Count > 0;
            OrangeAction(card, more ? T("review_again") : T("choose_level"), start, y,
                more ? PlayReview : (UnityEngine.Events.UnityAction)GoToLevelMap, 400);
            if (more) AddQuietButton(card, T("choose_level"), start, y + 92, 400, GoToLevelMap);
            return;
        }
        int next = round.LevelIndex + 1;
        bool hasNext = next < round.LevelCount;
        float left = (card.sizeDelta.x - 400) / 2f;
        OrangeAction(card, hasNext ? F("next_level", next + 1) : T("play_again"), left, y,
            () => PlayLevel(hasNext ? next : round.LevelIndex), 400);
        if (!hasNext)
        {
            AddQuietButton(card, T("choose_level"), left, y + 92, 400, GoToLevelMap);
            return;
        }
        AddQuietButton(card, T("play_again"), left, y + 92, 192, () => PlayLevel(round.LevelIndex));
        AddQuietButton(card, T("choose_level"), left + 208, y + 92, 192, GoToLevelMap);
    }

    private void AddQuietButton(RectTransform card, string title, float x, float y, float width,
        UnityEngine.Events.UnityAction onClick)
    {
        const float height = 54f;
        var button = Action(card, title, false, x, y, width, height, onClick);
        button.image.color = Clay;
        button.image.pixelsPerUnitMultiplier = 12f / 18f;
        var inside = Filled(button.transform, "Mặt nút", WarmTile, 2, 2, width - 4, height - 4, true);
        inside.pixelsPerUnitMultiplier = 12f / 16f;
        inside.rectTransform.SetAsFirstSibling();
        var label = button.GetComponentInChildren<Text>();
        label.color = Clay;
        label.fontSize = 19;
    }

    private static IEnumerator PopIn(RectTransform item, float delay)
    {
        const float duration = .26f;
        item.localScale = Vector3.zero;
        for (float time = -delay; time < duration; time += Time.unscaledDeltaTime)
        {
            if (item == null) yield break;
            if (time > 0f)
            {
                float progress = time / duration;
                item.localScale = Vector3.one * (Mathf.SmoothStep(0f, 1f, progress)
                    + .10f * Mathf.Sin(progress * Mathf.PI));
            }
            yield return null;
        }
        if (item != null) item.localScale = Vector3.one;
    }

    private static IEnumerator Sway(RectTransform item, float period, float lift)
    {
        Vector2 rest = item.anchoredPosition;
        for (float time = 0f; item != null && item.gameObject.activeInHierarchy; time += Time.unscaledDeltaTime)
        {
            float wave = Mathf.Sin(time * 2f * Mathf.PI / period);
            item.anchoredPosition = rest + Vector2.up * (lift * wave);
            item.localRotation = Quaternion.Euler(0f, 0f, .9f * wave);
            yield return null;
        }
    }

    private IEnumerator RainConfetti(RectTransform area, Vector2 size)
    {
        const int count = 46;
        const float duration = 6.5f;
        var colors = new Color[]
        {
            new Color32(234, 60, 70, 255), ResultGold, new Color32(83, 187, 134, 255),
            new Color32(94, 150, 255, 255), new Color32(244, 120, 170, 255), new Color32(150, 90, 220, 255)
        };
        var bits = new RectTransform[count];
        var faces = new Image[count];
        var starts = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            faces[i] = Filled(area, "Mảnh giấy", colors[i % colors.Length], 0, 0, 8, 13, true);
            faces[i].pixelsPerUnitMultiplier = 5f;
            bits[i] = faces[i].rectTransform;
            bits[i].pivot = new Vector2(.5f, .5f);
            starts[i] = new Vector3(Random.Range(10f, size.x - 10f), Random.Range(-20f, size.y), Random.Range(48f, 92f));
        }
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            if (area == null) yield break;
            float fade = Mathf.Clamp01((duration - time) / 1.2f);
            for (int i = 0; i < count; i++)
            {
                float fall = Mathf.Repeat(starts[i].y + time * starts[i].z, size.y);
                bits[i].anchoredPosition = new Vector2(starts[i].x + 14f * Mathf.Sin(time * 2.1f + i), -fall);
                bits[i].localRotation = Quaternion.Euler(0f, 0f, i * 37f + time * (i % 2 == 0 ? 150f : -120f));
                var color = faces[i].color;
                // Bits thin out before they reach the ribbon.
                color.a = fade * Mathf.Clamp01((size.y - fall) / 40f);
                faces[i].color = color;
            }
            yield return null;
        }
        if (area != null) Destroy(area.gameObject);
    }

#if UNITY_EDITOR
    // Unity menu "Kotoba Quest": shows a result screen while the game is playing. Saves nothing.
    [UnityEditor.MenuItem("Kotoba Quest/Xem màn kết thúc/1. Qua ải thường")]
    private static void PreviewCleared() => PreviewResults(7, false);

    [UnityEditor.MenuItem("Kotoba Quest/Xem màn kết thúc/2. Thắng phù thủy")]
    private static void PreviewVictory() => PreviewResults(9, false);

    [UnityEditor.MenuItem("Kotoba Quest/Xem màn kết thúc/3. Thua phù thủy")]
    private static void PreviewDefeat() => PreviewResults(9, true);

    private static void PreviewResults(int level, bool lost)
    {
        var game = Application.isPlaying ? FindAnyObjectByType<KotobaQuest>() : null;
        if (game == null)
        {
            Debug.Log("Bấm Play trước, rồi chọn lại mục này.");
            return;
        }
        game.round.LoadLevels(game.vocabulary.Words());
        game.round.ShowStudy(level);
        game.round.PreviewEnd(lost);
        game.challengeLives = 2;
        game.ShowScreen();
    }
#endif
}
