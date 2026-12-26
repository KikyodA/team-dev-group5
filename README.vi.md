<p align="center"><img src="docs/images/icon.png" width="150" alt="Biểu tượng Kotoba Quest"></p>

<h1 align="center">Kotoba Quest（ことばクエスト）</h1>

<p align="center"><a href="README.md">日本語</a> ｜ <b>Tiếng Việt</b></p>

<p align="center">Game học từ tiếng Nhật: nhìn tranh rồi xếp các khối chữ thành từ.<br>Group 5（ドゥック、ホンモ）</p>

![Màn hình game](docs/images/play-pc.jpg)

## Tải về

| Máy | Tải về | Yêu cầu |
|---|---|---|
| Windows | [KotobaQuest-Windows.zip](https://github.com/KikyodA/team-dev-group5/releases/latest/download/KotobaQuest-Windows.zip) | Windows 64-bit |
| Mac | [KotobaQuest-Mac.zip](https://github.com/KikyodA/team-dev-group5/releases/latest/download/KotobaQuest-Mac.zip) | macOS 12 trở lên (Apple silicon, Intel) |
| Android | Đang chuẩn bị | ― |

Các phiên bản cũ có ở [Releases](https://github.com/KikyodA/team-dev-group5/releases).

## Giới thiệu

- **646 từ JLPT N5**, từ nào cũng có tranh.
- **Phiêu lưu và Thách đấu:** học 20 từ qua 4 ải, rồi ôn lại khi đấu với phù thủy.
- **5 ngôn ngữ:** Nhật, Việt, Anh, Hàn, Trung.
- **Thêm từ của riêng bạn**, kèm ảnh.
- **Ôn từ hay sai:** game ghi lại lỗi và có màn ôn riêng.

N4 đến N1 đang chuẩn bị.

> Các tính năng thêm ngày 26/12/2026 chưa có trong bản tải về. Xem [nhật ký cập nhật](docs/更新履歴.md).

## Cài đặt

**Windows:** tải file ZIP, bấm chuột phải chọn "Extract All", rồi chạy `KotobaQuest.exe`. Nếu Windows cảnh báo, chọn "More info" → "Run anyway". Giữ nguyên cả thư mục, đừng chuyển riêng file `.exe`.

**Mac:** tải file ZIP, giải nén, kéo `KotobaQuest.app` vào "Applications" rồi mở. Nếu bị chặn vì không rõ nhà phát triển, vào "System Settings" → "Privacy & Security" → "Open Anyway".

> Cảnh báo xuất hiện vì đây là bài của trường, không có chữ ký nhà phát triển trả phí. Chỉ mở file tải từ trang này.

## Cách chơi

1. Bấm "Bắt đầu" để vào sảnh. Game cho biết bạn đang học đến ải nào và các từ sai lần trước. Đổi ngôn ngữ bằng biểu tượng quả địa cầu.
2. Bấm "CHƠI" để học tiếp, hoặc chọn "Vượt ải" → "N5".
3. Nhìn tranh, kéo hoặc bấm các khối chữ vào ô đáp án theo đúng thứ tự.
4. Xếp sai thì các khối quay về kệ và đổi chỗ. Thử lại.
5. Đúng cả 5 từ là qua ải.

Ở màn hình ngang, có chữ bị khối phía trước chắn, phải dời khối đó trước. Ở màn hình dọc, khối nào cũng lấy được.

### Thách đấu với phù thủy

- Ôn 20 từ của 4 ải trước, chia 4 nhóm, mỗi nhóm 5 từ. Gợi ý chỉ có tranh.
- Qua một nhóm, phù thủy mất 1 HP. Qua cả 4 nhóm là thắng.
- Mỗi nhóm có 3 phút, tổng cộng 3 trái tim. Hết giờ hoặc hết tim là thua.
- Cứ 25 đến 35 giây phù thủy có thể giật một chữ. **Phải bấm vào cô ta 3 lần mới xếp chữ tiếp được.** Đồng hồ vẫn chạy.

### Ôn tập và từ của bạn

- **Từ hay sai:** xem số lần đúng, sai và tỷ lệ chính xác. Sau mỗi ải cũng hiện từ sai của ải đó.
- **Ôn từ sai:** tối đa 5 từ hay sai nhất. Đúng ngay lần đầu 2 lần liên tiếp thì từ rời danh sách.
- **Thêm từ ngữ:** kana (1 đến 6 chữ), kanji (không bắt buộc), cách đọc, nghĩa, ảnh JPG hoặc PNG tới 30 MB. Sửa và xóa trong "Từ của tôi".
- **Màn của tôi:** chọn tối đa 10 từ do bạn tự thêm để chơi.

Màn "Ôn từ sai" và "Màn của tôi" không tính vào tiến độ ải.

### Cài đặt trong game

Bấm biểu tượng bánh răng để chỉnh âm lượng nhạc nền, hiệu ứng và giọng đọc. Tiến độ được lưu tự động trên máy.

## Dành cho người phát triển

1. Cài Unity 6.6 (6000.6.9f1) bằng Unity Hub.
2. Chọn "Add project from disk", chọn thư mục `kotoba-quest-unity`.
3. Mở `Assets/Scenes/KotobaQuest.unity` rồi bấm Play.

Tạo file phát hành bằng menu **Kotoba Quest → Xuất bản tải** trong Unity.

Tài liệu yêu cầu: [tiếng Việt](docs/yeu-cau-group5.vi.md), [日本語](docs/要件定義書Group5.md). Giấy phép tài nguyên: [ThirdPartyNotices.md](kotoba-quest-unity/ThirdPartyNotices.md).
