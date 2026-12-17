# Thiết kế màn bằng Level Editor · Ferry Pop 5.2

Chọn **Ferry Pop → Design workspace** để mở bàn vẽ lớn trong Unity, hoặc **Ferry Pop → Level Editor** để đặt tab cạnh Scene. Nhấn **Shift+Space** khi trỏ vào tab để đổi giữa chế độ phóng to và bố cục thông thường. Khi cửa sổ hẹp, bảng vẽ và bộ giải nằm bên dưới lưới, cuộn xuống để xem. Hàng trên cùng sát phà. Chỉ những xe có đường trống tới hàng đó mới đi được.

## Chọn số chỗ và bố cục

Trong mục **Số chỗ trên phà** cạnh tên bến, chọn từ **3 đến 7**. Các ô trong bảng **Bộ giải** cập nhật ngay. Đổi số chỗ sẽ dừng phát lại và bỏ kết quả kiểm tra cũ. Nhấn **Kiểm tra** để tìm lời giải với sức chứa mới. Có thể hoàn tác hoặc làm lại từng lần đổi.

Màn mới mặc định có 7 chỗ. **Nhân bản** giữ sức chứa của màn gốc. **Lưu JSON** ghi số chỗ vào `trayCapacity`. Khi mở tệp cũ thiếu trường này, công cụ dùng 7 chỗ. Nếu tệp ghi số ngoài khoảng cho phép, hãy chọn lại một giá trị hợp lệ trước khi lưu.

**Chơi thử** cho thấy bố cục thật. Lưới có tối đa 4 hàng và 4 cột dùng boong Vườn Mây với cây xanh dọc hai bên. Từ 5 hàng hoặc 5 cột, boong mở rộng để xe có chỗ đi vòng. Các ô đỗ nằm giữa phà. Xe trên lưới, khi rẽ và khi đỗ dùng chung một kích thước trong từng màn. Với lưới lớn, bớt chỗ đỗ có thể tăng độ khó mà cỡ xe vẫn giữ nguyên vì xe còn phải vừa ô lưới.

## Tạo màn 6 mà vẫn giữ nguyên năm màn gốc

1. Bấm **+ Mới**. Công cụ chọn ID dương nhỏ nhất còn trống. Để bắt đầu từ một bố cục có sẵn, chọn tệp ở góc trái rồi bấm **Nhân bản**. Bản sao có ID riêng.
2. Nhập tên **Cảng Trăng** và hướng dẫn **Mở lối ở giữa để đón xe bên dưới**. Chọn **5** chỗ trên phà. Dùng các nút cạnh **Cột** và **Hàng** để đặt lưới 5 × 4.
3. Tô theo mẫu dưới đây. Ô trống dùng dấu chấm. Có thể kéo chuột trái để tô nhiều ô trong một lượt, kéo chuột phải để tẩy.
4. Bấm **Kiểm tra**. Mẫu có 12 xe, đủ 4 bộ ba và cần ít nhất 3 chỗ. Bấm **Lời giải** rồi **Chạy** để xem một cách thắng. Thanh trượt và các nút **Trước**, **Sau** cho phép xem lại từng lượt.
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

Trước khi tẩy, mỗi mẫu có 12 xe và một đường thắng 12 lượt. Chữ S cần ít nhất 3 chỗ, Vòng đảo cần ít nhất 4. Thử đặt Vòng đảo ở 3 chỗ rồi bấm **Kiểm tra**. Kết quả sẽ là **Vô nghiệm**. Tăng lên 4 chỗ rồi dùng **Kiểm tra → Lời giải → Chạy** để thấy cách tận dụng chỗ cuối. Bấm **Chơi thử** để giữ nguyên danh sách năm màn.

## Đọc kết quả kiểm tra

- **Số màu đỏ ở bảng vẽ** báo số xe của màu đó chưa chia hết cho 3. ID phải là số nguyên dương duy nhất, tên bến không được trống, bàn phải là hình chữ nhật tối đa 7 × 7. Mỗi màn cần ít nhất một bộ ba.
- **Có lời giải** cho biết đã tìm được đường thắng. Bộ giải dùng chung luật trong [Puzzle](../Assets/Core/Puzzle.cs). Ô viền vàng là xe sẽ đi tiếp, các ô viền xanh chỉ đường ra. Khi xem lời giải, xe trên lưới và hàng chờ trong bảng bộ giải dùng chung kích thước, đèn pha hướng về mép trên. Hàng và cột trên cửa sổ đếm từ 1. Các chỉ số ô in trong Console của công cụ dòng lệnh đếm từ 0.
- **Trên phà** cho biết số xe còn chờ sau khi xóa bộ ba trên tổng sức chứa. Con số chuyển vàng khi còn đúng một chỗ. Lúc này xe tiếp theo phải hoàn thành một bộ ba.
- **Cần ít nhất … chỗ** là sức chứa nhỏ nhất đã chứng minh đủ để thắng. Con số này tính cả xe sắp lên phà. Ví dụ, nếu cách thắng tiết kiệm nhất có lúc để lại 4 xe chờ thì phà cần ít nhất 5 chỗ. Dấu gạch ngang cho biết bộ giải đã tìm được cách thắng nhưng hết ngân sách khi thử chứng minh mức tối thiểu.
- **Vô nghiệm** nghĩa là đã duyệt hết các trạng thái có thể tới với sức chứa đang chọn mà không thắng. Thử tăng số chỗ hoặc mở thêm lối. Với lưới hai hàng `###` và `RRR`, cả ba cửa đều bị chặn nên tăng số chỗ cũng không giúp được.
- **Chưa kết luận** nghĩa là đã dùng hết 300.000 trạng thái trước khi chứng minh được có hay không có lời giải. Hãy thử mở thêm đường hoặc giảm số nhánh. Cần có ít nhất một lời giải để lưu hoặc chơi thử.

## An toàn khi chỉnh sửa

Cửa sổ luôn chỉnh bản sao trong bộ nhớ. Chọn lại tên tệp ở góc trái để nạp lại từ đĩa. Nếu đổi màn khi còn thay đổi chưa lưu, cửa sổ sẽ hỏi trước khi bỏ bản nháp. Khi chỉnh trực tiếp một màn đã nạp, **Lưu JSON** ghi vào đúng tệp đó và giữ nguyên GUID, kể cả khi đổi ID. Để tạo tệp khác, dùng **Nhân bản**. Nếu tệp đã bị sửa bên ngoài kể từ lần tải, thao tác lưu bị chặn để tránh ghi đè.

Dùng **Ferry Pop → Tests → Level Editor** để kiểm tra sức chứa 3–7, tệp cũ, số chỗ sai và trường hợp ghép ở chỗ cuối. Bộ kiểm thử còn kiểm tra mẫu vật cản, thao tác xoay, tẩy, giới hạn lưới, cách ghép khối, đọc và ghi UTF-8 trong thư mục tạm, phát hiện trùng ID, bảo vệ tệp đã đổi, mẫu màn 6 và phát lại từng bước của chiến dịch. [Thiết kế và kiểm tra màn](Levels.md) giải thích thuật toán và cách chạy kiểm thử bằng .NET.
