using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal sealed class KotobaRound
{
    internal sealed class Word
    {
        public readonly string Image, Kana, Reading, Distractors, Kanji;
        public readonly bool IsCustom;
        /// <summary>JLPT level shown with the word; empty for words the player added.</summary>
        public string Jlpt => IsCustom ? "" : "N5";
        /// <summary>Localization key of the word's topic, shown in the level header.</summary>
        public readonly string CategoryKey;
        private readonly string meaning;
        private readonly string[] meanings;

        /// <summary>Meaning in the current UI language. Words the player added keep the meaning they typed.</summary>
        public string Meaning => meanings != null ? KotobaLocalization.Pick(meanings) : meaning;

        public Word(string image, string kana, string reading, string meaning, string distractors,
            bool isCustom = false, string kanji = "", string[] meanings = null, string categoryKey = null)
        {
            CategoryKey = categoryKey ?? (isCustom ? "custom_word" : "category_fruit");
            Image = image;
            Kana = kana;
            Reading = reading;
            this.meaning = meaning;
            this.meanings = meanings;
            Distractors = distractors;
            IsCustom = isCustom;
            Kanji = kanji;
        }
    }

    public enum Stage { Home, Menu, Vocabulary, Levels, Study, Adventure, Challenge, Results, Jlpt, Stats, MyLevel }
    public enum Answer { Incomplete, Retry, Correct }

    private static readonly Word[] FruitWords =
    {
        new Word("apple", "リンゴ", "ringo", "quả táo", "ラマクセ", kanji: "林檎",
            meanings: new[] { "quả táo", "apple", "apple", "사과", "苹果" }),
        new Word("banana", "バナナ", "banana", "quả chuối", "ゴイマセ",
            meanings: new[] { "quả chuối", "banana", "banana", "바나나", "香蕉" }),
        new Word("grapes", "ぶどう", "budō", "quả nho", "みなすき", kanji: "葡萄",
            meanings: new[] { "quả nho", "grapes", "grapes", "포도", "葡萄" }),
        new Word("watermelon", "すいか", "suika", "quả dưa hấu", "うこもき", kanji: "西瓜",
            meanings: new[] { "quả dưa hấu", "watermelon", "watermelon", "수박", "西瓜" }),
        new Word("strawberry", "いちご", "ichigo", "quả dâu tây", "ぶかしき", kanji: "苺",
            meanings: new[] { "quả dâu tây", "strawberry", "strawberry", "딸기", "草莓" }),
        new Word("peach", "もも", "momo", "quả đào", "みこかき", kanji: "桃",
            meanings: new[] { "quả đào", "peach", "peach", "복숭아", "桃子" })
    };

    [Serializable]
    private sealed class VocabularyFile
    {
        public VocabularyEntry[] words;
    }

    [Serializable]
    private sealed class VocabularyEntry
    {
        public string id, kana, kanji, reading, distractors;
        public string[] meanings;
    }

    private static Word[] builtInWords;

    /// <summary>
    /// The six picture words, then every JLPT N5 word in Resources/Vocabulary/N5.json
    /// (Vietnamese, English, Japanese UI, Korean, Chinese meanings; empty ones fall back to English).
    /// </summary>
    private static Word[] Words
    {
        get
        {
            if (builtInWords != null) return builtInWords;
            var words = new List<Word>(FruitWords);
            var asset = Resources.Load<TextAsset>("Vocabulary/N5");
            if (asset != null)
            {
                var file = JsonUtility.FromJson<VocabularyFile>(asset.text);
                foreach (var entry in file?.words ?? Array.Empty<VocabularyEntry>())
                {
                    if (string.IsNullOrEmpty(entry.kana) || words.Any(word => word.Kana == entry.kana)) continue;
                    words.Add(new Word(entry.id, entry.kana, entry.reading, entry.meanings?.FirstOrDefault() ?? "",
                        entry.distractors ?? "", kanji: entry.kanji ?? "", meanings: entry.meanings,
                        categoryKey: "category_n5"));
                }
            }
            else
            {
                Debug.LogWarning("Missing vocabulary file: Resources/Vocabulary/N5.json");
            }
            builtInWords = words.ToArray();
            return builtInWords;
        }
    }

    public const int AdventureLevelsPerGroup = 4;
    public const int LevelsPerGroup = AdventureLevelsPerGroup + 1;
    public const int StudyWordsPerLevel = 5;
    public const int StudyShelfCount = 7;
    public const int StudyShelfCapacity = 6;

    private readonly System.Random random = new System.Random();
    private Word[] levelWords = Array.Empty<Word>();
    private Word[] order = Array.Empty<Word>();
    private char[] letters;
    private int[] slots;
    private bool[] studySpent;
    private bool attempted;
    // Wrong answers and solved words of the level being played or just finished, by kana.
    private readonly Dictionary<string, int> levelWrong = new Dictionary<string, int>();
    private readonly HashSet<string> levelSolved = new HashSet<string>();
    public int WrongInLevel(string kana) => levelWrong.TryGetValue(kana, out int count) ? count : 0;
    public bool SolvedInLevel(string kana) => levelSolved.Contains(kana);
    public int LevelMistakes => levelWrong.Values.Sum();
    public IReadOnlyList<Word> MissedWords => order.Where(word => WrongInLevel(word.Kana) > 0)
        .GroupBy(word => word.Kana).Select(group => group.First())
        .OrderByDescending(word => WrongInLevel(word.Kana)).ToList();

    private void ResetLevelStats()
    {
        levelWrong.Clear();
        levelSolved.Clear();
    }
    public Stage CurrentStage { get; private set; }
    public int Question { get; private set; }
    public int Score { get; private set; }
    public bool ChallengeFailed { get; private set; }
    public int LevelIndex { get; private set; }
    // Rounded up so every word (including ones the player added) appears in some level;
    // the last level borrows words from the start of the list to fill its 5 slots.
    private int AdventureLevelCount =>
        Math.Max(1, (levelWords.Length + StudyWordsPerLevel - 1) / StudyWordsPerLevel);
    public int LevelCount => AdventureLevelCount + AdventureLevelCount / AdventureLevelsPerGroup;
    public int Total => order.Length;
    public int ChallengeGroupsCompleted => (Question + (Solved ? 1 : 0)) / StudyWordsPerLevel;
    public int ChallengeSourceLevel => LevelIndex - AdventureLevelsPerGroup + ChallengeGroupsCompleted;
    public Word CurrentWord => order[Question];
    /// <summary>The words of the level being played or just finished, in question order.</summary>
    public IReadOnlyList<Word> PlayedWords => order;
    public bool Solved { get; private set; }
    /// <summary>True while playing the extra level made of often-missed words.</summary>
    public bool IsReview { get; private set; }
    /// <summary>Localization key naming the extra level being played.</summary>
    public string ReviewKey { get; private set; }
    public bool IsMyLevel => IsReview && ReviewKey == "my_level";
    public IReadOnlyList<char> Letters => letters;
    public IReadOnlyList<int> Slots => slots;
    public bool Complete => slots.All(index => index >= 0);
    public bool HasLetters => slots.Any(index => index >= 0);
    public int FirstEmpty => Array.IndexOf(slots, -1);

    public void ShowHome() => CurrentStage = Stage.Home;
    public void ShowMenu() => CurrentStage = Stage.Menu;
    public void ShowVocabulary() => CurrentStage = Stage.Vocabulary;
    public void ShowLevels() => CurrentStage = Stage.Levels;
    public void ShowJlpt() => CurrentStage = Stage.Jlpt;
    public void ShowStats() => CurrentStage = Stage.Stats;
    public void ShowMyLevel() => CurrentStage = Stage.MyLevel;

    public static IEnumerable<Word> AllWords(IEnumerable<Word> addedWords) => Words.Concat(addedWords);

    public static Word FindWord(string kana, IEnumerable<Word> addedWords)
        => Words.Concat(addedWords).FirstOrDefault(word => word.Kana == kana);

    public void ShowStudy(int index)
    {
        ChallengeFailed = false;
        IsReview = false;
        ResetLevelStats();
        LevelIndex = index;
        bool challenge = IsChallengeLevel(index);
        // Each adventure level has its own 5 words (no overlap with the next level);
        // the challenge reviews the 20 words of the 4 levels before it.
        int first = StudyWordIndex(index);
        int count = (challenge ? AdventureLevelsPerGroup : 1) * StudyWordsPerLevel;
        order = Enumerable.Range(first, count).Select(position => levelWords[position % levelWords.Length]).ToArray();
        Question = 0;
        Score = 0;
        CurrentStage = Stage.Study;
        SetupStudyLetters();
    }

    /// <summary>Plays the given words in the study room, outside the level map.</summary>
    public void ShowReview(IEnumerable<Word> words, string titleKey = "review_level",
        int maximum = StudyWordsPerLevel)
    {
        ChallengeFailed = false;
        IsReview = true;
        ReviewKey = titleKey;
        ResetLevelStats();
        LevelIndex = 0;
        order = words.Take(maximum).ToArray();
        Question = 0;
        Score = 0;
        CurrentStage = Stage.Study;
        SetupStudyLetters();
    }

    private void SetupStudyLetters()
    {
        string required = string.Concat(order.Skip(Question / StudyWordsPerLevel * StudyWordsPerLevel)
            .Take(StudyWordsPerLevel).Select(word => word.Kana));
        const string kana = "あいうえおかきくけこさしすせそたちつてとなにぬねのまみむめもらりるれろアイウエオカキクケコサシスセソタチツテトナニヌネノマミムメモラリルレロ";
        var noise = kana.Where(letter => !required.Contains(letter)).ToArray();
        Shuffle(noise);
        int maxNoise = IsChallengeLevel(LevelIndex) ? 12 : 9;
        int noiseCount = Math.Min(maxNoise, (StudyShelfCount - 1) * StudyShelfCapacity - required.Length);
        letters = required.Concat(noise.Take(noiseCount)).ToArray();
        Shuffle(letters);
        studySpent = new bool[letters.Length];
        ResetAnswer();
    }

    public bool IsStudyTileSpent(int tile) => studySpent[tile];

    public List<int>[] ArrangeStudyShelves()
    {
        const int activeShelves = StudyShelfCount - 1;
        var shelves = Enumerable.Range(0, StudyShelfCount).Select(_ => new List<int>(StudyShelfCapacity)).ToArray();
        var shelfOrder = Enumerable.Range(0, StudyShelfCount).ToArray();
        Shuffle(shelfOrder);
        var available = Enumerable.Range(0, letters.Length).Where(tile => !studySpent[tile]).ToArray();
        Shuffle(available);

        string allAnswers = string.Concat(order.Skip(Question / StudyWordsPerLevel * StudyWordsPerLevel)
            .Take(StudyWordsPerLevel).Select(word => word.Kana));
        int blocker = available.First(tile => !allAnswers.Contains(letters[tile]));
        int blocked = available.First(tile => CurrentWord.Kana.Contains(letters[tile]));
        // The first item is closest to the open end. Leave one entire shelf out of the deal
        // so there is always room on other shelves to move anything blocking a needed tile.
        shelves[shelfOrder[0]].Add(blocker);
        shelves[shelfOrder[0]].Add(blocked);
        int nextShelf = 1;
        foreach (int tile in available)
        {
            if (tile == blocker || tile == blocked) continue;
            while (shelves[shelfOrder[nextShelf]].Count == StudyShelfCapacity)
                nextShelf = (nextShelf + 1) % activeShelves;
            shelves[shelfOrder[nextShelf]].Add(tile);
            nextShelf = (nextShelf + 1) % activeShelves;
        }
        return shelves;
    }

    public void LoadLevels(IEnumerable<Word> addedWords)
    {
        levelWords = Words.Concat(addedWords).ToArray();
        ShowLevels();
    }

    public static bool IsChallengeLevel(int index) => index % LevelsPerGroup == AdventureLevelsPerGroup;

    private static int StudyWordIndex(int index)
    {
        int group = index / LevelsPerGroup;
        int adventureLevel = group * AdventureLevelsPerGroup + (IsChallengeLevel(index) ? 0 : index % LevelsPerGroup);
        return adventureLevel * StudyWordsPerLevel;
    }

    private static int FirstWordIndex(int index)
    {
        int groupStart = index / LevelsPerGroup * AdventureLevelsPerGroup;
        return groupStart + (IsChallengeLevel(index) ? 0 : index % LevelsPerGroup);
    }

    public void StartLevel(int index)
    {
        studySpent = null;
        ResetLevelStats();
        LevelIndex = index;
        bool challenge = IsChallengeLevel(index);
        order = new Word[challenge ? AdventureLevelsPerGroup : 1];
        Array.Copy(levelWords, FirstWordIndex(index), order, 0, order.Length);
        if (challenge) Shuffle(order);
        CurrentStage = challenge ? Stage.Challenge : Stage.Adventure;
        Question = 0;
        Score = 0;
        Setup();
    }

    public static bool HasBuiltInWord(string kana)
        => Words.Any(word => KotobaVocabulary.SameKana(word.Kana, kana));

    public void Advance()
    {
        if (!Solved) return;
        bool study = CurrentStage == Stage.Study;
        if (study)
            foreach (int tile in slots) studySpent[tile] = true;
        if (Question + 1 < Total)
        {
            Question++;
            if (study && Question % StudyWordsPerLevel == 0) SetupStudyLetters();
            else if (study) ResetAnswer();
            else Setup();
        }
        else
        {
            CurrentStage = Stage.Results;
        }
    }

    public void FailChallenge()
    {
        if (CurrentStage != Stage.Study || !IsChallengeLevel(LevelIndex)) return;
        ChallengeFailed = true;
        CurrentStage = Stage.Results;
    }

#if UNITY_EDITOR
    /// <summary>Jumps to the end of a level so its result screen can be checked in the editor.</summary>
    internal void PreviewEnd(bool lost)
    {
        Question = lost ? 7 : Total - 1;
        Score = lost ? 5 : Math.Max(1, Total - 2);
        Solved = !lost;
        ChallengeFailed = lost;
        CurrentStage = Stage.Results;
    }
#endif

    public int Add(int tile)
    {
        int target = FirstEmpty;
        if (Solved || target < 0 || slots.Contains(tile) || (CurrentStage == Stage.Study && studySpent[tile])) return -1;
        slots[target] = tile;
        return target;
    }

    public bool Move(int from, int to)
    {
        if ((Solved && CurrentStage != Stage.Study) || from == to || slots[from] < 0) return false;
        if (CurrentStage == Stage.Study && slots[to] >= 0) return false;
        (slots[from], slots[to]) = (slots[to], slots[from]);
        Solved = false;
        return true;
    }

    public bool Remove(int position)
    {
        if ((Solved && CurrentStage != Stage.Study) || slots[position] < 0) return false;
        slots[position] = -1;
        Solved = false;
        return true;
    }

    public void Clear()
    {
        if (!Solved) Array.Fill(slots, -1);
    }

    public Answer Check()
    {
        if (Solved) return Answer.Correct;
        if (!Complete) return Answer.Incomplete;
        var guess = new string(slots.Select(index => letters[index]).ToArray());
        Solved = guess == CurrentWord.Kana;
        if (Solved && !attempted && (CurrentStage == Stage.Challenge
            || (CurrentStage == Stage.Study && IsChallengeLevel(LevelIndex)))) Score++;
        KotobaStats.Record(CurrentWord.Kana, Solved, !attempted);
        if (Solved) levelSolved.Add(CurrentWord.Kana);
        else levelWrong[CurrentWord.Kana] = WrongInLevel(CurrentWord.Kana) + 1;
        attempted = true;
        return Solved ? Answer.Correct : Answer.Retry;
    }

    private void Setup()
    {
        int distractorCount = Math.Min(LevelIndex % LevelsPerGroup + 1, AdventureLevelsPerGroup);
        letters = (CurrentWord.Kana + CurrentWord.Distractors.Substring(0, distractorCount)).ToCharArray();
        Shuffle(letters);
        ResetAnswer();
    }

    private void ResetAnswer()
    {
        slots = new int[CurrentWord.Kana.Length];
        Array.Fill(slots, -1);
        attempted = false;
        Solved = false;
    }

    private void Shuffle<T>(T[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
