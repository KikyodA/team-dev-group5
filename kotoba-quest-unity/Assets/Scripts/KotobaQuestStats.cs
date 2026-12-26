using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The screen listing the words the player often gets wrong.</summary>
public sealed partial class KotobaQuest
{
    // Keeps the number of pictures loaded at once small.
    private const int MaximumReviewRows = 50;

    private void ShowStats()
    {
        float width = portrait ? 508 : 1040;
        float height = portrait ? 1000 : 558;
        float listTop = portrait ? 180 : 188;
        var layout = Centered(page, "Word statistics", width, height);
        AddMenuHeader(layout, T("stats"), T("back"), GoToMenu);

        int correct = KotobaStats.TotalCorrect, wrong = KotobaStats.TotalWrong;
        var summary = Filled(layout, "Summary", Paper, 0, listTop - 92, width, 80, true).rectTransform;
        int accuracy = correct + wrong == 0 ? 0 : Mathf.RoundToInt(100f * correct / (correct + wrong));
        AddResultText(summary, F("stats_summary", correct, wrong, accuracy), 21, StudyWordInk, 16, 8, width - 32, 34, true);
        AddResultText(summary, T("stats_review_hint"), 15, StudySoftInk, 16, 44, width - 32, 26);

        var words = vocabulary.Words().ToList();
        var rows = KotobaStats.ReviewList()
            .Select(entry => (entry, word: KotobaRound.FindWord(entry.kana, words)))
            .Where(row => row.word != null)
            .Take(MaximumReviewRows)
            .ToList();

        var panel = Filled(layout, "Review list", Paper, 0, listTop, width, height - listTop, true).rectTransform;
        if (rows.Count == 0)
        {
            AddResultText(panel, T(correct + wrong == 0 ? "stats_empty" : "stats_all_good"), 20, StudySoftInk,
                20, 20, width - 40, height - listTop - 40);
        }
        else
        {
            AddReviewList(panel, rows.Select(row => (row.word, row.entry.wrong, row.entry.correct)).ToList(),
                width, height - listTop - 76, portrait ? 1 : 2);
            var play = Action(panel, F("play_review", Mathf.Min(rows.Count, KotobaRound.StudyWordsPerLevel)), true,
                (width - 360) / 2f, height - listTop - 68, 360, 56, PlayReview);
            play.image.color = Clay;
        }
        StartCoroutine(Enter(layout.GetComponent<CanvasGroup>()));
    }

    private List<KotobaRound.Word> ReviewWords()
    {
        var added = vocabulary.Words().ToList();
        return KotobaStats.ReviewList().Select(entry => KotobaRound.FindWord(entry.kana, added))
            .Where(word => word != null).ToList();
    }

    private void PlayReview()
    {
        round.LoadLevels(vocabulary.Words());
        var words = ReviewWords();
        // Nothing to practise: the statistics screen says so.
        if (words.Count == 0) round.ShowStats();
        else round.ShowReview(words);
        Play("next");
        ShowScreen();
    }

    private void AddReviewList(RectTransform panel, List<(KotobaRound.Word word, int wrong, int correct)> rows,
        float width, float height, int columns)
    {
        float rowWidth = (width - 16 - 8 * (columns + 1)) / columns;
        const float rowStep = 72;
        float contentHeight = 8 + rowStep * ((rows.Count + columns - 1) / columns);

        var viewport = Rect(panel, "Viewport", 8, 8, width - 16, height - 16);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", 0, 0, width - 16, contentHeight);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;

        for (int i = 0; i < rows.Count; i++)
            AddReviewRow(content, rows[i].word, rows[i].wrong, rows[i].correct,
                8 + i % columns * (rowWidth + 8), 8 + i / columns * rowStep, rowWidth);
    }

    private void AddMissedButton(RectTransform card, float y)
    {
        AddQuietButton(card, F("level_missed_button", round.MissedWords.Count),
            (card.sizeDelta.x - 400) / 2f, y, 400, ShowMissedWords);
    }

    /// <summary>The words missed in the level just finished, over the result screen.</summary>
    private void ShowMissedWords()
    {
        var overlay = FillParent(page, "Missed words overlay");
        overlay.gameObject.AddComponent<Image>().color = new Color32(27, 17, 45, 170);
        float width = portrait ? 500 : 620;
        const float height = 560;
        var dialog = Centered(overlay, "Missed words", width, height);
        Filled(dialog, "Surface", Paper, 0, 0, width, height, true);
        AddResultText(dialog, F("level_mistakes", round.LevelMistakes, round.MissedWords.Count), 21, StudyWordInk,
            20, 14, width - 40, 34, true);
        var list = Rect(dialog, "List", 0, 58, width, 420);
        AddReviewList(list, round.MissedWords.Select(word =>
                (word, round.WrongInLevel(word.Kana), round.SolvedInLevel(word.Kana) ? 1 : 0)).ToList(),
            width, 420, 1);
        Action(dialog, T("close"), false, (width - 210) / 2f, 496, 210, 46, () => Destroy(overlay.gameObject));
    }

    private void AddReviewRow(RectTransform parent, KotobaRound.Word word, int wrong, int correct,
        float x, float y, float width)
    {
        var row = Filled(parent, "Từ " + word.Kana, ResultTile, x, y, width, 64, true).rectTransform;
        AddResultPicture(row, word, 11, 8, 48);
        string title = string.IsNullOrEmpty(word.Kanji) ? word.Kana : word.Kanji + "  " + word.Kana;
        if (word.Jlpt.Length > 0) title += "  · " + word.Jlpt;
        var main = AddResultText(row, title, 20, StudyWordInk, 72, 4, width - 72 - 126, 32, true);
        main.alignment = TextAnchor.MiddleLeft;
        var meaning = AddResultText(row, word.Meaning, 14, StudySoftInk, 72, 36, width - 72 - 126, 24);
        meaning.alignment = TextAnchor.MiddleLeft;
        AddResultText(row, F("stats_wrong_count", wrong), 18, Coral, width - 118, 7, 108, 28, true);
        AddResultText(row, F("stats_correct_count", correct), 14, ResultGreen, width - 118, 36, 108, 22);
    }
}
