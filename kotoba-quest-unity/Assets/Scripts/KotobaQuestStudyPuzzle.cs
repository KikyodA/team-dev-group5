using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class KotobaQuest
{
    private Image studyDrop;
    private RawImage studyMonkey;
    private KotobaStudyGuide studyGuide;
    private RectTransform studyMonkeyShelf;
    private RectTransform studyControls, studyQuestionLayer;
    private readonly List<RectTransform> studyShelves = new List<RectTransform>(8);
    private int studyFlyingTile = -1;
    private bool studyResolving;
    private Sprite studyIce, studySnow;
    private Sprite[] studyJewelIce;
    private const float StudyIceSize = 60f;
    private float studyAnswerSize = 46f;
    private static readonly Color StudyPanelFill = new Color32(255, 247, 234, 255);
    private static readonly Color StudyWordInk = new Color32(92, 46, 24, 255);
    private static readonly Color StudySoftInk = new Color32(150, 112, 88, 255);
    private static readonly Color StudyDivider = new Color32(236, 208, 178, 255);
    private static readonly Color StudyEmptySlot = new Color32(243, 229, 211, 255);
    private const int StudyLettersPerShelf = KotobaRound.StudyShelfCapacity;
    private const float StudyShelfLetterGap = 4f;
    private const float StudyShelfDropMargin = 22f;
    private static readonly Color32[] StudyIceColors =
    {
        new Color32(234, 0, 38, 255),
        new Color32(255, 111, 0, 255),
        new Color32(255, 218, 0, 255),
        new Color32(0, 210, 52, 255),
        new Color32(0, 94, 255, 255),
        new Color32(135, 0, 243, 255)
    };

    private void ShowStudyPuzzle(RectTransform controls, RectTransform monkeyShelf,
        IReadOnlyList<RectTransform> letterShelves, KotobaStudyGuide guide)
    {
        ClearStolenLetter();
        studyGuide = guide;
        studyControls = controls;
        studyQuestionLayer = null;
        studyMonkeyShelf = monkeyShelf;
        studyFlyingTile = -1;
        studyResolving = false;
        studyBossBusy = false;
        studyShelves.Clear();
        studyShelves.Add(monkeyShelf);
        studyShelves.AddRange(letterShelves);
        if (studyIce == null) studyIce = LoadStudyTileSprite("Brand/StudyIceBlock");
        if (studySnow == null) studySnow = LoadStudyTileSprite("Brand/StudyIceSnow");
        if (studyJewelIce == null)
        {
            var atlas = Resources.Load<Texture2D>("Brand/StudyJewelIce");
            if (atlas != null)
            {
                studyJewelIce = new Sprite[6];
                float width = atlas.width / 3f, height = atlas.height / 2f;
                for (int i = 0; i < studyJewelIce.Length; i++)
                    studyJewelIce[i] = Sprite.Create(atlas,
                        new Rect(i % 3 * width, (1 - i / 3) * height, width, height),
                        new Vector2(.5f, .5f), 100f);
            }
        }

        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        if (challenge) BeginChallengeStatus(page);
        var monkeyRect = Rect(monkeyShelf, "Khỉ nhặt chữ bằng hai tay", 0, 0,
            portrait ? (challenge ? 92 : 118) : challenge ? 98 : 130,
            portrait ? (challenge ? 88 : 113) : challenge ? 94 : 124);
        PlaceStudyItem(monkeyRect, portrait ? .12f : .40f);
        studyMonkey = monkeyRect.gameObject.AddComponent<RawImage>();
        studyMonkey.texture = Resources.Load<Texture2D>(challenge ? "Brand/StudyMonkeyScared" : "Brand/StudyMonkey");
        studyMonkey.enabled = studyMonkey.texture != null;
        studyMonkey.raycastTarget = false;
        SetStudyMonkeyFrame(0);
        if (studyMonkey.enabled) StartCoroutine(AnimateStudyMonkeyIdle(monkeyRect));

        float dropWidth = portrait ? 122f : 108f;
        float dropHeight = portrait ? 56f : challenge ? 30f : 56f;
        studyDrop = Filled(monkeyShelf, "Khu vực đưa chữ vào đáp án", WarmLine, 0, 0, dropWidth, dropHeight, true);
        PlaceStudyItem(studyDrop.rectTransform, portrait ? .86f : .63f);
        studyDrop.rectTransform.anchoredPosition = Vector2.up * (portrait ? 4f : challenge ? 62f : StudyIceSize + 8f);
        var dropLabel = Label(studyDrop.rectTransform, T("drop_answer"), Clay, 14, 0, 0, dropWidth, dropHeight,
            TextAnchor.MiddleCenter, true);
        dropLabel.resizeTextForBestFit = true;
        dropLabel.resizeTextMinSize = 10;
        dropLabel.resizeTextMaxSize = 14;

        RebuildStudyTiles();
        BuildStudyQuestion();
        RenderLetters();
        if (challenge) StartCoroutine(AnimateChallengeWitch(page));
    }

    private void RebuildStudyTiles()
    {
        ClearStolenLetter();
        if (tiles != null)
            foreach (var cell in tiles)
                if (cell.Rect != null) Destroy(cell.Rect.gameObject);
        tiles = new Cell[round.Letters.Count];
        for (int i = 0; i < tiles.Length; i++)
        {
            var cell = NewCell(studyControls, 0, 0, StudyIceSize, StudyIceSize, null);
            cell.Snow = AddStudySnow(cell.Face);
            WireDrag(cell, i, false);
            tiles[i] = cell;
        }
        PlaceStudyTiles();
    }

    private void BuildStudyQuestion()
    {
        if (studyQuestionLayer != null)
        {
            studyQuestionLayer.gameObject.SetActive(false);
            Destroy(studyQuestionLayer.gameObject);
        }
        if (uploadedPicture != null)
        {
            Destroy(uploadedPicture);
            uploadedPicture = null;
        }
        studyQuestionLayer = FillParent(studyControls, "Từ vựng hiện tại");
        bool challenge = KotobaRound.IsChallengeLevel(round.LevelIndex);
        if (portrait)
        {
            BuildPortraitQuestion(challenge);
            return;
        }
        float panelWidth = challenge ? 540f : 600f;
        float panelHeight = challenge ? 66f : 100f;
        var panel = Filled(studyQuestionLayer, "Khung gợi ý và đáp án", Clay,
            0, 0, panelWidth, panelHeight, true).rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(challenge ? 0f : .5f, 1f);
        panel.anchoredPosition = challenge ? new Vector2(16f, -16f) : new Vector2(0f, -38f);
        if (!challenge) panel.localScale = Vector3.one * .75f;
        Filled(panel, "Nền khung chung", challenge ? Paper : StudyPanelFill,
            2, 2, panelWidth - 4f, panelHeight - 4f, true);

        // Hint on the left (picture, then word / reading / meaning in one column), answer on the right.
        var word = round.CurrentWord;
        float pictureSize = challenge ? 46f : 60f;
        float pictureX = challenge ? 25f : 20f;
        float pictureY = (panelHeight - pictureSize) / 2f;
        AddStudyPicture(panel, word, pictureX, pictureY, pictureSize);

        if (!challenge)
        {
            string hiragana = string.Concat(System.Linq.Enumerable.Select(word.Kana,
                letter => letter >= 'ァ' && letter <= 'ヶ' ? (char)(letter - 0x60) : letter));
            bool hasKanji = !string.IsNullOrEmpty(word.Kanji);
            StudyHintLine(panel, hasKanji ? word.Kanji : hiragana, StudyWordInk, 27, 15, hasKanji ? 7f : 17f, 42f, true);
            if (hasKanji) StudyHintLine(panel, hiragana, Clay, 16, 11, 43f, 25f, false);
            StudyHintLine(panel, word.Meaning, StudySoftInk, 14, 9, hasKanji ? 66f : 57f, 23f, false);
        }

        float dividerX = challenge ? 96f : 246f;
        float dividerInset = challenge ? 14f : 20f;
        Filled(panel, "Vạch ngăn gợi ý và đáp án", StudyDivider, dividerX, dividerInset,
            1.5f, panelHeight - 2f * dividerInset);

        AddStudyCounter(panel, panelWidth);
        float answerX = dividerX + 12f;
        float answerWidth = panelWidth - 14f - answerX;
        AddStudySlots(panel, answerX + answerWidth / 2f, panelHeight / 2f, answerWidth, challenge ? 42f : 46f);
        AddStudyFeedback(panel, panelWidth, panelHeight);
        if (challenge) ShowChallengeHealth(studyQuestionLayer);
    }

    private void AddStudyPicture(RectTransform panel, KotobaRound.Word word, float pictureX, float pictureY,
        float pictureSize)
    {
        // Every picture sits in a frame of the same size, whatever its own shape.
        Filled(panel, "Picture frame", Clay, pictureX - 4f, pictureY - 4f, pictureSize + 8f, pictureSize + 8f, true);
        Filled(panel, "Picture mat", Paper, pictureX - 2f, pictureY - 2f, pictureSize + 4f, pictureSize + 4f, true);
        var texture = LoadWordPicture(word);
        if (texture != null)
        {
            float fit = pictureSize / Mathf.Max(texture.width, texture.height);
            float width = texture.width * fit;
            float height = texture.height * fit;
            var art = Rect(panel, "Ảnh của ải", pictureX + (pictureSize - width) / 2f,
                pictureY + (pictureSize - height) / 2f, width, height).gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
        }
        else Label(panel, T("no_image"), Muted, 11, pictureX, pictureY, pictureSize, pictureSize);
        if (word.Jlpt.Length == 0) return;
        var badge = Filled(panel, "JLPT badge", Clay, pictureX - 8f, pictureY - 8f, 28f, 18f, true).rectTransform;
        Label(badge, word.Jlpt, Paper, 11, 0, 0, 28, 18, TextAnchor.MiddleCenter, true);
    }

    private void AddStudyCounter(RectTransform panel, float panelWidth)
    {
        // The counter sits on the top edge of the frame, clear of the answer blocks.
        var counter = Filled(panel, "Tiến độ từ vựng", Clay, panelWidth - 74f, -12f, 54f, 24f, true).rectTransform;
        Label(counter, $"{round.Question + 1}/{round.Total}", Paper, 13, 0, 0, 54, 24,
            TextAnchor.MiddleCenter, true);
    }

    private void AddStudySlots(RectTransform panel, float centerX, float centerY, float answerWidth, float maximumSize)
    {
        const float gap = 8f;
        int slotCount = round.Slots.Count;
        studyAnswerSize = Mathf.Min(maximumSize, (answerWidth - gap * (slotCount - 1)) / slotCount);
        float boardWidth = slotCount * (studyAnswerSize + gap) - gap;
        var board = Rect(panel, "Bảng đáp án", centerX - boardWidth / 2f,
            centerY - studyAnswerSize / 2f, boardWidth, studyAnswerSize);
        answerRow = board;
        slots = new Cell[slotCount];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = NewCell(board, i * (studyAnswerSize + gap), 0f, studyAnswerSize, studyAnswerSize, null);
            // The font's line height is about 1.45x its size; overflow keeps the letter from being clipped away.
            slots[i].Label.fontSize = Mathf.RoundToInt(studyAnswerSize * .58f);
            slots[i].Label.horizontalOverflow = HorizontalWrapMode.Overflow;
            slots[i].Label.verticalOverflow = VerticalWrapMode.Overflow;
            slots[i].Snow = AddStudySnow(slots[i].Face);
            slots[i].Face.pixelsPerUnitMultiplier = 1.2f;
            WireDrag(slots[i], i, true);
        }
    }

    private void AddStudyFeedback(RectTransform panel, float panelWidth, float panelHeight)
    {
        feedback = Label(panel, "", Green, 17, (panelWidth - 378f) / 2f, panelHeight + 1f, 378f, 26f,
            TextAnchor.MiddleCenter, true);
        var feedbackOutline = feedback.gameObject.AddComponent<Outline>();
        feedbackOutline.effectColor = Paper;
        feedbackOutline.effectDistance = new Vector2(1f, -1f);
    }

    private void StudyHintLine(RectTransform panel, string value, Color color, int size, int minimumSize,
        float y, float height, bool bold)
    {
        var line = Label(panel, value, color, size, 94, y, 142, height, TextAnchor.MiddleLeft, bold);
        line.resizeTextForBestFit = true;
        line.resizeTextMinSize = minimumSize;
        line.resizeTextMaxSize = size;
    }

    private void PlaceStudyTiles()
    {
        var layout = round.ArrangeStudyShelves();
        for (int row = 0; row < layout.Length; row++)
        {
            var shelf = studyShelves[row + 1];
            bool left = shelf.pivot.x == 0f;
            var rowTiles = layout[row];
            for (int column = 0; column < rowTiles.Count; column++)
            {
                var tile = tiles[rowTiles[column]].Rect;
                tile.SetParent(shelf, false);
                PlaceStudyItem(tile, left ? .535f : .465f);
                float offset = ((rowTiles.Count - 1) * .5f - column) * (StudyIceSize + StudyShelfLetterGap);
                tile.anchoredPosition = new Vector2(left ? offset : -offset, 0f);
            }
        }
    }

    private static void PlaceStudyItem(RectTransform item, float x)
    {
        item.anchorMin = item.anchorMax = new Vector2(x, .72f);
        item.pivot = new Vector2(.5f, 0);
        item.anchoredPosition = Vector2.zero;
    }

    private void SetStudyMonkeyFrame(int frame)
    {
        studyMonkey.uvRect = new Rect(frame / 3f, .045f, 1f / 3f, .94f);
    }

    private static Color StudyIceColor(int index) => StudyIceColors[index % StudyIceColors.Length];

    private static Sprite LoadStudyTileSprite(string resource)
    {
        var texture = Resources.Load<Texture2D>(resource);
        return texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private Image AddStudySnow(Image face)
    {
        if (studySnow == null) return null;
        var layer = FillParent(face.rectTransform, "Tuyết phủ khối băng");
        layer.SetAsFirstSibling();
        var snow = layer.gameObject.AddComponent<Image>();
        snow.sprite = studySnow;
        snow.raycastTarget = false;
        return snow;
    }

    private void StyleStudyIce(Image face, Text lettering, Image snow, int tileIndex)
    {
        bool occupied = tileIndex >= 0;
        bool frosted = occupied && studyIce != null;
        bool jewel = occupied && studyJewelIce != null;
        face.sprite = jewel ? studyJewelIce[tileIndex % studyJewelIce.Length] : frosted ? studyIce : rounded;
        face.type = frosted ? Image.Type.Simple : Image.Type.Sliced;
        face.color = jewel ? Color.white : occupied ? StudyIceColor(tileIndex) : StudyEmptySlot;
        Color linear = face.color.linear;
        float luminance = .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
        lettering.color = jewel ? Color.white : occupied ? (luminance < .22f ? Color.white : Ink) : Muted;
        lettering.fontStyle = occupied ? FontStyle.Bold : FontStyle.Normal;
        if (snow != null)
        {
            snow.enabled = !jewel && occupied && face.enabled;
            snow.color = Color.white;
        }
    }

    private IEnumerator AnimateStudyMonkeyIdle(RectTransform monkey)
    {
        const float breathPeriod = 2.8f;
        const float swayPeriod = 4.6f;
        float elapsed = 0f;
        while (monkey != null && monkey.gameObject.activeInHierarchy)
        {
            if (studyFlyingTile < 0)
            {
                float breath = .5f - .5f * Mathf.Cos(2f * Mathf.PI * elapsed / breathPeriod);
                monkey.localScale = new Vector3(1f + .012f * breath, 1f + .025f * breath, 1f);
                float sway = .6f * Mathf.Sin(2f * Mathf.PI * elapsed / swayPeriod);
                monkey.localRotation = Quaternion.Euler(0f, 0f, sway);
                if (KotobaRound.IsChallengeLevel(round.LevelIndex))
                    monkey.anchoredPosition = new Vector2(.9f * Mathf.Sin(elapsed * 32f), 0f);
                elapsed += Time.unscaledDeltaTime;
            }
            else
            {
                elapsed = 0f;
                monkey.anchoredPosition = Vector2.zero;
            }
            yield return null;
        }
    }

    private bool IsOverStudyMonkey(Vector2 position) =>
        RectTransformUtility.RectangleContainsScreenPoint(studyDrop.rectTransform, position);

    private int StudyBlockingTileCount(int index)
    {
        var block = tiles[index].Rect;
        var shelf = (RectTransform)block.parent;
        float direction = shelf.pivot.x == 0f ? 1f : -1f;
        float blockX = shelf.InverseTransformPoint(block.position).x;
        int blockers = 0;
        foreach (var cell in tiles)
        {
            if (cell.Rect == block || !cell.Face.enabled || cell.Rect.parent != shelf) continue;
            float otherX = shelf.InverseTransformPoint(cell.Rect.position).x;
            if ((otherX - blockX) * direction > 0f) blockers++;
        }
        return blockers;
    }

    private bool CanLiftStudyTile(int index)
    {
        // On a phone any block can be picked up; wide screens keep the "clear the way first" rule.
        if (portrait) return true;
        int blockers = StudyBlockingTileCount(index);
        if (blockers == 0) return true;
        ShowStudyDropHint(F("move_blockers", blockers));
        return false;
    }

    private void ShowStudyDropHint(string message)
    {
        feedback.color = Coral;
        feedback.text = message;
    }

    private void DropStudyLetter(int tile, KotobaDrag source, int answerSlot, Vector2 position)
    {
        if (answerSlot >= 0)
        {
            if (!source.FromSlot) TossStudyLetter(tile, StudyPickupPosition(position));
            else if (round.Move(source.Index, answerSlot))
            {
                ChangeBoard("place");
                StartCoroutine(Pulse(slots[answerSlot].Rect));
                CheckStudyAnswer();
            }
            else if (source.Index != answerSlot) ShowStudyDropHint(T("slot_taken"));
            return;
        }

        var target = FindStudyShelf(position, out var shelfPoint);
        if (target == studyMonkeyShelf || IsOverStudyMonkey(position))
        {
            ShowStudyDropHint(source.FromSlot ? T("return_block") : T("answer_full"));
            return;
        }

        if (target != null) PlaceStudyLetterOnShelf(tile, source, target, shelfPoint.x);
    }

    private RectTransform FindStudyShelf(Vector2 position, out Vector2 pointOnShelf)
    {
        RectTransform nearest = null;
        pointOnShelf = default;
        float nearestDistance = StudyShelfDropMargin * StudyShelfDropMargin;
        foreach (var shelf in studyShelves)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(shelf, position, null, out var point))
                continue;
            var bounds = shelf.rect;
            var onShelf = new Vector2(
                Mathf.Clamp(point.x, bounds.xMin, bounds.xMax),
                Mathf.Clamp(point.y, bounds.yMin, StudyIceSize));
            float distance = (point - onShelf).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = shelf;
            pointOnShelf = onShelf;
        }
        return nearest;
    }

    private Vector2 StudyPickupPosition(Vector2 position)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(page, position, null, out var pickup)
            ? pickup
            : StudyPoint(page, studyDrop.rectTransform, .5f, .5f);
    }

    // source is null when the letter comes back from the witch instead of the player's hand.
    private bool PlaceStudyLetterOnShelf(int tile, KotobaDrag source, RectTransform shelf, float requestedX)
    {
        var row = new List<(RectTransform Block, float X)>(StudyLettersPerShelf);
        var incoming = tiles[tile].Rect;
        foreach (var cell in tiles)
        {
            if (cell.Rect != incoming && cell.Face.enabled && cell.Rect.parent == shelf)
                row.Add((cell.Rect, shelf.InverseTransformPoint(cell.Rect.position).x));
        }
        if (row.Count == StudyLettersPerShelf)
        {
            if (source != null) ShowStudyDropHint(T("board_full"));
            return false;
        }

        var bounds = shelf.rect;
        var layer = (RectTransform)shelf.parent;
        // Each shelf starts just outside the viewport. Keep the entire block inside the visible surface.
        float visibleLeft = shelf.InverseTransformPoint(layer.TransformPoint(new Vector3(layer.rect.xMin, 0f))).x;
        float visibleRight = shelf.InverseTransformPoint(layer.TransformPoint(new Vector3(layer.rect.xMax, 0f))).x;
        const float halfSize = StudyIceSize / 2f;
        const float preferredStep = StudyIceSize + StudyShelfLetterGap;
        float minimum = Mathf.Max(bounds.xMin, visibleLeft) + halfSize;
        float maximum = Mathf.Min(bounds.xMax, visibleRight) - halfSize;
        if (maximum - minimum < row.Count * StudyIceSize) return false;
        bool fromSlot = source != null && source.FromSlot;
        if (fromSlot && !round.Remove(source.Index)) return false;

        row.Sort((a, b) => a.X.CompareTo(b.X));
        if (row.Count == 0) row.Add((incoming, requestedX));
        else if (portrait || source == null)
        {
            // Blocks can leave gaps anywhere, so a block goes back exactly where it was dropped.
            row.Add((incoming, requestedX));
            row.Sort((a, b) => a.X.CompareTo(b.X));
        }
        else if (shelf.pivot.x == 0f)
            row.Add((incoming, Mathf.Max(requestedX, row[row.Count - 1].X + preferredStep)));
        else
            row.Insert(0, (incoming, Mathf.Min(requestedX, row[0].X - preferredStep)));
        float step = row.Count > 1 ? Mathf.Min(preferredStep, (maximum - minimum) / (row.Count - 1)) : preferredStep;
        float nextMinimum = minimum;
        for (int i = 0; i < row.Count; i++)
        {
            var (block, desiredX) = row[i];
            float x = Mathf.Clamp(desiredX, nextMinimum, maximum - step * (row.Count - 1 - i));
            if (block == incoming) block.SetParent(shelf, false);
            PlaceStudyItem(block, Mathf.InverseLerp(bounds.xMin, bounds.xMax, x));
            nextMinimum = x + step;
        }
        ChangeBoard(fromSlot ? "remove" : "place");
        return true;
    }

    private void TossStudyLetter(int index, Vector2 pickup)
    {
        int nextSlot = round.FirstEmpty;
        if (studyFlyingTile >= 0 || nextSlot < 0 || !tiles[index].Button.interactable) return;
        if (!CanLiftStudyTile(index)) return;
        studyFlyingTile = index;
        feedback.text = "";
        RenderLetters();
        StartCoroutine(AnimateStudyToss(page, index, slots[nextSlot].Rect, pickup));
    }

    private IEnumerator AnimateStudyToss(RectTransform view, int index, RectTransform destination, Vector2 pickup)
    {
        const float grabTime = .22f;
        const float liftTime = .10f;
        const float flightTime = .44f;
        const float size = StudyIceSize;
        var face = Filled(view, "Khối chữ được khỉ hất lên", Clay, 0, 0, size, size, true);
        var token = face.rectTransform;
        token.anchorMin = token.anchorMax = view.pivot;
        token.pivot = new Vector2(.5f, .5f);
        var lettering = Label(token, round.Letters[index].ToString(), Ink, 34, 0, 0, size, size);
        StyleStudyIce(face, lettering, AddStudySnow(face), index);
        var monkeyRect = studyMonkey.rectTransform;
        monkeyRect.localScale = Vector3.one;
        monkeyRect.localRotation = Quaternion.identity;
        SetStudyMonkeyFrame(1);
        Play("pick");

        for (float elapsed = 0f; elapsed < grabTime + liftTime + flightTime; elapsed += Time.unscaledDeltaTime)
        {
            if (view == null || !view.gameObject.activeInHierarchy) yield break;
            Vector2 held = StudyPoint(view, monkeyRect, .67f, .21f);
            Vector2 launch = StudyPoint(view, monkeyRect, .77f, .63f);
            if (elapsed < grabTime)
            {
                token.anchoredPosition = Vector2.Lerp(pickup, held, Mathf.SmoothStep(0f, 1f, elapsed / grabTime));
            }
            else if (elapsed < grabTime + liftTime)
            {
                float lift = (elapsed - grabTime) / liftTime;
                if (lift >= .45f) SetStudyMonkeyFrame(2);
                token.anchoredPosition = Vector2.Lerp(held, launch, lift);
            }
            else
            {
                SetStudyMonkeyFrame(2);
                float flight = (elapsed - grabTime - liftTime) / flightTime;
                Vector2 target = StudyPoint(view, destination, .5f, .5f);
                float answerScale = destination.rect.width * destination.lossyScale.x
                    / (StudyIceSize * view.lossyScale.x);
                token.anchoredPosition = Vector2.Lerp(launch, target, flight)
                    + Vector2.up * (4f * flight * (1f - flight) * 45f);
                token.localRotation = Quaternion.Euler(0f, 0f, -22f * Mathf.Sin(flight * Mathf.PI));
                token.localScale = Vector3.one * Mathf.Lerp(1f, answerScale, flight);
            }
            yield return null;
        }

        if (view == null || !view.gameObject.activeInHierarchy) yield break;
        Destroy(token.gameObject);
        SetStudyMonkeyFrame(0);
        studyFlyingTile = -1;
        int slot = round.Add(index);
        ChangeBoard("place");
        if (slot >= 0) StartCoroutine(Pulse(slots[slot].Rect));
        CheckStudyAnswer();
    }

    private static Vector2 StudyPoint(RectTransform view, RectTransform item, float x, float y)
    {
        var rect = item.rect;
        var point = new Vector2(rect.xMin + rect.width * x, rect.yMin + rect.height * y);
        return view.InverseTransformPoint(item.TransformPoint(point));
    }

    private void CheckStudyAnswer()
    {
        var answer = round.Check();
        if (answer == KotobaRound.Answer.Incomplete) return;
        bool correct = answer == KotobaRound.Answer.Correct;
        studyResolving = true;
        bool outOfLives = !correct && LoseChallengeHeart();
        feedback.color = correct ? Green : Coral;
        feedback.text = correct ? T("correct") : outOfLives ? T("out_of_lives") : T("wrong_shuffle");
        if (studyGuide != null) studyGuide.ShowReaction(correct);
        Play(correct ? "correct" : "wrong");
        if (correct) RefreshChallengeHealth();
        RenderLetters();
        StartCoroutine(ResolveStudyAnswer(page, correct, outOfLives));
    }

    private IEnumerator ResolveStudyAnswer(RectTransform view, bool correct, bool outOfLives)
    {
        yield return new WaitForSecondsRealtime(correct ? .90f : .70f);
        if (view == null || !view.gameObject.activeInHierarchy) yield break;

        if (outOfLives)
        {
            round.FailChallenge();
            ShowScreen();
            yield break;
        }

        if (correct)
        {
            round.Advance();
            if (round.CurrentStage == KotobaRound.Stage.Results)
            {
                if (!round.IsReview)
                {
                    PlayerPrefs.SetInt(CompletedLevelKey + round.LevelIndex, 1);
                    PlayerPrefs.Save();
                }
                ShowScreen();
                yield break;
            }
            if (round.Question % KotobaRound.StudyWordsPerLevel == 0)
            {
                RebuildStudyTiles();
                ResetChallengeTimer();
            }
            BuildStudyQuestion();
        }
        else yield return AnimateStudyShuffle(view);

        if (view == null || !view.gameObject.activeInHierarchy) yield break;
        studyResolving = false;
        feedback.text = "";
        RenderLetters();
    }

    private IEnumerator AnimateStudyShuffle(RectTransform view)
    {
        var origins = new Vector3[tiles.Length];
        for (int i = 0; i < tiles.Length; i++)
            origins[i] = tiles[i].Rect.position;
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i].Rect;
            origins[round.Slots[i]] = slot.TransformPoint(slot.rect.center) - slot.up * (StudyIceSize / 2f);
        }

        round.Clear();
        PlaceStudyTiles();
        var destinations = new Vector2[tiles.Length];
        var offsets = new Vector2[tiles.Length];
        for (int i = 0; i < tiles.Length; i++)
        {
            var tile = tiles[i].Rect;
            destinations[i] = tile.anchoredPosition;
            offsets[i] = tile.parent.InverseTransformVector(origins[i] - tile.position);
        }
        RenderLetters();

        const float duration = .48f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (view == null || !view.gameObject.activeInHierarchy) yield break;
            float t = elapsed / duration;
            float remaining = 1f - Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (round.IsStudyTileSpent(i)) continue;
                tiles[i].Rect.anchoredPosition = destinations[i] + offsets[i] * remaining
                    + Vector2.up * (16f * Mathf.Sin(t * Mathf.PI));
            }
            yield return null;
        }
        if (view == null || !view.gameObject.activeInHierarchy) yield break;
        for (int i = 0; i < tiles.Length; i++)
            if (!round.IsStudyTileSpent(i)) tiles[i].Rect.anchoredPosition = destinations[i];
    }
}
