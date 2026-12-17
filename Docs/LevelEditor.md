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
| 7 | Vật cản, giữ mẫu đang chọn | # |
| 8 | Tẩy | . |

Khi con trỏ nằm ngoài ô nhập chữ, dùng **Ctrl+Z** để hoàn tác, **Ctrl+Y** hoặc **Ctrl+Shift+Z** để làm lại, **Ctrl+S** để lưu và **Esc** để thoát xem lời giải. Trên macOS dùng phím Command. Mỗi nét kéo là một bước hoàn tác. Thu nhỏ lưới giữ góc trên bên trái và cắt phần thừa. Có thể hoàn tác thay đổi kích thước hoặc xóa lưới.

## Chia lối trên boong bằng vật cản

Chọn một mẫu ngay dưới bảng màu. Mẫu đã chọn trở thành cọ **Vật cản**. Dùng các nút **−** và **+** để chỉnh kích thước. Nút **Xoay 90°** hoặc phím **R** xoay cọ theo chiều kim đồng hồ. Tiêu đề cạnh nút xoay cho biết số cột × số hàng sau khi xoay.

| Mẫu | Kích thước trước khi xoay | Cách dùng |
| --- | --- | --- |
| **1 ô** | 1 × 1 | Kéo để ghép một cụm tự do hoặc sửa một ô. |
| **Thanh** | Dài 2–7 ô | Đặt hai thanh so le để tạo lối chữ S. Xoay để đặt dọc. |
| **Đảo** | Dài 2–7 ô, sâu 2–7 ô | Đặt giữa boong, chừa khoảng trống xung quanh để rẽ hai bên. |
| **Chữ L** | Dài 2–7 ô, sâu 2–7 ô | Tạo một góc khuất. Chừa xe và ô trống trong lòng chữ L. |
| **Chữ U** | Dài 3–7 ô, sâu 2–7 ô | Tạo ngõ cụt. Xoay để đổi hướng miệng ngõ. |

Con trỏ đặt tại góc trên trái của khung bao mẫu. Di chuột để xem các ô sắp thay đổi. Viền xanh đánh dấu vị trí đặt, viền vàng báo xe sẽ bị thay, viền đỏ báo vượt lưới. Mẫu vượt lưới sẽ không được đặt. Nhấp trái để đóng một mẫu hoặc kéo để tô liên tục. Chuột phải luôn tẩy từng ô, kể cả khi đang chọn một mẫu lớn.

**Thử bố cục hai cửa của màn 5.** Trên lưới 7 × 7, đặt **Thanh** dài 2 ô theo chiều dọc tại hàng 1, cột 1 và cột 7. Đặt **Đảo** dài 3 ô, sâu 2 ô tại hàng 1, cột 3. Hai hàng đầu cùng có dạng `#.###.#`. Xe sẽ đi được qua hai cửa ở cột 2 và cột 6 khi các ô đó trống.

JSON chỉ lưu `#` cho các ô bị chắn. Khi vẽ, xem lời giải và chạy game, các ô liền nhau được ghép thành từng khối chữ nhật. Hai lần đặt liền nhau có thể tạo thành một khối lớn. Tẩy một ô có thể tách khối hoặc mở thêm lối, không cần chỉnh prefab. Sau khi sửa, bấm **Kiểm tra** để xác nhận số xe từng màu và khả năng giải màn.

## Thử hai lối khác bằng cùng bộ cọ

Hai sơ đồ này chỉ là mẫu trong hướng dẫn. Để thử, bấm **+ Mới**, chỉnh lưới 7 × 7 rồi tô theo một trong hai cột dưới đây. Mỗi dòng là một hàng tính từ trên xuống. Dấu chấm là ô trống.

```text
Chữ S         Vòng đảo
.......       ###.###
######.       .R...B.
.......       ..###..
.######       ..###..
......R       .Y...G.
R.B.Y.G       B..R..Y
YBGRYBG       G.BRG.Y
```

