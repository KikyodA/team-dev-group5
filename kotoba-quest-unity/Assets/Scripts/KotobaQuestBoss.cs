using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class KotobaQuest
{
    private bool studyBossBusy;
    private RawImage challengeWitch;
    private Texture2D[] challengeReachFrames;
    private const float ChallengeFrameTime = .10f;
    private Image[] challengeHealthSegments;
    private Text challengeHealthLabel;
    private Text challengeTimeLabel;
    private int challengeLives;
    private float challengeSeconds;
    private Coroutine challengeTimer;
    private Image challengeClockIcon;
    private Image[] challengeHeartIcons;
    private Sprite challengeHeartSprite, challengeClockSprite, challengeSuctionSprite;

    // Time for each group of 5 words. The clock starts again whenever the next group begins.
    private const float ChallengeSecondsPerGroup = 180f;

    private void BeginChallengeStatus(RectTransform view)
    {
        // Laying the same screen out again (window resized) must not hand back lives or time.
        if (!rebuildingScreen)
        {
            challengeLives = 3;
            challengeSeconds = ChallengeSecondsPerGroup;
        }
        if (challengeTimer != null) StopCoroutine(challengeTimer);
        challengeTimer = StartCoroutine(RunChallengeTimer(view));
    }

    private IEnumerator RunChallengeTimer(RectTransform view)
    {
        while (view != null && view.gameObject.activeInHierarchy && studyControls != null
            && KotobaRound.IsChallengeLevel(round.LevelIndex))
        {
            yield return null;
            challengeSeconds = Mathf.Max(0f, challengeSeconds - Time.unscaledDeltaTime);
            RefreshChallengeHealth();
            if (challengeSeconds <= 0f)
            {
                round.FailChallenge();
                Play("wrong");
                ShowScreen();
                yield break;
            }
        }
    }

    /// <summary>Gives the full time back when the challenge moves on to its next 5 words.</summary>
    private void ResetChallengeTimer()
    {
        if (!KotobaRound.IsChallengeLevel(round.LevelIndex)) return;
        challengeSeconds = ChallengeSecondsPerGroup;
        RefreshChallengeHealth();
    }

    private bool LoseChallengeHeart()
    {
        if (!KotobaRound.IsChallengeLevel(round.LevelIndex)) return false;
        challengeLives--;
        RefreshChallengeHealth();
        return challengeLives <= 0;
    }

    private void ShowChallengeHealth(RectTransform parent)
    {
        if (portrait)
        {
            ShowPortraitChallengeHealth(parent);
            return;
        }
        var health = Filled(parent, "Thanh trạng thái thách đấu", new Color32(37, 17, 28, 235),
            0, 0, 264, 104, true).rectTransform;
        health.anchorMin = health.anchorMax = health.pivot = new Vector2(1f, 1f);
        health.anchoredPosition = new Vector2(-80f, -16f);
        if (challengeClockSprite == null) challengeClockSprite = CreateChallengeIcon(false);
        if (challengeHeartSprite == null) challengeHeartSprite = CreateChallengeIcon(true);
        challengeClockIcon = Icon(health, "Đồng hồ", challengeClockSprite, Paper, 10, 7, 23, 23);
        challengeTimeLabel = Label(health, "", Paper, 18, 38, 5, 76, 26,
            TextAnchor.MiddleLeft, true);
        challengeHeartIcons = new Image[3];
        for (int i = 0; i < challengeHeartIcons.Length; i++)
            challengeHeartIcons[i] = Icon(health, "Mạng " + (i + 1), challengeHeartSprite,
                new Color32(255, 91, 108, 255), 187 + i * 22, 7, 20, 20);
        challengeHealthLabel = Label(health, "", Paper, 15, 12, 31, 240, 19,
            TextAnchor.MiddleCenter, true);
        challengeHealthSegments = new Image[KotobaRound.AdventureLevelsPerGroup];
        for (int i = 0; i < challengeHealthSegments.Length; i++)
        {
            var socket = Filled(health, "Mốc máu " + (i + 1), new Color32(78, 37, 47, 255),
                12 + i * 59, 53, 55, 23, true);
            challengeHealthSegments[i] = Filled(socket.transform, "Máu còn lại", new Color32(235, 43, 69, 255),
                2, 2, 51, 19, true);
            Label(health, F("level_short", round.LevelIndex - 3 + i), Paper, 13,
                12 + i * 59, 78, 55, 20, TextAnchor.MiddleCenter, true);
        }
        RefreshChallengeHealth();
    }

    private void RefreshChallengeHealth()
    {
        if (!KotobaRound.IsChallengeLevel(round.LevelIndex) || challengeTimeLabel == null) return;
        int cleared = round.ChallengeGroupsCompleted;
        int wholeSeconds = Mathf.CeilToInt(challengeSeconds);
        challengeTimeLabel.text = $"{wholeSeconds / 60:00}:{wholeSeconds % 60:00}";
        for (int i = 0; i < challengeHeartIcons.Length; i++)
            if (challengeHeartIcons[i] != null) challengeHeartIcons[i].enabled = i < challengeLives;
        if (challengeHealthLabel != null) challengeHealthLabel.text = T("witch_caps");
        for (int i = 0; i < challengeHealthSegments.Length; i++)
            if (challengeHealthSegments[i] != null) challengeHealthSegments[i].enabled = i >= cleared;
    }

    private Image Icon(Transform parent, string name, Sprite sprite, Color color,
        float x, float y, float width, float height)
    {
        var image = Filled(parent, name, color, x, y, width, height, true);
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        return image;
    }

    private static Sprite CreateChallengeIcon(bool heart, int size = 48)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = (x + .5f) / size * 2f - 1f;
            float py = (y + .5f) / size * 2f - 1f;
            bool draw;
            if (heart)
            {
                // Scaled so the whole heart fits; otherwise its lobes are cut off by the texture's edge.
                float hx = px * 1.16f, hy = py * 1.16f + .06f;
                float value = Mathf.Pow(hx * hx + hy * hy - .72f, 3f) - hx * hx * Mathf.Pow(hy, 3f);
                draw = value <= 0f;
            }
            else
            {
                float distance = Mathf.Sqrt(px * px + py * py);
                bool ring = distance > .63f && distance < .91f;
                bool minute = Mathf.Abs(px) < .10f && py > -.08f && py < .57f;
                bool hour = Mathf.Abs(py) < .10f && px > -.43f && px < .10f;
                draw = ring || minute || hour;
            }
            texture.SetPixel(x, y, draw ? Color.white : Color.clear);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
    }

    private static Sprite CreateSuctionSprite()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float px = (x + .5f) / size * 2f - 1f;
            float py = (y + .5f) / size * 2f - 1f;
            float distance = Mathf.Sqrt(px * px + py * py);
            float alpha = Mathf.Clamp01(1f - distance) * Mathf.Clamp01(1f - distance) * 1.7f;
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
    }

    private void ShowChallengeWitch(RectTransform scene)
    {
        if (!KotobaRound.IsChallengeLevel(round.LevelIndex) || scene == null) return;
        if (challengeReachFrames == null)
        {
            challengeReachFrames = Resources.LoadAll<Texture2D>("Backgrounds/ChallengeReach");
            System.Array.Sort(challengeReachFrames,
                (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        challengeWitch = scene.GetComponent<RawImage>();
        if (challengeReachFrames.Length == 0)
        {
            challengeWitch.texture = Resources.Load<Texture2D>("Backgrounds/ChallengeGate");
            return;
        }
        challengeWitch.texture = challengeReachFrames[0];
        challengeWitch.uvRect = new Rect(0f, 0f, 1f, 1f);
        challengeWitch.raycastTarget = false;
    }

    /// <summary>Shows one pose. The arm is also drawn in front of the shelves and the letter it holds.</summary>
    private void SetWitchPose(RawImage witch, RawImage arm, int frame)
    {
        witch.texture = challengeReachFrames[frame];
        if (arm == null) return;
        arm.enabled = frame > 0 && frame <= challengeReachArms.Length;
        if (arm.enabled) arm.texture = challengeReachArms[frame - 1];
    }

    private IEnumerator AnimateChallengeWitch(RectTransform view)
    {
        while (view != null && view.gameObject.activeInHierarchy)
        {
            // Long enough to build a word or two between her grabs.
            yield return new WaitForSecondsRealtime(Random.Range(25f, 35f));
            if (view == null || !view.gameObject.activeInHierarchy
                || !KotobaRound.IsChallengeLevel(round.LevelIndex)) yield break;
            if (dragSource != null || studyFlyingTile >= 0 || studyResolving || studyBossBusy
                || studyControls == null
                || !studyControls.GetComponent<CanvasGroup>().interactable) continue;

            var available = new List<int>();
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i].Face.enabled) available.Add(i);
            if (available.Count == 0) continue;
            yield return ReachForStudyTile(view, available[Random.Range(0, available.Count)]);
            // One letter at a time: she waits until the player has won it back.
            while (stolenTile >= 0 && view != null && view.gameObject.activeInHierarchy) yield return null;
        }
    }

    private IEnumerator ReachForStudyTile(RectTransform view, int index)
    {
        if (!KotobaRound.IsChallengeLevel(round.LevelIndex)
            || studyBossBusy || challengeWitch == null || challengeReachFrames == null
            || challengeReachFrames.Length < 2 || index < 0 || index >= tiles.Length) yield break;

        var witch = challengeWitch;
        var cell = tiles[index];
        if (!cell.Face.enabled) yield break;
        studyBossBusy = true;
        RenderLetters();
        RawImage arm = AddWitchArm();
        // Under the arm, so the letter ends up in her palm with the fingers in front.
        var overlay = FillParent(studyControls, "Phù thủy lấy khối chữ");
        overlay.SetSiblingIndex(arm != null ? arm.transform.GetSiblingIndex()
            : studyQuestionLayer.GetSiblingIndex());
        var heldTile = Filled(overlay, "Khối đang bị phù thủy lấy", Clay,
            0, 0, StudyIceSize, StudyIceSize, true);
        var held = heldTile.rectTransform;
        held.anchorMin = held.anchorMax = overlay.pivot;
        held.pivot = new Vector2(.5f, .5f);
        var lettering = Label(held, round.Letters[index].ToString(), Ink, 34,
            0, 0, StudyIceSize, StudyIceSize);
        StyleStudyIce(heldTile, lettering, AddStudySnow(heldTile), index);
        heldTile.raycastTarget = false;
        lettering.raycastTarget = false;
        heldTile.gameObject.SetActive(false);
        if (challengeSuctionSprite == null) challengeSuctionSprite = CreateSuctionSprite();
        var suctionGlow = Filled(overlay, "Ánh sáng hút khối chữ", new Color(1f, .3f, .72f, 0f),
            0, 0, StudyIceSize * 1.65f, StudyIceSize * 1.65f, true).rectTransform;
        suctionGlow.anchorMin = suctionGlow.anchorMax = overlay.pivot;
        suctionGlow.pivot = new Vector2(.5f, .5f);
        suctionGlow.SetAsFirstSibling();
        var sparks = new Image[7];
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Icon(overlay, "Tia hút " + (i + 1), challengeSuctionSprite, Color.white, 0, 0, 13, 13);
            sparks[i].rectTransform.anchorMin = sparks[i].rectTransform.anchorMax = overlay.pivot;
            sparks[i].rectTransform.pivot = new Vector2(.5f, .5f);
            sparks[i].enabled = false;
        }

        try
        {
            // Drawn poses share one fixed camera and gate; nothing stretches the arm.
            for (int frame = 1; frame < challengeReachFrames.Length; frame++)
            {
                if (view == null || !view.gameObject.activeInHierarchy) yield break;
                SetWitchPose(witch, arm, frame);
                yield return new WaitForSecondsRealtime(ChallengeFrameTime);
            }

            if (view == null || !view.gameObject.activeInHierarchy) yield break;
            Vector2 origin = StudyPoint(overlay, cell.Rect, .5f, .5f);
            Vector2 grasp = StudyPoint(overlay, witch.rectTransform, StolenLetterSpot.x, StolenLetterSpot.y);
            float palmScale = StolenLetterScale;
            cell.Face.enabled = false;
            cell.Label.enabled = false;
            if (cell.Snow != null) cell.Snow.enabled = false;
            heldTile.gameObject.SetActive(true);
            Play("pick");

            const float liftTime = .28f;
            const float holdTime = .12f;
            const float total = liftTime + holdTime;
            for (float elapsed = 0f; elapsed < total; elapsed += Time.unscaledDeltaTime)
            {
                if (view == null || !view.gameObject.activeInHierarchy) yield break;
                if (elapsed < liftTime)
                {
                    float pull = Mathf.SmoothStep(0f, 1f, elapsed / liftTime);
                    held.anchoredPosition = Vector2.Lerp(origin, grasp, pull);
                    held.localScale = Vector3.one * Mathf.Lerp(1f, palmScale, pull);
                    suctionGlow.anchoredPosition = held.anchoredPosition;
                    suctionGlow.GetComponent<Image>().color = new Color(1f, .3f, .72f, .42f * (1f - pull));
                    for (int i = 0; i < sparks.Length; i++)
                    {
                        float angle = i * Mathf.PI * 2f / sparks.Length + elapsed * 19f;
                        float radius = Mathf.Lerp(64f, 8f, pull);
                        sparks[i].enabled = true;
                        sparks[i].rectTransform.anchoredPosition = held.anchoredPosition
                            + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                        sparks[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, .35f, pull);
                        sparks[i].color = Color.Lerp(new Color(92f / 255f, .85f, 1f), new Color(1f, .28f, .68f), pull);
                    }
                }
                else
                {
                    held.anchoredPosition = grasp;
                    held.localScale = Vector3.one * palmScale;
                    suctionGlow.GetComponent<Image>().color = Color.clear;
                    foreach (var spark in sparks) spark.enabled = false;
                }
                yield return null;
            }

            if (view == null || !view.gameObject.activeInHierarchy) yield break;
            // Her arm stays out, with the letter closed inside her palm.
            stolenTile = index;
            stolenArm = arm;
        }
        finally
        {
            if (overlay != null) Destroy(overlay.gameObject);
            if (stolenTile != index)
            {
                if (arm != null) Destroy(arm.gameObject);
                if (witch != null) witch.texture = challengeReachFrames[0];
            }
            // An old screen must not unlock or redraw a newly opened level.
            if (view != null && view.gameObject.activeInHierarchy && witch == challengeWitch)
            {
                cell.Label.enabled = true;
                studyBossBusy = false;
                RenderLetters();
                if (stolenTile == index) ShowStolenLetter();
            }
        }
    }
}
