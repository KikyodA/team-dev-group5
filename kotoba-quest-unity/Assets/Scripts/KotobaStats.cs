using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>How often the player spelled each word right or wrong, saved on this device.</summary>
internal static class KotobaStats
{
    private const string StoreKey = "Kotoba.WordStats";
    /// <summary>A word leaves the review list after this many first-try answers in a row.</summary>
    private const int MasteredStreak = 2;

    [Serializable]
    internal sealed class Entry
    {
        public string kana;
        public int correct, wrong, streak;

        public int Attempts => correct + wrong;
        public float WrongRate => Attempts == 0 ? 0f : (float)wrong / Attempts;
        public bool NeedsReview => wrong > 0 && streak < MasteredStreak;
    }

    [Serializable]
    private sealed class Store
    {
        public List<Entry> entries = new List<Entry>();
        // Words missed since the last welcome notice, with how often.
        public List<Entry> recent = new List<Entry>();
    }

    private static Store store;

    private static Store Data
    {
        get
        {
            if (store != null) return store;
            try { store = JsonUtility.FromJson<Store>(PlayerPrefs.GetString(StoreKey, "{}")); }
            catch (ArgumentException) { }
            store ??= new Store();
            store.entries ??= new List<Entry>();
            store.recent ??= new List<Entry>();
            return store;
        }
    }

    public static int TotalCorrect => Data.entries.Sum(entry => entry.correct);
    public static int TotalWrong => Data.entries.Sum(entry => entry.wrong);

    public static Entry Find(string kana) => Data.entries.FirstOrDefault(entry => entry.kana == kana);

    /// <summary>Words still worth practising, the most often missed first.</summary>
    public static List<Entry> ReviewList() => Data.entries.Where(entry => entry.NeedsReview)
        .OrderByDescending(entry => entry.WrongRate).ThenByDescending(entry => entry.wrong).ToList();

    public static void Remove(string kana)
    {
        Data.recent.RemoveAll(entry => entry.kana == kana);
        Data.entries.RemoveAll(entry => entry.kana == kana);
        Save();
    }

    /// <summary>Hands over the words missed last time and starts a new list.</summary>
    public static List<Entry> TakeRecentMisses()
    {
        var missed = Data.recent.OrderByDescending(entry => entry.wrong).ToList();
        Data.recent.Clear();
        Save();
        return missed;
    }

    private static void Save()
    {
        PlayerPrefs.SetString(StoreKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    /// <summary>Records one checked answer. firstTry: no wrong answer came before it for this question.</summary>
    public static void Record(string kana, bool correct, bool firstTry)
    {
        var entry = Find(kana);
        if (entry == null) Data.entries.Add(entry = new Entry { kana = kana });
        if (!correct)
        {
            entry.wrong++;
            entry.streak = 0;
            var last = Data.recent.FirstOrDefault(item => item.kana == kana);
            if (last == null) Data.recent.Add(last = new Entry { kana = kana });
            last.wrong++;
        }
        else
        {
            entry.correct++;
            if (firstTry) entry.streak++;
        }
        Save();
    }
}
