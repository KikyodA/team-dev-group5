# Tài liệu định nghĩa yêu cầu: Kotoba Quest（コトバクエスト）, Group 5

> Game học tiếng Nhật làm bằng Unity và C#. Cập nhật: 26/12/2026.
>
> [日本語](要件定義書Group5.md) ｜ [Nhật ký cập nhật](更新履歴.md)

## 1. Nhóm

- Group 5, thành viên: ドゥック (Đức), ホンモ.
- Đức muốn làm game, ホンモ muốn làm ứng dụng học tiếng Nhật. Hai ý tưởng ghép lại thành một game học tiếng Nhật.

## 2. Mục tiêu

- Học tiếng Nhật không nhàm chán.
- Dùng tranh để dễ nhớ từ.
- Học lúc nào cũng được, như chơi game.

## 3. Đối tượng

Người muốn học tiếng Nhật, nhất là người mới bắt đầu.

## 4. Kịch bản sử dụng

1. Mở game, bấm "Bắt đầu" để vào sảnh và xem thông báo.
2. Học tiếp ải đang dở, hoặc chọn cấp JLPT rồi chọn ải.
3. Ải thường: xem tranh, kanji, kana, nghĩa rồi xếp khối chữ.
4. Đúng thì sang từ tiếp. Sai thì khối quay về và xáo lại.
5. Đúng 5 từ là qua ải. Qua 4 ải thì đến ải phù thủy.
6. Ải phù thủy ôn 20 từ. Sai mất 1 trong 3 mạng.

## 5. Chức năng

| ID | Chức năng | Mô tả | Ưu tiên | Phụ trách |
|---|---|---|---|---|
| F1 | Chọn cấp JLPT | N5 đến N1 | Bắt buộc | Cả nhóm |
| F2 | Chọn ải, tiến trình | Qua 4 ải thường mở ải phù thủy | Bắt buộc | Cả nhóm |
| F3 | Kéo thả khối chữ | Xếp đúng thứ tự thành từ | Bắt buộc | ホンモ |
| F4 | Chấm đúng sai | Sai thì xáo lại | Bắt buộc | ホンモ |
| F5 | Mạng, thua | Ải phù thủy có 3 mạng | Bắt buộc | ホンモ |
| F6 | Hiển thị từ và tranh | Tranh, kanji, kana, nghĩa | Nên có | Đức |
| F7 | Ải phù thủy | 20 từ chia 4 nhóm | Nên có | Cả nhóm |
| F8 | Hoạt hình nhân vật | Biểu cảm, chuyển động phù thủy | Nên có | Đức |
| F9 | Từ tự thêm | Thêm, sửa, xóa, kèm ảnh | Để sau (đã làm) | Chưa định |
| F10 | Âm thanh, cài đặt | Nhạc nền, hiệu ứng, giọng đọc | Nên có | ホンモ |
| F11 | Lưu tiến độ | Ải đã qua, âm lượng | Bắt buộc | ホンモ |
| F12 | Gợi ý | Gợi ý bằng tranh | Nên có | Đức |
| F13 | Ghi từ hay sai | Số lần đúng, sai, tỷ lệ chính xác | Bổ sung | Chưa định |
| F14 | Ôn từ sai | Tối đa 5 từ | Bổ sung | Chưa định |
| F15 | Màn của tôi | Tối đa 10 từ tự thêm | Bổ sung | Chưa định |
| F16 | Sảnh, thông báo | Học tiếp, từ sai lần trước | Bổ sung | Chưa định |

Hiện trạng: N5 chơi được (646 từ). N4 đến N1 chờ dữ liệu.

## 6. Màn hình

| ID | Màn hình | Nội dung |
|---|---|---|
| S1 | Tiêu đề | Logo, nút "Bắt đầu", ngôn ngữ, cài đặt |
| S2 | Chọn cấp JLPT | Nút N5 đến N1; N4 đến N1 ghi "Sắp ra mắt" |
| S3 | Chọn ải | Tiến trình, ải thường, ải phù thủy |
| S4 | Ải thường | Tranh, kanji, kana, nghĩa, khối chữ, ô đáp án |
| S5 | Ải phù thủy | Đồng hồ, 3 mạng, HP 4 vạch, tranh, khối chữ |
| S6 | Kết quả | Thắng hoặc thua, từ sai, chơi tiếp, chọn ải |
| S7 | Thêm từ | Kana, kanji, cách đọc, nghĩa, ảnh, "Từ của tôi" |
| S8 | Cài đặt | Thanh âm lượng |
| S9 | Sảnh | Tiến độ, nút CHƠI, 5 ô tính năng, thông báo |
| S10 | Từ hay sai | Đúng, sai, tỷ lệ, danh sách, nút ôn |
| S11 | Màn của tôi | Tìm kiếm, chọn từ, nút chơi |

