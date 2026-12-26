using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge levels: the witch keeps one letter she grabbed until the player hits her three times.
/// Until then no letter can be picked up or placed.
/// </summary>
public sealed partial class KotobaQuest
{
    private const int WitchHitsNeeded = 3;
    // Places inside the witch picture (0..1 from its bottom-left corner) while her arm is fully out.
    private static readonly Vector2 StolenLetterSpot = new Vector2(.495f, .400f);
    private Vector2 StolenPipsSpot => portrait ? new Vector2(.709f, .282f) : new Vector2(.497f, .135f);
    // Small enough to disappear completely behind her hand.
    private const float StolenLetterScale = .3f;

    private int stolenTile = -1;
    private int witchHits;
    private RectTransform stolenView, stolenBlock, stolenGap;
    private Image stolenPipBar;
    private RawImage stolenArm;
    private Vector2 stolenBlockRest;
    private RawImage[] stolenPips;
    private RectTransform witchGuide;
    private Text witchGuideText;
    private GameObject challengeTitle;
    private Coroutine witchFlinch;
    private RawImage flinchingWitch;
    private Vector2 witchRestPosition;

    private void ShowStolenLetter()
    {
        witchHits = 0;
        var witch = challengeWitch.rectTransform;
        witchRestPosition = witch.anchoredPosition;
        if (challengeTitle != null) challengeTitle.SetActive(false);

        // Tapping her face, the letter or the fists counts as a hit.
        var hitArea = Filled(studyControls, "Vùng đánh phù thủy", Color.clear, 0, 0,
            witch.rect.width * .30f, witch.rect.height * .80f);
        hitArea.raycastTarget = true;
        stolenView = hitArea.rectTransform;
        PlaceOverWitch(stolenView, new Vector2(.5f, .56f));
        if (studyQuestionLayer != null) stolenView.SetSiblingIndex(studyQuestionLayer.GetSiblingIndex());
        var button = hitArea.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(HitWitch);

        var face = Filled(studyControls, "Chữ bị giật", Clay, 0, 0, StudyIceSize, StudyIceSize, true);
        stolenBlock = face.rectTransform;
        PlaceOverWitch(stolenBlock, StolenLetterSpot);
        stolenBlock.localScale = Vector3.one * StolenLetterScale;
        stolenBlockRest = stolenBlock.anchoredPosition;
        stolenBlock.SetSiblingIndex(stolenArm != null ? stolenArm.transform.GetSiblingIndex()
            : stolenView.GetSiblingIndex());
        var lettering = Label(stolenBlock, round.Letters[stolenTile].ToString(), Ink, 34, 0, 0,
            StudyIceSize, StudyIceSize);
        StyleStudyIce(face, lettering, AddStudySnow(face), stolenTile);
        // Closed inside her palm: it only shows again when the player has won it back.
        stolenBlock.gameObject.SetActive(false);

        stolenPipBar = Filled(studyControls, "Số lần đánh", new Color32(255, 211, 71, 255), 0, 0, 138, 40, true);
        var bar = stolenPipBar.rectTransform;
        PlaceOverWitch(bar, StolenPipsSpot);
        bar.SetParent(stolenView, true);
        Filled(bar, "Nền", new Color32(60, 28, 42, 255), 2, 2, 134, 36, true);
        var fist = Resources.Load<Texture2D>("Brand/WitchHitFist");
        stolenPips = new RawImage[WitchHitsNeeded];
        for (int i = 0; i < stolenPips.Length; i++)
        {
            stolenPips[i] = Rect(bar, "Cú đánh " + (i + 1), 13 + i * 42, 6, 28, 28).gameObject.AddComponent<RawImage>();
            stolenPips[i].texture = fist;
            stolenPips[i].raycastTarget = false;
        }
        AddWitchGuide(fist, bar);
        RefreshWitchHits();
        AddStolenGap();
        ShowStudyDropHint(F("witch_stole", round.Letters[stolenTile]));
    }

    // A punching fist and a sign, shown for as long as she holds a letter.
    private void AddWitchGuide(Texture2D fist, RectTransform bar)
    {
        var sign = Filled(bar, "Hit guide sign", Paper, -81, -44, 300, 38, true).rectTransform;
        sign.GetComponent<Image>().raycastTarget = false;
        witchGuideText = AddResultText(sign, "", 17, Coral, 8, 2, 284, 34, true);
        witchGuideText.raycastTarget = false;

        witchGuide = Centered(stolenView, "Punching fist", 96, 96);
        var art = witchGuide.gameObject.AddComponent<RawImage>();
        art.texture = fist;
        art.raycastTarget = false;
        StartCoroutine(PunchGuide(witchGuide));
    }

