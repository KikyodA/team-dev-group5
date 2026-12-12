using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Stores the player's UI-language choice and supplies translated UI text.</summary>
public enum KotobaLanguage { Vietnamese, English, Japanese, Korean, Chinese }

public static class KotobaLocalization
{
    private const string LanguageKey = "Kotoba.Language";
    private const string SetupKey = "Kotoba.Language.Setup";
    private static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
    {
        { "welcome", new[] { "Chọn quốc gia / ngôn ngữ", "Choose your country / language", "国・言語を選んでください", "국가 / 언어를 선택하세요", "选择国家/语言" } },
        { "welcome_hint", new[] { "Bạn có thể đổi lại trong phần cài đặt.", "You can change this later in Settings.", "あとで設定から変更できます。", "나중에 설정에서 변경할 수 있습니다.", "之后可在设置中更改。" } },
        { "start", new[] { "Bắt đầu", "Start", "はじめる", "시작", "开始" } },
        { "home", new[] { "Trang chủ", "Home", "ホーム", "홈", "主页" } },
        { "adventure", new[] { "Vượt ải", "Adventure", "ステージ", "스테이지", "关卡" } },
        { "add_words", new[] { "Thêm từ ngữ", "Add words", "単語を追加", "단어 추가", "添加单词" } },
        { "settings", new[] { "Cài đặt", "Settings", "設定", "설정", "设置" } },
        { "language", new[] { "Ngôn ngữ", "Language", "言語", "언어", "语言" } },
        { "close", new[] { "Đóng", "Close", "閉じる", "닫기", "关闭" } },
        { "back", new[] { "Quay lại", "Back", "戻る", "뒤로", "返回" } },
        { "select_jlpt", new[] { "CHỌN CẤP ĐỘ JLPT", "CHOOSE JLPT LEVEL", "JLPTレベルを選ぶ", "JLPT 레벨 선택", "选择JLPT等级" } },
        { "select_level_hint", new[] { "Chọn cấp độ bạn muốn học", "Choose a level to study", "学びたいレベルを選んでください", "학습할 레벨을 선택하세요", "想学习哪个等级？" } },
        { "start_learning", new[] { "Bắt đầu học", "Start learning", "学習を始める", "학습 시작", "开始学习" } },
        { "coming_soon", new[] { "Sắp ra mắt", "Coming soon", "準備中", "준비 중", "即将推出" } },
        { "music_volume", new[] { "Nhạc nền", "Music", "BGM", "배경 음악", "背景音乐" } },
        { "sound_volume", new[] { "Hiệu ứng âm thanh", "Sound effects", "効果音", "효과음", "音效" } },
        { "voice_volume", new[] { "Giọng đọc tiếng Nhật", "Japanese pronunciation", "日本語の発音", "일본어 발음", "日语发音" } },
        { "settings_hint", new[] { "Nhạc nền luôn nhỏ hơn hiệu ứng và giọng đọc.", "Music stays lower than sound effects and pronunciation.", "BGMは効果音と発音より小さくなります。", "배경 음악은 효과음과 발음보다 작게 재생됩니다.", "背景音乐会低于音效和发音。" } },
        { "on", new[] { "Bật", "On", "オン", "켜기", "开" } },
        { "off", new[] { "Tắt", "Off", "オフ", "끄기", "关" } },
        { "exit_level", new[] { "Thoát ải", "Exit level", "ステージを退出", "스테이지 나가기", "退出关卡" } },
        { "exit_question", new[] { "Bạn có chắc muốn thoát không?", "Are you sure you want to exit?", "本当に退出しますか？", "정말 나가시겠습니까?", "确定要退出吗？" } },
        { "exit_hint", new[] { "Bạn sẽ trở về bản đồ ải.", "You will return to the level map.", "ステージマップに戻ります。", "스테이지 맵으로 돌아갑니다.", "您将返回关卡地图。" } },
        { "stay", new[] { "Ở lại", "Stay", "続ける", "계속하기", "继续" } },
        { "drop_answer", new[] { "Đưa vào đáp án", "Drop into answer", "答えに入れる", "정답 칸에 놓기", "放入答案" } },
        { "no_image", new[] { "Chưa có ảnh", "No image", "画像がありません", "이미지가 없습니다", "暂无图片" } }
    };

    public static KotobaLanguage Current
    {
        get { return (KotobaLanguage)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, 4); }
    }

    public static bool HasChosenLanguage => PlayerPrefs.GetInt(SetupKey, 0) == 1;

    public static void Set(KotobaLanguage language)
    {
        PlayerPrefs.SetInt(LanguageKey, (int)language);
        PlayerPrefs.SetInt(SetupKey, 1);
        PlayerPrefs.Save();
    }

    public static string Get(string key)
    {
        if (!Text.TryGetValue(key, out var translations)) return key;
        return translations[(int)Current];
    }

    public static string NativeName(KotobaLanguage language)
    {
        switch (language)
        {
            case KotobaLanguage.English: return "English";
            case KotobaLanguage.Japanese: return "日本語";
            case KotobaLanguage.Korean: return "한국어";
            case KotobaLanguage.Chinese: return "中文";
            default: return "Tiếng Việt";
        }
    }

    public static string Flag(KotobaLanguage language)
    {
        switch (language)
        {
            case KotobaLanguage.English: return "🇬🇧";
            case KotobaLanguage.Japanese: return "🇯🇵";
            case KotobaLanguage.Korean: return "🇰🇷";
            case KotobaLanguage.Chinese: return "🇨🇳";
            default: return "🇻🇳";
        }
    }
}
