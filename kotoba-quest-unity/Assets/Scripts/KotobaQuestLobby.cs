using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The lobby shown when the game opens: continue playing, or pick any feature.</summary>
public sealed partial class KotobaQuest
{
    // The welcome notice appears once each time the game is opened.
    private bool welcomeClosed;
    private System.Collections.Generic.List<KotobaStats.Entry> lastMisses;

    private void ShowLobby()
    {
        var controls = FillParent(page, "Lobby controls");
        AddCornerAudioSettings(controls);
        var layout = Centered(controls, "Lobby", portrait ? 508 : 1060, portrait ? 960 : 610);

        // The level to continue: the first one not yet completed.
        round.LoadLevels(vocabulary.Words());
        int levels = round.LevelCount;
        round.ShowHome();
        int completed = Enumerable.Range(0, levels).Count(IsLevelComplete);
        int current = Enumerable.Range(0, levels).Where(index => !IsLevelComplete(index))
            .DefaultIfEmpty(levels - 1).First();

        int correct = KotobaStats.TotalCorrect, wrong = KotobaStats.TotalWrong;
        int accuracy = correct + wrong == 0 ? 0 : Mathf.RoundToInt(100f * correct / (correct + wrong));
        var profile = Filled(layout, "Player progress", Paper, 0, portrait ? 66 : 0, portrait ? 508 : 330, 84, true)
            .rectTransform;
        float inner = profile.sizeDelta.x - 32;
        AddResultText(profile, F("progress", completed, levels), 21, StudyWordInk, 16, 8, inner, 32, true);
        AddBar(profile, 16, 44, inner, (float)completed / Mathf.Max(1, levels), ResultTrack, ResultGold);
        AddResultText(profile, F("stats_summary", correct, wrong, accuracy), 13, StudySoftInk, 16, 60, inner, 20);

        var logoTexture = Resources.Load<Texture2D>("Brand/KotobaQuestLogo");
        if (logoTexture != null)
        {
            var logo = Rect(layout, "Kotoba Quest logo", portrait ? 14 : 290, portrait ? 180 : 100,
                480, 160).gameObject.AddComponent<RawImage>();
            logo.texture = logoTexture;
            logo.raycastTarget = false;
        }

        string levelName = KotobaRound.IsChallengeLevel(current)
            ? F("map_challenge_caps", current + 1) : F("map_level_caps", current + 1);
        OrangeAction(layout, T("play_caps") + "  ·  " + levelName, portrait ? 34 : 670, portrait ? 380 : 390, () =>
        {
            round.LoadLevels(vocabulary.Words());
            PlayLevel(current);
        }, portrait ? 440 : 380);

        int review = KotobaStats.ReviewList().Count;
        int mine = vocabulary.Words().Count();
        var tiles = new (string title, string note, Color color, UnityEngine.Events.UnityAction open)[]
        {
            (T("adventure"), "JLPT N5 – N1", Clay, () => OpenFromLobby(round.ShowJlpt)),
            (T("review_level"), review.ToString(), Coral, PlayReview),
            (T("stats"), accuracy + "%", Purple, () => OpenFromLobby(round.ShowStats)),
            (T("my_level"), LoadMyLevel().kana.Count + "/" + MaximumMyLevelWords, Green,
                () => OpenFromLobby(round.ShowMyLevel)),
            (T("add_words"), F("my_words", mine), ResultWitch, () => OpenFromLobby(round.ShowVocabulary))
        };
        for (int i = 0; i < tiles.Length; i++)
        {
            // Upright: two columns with the last tile across. Wide: one row along the bottom.
            bool lastAcross = portrait && i == tiles.Length - 1;
            float width = portrait ? (lastAcross ? 508 : 248) : 204;
            float x = portrait ? i % 2 * 260 : i * 214;
            float y = portrait ? 500 + i / 2 * 126 : 494;
            AddLobbyTile(layout, tiles[i].title, tiles[i].note, tiles[i].color, x, y, width, tiles[i].open);
        }
        StartCoroutine(Enter(layout.gameObject.AddComponent<CanvasGroup>()));
        if (!welcomeClosed) ShowWelcome(current, levelName, completed, levels);
    }

    /// <summary>Where the player is up to, and the words they missed last time.</summary>
    private void ShowWelcome(int current, string levelName, int completed, int levels)
    {
        lastMisses ??= KotobaStats.TakeRecentMisses();
        var added = vocabulary.Words().ToList();
        var rows = lastMisses
            .Select(entry => (word: KotobaRound.FindWord(entry.kana, added), entry.wrong))
            .Where(row => row.word != null)
            .Select(row => (row.word, row.wrong, KotobaStats.Find(row.word.Kana)?.correct ?? 0))
            .ToList();

        float width = portrait ? 500 : 620;
        float listHeight = rows.Count == 0 ? 60 : Mathf.Min(rows.Count, 4) * 72 + 24;
        float height = 222 + listHeight;
        var overlay = AddOverlay("Welcome", width, height, out var dialog);
        AddResultText(dialog, T("welcome_back"), 26, StudyWordInk, 20, 14, width - 40, 38, true);
        AddResultText(dialog, F("current_level", levelName), 20, Clay, 20, 58, width - 40, 30, true);
        AddBar(dialog, 40, 96, width - 80, (float)completed / Mathf.Max(1, levels), ResultTrack, ResultGold);
        AddResultText(dialog, F("progress", completed, levels), 15, StudySoftInk, 20, 112, width - 40, 24);

        if (rows.Count == 0)
            AddResultText(dialog, T("no_recent_misses"), 17, StudySoftInk, 20, 146, width - 40, listHeight);
        else
        {
            AddResultText(dialog, F("recent_misses", rows.Count), 17, Coral, 20, 140, width - 40, 26, true);
            var list = Rect(dialog, "List", 0, 164, width, listHeight - 18);
            AddReviewList(list, rows, width, listHeight - 18, 1);
        }

        void Close()
        {
            welcomeClosed = true;
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            ClearResultPictures();
        }

        float buttonWidth = (width - 60) / 2f;
        Action(dialog, T("close"), false, 20, height - 66, buttonWidth, 50, Close);
        var resume = Action(dialog, T("continue_learning"), true, 40 + buttonWidth, height - 66, buttonWidth, 50, () =>
        {
            Close();
            round.LoadLevels(vocabulary.Words());
            PlayLevel(current);
        });
        resume.image.color = Clay;
    }

    private void OpenFromLobby(System.Action show)
    {
        show();
        Play("next");
        ShowScreen();
    }

    private void AddLobbyTile(RectTransform parent, string title, string note, Color color,
        float x, float y, float width, UnityEngine.Events.UnityAction open)
    {
        Filled(parent, title + " rim", ResultGold, x - 3, y - 3, width + 6, 116, true);
        var tile = Action(parent, title, true, x, y, width, 110, open);
        tile.image.color = color;
        var label = tile.GetComponentInChildren<Text>();
        label.fontSize = 22;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 12;
        label.resizeTextMaxSize = 22;
        label.rectTransform.sizeDelta = new Vector2(width - 8, 70);
        AddResultText((RectTransform)tile.transform, note, 16, new Color32(255, 237, 190, 255),
            8, 70, width - 16, 30, true);
    }
}