- **Chữ S** dùng hai thanh ngang dài 6 ô. Đặt thanh trên ở hàng 2, cột 1 và thanh dưới ở hàng 4, cột 2. Giữ xe đỏ ngoài cùng bên phải ở hàng 5 khi chơi thử. Xe phải đi qua cửa trái trước rồi mới vòng sang phải.
- **Vòng đảo** dùng một đảo 3 × 2 tại hàng 3, cột 3 và hai thanh dài 3 ở hàng trên cùng. Hai lối quanh đảo cùng đổ về cửa ở cột 4. Thử tẩy một ô ở đầu thanh để quan sát cửa ra thay đổi.

Trước khi tẩy, mỗi mẫu có 12 xe và bộ giải tìm được lời giải 12 lượt. Mức chờ tối thiểu của chữ S là 2, của vòng đảo là 3. Dùng **Kiểm tra → Lời giải → Chạy** để đối chiếu. Bấm **Chơi thử** thay cho **Lưu JSON** nếu muốn giữ nguyên danh sách năm màn.

## Đọc kết quả kiểm tra

- **Số màu đỏ ở bảng vẽ** báo số xe của màu đó chưa chia hết cho 3. ID phải là số nguyên dương duy nhất, tên bến không được trống, bàn phải là hình chữ nhật tối đa 7 × 7. Mỗi màn cần ít nhất một bộ ba.
- **Có lời giải** cho biết đã tìm được đường thắng. Bộ giải dùng chung luật trong [Puzzle](../Assets/Core/Puzzle.cs). Ô viền vàng là xe sẽ đi tiếp, các ô viền xanh chỉ đường ra. Khi xem lời giải, xe trên lưới và hàng chờ trong bảng bộ giải dùng chung kích thước, đèn pha hướng về mép trên. Hàng và cột trên cửa sổ đếm từ 1. Các chỉ số ô in trong Console của công cụ dòng lệnh đếm từ 0.
- **Chờ tối thiểu lúc đông nhất** là mức thấp nhất có thể đạt được khi đếm số xe còn trên phà sau mỗi lần ghép. Bộ giải tìm một đường thắng rồi thử giới hạn từ 2 đến 5. Nếu các giới hạn thấp đều vô nghiệm, mức tối thiểu là 6. Dấu gạch ngang xuất hiện khi một lượt tìm giới hạn dùng hết ngân sách mà chưa chứng minh được mức thấp nhất.
- **Vô nghiệm** nghĩa là đã duyệt hết các trạng thái có thể tới mà không thắng. Thử lưới hai hàng `###` và `RRR` để kiểm tra trường hợp đủ ba xe nhưng cả ba cửa đều bị chặn.
- **Chưa kết luận** nghĩa là đã dùng hết 300.000 trạng thái trước khi chứng minh được có hay không có lời giải. Hãy thử mở thêm đường hoặc giảm số nhánh. Cần có ít nhất một lời giải để lưu hoặc chơi thử.

## An toàn khi chỉnh sửa

Cửa sổ luôn chỉnh bản sao trong bộ nhớ. Chọn lại tên tệp ở góc trái để nạp lại từ đĩa. Nếu đổi màn khi còn thay đổi chưa lưu, cửa sổ sẽ hỏi trước khi bỏ bản nháp. Khi chỉnh trực tiếp một màn đã nạp, **Lưu JSON** ghi vào đúng tệp đó và giữ nguyên GUID, kể cả khi đổi ID. Để tạo tệp khác, dùng **Nhân bản**. Nếu tệp đã bị sửa bên ngoài kể từ lần tải, thao tác lưu bị chặn để tránh ghi đè.

Dùng **Ferry Pop → Tests → Level Editor** để kiểm tra mẫu vật cản, thao tác xoay, tẩy, giới hạn lưới, cách ghép khối, đọc và ghi UTF-8 trong thư mục tạm, phát hiện trùng ID, bảo vệ tệp đã đổi, kiểm tra mẫu màn 6 và phát lại từng bước của chiến dịch. [Thiết kế và kiểm tra màn](Levels.md) giải thích thuật toán và cách chạy kiểm thử bằng .NET.
