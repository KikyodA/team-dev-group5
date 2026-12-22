using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

internal sealed class KotobaVocabulary
{
    private const string StoreKey = "Kotoba.CustomVocabulary";
    private const int MaximumImageBytes = 8 * 1024 * 1024;
    private static string Images => Path.Combine(Application.persistentDataPath, "VocabularyImages");

    [Serializable]
    private sealed class Entry
    {
        public string id;
        public string kana;
        public string reading;
        public string meaning;
    }

    [Serializable]
    private sealed class Library
    {
        public List<Entry> entries = new List<Entry>();
    }

    private readonly Library library;

    public KotobaVocabulary()
    {
        try
        {
            library = JsonUtility.FromJson<Library>(PlayerPrefs.GetString(StoreKey, "{}")) ?? new Library();
            library.entries ??= new List<Entry>();
            library.entries.RemoveAll(entry => entry == null || !Guid.TryParseExact(entry.id, "N", out _)
                || string.IsNullOrWhiteSpace(entry.kana) || !File.Exists(ImagePath(entry.id)));
        }
        catch (ArgumentException)
        {
            library = new Library();
        }
    }

    public IEnumerable<KotobaRound.Word> Words()
    {
        const string hiragana = "あいうえおかきくけこさしすせそたちつてとなにぬねのまみむめもらりるれろ";
        const string katakana = "アイウエオカキクケコサシスセソタチツテトナニヌネノマミムメモラリルレロ";
        foreach (var entry in library.entries)
        {
            string palette = entry.kana.Any(letter => letter >= 'ァ' && letter <= 'ヺ') ? katakana : hiragana;
            string candidates = new string(palette.Where(letter => !entry.kana.Contains(letter)).ToArray());
            string distractions = new string(candidates.Take(KotobaRound.AdventureLevelsPerGroup).ToArray());
            yield return new KotobaRound.Word(entry.id, entry.kana, entry.reading, entry.meaning, distractions, true);
        }
    }

    public bool TrySave(string kana, string reading, string meaning, byte[] image, out string message)
    {
        try
        {
            kana = kana.Trim().Normalize(NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            message = KotobaLocalization.Get("err_invalid_chars");
            return false;
        }
        reading = reading.Trim();
        meaning = meaning.Trim();

        if (kana.Length < 1 || kana.Length > 6 || !kana.All(IsKana) || kana.All(letter => letter == 'ー'))
        {
            message = KotobaLocalization.Get("err_kana_length");
            return false;
        }
        if (reading.Length == 0 || meaning.Length == 0)
        {
            message = KotobaLocalization.Get("err_need_reading");
            return false;
        }
        if (KotobaRound.HasBuiltInWord(kana) || library.entries.Any(entry => SameKana(entry.kana, kana)))
        {
            message = KotobaLocalization.Get("err_duplicate");
            return false;
        }
        if (image == null)
        {
            message = KotobaLocalization.Get("err_need_image");
            return false;
        }

        var entryToAdd = new Entry { id = Guid.NewGuid().ToString("N"), kana = kana, reading = reading, meaning = meaning };
        try
        {
            Directory.CreateDirectory(Images);
            File.WriteAllBytes(ImagePath(entryToAdd.id), image);
            library.entries.Add(entryToAdd);
            PlayerPrefs.SetString(StoreKey, JsonUtility.ToJson(library));
            PlayerPrefs.Save();
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is PlayerPrefsException)
        {
            library.entries.Remove(entryToAdd);
            message = KotobaLocalization.Get("err_save_failed");
            return false;
        }

        message = KotobaLocalization.Format("saved_word", kana);
        return true;
    }

    public static bool TryReadImage(string path, out byte[] bytes, out Texture2D texture, out string message)
    {
        bytes = null;
        texture = null;
        var file = path.Trim().Trim('"');
        if (file.Length == 0)
        {
            message = KotobaLocalization.Get("err_choose_image");
            return false;
        }

        try
        {
            var extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                message = KotobaLocalization.Get("err_image_format");
                return false;
            }
            var info = new FileInfo(file);
            if (!info.Exists || info.Length == 0 || info.Length > MaximumImageBytes)
            {
                message = KotobaLocalization.Get("err_image_size");
                return false;
            }
            var data = File.ReadAllBytes(file);
            texture = DecodeImage(data);
            if (texture == null)
            {
                message = KotobaLocalization.Get("err_image_read");
                return false;
            }
            bytes = data;
            message = KotobaLocalization.Get("image_chosen");
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
        {
            message = KotobaLocalization.Get("err_image_path");
            return false;
        }
    }

    public static Texture2D LoadImage(string id)
    {
        try
        {
            return DecodeImage(File.ReadAllBytes(ImagePath(id)));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Texture2D DecodeImage(byte[] bytes)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        if (ImageConversion.LoadImage(texture, bytes, true)) return texture;
        UnityEngine.Object.Destroy(texture);
        return null;
    }

    private static string ImagePath(string id) => Path.Combine(Images, id + ".image");

    public static bool SameKana(string first, string second)
        => ToHiragana(first) == ToHiragana(second);

    private static string ToHiragana(string kana)
        => new string(kana.Select(letter => letter >= 'ァ' && letter <= 'ヶ' ? (char)(letter - 0x60) : letter).ToArray());

    private static bool IsKana(char letter)
        => (letter >= 'ぁ' && letter <= 'ゖ') || (letter >= 'ァ' && letter <= 'ヺ') || letter == 'ー';
}
