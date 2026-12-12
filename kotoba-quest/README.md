# Kotoba Quest（ことばクエスト）

Game web học từ vựng tiếng Nhật bằng cách nhìn hình và xếp chữ. Bản đầu gồm 6 từ về trái cây.

- **Ải phiêu lưu** cho xem hình và cách đọc bằng chữ Latin. Thả chữ từ khay vào hàng đáp án, hoặc chạm vào chữ, để điền ô trống tiếp theo từ trái sang phải. Kéo giữa hai ô để đổi chỗ hoặc kéo chữ về khay để bỏ.
- Hiệu ứng âm thanh dùng âm tổng hợp trong trình duyệt. Nút **Âm thanh** lưu lựa chọn bật hoặc tắt trên thiết bị.
- **Ải thách đấu** dùng lại các từ vừa học theo thứ tự ngẫu nhiên và ẩn cách đọc. Điểm tính theo số từ ghép đúng ngay lần thử đầu tiên.
- Tiến độ nằm trong phiên PHP của mỗi người. Bản này không cần tài khoản hay cơ sở dữ liệu.

## Chạy trên máy

Cần PHP 8 trở lên và trình duyệt bật JavaScript. Từ thư mục `kotoba-quest`, chạy:

```sh
php -S localhost:8000 -t public
```

Mở [localhost:8000](http://localhost:8000). Đường dẫn này chỉ dùng để chạy thử trên máy.

## Đưa lên hosting PHP

Tải toàn bộ nội dung thư mục `public` lên thư mục web của hosting, ví dụ `public_html/kotoba-quest/`. Giữ ba tệp `index.php`, `style.css` và `game.js` chung một thư mục. Mở đường dẫn HTTPS của thư mục đó, ví dụ `https://ten-mien-cua-ban/kotoba-quest/`, rồi gửi đường dẫn cho người chơi. Hosting cần hỗ trợ phiên PHP.

## Thêm từ vựng

Chỉnh danh sách `$words` ở đầu `public/index.php`. Mỗi mục gồm hình gợi ý (`glyph`), đáp án kana (`answer`), cách đọc Latin (`reading`), nghĩa tiếng Việt (`meaning`) và các chữ gây nhiễu (`extra`). Các chữ trong đáp án, kể cả chữ lặp như hai chữ ナ trong バナナ, được tạo thành các ô chữ riêng.