    private static IEnumerator PunchGuide(RectTransform fist)
    {
        const float period = .8f;
        for (float time = 0f; fist != null; time += Time.unscaledDeltaTime)
        {
            // Draws back slowly, then jabs towards her.
            float phase = Mathf.Repeat(time, period) / period;
            float reach = phase < .7f ? Mathf.SmoothStep(0f, 1f, phase / .7f) : 1f - (phase - .7f) / .3f;
            fist.anchoredPosition = new Vector2(70f, -50f) * reach;
            fist.localScale = Vector3.one * (1f + .3f * reach);
            yield return null;
        }
    }

    private void PlaceOverWitch(RectTransform item, Vector2 spot)
    {
        item.anchorMin = item.anchorMax = studyControls.pivot;
        item.pivot = new Vector2(.5f, .5f);
        item.anchoredPosition = StudyPoint(studyControls, challengeWitch.rectTransform, spot.x, spot.y);
    }

    // A dotted outline where the letter used to be. It belongs to the hidden block, so it follows a shuffle.
    private void AddStolenGap()
    {
        const int dots = 6;
        const float size = 5f;
        stolenGap = FillParent(tiles[stolenTile].Rect, "Chỗ trống của chữ bị giật");
        float step = (StudyIceSize - size) / dots;
        var color = new Color32(190, 158, 132, 210);
        for (int i = 0; i < dots; i++)
        {
            float along = i * step;
            float far = StudyIceSize - size;
            Filled(stolenGap, "Chấm", color, along, 0, size, size, true);
            Filled(stolenGap, "Chấm", color, far, along, size, size, true);
            Filled(stolenGap, "Chấm", color, far - along, far, size, size, true);
            Filled(stolenGap, "Chấm", color, 0, far - along, size, size, true);
        }
    }

    private void RefreshWitchHits()
    {
        for (int i = 0; i < stolenPips.Length; i++)
            stolenPips[i].color = i < witchHits ? Color.white : new Color(.62f, .56f, .62f, .38f);
        if (witchGuideText != null) witchGuideText.text = F("witch_hit_guide", WitchHitsNeeded - witchHits);
        if (witchGuide != null) witchGuide.gameObject.SetActive(witchHits < WitchHitsNeeded);
    }

    private void HitWitch()
    {
        // Wait while a letter is in the air or an answer is being checked.
        if (stolenTile < 0 || stolenView == null || witchHits >= WitchHitsNeeded
            || studyFlyingTile >= 0 || studyResolving || studyBossBusy || dragSource != null) return;
        witchHits++;
        RefreshWitchHits();
        Play("hit");
        StartCoroutine(Pulse(stolenPips[witchHits - 1].rectTransform));
        StartCoroutine(ShowHitBurst(stolenView));
        if (witchFlinch != null) StopCoroutine(witchFlinch);
        witchFlinch = StartCoroutine(FlinchWitch(challengeWitch));
        if (witchHits == WitchHitsNeeded) StartCoroutine(ReturnStolenLetter(page));
    }

