using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The level the player builds from the words they added themselves.</summary>
public sealed partial class KotobaQuest
{
    private const string MyLevelKey = "Kotoba.MyLevel";
    // Two groups of five, played like the other levels.
    private const int MaximumMyLevelWords = 2 * KotobaRound.StudyWordsPerLevel;

    private string myLevelSearch = "";
    private int myLevelPage;

    [Serializable]
    private sealed class MyLevelWords
    {
        public List<string> kana = new List<string>();
    }

    private static MyLevelWords LoadMyLevel()
    {
        MyLevelWords saved = null;
        try { saved = JsonUtility.FromJson<MyLevelWords>(PlayerPrefs.GetString(MyLevelKey, "{}")); }
        catch (ArgumentException) { }
        saved ??= new MyLevelWords();
        saved.kana ??= new List<string>();
        return saved;
    }

    private static void SaveMyLevel(MyLevelWords level)
    {
        PlayerPrefs.SetString(MyLevelKey, JsonUtility.ToJson(level));
        PlayerPrefs.Save();
    }

    private void PlayMyLevel()
    {
        var added = vocabulary.Words().ToList();
        var words = LoadMyLevel().kana.Select(kana => added.FirstOrDefault(word => word.Kana == kana))
            .Where(word => word != null).Take(MaximumMyLevelWords).ToList();
        if (words.Count == 0) round.ShowMyLevel();
        else
        {
            round.LoadLevels(added);
            round.ShowReview(words, "my_level", MaximumMyLevelWords);
        }
        Play("next");
        ShowScreen();
    }

    private void ShowMyLevelBuilder()
    {
        float width = portrait ? 508 : 1040;
        float height = portrait ? 1000 : 558;
        var layout = Centered(page, "My level", width, height);
        AddMenuHeader(layout, T("my_level"), T("back"), GoToMenu);

        var all = vocabulary.Words().ToList();
        var level = LoadMyLevel();
        // Words deleted since they were picked drop out.
        level.kana.RemoveAll(kana => all.All(word => word.Kana != kana));

        var panel = Filled(layout, "Word picker", Paper, 0, 86, width, height - 86, true).rectTransform;
        float panelHeight = height - 86;
        if (all.Count == 0)
        {
            AddResultText(panel, T("my_words_empty"), 20, StudySoftInk, 20, 40, width - 40, 60);
            var add = Action(panel, T("add_words"), true, (width - 320) / 2f, 130, 320, 56, () =>
            {
                round.ShowVocabulary();
                Play("next");
                ShowScreen();
            });
            add.image.color = Clay;
            StartCoroutine(Enter(layout.GetComponent<CanvasGroup>()));
            return;
        }
        var search = MakeTextField(panel, T("search_word"), 16, 12, width - 32, 46, 30);
        search.text = myLevelSearch;

        int columns = portrait ? 1 : 2;
        int rowsPerPage = portrait ? 9 : 4;
        int pageSize = columns * rowsPerPage;
        var list = Rect(panel, "Words", 0, 68, width, rowsPerPage * 72);
        float bottom = panelHeight - (portrait ? 138 : 66);

        var previous = Action(panel, "←", false, 16, bottom, 64, 52, null);
        var pageLabel = Label(panel, "", StudyWordInk, 17, 84, bottom, 80, 52);
        var next = Action(panel, "→", false, 168, bottom, 64, 52, null);
        float playY = portrait ? bottom + 66 : bottom;
        var clearAll = Action(panel, T("clear_selection"), false, portrait ? width - 196 : 248, bottom, 180, 52, null);
        var play = Action(panel, "", true, portrait ? 16 : width - 376, playY, portrait ? width - 32 : 360, 52,
            PlayMyLevel);
        play.image.color = Clay;

        void Refresh()
        {
            // The only pictures on this screen are the rows about to be rebuilt.
            foreach (Transform child in list)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            ClearResultPictures();

            string query = myLevelSearch.Trim();
            var found = all.Where(word => query.Length == 0 || Matches(word, query)).ToList();
            int pages = Mathf.Max(1, (found.Count + pageSize - 1) / pageSize);
            myLevelPage = Mathf.Clamp(myLevelPage, 0, pages - 1);
            var shown = found.Skip(myLevelPage * pageSize).Take(pageSize).ToList();
            float rowWidth = (width - 16 * (columns + 1)) / columns;

            for (int i = 0; i < shown.Count; i++)
            {
                var word = shown[i];
                bool picked = level.kana.Contains(word.Kana);
                var row = Filled(list, "Word " + word.Kana, ResultTile, 16 + i % columns * (rowWidth + 16),
                    i / columns * 72, rowWidth, 64, true).rectTransform;
                AddResultPicture(row, word, 10, 8, 48);
                var title = AddResultText(row, WordTitle(word), 20, StudyWordInk, 72, 4, rowWidth - 154, 32, true);
                title.alignment = TextAnchor.MiddleLeft;
                var meaning = AddResultText(row, word.Meaning, 14, StudySoftInk, 72, 36, rowWidth - 154, 24);
                meaning.alignment = TextAnchor.MiddleLeft;
                var toggle = Action(row, picked ? "✓" : "+", picked, rowWidth - 72, 8, 62, 48, () =>
                {
                    if (!level.kana.Remove(word.Kana) && level.kana.Count < MaximumMyLevelWords)
                        level.kana.Add(word.Kana);
                    SaveMyLevel(level);
                    Refresh();
                });
                toggle.interactable = picked || level.kana.Count < MaximumMyLevelWords;
            }

            pageLabel.text = $"{myLevelPage + 1}/{pages}";
            previous.interactable = myLevelPage > 0;
            next.interactable = myLevelPage < pages - 1;
            clearAll.interactable = level.kana.Count > 0;
            play.interactable = level.kana.Count > 0;
            play.GetComponentInChildren<Text>().text = F("play_my_level", level.kana.Count, MaximumMyLevelWords);
        }

        previous.onClick.AddListener(() => { myLevelPage--; Refresh(); });
        next.onClick.AddListener(() => { myLevelPage++; Refresh(); });
        clearAll.onClick.AddListener(() =>
        {
            level.kana.Clear();
            SaveMyLevel(level);
            Refresh();
        });
        search.onValueChanged.AddListener(value =>
        {
            myLevelSearch = value;
            myLevelPage = 0;
            Refresh();
        });
        Refresh();
        StartCoroutine(Enter(layout.GetComponent<CanvasGroup>()));
    }

    private static bool Matches(KotobaRound.Word word, string query)
        => new[] { word.Kana, word.Kanji, word.Reading, word.Meaning }
            .Any(value => value != null && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

    private static string WordTitle(KotobaRound.Word word)
        => string.IsNullOrEmpty(word.Kanji) ? word.Kana : word.Kanji + "  " + word.Kana;
}