## 7. Chuyển màn

```mermaid
flowchart TD
    S1["S1 Tiêu đề"] -->|Bắt đầu| S9["S9 Sảnh"]
    S9 -->|CHƠI| S4["S4 Ải thường"]
    S9 --> S2["S2 Chọn cấp"]
    S9 --> S10["S10 Từ hay sai"]
    S9 --> S11["S11 Màn của tôi"]
    S9 --> S7["S7 Thêm từ"]
    S2 --> S3["S3 Chọn ải"]
    S3 --> S4
    S3 --> S5["S5 Ải phù thủy"]
    S10 --> S4
    S11 --> S4
    S4 --> S6["S6 Kết quả"]
    S5 --> S6
    S6 --> S3
```

Quy tắc:
- "Quay lại" ở các màn tính năng đưa về sảnh.
- Sai thì ở nguyên màn, khối quay về; ải phù thủy mất thêm 1 mạng.
- Phù thủy giật chữ (25 đến 35 giây một lần) thì phải bấm 3 lần mới xếp tiếp được.
- Muốn thoát ải thì game hỏi lại.

## 8. Dữ liệu lưu

Không dùng MySQL, Laravel, localStorage; không có đăng nhập. Dữ liệu nằm trên máy người chơi nên đổi máy sẽ không còn tiến độ.

| Dữ liệu | Nơi lưu |
|---|---|
| Từ vựng gốc | `Resources/Vocabulary/N5.json` |
| Ải đã qua | PlayerPrefs `Kotoba.Level.Completed.*` |
| Đúng, sai từng từ | PlayerPrefs `Kotoba.WordStats` |
| Từ tự thêm | PlayerPrefs `Kotoba.CustomVocabulary` |
| Từ chọn cho Màn của tôi | PlayerPrefs `Kotoba.MyLevel` |
| Âm lượng, ngôn ngữ | PlayerPrefs `Kotoba.Volume.*`, `Kotoba.Language` |
| Ảnh tự thêm | Thư mục dữ liệu của game |

## 9. Công nghệ

Unity 6, C#, Unity UI, hoạt hình khung PNG, PlayerPrefs, MP3 với AudioSource, Git và GitHub. Bản phát hành cho Windows và Mac. Không dùng API ngoài.

## 10. Quy tắc nhóm và lịch

- Họp 10 đến 15 phút sau buổi học hằng tuần.
- Kẹt quá 30 phút thì hỏi thành viên hoặc giảng viên.
- Trả lời tin nhắn trong 24 giờ.
- Báo trước phần mình sửa để không sửa trùng file.
- Đức: giao diện, nền, nhân vật, khối chữ. ホンモ: chức năng C#, mạng, đồng hồ, nhạc, lưu dữ liệu. Cả nhóm: từ N5, ảnh, âm thanh, kiểm thử, thuyết trình.

| Tuần | Việc | Mục tiêu |
|---|---|---|
| 1 | Màn cơ bản, nút bắt đầu | Vào được màn chơi |
| 2 | Kéo thả, chấm đáp án | Ghép được 1 từ |
| 3 | 4 ải thường, tranh, nghĩa | Chơi được 4 ải |
| 4 | Phù thủy, HP, mạng, đồng hồ | Chơi được ải phù thủy |
| 5 (tiếp từ 1/12) | Âm thanh, hoạt hình, cài đặt | Có tiếng và chuyển động |
| 6 | Sửa lỗi, tài liệu thuyết trình | Bản hoàn chỉnh |

## 11. Câu hỏi còn mở

| Câu hỏi | Trạng thái |
|---|---|
| Có được nộp game Unity cho môn này không? | Chưa rõ, cần hỏi giảng viên |
| Quyền sử dụng ảnh và nhạc có ổn không? | Chưa xác nhận |
| 3 phút cho ải phù thủy có quá dài không? | Chỉnh sau khi chơi thử |
