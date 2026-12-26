using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The "my words" list and the in-game picture browser used by the add-word screen.</summary>
public sealed partial class KotobaQuest
{
    private const string ImageFolderKey = "Kotoba.ImageFolder";
    // Keeps very large folders responsive.
    private const int MaximumBrowserRows = 300;

    private RectTransform AddOverlay(string name, float width, float height, out RectTransform dialog)
    {
        var overlay = FillParent(page, name);
        overlay.gameObject.AddComponent<Image>().color = new Color32(27, 17, 45, 170);
        dialog = Centered(overlay, name + " dialog", width, height);
        Filled(dialog, "Surface", Paper, 0, 0, width, height, true);
        return overlay;
    }

    private RectTransform AddScrollList(RectTransform parent, float x, float y, float width, float height,
        float contentHeight)
    {
        var viewport = Rect(parent, "Viewport", x, y, width, height);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect(viewport, "Content", 0, 0, width, contentHeight);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;
        return content;
    }

    private void ShowMyWords(Action<KotobaRound.Word> edit, Action<KotobaRound.Word> deleted)
    {
        float width = portrait ? 500 : 720;
        const float height = 560;
        var overlay = AddOverlay("My words", width, height, out var dialog);
        var words = vocabulary.Words().ToList();
        AddResultText(dialog, F("my_words", words.Count), 24, StudyWordInk, 20, 12, width - 40, 36, true);

        void Close()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            ClearResultPictures();
        }

        if (words.Count == 0)
            AddResultText(dialog, T("my_words_empty"), 18, StudySoftInk, 30, 150, width - 60, 200);
        else
        {
            const float rowStep = 76;
            var content = AddScrollList(dialog, 12, 60, width - 24, 420, rowStep * words.Count);
            float rowWidth = width - 24;
            for (int i = 0; i < words.Count; i++)
            {
                var word = words[i];
                var row = Filled(content, "Word " + word.Kana, ResultTile, 0, i * rowStep, rowWidth, 68, true)
                    .rectTransform;
                AddResultPicture(row, word, 10, 8, 52);
                var kana = AddResultText(row, WordTitle(word), 21, StudyWordInk, 74, 5, rowWidth - 270, 32, true);
                kana.alignment = TextAnchor.MiddleLeft;
                var meaning = AddResultText(row, word.Meaning, 14, StudySoftInk, 74, 38, rowWidth - 270, 24);
                meaning.alignment = TextAnchor.MiddleLeft;
                Action(row, T("edit_word"), false, rowWidth - 188, 12, 84, 44, () =>
                {
                    Close();
                    edit(word);
                });

                // The first tap only asks; the second one deletes.
                bool armed = false;
                Button remove = null;
                remove = Action(row, T("delete_word"), true, rowWidth - 96, 12, 86, 44, () =>
                {
                    if (!armed)
                    {
                        armed = true;
                        remove.GetComponentInChildren<Text>().text = T("delete_confirm");
                        return;
                    }
                    if (!vocabulary.Delete(word.Image)) return;
                    Close();
                    deleted(word);
                    ShowMyWords(edit, deleted);
                });
                remove.image.color = Coral;
            }
        }
        Action(dialog, T("close"), false, (width - 210) / 2f, 496, 210, 46, Close);
    }

    private void ShowImageBrowser(Action<string> chosen)
    {
        string folder = PlayerPrefs.GetString(ImageFolderKey, "");
        if (!Directory.Exists(folder)) folder = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (!Directory.Exists(folder)) folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Directory.Exists(folder)) folder = Application.persistentDataPath;
        ShowImageFolder(folder, chosen);
    }

    private void ShowImageFolder(string folder, Action<string> chosen)
    {
        float width = portrait ? 500 : 720;
        const float height = 600;
        var overlay = AddOverlay("Picture browser", width, height, out var dialog);

        void Close()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
        }

        void Open(string next)
        {
            Close();
            ShowImageFolder(next, chosen);
        }

        AddResultText(dialog, T("choose_image_title"), 22, StudyWordInk, 20, 10, width - 40, 32, true);
        AddResultText(dialog, folder, 13, StudySoftInk, 20, 44, width - 40, 24);

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var shortcuts = new[]
        {
            (label: "↑", path: Directory.GetParent(folder)?.FullName),
            (label: T("folder_pictures"), path: Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)),
            (label: "Desktop", path: Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)),
            (label: "Downloads", path: string.IsNullOrEmpty(home) ? null : Path.Combine(home, "Downloads"))
        };
        float step = (width - 24) / shortcuts.Length;
        for (int i = 0; i < shortcuts.Length; i++)
        {
            string target = shortcuts[i].path;
            var button = Action(dialog, shortcuts[i].label, false, 12 + i * step, 72, step - 6, 42,
                () => Open(target));
            button.interactable = !string.IsNullOrEmpty(target) && Directory.Exists(target);
        }

        var items = new List<(string label, string path, bool isFolder)>();
        try
        {
            // Windows drive letters, shown at the top of a drive.
            if (Application.platform == RuntimePlatform.WindowsPlayer
                || Application.platform == RuntimePlatform.WindowsEditor)
                if (Directory.GetParent(folder) == null)
                    items.AddRange(Directory.GetLogicalDrives().Where(drive => drive != folder)
                        .Select(drive => (drive, drive, true)));
            items.AddRange(Directory.GetDirectories(folder)
                .Where(path => !Path.GetFileName(path).StartsWith("."))
                .OrderBy(path => path)
                .Select(path => ("▶ " + Path.GetFileName(path), path, true)));
            items.AddRange(Directory.GetFiles(folder)
                .Where(path => KotobaVocabulary.IsImagePath(path))
                .OrderBy(path => path)
                .Select(path => (Path.GetFileName(path), path, false)));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            AddResultText(dialog, T("err_image_path"), 16, Coral, 20, 130, width - 40, 30);
        }

        const float rowStep = 48;
        int shown = Mathf.Min(items.Count, MaximumBrowserRows);
        var content = AddScrollList(dialog, 12, 124, width - 24, 400, rowStep * shown);
        for (int i = 0; i < shown; i++)
        {
            var item = items[i];
            var button = Action(content, item.label, false, 0, i * rowStep, width - 24, 44, () =>
            {
                if (item.isFolder)
                {
                    Open(item.path);
                    return;
                }
                PlayerPrefs.SetString(ImageFolderKey, folder);
                Close();
                chosen(item.path);
            });
            if (!item.isFolder) button.image.color = WarmTile;
        }
        Action(dialog, T("close"), false, (width - 210) / 2f, 540, 210, 44, Close);
    }
}
