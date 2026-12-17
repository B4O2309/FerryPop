# Thiết kế màn bằng Level Editor

Chọn **Ferry Pop → Design workspace** để mở bàn vẽ lớn trong Unity, hoặc **Ferry Pop → Level Editor** để đặt tab cạnh Scene. Nhấn **Shift+Space** khi trỏ vào tab để đổi giữa chế độ phóng to và bố cục thông thường. Khi cửa sổ hẹp, bảng vẽ và bộ giải nằm bên dưới lưới, cuộn xuống để xem. Hàng trên cùng sát phà. Chỉ những xe có đường trống tới hàng đó mới đi được.

## Tạo màn 6 mà vẫn giữ nguyên năm màn gốc

1. Bấm **+ Mới**. Công cụ chọn ID dương nhỏ nhất còn trống. Để bắt đầu từ một bố cục có sẵn, chọn tệp ở góc trái rồi bấm **Nhân bản**. Bản sao có ID riêng.
2. Nhập tên **Cảng Trăng** và hướng dẫn **Mở lối ở giữa để đón xe bên dưới**. Dùng các nút cạnh **Cột** và **Hàng** để đặt lưới 5 × 4.
3. Tô theo mẫu dưới đây. Ô trống dùng dấu chấm. Có thể kéo chuột trái để tô nhiều ô trong một lượt, kéo chuột phải để tẩy.
4. Bấm **Kiểm tra**. Mẫu có 12 xe, đủ 4 bộ ba. Bấm **Lời giải** rồi **Chạy** để xem một cách thắng. Thanh trượt và các nút **Trước**, **Sau** cho phép xem lại từng lượt.
5. Bấm **Chơi thử** để chạy bản nháp trong scene Harbor. Game View hiện chữ **Thử** kèm ID của màn. Khi dừng Play, Unity trở về bàn vẽ. Dữ liệu thử nằm tạm trong phiên Unity. Thắng ở chế độ này không ghi sao và bản nháp không ghi đè JSON trên đĩa.
6. Bấm **Lưu JSON** khi muốn thêm màn vào trò chơi. Với năm màn gốc, tệp mới là `Assets/Resources/Levels/06.json`. Mở lại Play bình thường và chọn **Chọn bến → Sau**. Xuất lại WebGL để đưa màn mới vào bản chơi ngoài Unity.

```text
BB#YR
G...B
YRGYG
##R##
```

| Phím | Cọ | Ký hiệu JSON |
| --- | --- | --- |
| 1 | Đỏ | R |
| 2 | Lam | B |
| 3 | Vàng | Y |
| 4 | Lục | G |
| 5 | Tím | P |
| 6 | Cam | O |
| 7 | Thùng chắn đường | # |
| 8 | Tẩy | . |

Khi con trỏ nằm ngoài ô nhập chữ, dùng **Ctrl+Z** để hoàn tác, **Ctrl+Y** hoặc **Ctrl+Shift+Z** để làm lại, **Ctrl+S** để lưu và **Esc** để thoát xem lời giải. Trên macOS dùng phím Command. Mỗi nét kéo là một bước hoàn tác. Thu nhỏ lưới giữ góc trên bên trái và cắt phần thừa. Có thể hoàn tác thay đổi kích thước hoặc xóa lưới.

## Đọc kết quả kiểm tra

- **Số màu đỏ ở bảng vẽ** báo số xe của màu đó chưa chia hết cho 3. ID phải là số nguyên dương duy nhất, tên bến không được trống, bàn phải là hình chữ nhật tối đa 7 × 7. Mỗi màn cần ít nhất một bộ ba.
- **Có lời giải** cho biết đã tìm được đường thắng. Bộ giải dùng chung luật trong [Puzzle](../Assets/Core/Puzzle.cs). Ô viền vàng là xe sẽ đi tiếp, các ô viền xanh chỉ đường ra. Hàng và cột trên cửa sổ đếm từ 1. Các chỉ số ô in trong Console của công cụ dòng lệnh đếm từ 0.
- **Chờ tối thiểu lúc đông nhất** là mức thấp nhất có thể đạt được khi đếm số xe còn trên phà sau mỗi lần ghép. Bộ giải tìm một đường thắng rồi thử giới hạn từ 2 đến 5. Nếu các giới hạn thấp đều vô nghiệm, mức tối thiểu là 6. Dấu gạch ngang xuất hiện khi một lượt tìm giới hạn dùng hết ngân sách mà chưa chứng minh được mức thấp nhất.
- **Vô nghiệm** nghĩa là đã duyệt hết các trạng thái có thể tới mà không thắng. Thử lưới hai hàng `###` và `RRR` để kiểm tra trường hợp đủ ba xe nhưng cả ba cửa đều bị chặn.
- **Chưa kết luận** nghĩa là đã dùng hết 300.000 trạng thái trước khi chứng minh được có hay không có lời giải. Hãy thử mở thêm đường hoặc giảm số nhánh. Cần có ít nhất một lời giải để lưu hoặc chơi thử.

## An toàn khi chỉnh sửa

Cửa sổ luôn chỉnh bản sao trong bộ nhớ. Chọn lại tên tệp ở góc trái để nạp lại từ đĩa. Nếu đổi màn khi còn thay đổi chưa lưu, cửa sổ sẽ hỏi trước khi bỏ bản nháp. Khi chỉnh trực tiếp một màn đã nạp, **Lưu JSON** ghi vào đúng tệp đó và giữ nguyên GUID, kể cả khi đổi ID. Để tạo tệp khác, dùng **Nhân bản**. Nếu tệp đã bị sửa bên ngoài kể từ lần tải, thao tác lưu bị chặn để tránh ghi đè.

Dùng **Ferry Pop → Tests → Level Editor** để kiểm tra việc đọc và ghi UTF-8 trong thư mục tạm, phát hiện trùng ID, bảo vệ tệp đã đổi, kiểm tra mẫu màn 6 và phát lại từng bước của chiến dịch. [Thiết kế và kiểm tra màn](Levels.md) giải thích thuật toán và cách chạy kiểm thử bằng .NET.