    private IEnumerator FlinchWitch(RawImage witch)
    {
        const float duration = .30f;
        // On wide screens the picture is fitted to the screen edges, so it only swells instead of moving.
        bool move = portrait;
        flinchingWitch = witch;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (witch == null) yield break;
            float fade = 1f - elapsed / duration;
            float swing = Mathf.Sin(elapsed * 70f) * fade;
            var tint = Color.Lerp(Color.white, new Color(1f, .38f, .42f), fade);
            var sway = move ? new Vector2(10f * swing, 0f) : Vector2.zero;
            witch.color = tint;
            witch.rectTransform.localScale = Vector3.one * (1f + .025f * fade);
            if (move) witch.rectTransform.anchoredPosition = witchRestPosition + sway;
            if (stolenArm != null)
            {
                stolenArm.color = tint;
                stolenArm.rectTransform.localScale = witch.rectTransform.localScale;
                stolenArm.rectTransform.position = witch.rectTransform.position;
            }
            if (stolenBlock != null && !studyBossBusy) stolenBlock.anchoredPosition = stolenBlockRest + sway;
            yield return null;
        }
        RestWitch(witch);
    }

    private void RestWitch(RawImage witch)
    {
        witchFlinch = null;
        if (witch == null) return;
        witch.color = Color.white;
        witch.rectTransform.localScale = Vector3.one;
        if (portrait) witch.rectTransform.anchoredPosition = witchRestPosition;
        if (stolenArm == null) return;
        stolenArm.color = Color.white;
        stolenArm.rectTransform.localScale = Vector3.one;
        stolenArm.rectTransform.position = witch.rectTransform.position;
    }

    private IEnumerator ShowHitBurst(RectTransform area)
    {
        const float duration = .30f;
        const float size = 110f;
        var burst = Rect(studyControls, "Cú đánh trúng", 0, 0, size, size);
        burst.anchorMin = burst.anchorMax = studyControls.pivot;
        burst.pivot = new Vector2(.5f, .5f);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(studyControls, Input.mousePosition, null, out var point)
            || !RectTransformUtility.RectangleContainsScreenPoint(area, Input.mousePosition))
            point = StudyPoint(studyControls, area, .5f, .6f);
        burst.anchoredPosition = point;
        burst.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
        var art = burst.gameObject.AddComponent<RawImage>();
        art.texture = Resources.Load<Texture2D>("Brand/WitchHitBurst");
        art.raycastTarget = false;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (burst == null) yield break;
            float progress = elapsed / duration;
            burst.localScale = Vector3.one * Mathf.Lerp(.45f, 1.1f, Mathf.Sqrt(progress));
            art.color = new Color(1f, 1f, 1f, Mathf.Clamp01(2f - 2f * progress));
            yield return null;
        }
        if (burst != null) Destroy(burst.gameObject);
    }

    private IEnumerator ReturnStolenLetter(RectTransform view)
    {
        studyBossBusy = true;
        RenderLetters();
        yield return new WaitForSecondsRealtime(.22f);
        if (view == null || !view.gameObject.activeInHierarchy) yield break;
        if (stolenTile < 0)
        {
            studyBossBusy = false;
            RenderLetters();
            yield break;
        }

        int tile = stolenTile;
        var home = tiles[tile].Rect;
        stolenBlock.gameObject.SetActive(true);
        stolenBlock.SetAsLastSibling();
        float palmScale = stolenBlock.localScale.x;
        if (stolenPipBar != null) stolenPipBar.gameObject.SetActive(false);
        Vector2 from = stolenBlock.anchoredPosition;
        const float duration = .42f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (view == null || !view.gameObject.activeInHierarchy) yield break;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            Vector2 to = StudyPoint(studyControls, home, .5f, .5f);
            stolenBlock.anchoredPosition = Vector2.Lerp(from, to, progress)
                + Vector2.up * (60f * Mathf.Sin(progress * Mathf.PI));
            stolenBlock.localRotation = Quaternion.Euler(0f, 0f, 360f * progress);
            stolenBlock.localScale = Vector3.one * Mathf.Lerp(palmScale, 1f, progress);
            // The empty hand slips back over the gate.
            SetWitchPose(challengeWitch, stolenArm,
                Mathf.RoundToInt(Mathf.Lerp(challengeReachFrames.Length - 1, 0f, elapsed / duration)));
            yield return null;
        }

        ClearStolenLetter();
        studyBossBusy = false;
        PutLetterBack(tile, home);
        RenderLetters();
        StartCoroutine(Pulse(home));
    }

    // Usually its old spot; if the player filled that shelf meanwhile, the first shelf with room.
    private void PutLetterBack(int tile, RectTransform home)
    {
        var shelf = (RectTransform)home.parent;
        float x = shelf.InverseTransformPoint(home.TransformPoint(home.rect.center)).x;
        if (PlaceStudyLetterOnShelf(tile, null, shelf, x)) return;
        foreach (var other in studyShelves)
        {
            if (other == shelf || other == studyMonkeyShelf) continue;
            if (PlaceStudyLetterOnShelf(tile, null, other, other.rect.center.x)) return;
        }
        ChangeBoard("place");
    }

    private void ClearStolenLetter()
    {
        stolenTile = -1;
        witchHits = 0;
        if (witchFlinch != null)
        {
            StopCoroutine(witchFlinch);
            RestWitch(flinchingWitch);
        }
        if (stolenArm != null) Destroy(stolenArm.gameObject);
        stolenArm = null;
        if (challengeWitch != null && challengeReachFrames != null && challengeReachFrames.Length > 0)
            challengeWitch.texture = challengeReachFrames[0];
        if (stolenBlock != null) Destroy(stolenBlock.gameObject);
        if (stolenView != null) Destroy(stolenView.gameObject);
        if (stolenGap != null) Destroy(stolenGap.gameObject);
        stolenBlock = stolenView = stolenGap = witchGuide = null;
        witchGuideText = null;
        stolenPipBar = null;
        if (challengeTitle != null) challengeTitle.SetActive(true);
    }
}
