# Kotoba Quest（ことばクエスト）— Unity 2D

Game nhìn hình và ghép từ vựng tiếng Nhật. Dự án này dùng Unity 6.6 và C#.

## Mở và chơi

1. Cài Unity Hub và Unity Editor 6.6 (6000.6.9f1).
2. Trong Unity Hub, chọn **Add → Add project from disk** và chọn chính thư mục `kotoba-quest-unity`, nơi có `Assets`, `Packages` và `ProjectSettings`.
3. Mở scene `Assets/Scenes/KotobaQuest.unity` rồi bấm **Play**. Giao diện được tạo lúc chơi nên scene có thể trông trống khi chưa bấm Play.

## Luật chơi

- **Ải phiêu lưu:** 6 hình trái cây kèm cách đọc bằng chữ Latin.
- **Ải thách đấu:** dùng lại 6 từ theo thứ tự ngẫu nhiên và chỉ hiện hình. Điểm là số từ ghép đúng ngay lần thử đầu.
- Giữ và kéo chữ từ khay vào hàng đáp án để điền ô trống đầu tiên. Kéo giữa hai ô để đổi chỗ hoặc kéo về khay để bỏ. Bạn cũng có thể chạm hoặc bấm vào chữ.
- Có âm thanh khi kéo, đặt, kiểm tra, chuyển câu và hiệu ứng rung hoặc pháo giấy. Nút âm thanh lưu cài đặt trên thiết bị.

## Xuất bản

Trong **File → Build Profiles**, chọn nền tảng mong muốn và cài mô-đun tương ứng trong Unity Hub. Khi muốn chia sẻ bằng link, chọn **Web**, xuất thư mục build và đưa thư mục đó lên hosting dành cho tệp web. Unity không cần PHP để chạy bản này. Scene KotobaQuest đã được thêm vào danh sách build.

Hình minh họa và phông chữ được ghi nguồn trong `Assets/StreamingAssets/Art-Credits.txt`.
