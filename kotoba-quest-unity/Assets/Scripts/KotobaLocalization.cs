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
        { "stats", new[] { "Từ hay sai", "Tricky words", "苦手な単語", "자주 틀리는 단어", "易错单词" } },
        { "stats_summary", new[] { "Đúng {0} · Sai {1} · Chính xác {2}%", "Right {0} · Wrong {1} · Accuracy {2}%", "正解 {0} · ミス {1} · 正答率 {2}%", "정답 {0} · 오답 {1} · 정확도 {2}%", "答对 {0} · 答错 {1} · 正确率 {2}%" } },
        { "stats_review_hint", new[] { "Đúng ngay lần đầu 2 lần liên tiếp thì từ sẽ rời danh sách.", "A word leaves the list after 2 first-try answers in a row.", "2回続けて一回で正解すると、リストから消えます。", "두 번 연속 첫 시도에 맞히면 목록에서 빠집니다.", "连续两次一次答对，该词会移出列表。" } },
        { "stats_empty", new[] { "Chưa có dữ liệu. Hãy chơi một ải!", "No answers yet. Play a level!", "まだ記録がありません。ステージで遊ぼう！", "아직 기록이 없어요. 스테이지를 플레이해 보세요!", "还没有记录。先玩一关吧！" } },
        { "stats_all_good", new[] { "Không có từ nào cần ôn. Giỏi lắm!", "No words to review. Well done!", "復習する単語はありません。すごい！", "복습할 단어가 없어요. 잘했어요!", "没有需要复习的单词。真棒！" } },
        { "stats_wrong_count", new[] { "Sai {0}", "Wrong {0}", "ミス {0}", "오답 {0}", "错 {0}" } },
        { "stats_correct_count", new[] { "Đúng {0}", "Right {0}", "正解 {0}", "정답 {0}", "对 {0}" } },
        { "level_mistakes", new[] { "Màn này: sai {0} lần ở {1} từ", "This level: {0} mistakes on {1} words", "このステージ：ミス{0}回（{1}語）", "이번 스테이지: {1}개 단어에서 {0}번 틀림", "本关：{1}个单词共错{0}次" } },
        { "level_missed_button", new[] { "Xem từ đã sai ({0})", "Missed words ({0})", "間違えた単語（{0}）", "틀린 단어 보기 ({0})", "查看错词（{0}）" } },
        { "my_words", new[] { "Từ của tôi ({0})", "My words ({0})", "自分の単語（{0}）", "내 단어 ({0})", "我的单词（{0}）" } },
        { "my_words_empty", new[] { "Bạn chưa thêm từ nào.", "You have not added any words yet.", "まだ単語を追加していません。", "아직 추가한 단어가 없어요.", "还没有添加单词。" } },
        { "edit_word", new[] { "Sửa", "Edit", "編集", "수정", "编辑" } },
        { "delete_word", new[] { "Xóa", "Delete", "削除", "삭제", "删除" } },
        { "delete_confirm", new[] { "Xóa thật?", "Sure?", "本当に？", "정말?", "确定？" } },
        { "save_changes", new[] { "Lưu thay đổi", "Save changes", "変更を保存", "변경 저장", "保存修改" } },
        { "cancel_edit", new[] { "Hủy", "Cancel", "キャンセル", "취소", "取消" } },
        { "folder_pictures", new[] { "Ảnh", "Pictures", "ピクチャ", "사진", "图片" } },
        { "review_level", new[] { "Ôn từ sai", "Review", "復習", "복습", "错词复习" } },
        { "play_review", new[] { "Chơi ôn {0} từ hay sai", "Practise {0} tricky words", "苦手な{0}語を復習", "틀린 단어 {0}개 복습", "复习{0}个易错词" } },
        { "review_again", new[] { "Ôn tiếp", "Review again", "もう一度復習", "계속 복습", "继续复习" } },
        { "my_level", new[] { "Màn của tôi", "My level", "マイステージ", "내 스테이지", "我的关卡" } },
        { "search_word", new[] { "Tìm theo kana, kanji, cách đọc, nghĩa", "Search kana, kanji, reading, meaning", "かな・漢字・読み・意味で検索", "가나, 한자, 읽기, 뜻으로 검색", "按假名、汉字、读音、意思搜索" } },
        { "clear_selection", new[] { "Bỏ chọn hết", "Clear all", "すべて解除", "모두 해제", "全部取消" } },
        { "play_my_level", new[] { "Chơi ({0}/{1} từ)", "Play ({0}/{1} words)", "プレイ（{0}/{1}語）", "플레이 ({0}/{1}개)", "开始（{0}/{1}个词）" } },
        { "choose_words", new[] { "Chọn từ khác", "Choose words", "単語を選ぶ", "단어 선택", "选择单词" } },
        { "word_kanji", new[] { "Kanji (không bắt buộc)", "Kanji (optional)", "漢字（任意）", "한자 (선택)", "汉字（选填）" } },
        { "example_kanji", new[] { "Ví dụ: 桜", "e.g. 桜", "例：桜", "예: 桜", "例如：桜" } },
        { "witch_hit_guide", new[] { "Đấm phù thủy {0} lần để lấy lại chữ!", "Punch the witch {0} times to get it back!", "魔女をあと{0}回タップして取り返そう！", "마녀를 {0}번 눌러 되찾으세요!", "再点女巫{0}次夺回字！" } },
        { "welcome_back", new[] { "Chào bạn!", "Welcome!", "ようこそ！", "환영합니다!", "欢迎！" } },
        { "current_level", new[] { "Bạn đang học đến {0}", "You are up to {0}", "今は{0}まで進んでいます", "현재 {0}까지 학습 중", "你学到了{0}" } },
        { "recent_misses", new[] { "Từ sai lần trước ({0})", "Missed last time ({0})", "前回間違えた単語（{0}）", "지난번에 틀린 단어 ({0})", "上次答错的词（{0}）" } },
        { "no_recent_misses", new[] { "Không có từ sai nào từ lần trước.", "No missed words from last time.", "前回の間違いはありません。", "지난번에 틀린 단어가 없어요.", "上次没有答错的词。" } },
        { "continue_learning", new[] { "Học tiếp", "Continue", "続ける", "이어서 학습", "继续学习" } },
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
        { "no_image", new[] { "Chưa có ảnh", "No image", "画像がありません", "이미지가 없습니다", "暂无图片" } },
        { "adventure_caps", new[] { "PHIÊU LƯU", "ADVENTURE", "アドベンチャー", "모험", "冒险" } },
        { "challenge_caps", new[] { "THÁCH ĐẤU", "CHALLENGE", "チャレンジ", "도전", "挑战" } },
        { "level_adventure", new[] { "Phiêu lưu", "Adventure", "アドベンチャー", "모험", "冒险" } },
        { "level_challenge", new[] { "Thách đấu", "Challenge", "チャレンジ", "도전", "挑战" } },
        { "retry_caps", new[] { "THỬ LẠI!", "TRY AGAIN!", "もう一度！", "다시 도전!", "再试一次！" } },
        { "victory_caps", new[] { "CHIẾN THẮNG!", "VICTORY!", "勝利！", "승리!", "胜利！" } },
        { "level_complete", new[] { "Hoàn thành ải {0}", "Level {0} complete", "ステージ{0}クリア", "스테이지 {0} 완료", "第{0}关完成" } },
        { "challenge_failed", new[] { "Hết thời gian hoặc 3 trái tim. Hãy thử lại ải thách đấu.", "Out of time or hearts. Try the challenge again.", "時間切れか、ハートがなくなりました。もう一度挑戦しましょう。", "시간이 다 되었거나 하트를 모두 잃었습니다. 도전을 다시 해 보세요.", "时间到了或心已用完。请再次挑战。" } },
        { "challenge_won", new[] { "Bạn đánh bại phù thủy với {0} từ đúng ngay lần thử đầu tiên.", "You beat the witch with {0} words right on the first try.", "{0}語を一回で正解して魔女を倒しました！", "첫 시도에 단어 {0}개를 맞혀 마녀를 물리쳤습니다.", "你一次答对{0}个单词，打败了女巫。" } },
        { "all_words_correct", new[] { "Bạn đã ghép đúng cả {0} từ.", "You matched all {0} words.", "{0}語すべて正解しました。", "단어 {0}개를 모두 맞혔습니다.", "你答对了全部{0}个单词。" } },
        { "next_level", new[] { "Sang ải {0}  →", "Level {0}  →", "ステージ{0}へ  →", "스테이지 {0}  →", "前往第{0}关  →" } },
        { "play_again", new[] { "Chơi lại", "Play again", "もう一度", "다시 하기", "再玩一次" } },
        { "choose_level", new[] { "Chọn ải", "Choose level", "ステージを選ぶ", "스테이지 선택", "选择关卡" } },
        { "level_header", new[] { "Ải {0} · {1}", "Level {0} · {1}", "ステージ{0} · {1}", "스테이지 {0} · {1}", "第{0}关 · {1}" } },
        { "level_short", new[] { "Ải {0}", "Level {0}", "ステージ{0}", "스테이지 {0}", "第{0}关" } },
        { "question_n", new[] { "Câu {0}/{1}", "Question {0}/{1}", "問題 {0}/{1}", "문제 {0}/{1}", "第{0}/{1}题" } },
        { "custom_word", new[] { "Từ đã thêm", "Your word", "追加した単語", "추가한 단어", "已添加的单词" } },
        { "category_n5", new[] { "JLPT N5", "JLPT N5", "JLPT N5", "JLPT N5", "JLPT N5" } },
        { "category_fruit", new[] { "Trái cây", "Fruit", "くだもの", "과일", "水果" } },
        { "guess_picture", new[] { "Đoán từ qua hình", "Guess from the picture", "絵を見て当てよう", "그림 보고 맞히기", "看图猜词" } },
        { "listen", new[] { "Nghe phát âm", "Listen", "発音を聞く", "발음 듣기", "听发音" } },
        { "reading", new[] { "Cách đọc", "Reading", "読み方", "읽는 법", "读法" } },
        { "build_word", new[] { "Ghép từ tiếng Nhật", "Build the Japanese word", "日本語の単語を作ろう", "일본어 단어 만들기", "拼出日语单词" } },
        { "build_hint", new[] { "Kéo chữ vào hàng đáp án. Chữ sẽ tự điền ô tiếp theo.", "Drag letters into the answer row. Each one fills the next box.", "文字を答えの列にドラッグ。次のマスに自動で入ります。", "글자를 정답 줄로 끌어 놓으세요. 다음 칸에 자동으로 채워집니다.", "把字拖到答案行，会自动填入下一格。" } },
        { "clear_letters", new[] { "Xóa chữ", "Clear", "消す", "지우기", "清除" } },
        { "check", new[] { "Kiểm tra", "Check", "チェック", "확인", "检查" } },
        { "wrong_retry", new[] { "Chưa đúng. Hãy đổi thứ tự các chữ và thử lại.", "Not quite. Rearrange the letters and try again.", "ちがいます。文字の順番を変えてもう一度。", "틀렸어요. 글자 순서를 바꿔 다시 해 보세요.", "不对。调整字的顺序再试一次。" } },
        { "correct", new[] { "Chính xác!", "Correct!", "正解！", "정답!", "正确！" } },
        { "next_question", new[] { "Câu tiếp theo  →", "Next question  →", "次の問題  →", "다음 문제  →", "下一题  →" } },
        { "see_results", new[] { "Xem kết quả  →", "See results  →", "結果を見る  →", "결과 보기  →", "查看结果  →" } },
        { "finish_level", new[] { "Hoàn thành ải  →", "Finish level  →", "ステージ完了  →", "스테이지 완료  →", "完成关卡  →" } },
        { "jlpt_preparing", new[] { "N{0}: bộ từ vựng đang được chuẩn bị", "N{0}: vocabulary coming soon", "N{0}：単語を準備中です", "N{0}: 단어 준비 중", "N{0}：词汇准备中" } },
        { "map_level_caps", new[] { "ẢI {0}", "LEVEL {0}", "ステージ{0}", "스테이지 {0}", "第{0}关" } },
        { "map_challenge_caps", new[] { "ẢI {0} · THÁCH ĐẤU", "LEVEL {0} · CHALLENGE", "ステージ{0} · チャレンジ", "스테이지 {0} · 도전", "第{0}关 · 挑战" } },
        { "challenge_n_caps", new[] { "THÁCH ĐẤU {0}", "CHALLENGE {0}", "チャレンジ{0}", "도전 {0}", "挑战 {0}" } },
        { "play_caps", new[] { "CHƠI", "PLAY", "プレイ", "플레이", "开始" } },
        { "progress", new[] { "N5 · Đã qua {0}/{1}", "N5 · Cleared {0}/{1}", "N5 · クリア {0}/{1}", "N5 · 클리어 {0}/{1}", "N5 · 已通过 {0}/{1}" } },
        { "word_japanese", new[] { "Từ tiếng Nhật", "Japanese word", "日本語の単語", "일본어 단어", "日语单词" } },
        { "word_romaji", new[] { "Cách đọc bằng chữ Latin", "Reading in Latin letters", "ローマ字の読み方", "로마자 읽기", "罗马字读法" } },
        { "word_meaning", new[] { "Nghĩa tiếng Việt", "Meaning (English)", "意味", "뜻 (한국어)", "中文意思" } },
        { "example_kana", new[] { "Ví dụ: さくら", "e.g. さくら", "例：さくら", "예: さくら", "例如：さくら" } },
        { "example_reading", new[] { "Ví dụ: sakura", "e.g. sakura", "例：sakura", "예: sakura", "例如：sakura" } },
        { "example_meaning", new[] { "Ví dụ: hoa anh đào", "e.g. cherry blossom", "例：cherry blossom", "예: 벚꽃", "例如：樱花" } },
        { "illustration", new[] { "Ảnh minh họa", "Picture", "イラスト", "그림", "插图" } },
        { "image_limits", new[] { "JPG hoặc PNG · tối đa 30 MB", "JPG or PNG · up to 30 MB", "JPGまたはPNG・最大30MB", "JPG 또는 PNG · 최대 30MB", "JPG或PNG · 最大30 MB" } },
        { "image_path", new[] { "Đường dẫn tệp ảnh", "Image file path", "画像ファイルのパス", "이미지 파일 경로", "图片文件路径" } },
        { "choose_image_title", new[] { "Chọn ảnh minh họa", "Choose a picture", "イラストを選ぶ", "그림 선택", "选择插图" } },
        { "image_filter", new[] { "Ảnh JPG và PNG", "JPG and PNG images", "JPG・PNG画像", "JPG 및 PNG 이미지", "JPG和PNG图片" } },
        { "image_chosen", new[] { "Đã chọn ảnh.", "Picture selected.", "画像を選びました。", "그림을 선택했습니다.", "已选择图片。" } },
        { "choose_file", new[] { "Chọn tệp…", "Choose file…", "ファイルを選ぶ…", "파일 선택…", "选择文件…" } },
        { "use_path", new[] { "Dùng đường dẫn", "Use path", "パスを使う", "경로 사용", "使用路径" } },
        { "save_word", new[] { "Lưu từ", "Save word", "単語を保存", "단어 저장", "保存单词" } },
        { "witch_caps", new[] { "PHÙ THỦY", "WITCH", "魔女", "마녀", "女巫" } },
        { "move_blockers", new[] { "Dời {0} khối đang chắn trước.", "Move the {0} blocks in front first.", "前をふさぐ{0}個のブロックを先に動かそう。", "앞을 막는 블록 {0}개를 먼저 옮기세요.", "先移开挡在前面的{0}个方块。" } },
        { "slot_taken", new[] { "Ô đáp án này đã có chữ.", "This answer box is already filled.", "この答えのマスはもう埋まっています。", "이 정답 칸에는 이미 글자가 있습니다.", "这个答案格已经有字了。" } },
        { "return_block", new[] { "Hãy trả khối về ván thường.", "Put the block back on the board.", "ブロックを盤に戻してください。", "블록을 판으로 되돌리세요.", "请把方块放回棋盘。" } },
        { "answer_full", new[] { "Hàng đáp án đã đầy.", "The answer row is full.", "答えの列がいっぱいです。", "정답 줄이 가득 찼습니다.", "答案行已满。" } },
        { "result_lives", new[] { "Còn {0} mạng", "{0} hearts left", "残りハート {0}", "남은 하트 {0}개", "剩余{0}颗心" } },
        { "result_first_try", new[] { "đúng ngay lần đầu", "right first try", "一回で正解", "첫 시도에 정답", "一次答对" } },
        { "result_groups", new[] { "nhóm từ đã vượt", "word groups cleared", "クリアした組", "통과한 단어 묶음", "通过的词组" } },
        { "witch_beaten", new[] { "Bạn đã đánh bại phù thủy ải {0}", "You beat the witch of level {0}", "ステージ{0}の魔女を倒した！", "스테이지 {0}의 마녀를 물리쳤어요", "你打败了第{0}关的女巫" } },
        { "witch_won", new[] { "PHÙ THỦY THẮNG!", "THE WITCH WINS!", "魔女の勝ち！", "마녀의 승리!", "女巫赢了！" } },
        { "result_words", new[] { "{0}/{1} từ", "{0}/{1} words", "{0}/{1}語", "단어 {0}/{1}개", "{0}/{1}个单词" } },
        { "result_fail_hint", new[] { "Hết giờ hoặc hết mạng. Thử lại nhé!", "Out of time or hearts. Try again!", "時間切れかハート切れ。もう一度！", "시간이나 하트가 없어요. 다시 해 봐요!", "时间到或心用完了，再试一次！" } },
        { "try_again", new[] { "Thử lại", "Try again", "もう一度挑戦", "다시 도전", "再试一次" } },
        { "witch_stole", new[] { "Phù thủy giật mất chữ {0}! Chạm vào cô ấy 3 lần.", "The witch took {0}! Tap her 3 times.", "魔女に「{0}」を取られた！3回タップしよう。", "마녀가 {0}을(를) 가져갔어요! 3번 누르세요.", "女巫抢走了{0}！点她3次。" } },
        { "board_full", new[] { "Ván này đã đủ 6 khối.", "This board already has 6 blocks.", "この盤はもう6個のブロックでいっぱいです。", "이 판에는 이미 블록 6개가 있습니다.", "这块棋盘已经有6个方块。" } },
        { "out_of_lives", new[] { "Hết mạng!", "Out of lives!", "ライフがなくなりました！", "목숨을 모두 잃었습니다!", "生命用完了！" } },
        { "wrong_shuffle", new[] { "Chưa đúng. Đang xáo lại các khối…", "Not quite. Shuffling the blocks…", "ちがいます。ブロックをシャッフル中…", "틀렸어요. 블록을 섞는 중…", "不对。正在重新打乱方块…" } },
        { "err_invalid_chars", new[] { "Từ tiếng Nhật có ký tự không hợp lệ.", "The Japanese word has invalid characters.", "日本語の単語に使えない文字があります。", "일본어 단어에 사용할 수 없는 문자가 있습니다.", "日语单词含有无效字符。" } },
        { "err_kana_length", new[] { "Nhập từ tiếng Nhật từ 1 đến 6 chữ hiragana hoặc katakana.", "Enter a Japanese word of 1 to 6 hiragana or katakana.", "ひらがなかカタカナで1〜6文字の単語を入力してください。", "히라가나 또는 가타카나 1~6자로 입력하세요.", "请输入1到6个平假名或片假名。" } },
        { "err_need_reading", new[] { "Nhập cả cách đọc và nghĩa của từ.", "Enter both the reading and the meaning.", "読み方と意味を両方入力してください。", "읽는 법과 뜻을 모두 입력하세요.", "请同时输入读法和意思。" } },
        { "err_duplicate", new[] { "Từ này đã có trong bộ câu hỏi.", "This word is already in the quiz.", "この単語はすでに問題にあります。", "이 단어는 이미 문제에 있습니다.", "这个单词已经在题库中。" } },
        { "err_need_image", new[] { "Chọn ảnh minh họa trước khi lưu.", "Choose a picture before saving.", "保存する前にイラストを選んでください。", "저장하기 전에 그림을 선택하세요.", "保存前请选择插图。" } },
        { "err_save_failed", new[] { "Không lưu được từ trên thiết bị này.", "Could not save the word on this device.", "この端末に単語を保存できませんでした。", "이 기기에 단어를 저장하지 못했습니다.", "无法在此设备上保存单词。" } },
        { "saved_word", new[] { "Đã lưu {0}. Từ này sẽ có trong lượt vượt ải mới.", "Saved {0}. It will appear in your next adventure.", "{0}を保存しました。次の挑戦から出題されます。", "{0}을(를) 저장했습니다. 다음 모험부터 나옵니다.", "已保存{0}。下一轮闯关时会出现。" } },
        { "err_choose_image", new[] { "Chọn ảnh JPG hoặc PNG.", "Choose a JPG or PNG picture.", "JPGかPNGの画像を選んでください。", "JPG 또는 PNG 그림을 선택하세요.", "请选择JPG或PNG图片。" } },
        { "err_image_format", new[] { "Ảnh cần có định dạng JPG hoặc PNG.", "The picture must be JPG or PNG.", "画像はJPGかPNG形式にしてください。", "그림은 JPG 또는 PNG 형식이어야 합니다.", "图片必须是JPG或PNG格式。" } },
        { "err_image_size", new[] { "Chọn tệp ảnh có sẵn và nhỏ hơn 30 MB.", "Choose an existing image file under 30 MB.", "30MB未満の画像ファイルを選んでください。", "30MB 미만의 이미지 파일을 선택하세요.", "请选择小于30 MB的图片文件。" } },
        { "err_image_read", new[] { "Không đọc được tệp ảnh này.", "Could not read this image file.", "この画像ファイルを読み込めませんでした。", "이 이미지 파일을 읽을 수 없습니다.", "无法读取此图片文件。" } },
        { "err_image_path", new[] { "Không mở được đường dẫn ảnh.", "Could not open the image path.", "画像のパスを開けませんでした。", "이미지 경로를 열 수 없습니다.", "无法打开图片路径。" } }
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
        return Pick(translations);
    }

    /// <summary>Translated text with {0}, {1}… filled in, e.g. Format("level_short", 3).</summary>
    public static string Format(string key, params object[] args)
    {
        string pattern = Get(key);
        try { return string.Format(pattern, args); }
        catch (FormatException) { return pattern; }
    }

    /// <summary>Picks the entry for the current language; falls back to English, then Vietnamese.</summary>
    public static string Pick(string[] translations)
    {
        if (translations == null || translations.Length == 0) return string.Empty;
        int index = (int)Current;
        if (index < translations.Length && !string.IsNullOrEmpty(translations[index])) return translations[index];
        int english = (int)KotobaLanguage.English;
        if (english < translations.Length && !string.IsNullOrEmpty(translations[english])) return translations[english];
        return translations[0];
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

    /// <summary>
    /// Short language code shown on the language buttons. Flag emoji are not in KotobaFont
    /// (Noto Sans CJK JP) and Unity's legacy Text cannot draw colour emoji, so they showed as boxes.
    /// </summary>
    public static string Flag(KotobaLanguage language)
    {
        switch (language)
        {
            case KotobaLanguage.English: return "EN";
            case KotobaLanguage.Japanese: return "JA";
            case KotobaLanguage.Korean: return "KO";
            case KotobaLanguage.Chinese: return "ZH";
            default: return "VI";
        }
    }
}
