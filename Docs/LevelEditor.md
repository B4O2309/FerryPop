# Thiết kế màn bằng Level Editor · Ferry Pop 7.1

**[Kho booster chung](#kho-booster-chung)** · **[Vẽ viền bản đồ](#vẽ-viền-bản-đồ)** · [Cấu hình viền trong JSON](Levels.md#cấu-hình-viền-trong-json) · [Vẽ vật cản](#chia-lối-trên-boong-bằng-vật-cản)

Chọn **Ferry Pop → Design workspace** để mở bàn vẽ lớn trong Unity, hoặc **Ferry Pop → Level Editor** để đặt tab cạnh Scene. Nhấn **Shift+Space** khi trỏ vào tab để đổi giữa chế độ phóng to và bố cục thông thường. Khi cửa sổ hẹp, bảng vẽ và bộ giải nằm bên dưới lưới, cuộn xuống để xem. Hàng trên cùng sát phà. Chỉ những xe có đường trống tới hàng đó mới đi được.

## Vẽ viền bản đồ

Nhấn **V** hoặc chọn **Viền bản đồ** cạnh **Xe và vật cản**. Dùng thanh trượt để chỉnh bề rộng mép boong. Dùng cọ để quy định ô nào xe được đi qua. Hai thao tác này có thể kết hợp trên cùng một màn.

### Cân bố cục mà vẫn giữ đường đi

Cả năm màn dùng chung nền Cảng Mây. Để thu gọn một lưới nhỏ hoặc nới rộng lưới đông xe, hãy chỉnh năm thanh trượt và giữ nguyên các ô trên bàn. Xem [thông số viền của từng màn](Levels.md#bố-cục-theo-kích-thước-lưới).

1. Mở **Bến Nắng**, nhấn **V**. Hai cạnh trái và phải cùng dày 22% một ô, gồm **Toàn viền** 16 và mỗi bên cộng 6. Phần kem chiếm thêm một số ô ở bốn góc do cọ viền tạo.
2. Thử giảm **Toàn viền** xuống 6. Các xe cách nhau xa hơn, cửa giữa vẫn rộng một ô. Giữ **Trái** và **Phải** bằng nhau để lưới nằm giữa boong. Tăng **Dưới** nếu muốn đẩy lưới lên gần phà hơn.
3. Bấm **Chơi thử** để xem tỉ lệ thật. Chạm xe đỏ đầu tiên rồi so cỡ xe trên phà với hai xe đỏ còn lại. Dừng Play và nhấn **Ctrl+Z** để hoàn tác lần chỉnh gần nhất. **Đặt lại** đưa cả năm thanh về 0 và xóa mọi ô viền đã tô.

### Chơi thử một mẫu

1. Bấm tên màn ở góc trên trái, mở **Mẫu viền** rồi chọn [Cổng Mây](../Assets/Editor/BorderExamples/06.json) hoặc [Cánh Buồm Đôi](../Assets/Editor/BorderExamples/07.json). Editor mở bản nháp với ID còn trống và chọn sẵn tab viền.
2. Bấm **Chơi thử**, giữ một xe có đường ra và quan sát vệt mây. Dừng Play để quay về bản nháp. Các mẫu nằm trong thư mục Editor nên vẫn chỉ có năm màn khi chơi bình thường.
3. Thay đổi một cạnh hoặc tô thêm viền, bấm **Kiểm tra → Lời giải → Chạy** để xem đường mới. Bấm **Lưu JSON** nếu muốn thêm bản nháp vào danh sách màn chơi. Tệp mẫu gốc vẫn được giữ nguyên.

| Mẫu | Bố cục | Thử thay đổi |
| --- | --- | --- |
| **Cổng Mây** | 5 × 5, 15 xe, 5 chỗ, một cửa ở cột 3 | Tẩy ô viền hàng 1, cột 2 để mở thêm một cửa ngay trên xe đỏ. Xem lại đường đi của xe này. |
| **Cánh Buồm Đôi** | 7 × 7, 27 xe, 7 chỗ, hai lối quanh khoang máy | Đổi **Phải** từ 14 về 0 để cân hai cạnh. Giữ nguyên các ô viền và so vị trí xe trước và sau khi chỉnh. |

### Chỉnh độ dày và giới hạn đường đi

| Thao tác | Kết quả |
| --- | --- |
| Kéo **Toàn viền** | Đặt độ dày chung cho bốn cạnh, từ 0 đến 50% cạnh một ô. Lưới co lại để vừa boong, số hàng và cột giữ nguyên. |
| Kéo **Trái**, **Phải**, **Trên**, **Dưới** | Cộng thêm 0–50% cho từng cạnh. Với **Toàn viền** 10 và **Trái** 25, cạnh trái dày 35% một ô. Mép trên chừa lối lên phà. |
| Chọn **Tô viền** rồi kéo từ mép vào ô trống | Các ô màu kem nối thành viền. Xe, vệt mây và bộ giải tránh các ô này. Tô một phần hàng đầu để thu hẹp cửa ra. Vạch xanh cho biết cửa còn mở. |
| Chọn **Tẩy viền** hoặc kéo chuột phải trong tab viền | Tẩy từ đầu nét ở trong lưới về phía mép. Nếu thao tác làm một mảng viền bị tách rời, editor giữ nguyên ô đó. |
| **Xóa nét** | Xóa các ô đã tô, giữ nguyên năm thanh trượt. |
| **Đặt lại** | Xóa các ô viền và đưa cả năm giá trị về 0. Xe và vật cản vẫn ở nguyên vị trí. |

Mỗi mảng viền phải nối ngang hoặc dọc tới ít nhất một mép lưới. Hai ô chỉ chạm góc chưa tạo thành một nét liền. Để đặt một đảo độc lập ở giữa, nhấn **7** để chuyển sang cọ vật cản. Muốn đổi một ô có xe hoặc vật cản thành viền, hãy dời hoặc tẩy nội dung ô trước. Cọ xe và mẫu vật cản cũng không thể đè lên viền.

Hãy chừa ít nhất một ô ở hàng trên cùng cho xe ra. Nếu vật cản chặn nốt cửa còn lại, **Kiểm tra** sẽ báo màn vô nghiệm. Khi chỉnh một màn đang có, dùng **Nhân bản** để thử các biến thể mà vẫn giữ tệp cũ.

**Ctrl+Z** hoàn tác một nét kéo hoặc một lần chỉnh thanh trượt. Khi mở rộng lưới, phần viền chạm cạnh phải hoặc cạnh dưới được nối tới mép mới. Thu lưới sẽ cắt lớp viền cùng các ô tương ứng. Editor hỏi trước nếu phần bị cắt có xe hoặc vật cản.

## Kho booster chung

Trong **Ferry Pop → Level Editor**, chọn bến rồi mở một trong ba tab dưới thông tin màn.

| Tab | Chỉnh gì | Cách lưu |
| --- | --- | --- |
| **Thưởng lần đầu** | Số lượt Hoàn tác, Tráo xe, Dự bị và Nam châm khi thắng bến đang chọn lần đầu. Đặt cả bốn về 0 để bỏ quà booster. | **Lưu JSON** ghi `firstClearRewards` vào tệp của bến đó, ví dụ [màn 4](../Assets/Resources/Levels/04.json). |
| **Kho chung** | Số lượt lúc bắt đầu chiến dịch. Mặc định là 3, 1, 1, 1 theo thứ tự trên. | **Lưu kho** ghi vào [BoosterStock.json](../Assets/Resources/BoosterStock.json). |
| **Hỗ trợ khi thua** | Nhấn **Đang bật** hoặc **Đang tắt** để đổi trạng thái chung cho mọi bến. Chỉnh ba mốc và số lượt của từng loại trong hai gói quà. | **Lưu kho** ghi cả thiết lập hỗ trợ và kho ban đầu. **Tải lại** nạp lại hai tab từ đĩa. |

Mỗi ô số lượng nhận giá trị từ 0 đến 99. Số dư sau khi cộng nhiều quà có thể lớn hơn 99. Ba mốc phải tăng dần từ 1 đến 99. Mặc định sau 2 lần thua sẽ có gợi ý đầu ván sau, sau 3 lần được 1 Hoàn tác và sau 5 lần được 1 Dự bị. Chỉ tính ván thua ở bến chưa thắng khi đã hết cả bốn loại. [Quy tắc nhận quà](Boosters.md#hỗ-trợ-khi-thua).

### Thử cấu hình

1. Chọn **Đảo Vẹt**. Ở **Thưởng lần đầu**, kiểm tra Dự bị và Nam châm đều là 1. Mở **Chơi thử** để thử màn nháp với tiến độ riêng. Bản thử dùng thiết lập kho đã lưu.
2. Để kiểm tra dữ liệu qua nhiều phiên, mở cảnh **Harbor** rồi nhấn **Play** bình thường. Trong Editor, **Kho chung → Đặt lại tiến độ** yêu cầu xác nhận trước khi xóa tiến độ chơi của dự án. Thao tác này giữ lựa chọn âm thanh và không ảnh hưởng bản web.
3. Khi chỉ chỉnh quà, màn đã nhận sẽ không phát quà lần nữa. Nếu đổi bố cục khiến mã nhận diện bến thay đổi, game tính đó là bố cục mới. Đổi số dư ban đầu sẽ điều chỉnh số lượt còn lại theo phần đã nhận và đã dùng. Xuất lại WebGL để áp dụng thay đổi trên web.

## Chọn số chỗ và bố cục

Trong mục **Số chỗ trên phà** cạnh tên bến, chọn từ **3 đến 7**. Số ô [Dự bị](Boosters.md) tự thay đổi theo số chỗ này. Màn vẫn cần có lời giải khi không dùng booster. Nếu bạn đặt xe ngay ở hàng đầu, bản chơi tự chừa khoảng trống trên lưới cho hàng dự bị. Khoảng này vẫn giữ nguyên sau khi di chuyển hoặc hoàn tác. Các ô trong bảng **Bộ giải** cập nhật ngay. Đổi số chỗ sẽ dừng phát lại và bỏ kết quả kiểm tra cũ. Nhấn **Kiểm tra** để tìm lời giải với sức chứa mới. Có thể hoàn tác hoặc làm lại từng lần đổi.

Màn mới mặc định có 7 chỗ. **Nhân bản** giữ sức chứa của màn gốc. **Lưu JSON** ghi số chỗ vào `trayCapacity`. Khi mở tệp cũ thiếu trường này, công cụ dùng 7 chỗ. Nếu tệp ghi số ngoài khoảng cho phép, hãy chọn lại một giá trị hợp lệ trước khi lưu.

Các ô đỗ nằm giữa phà. Xe trên lưới, khi rẽ và khi đỗ dùng chung một kích thước trong từng màn. Cỡ xe phải vừa cả ô lưới và chỗ đỗ. Nếu viền quá dày làm ô lưới hẹp lại, xe trên phà cũng có thể nhỏ đi. Với lưới lớn, bớt chỗ đỗ có thể tăng độ khó mà cỡ xe vẫn giữ nguyên.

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
| V | Đổi giữa **Xe và vật cản** và **Viền bản đồ** | `border.mask` dùng `X` hoặc `.` |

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

Con trỏ đặt tại góc trên trái của khung bao mẫu. Di chuột để xem các ô sắp thay đổi. Viền xanh đánh dấu vị trí đặt, viền vàng báo xe sẽ bị thay. Viền đỏ báo mẫu vượt lưới hoặc chạm ô viền. Cả mẫu sẽ được giữ lại trên cọ nếu có ô không đặt được. Nhấp trái để đặt một mẫu hoặc kéo để tô liên tục. Chuột phải luôn tẩy từng ô, kể cả khi đang chọn một mẫu lớn.

### Thử cửa giữa và hai nhánh của màn 5

1. Mở **Eo Song Đảo**, bấm **Nhân bản** để giữ nguyên màn gốc. Trong tab **Viền bản đồ**, kiểm tra hàng đầu. Ba ô màu kem bên trái và ba ô bên phải chừa đúng cột 4 cho xe đi qua.
2. Bấm **7**, dùng chuột phải tẩy ba ô chắn ở hàng 3, cột 3–5. Chọn **Thanh** dài 3 ô, nằm ngang. Đặt cọ ở hàng 3, cột 3 để khôi phục khối chắn. Thử **Kiểm tra** với 6 chỗ rồi 7 chỗ. Chỉ cấu hình 7 chỗ có lời giải.
3. Với 7 chỗ, chọn **Lời giải** rồi kéo thanh trượt tới lượt 6. Hàng đỗ có hai xe cam, hai tím, một lục và một đỏ. Xe cam tiếp theo ở hàng 4, cột 4 sẽ [đi vòng bên trái](OrangeTurn.png). Bấm **Sau** một lần để kiểm tra phà còn 4 xe.
4. Bấm **Vẽ tiếp**, nhấn **V** rồi nhấp chuột phải vào ô viền hàng 1, cột 6 rồi chạy **Kiểm tra** lại. Xe vàng ở ngay dưới có thêm đường ra riêng. Dùng **Chơi thử** để so sánh, sau đó dừng Play rồi **Ctrl+Z** nếu muốn khôi phục cửa cũ.

Xem [năm bố cục](Campaign.png) để đối chiếu số cửa, [các xe phải dời](Blockers.png) và [lượt ghép xe cam](Boarding.png) của màn 5.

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

Dùng **Ferry Pop → Tests → Level Editor** để kiểm tra cọ viền, độ dày từng cạnh, xung đột với xe và vật cản, đổi kích thước lưới và phát lại lời giải qua một cửa duy nhất. Bộ kiểm thử còn kiểm tra sức chứa 3–7, mẫu vật cản, xoay, tẩy, ghép khối, đọc và ghi UTF-8 trong thư mục tạm, phát hiện trùng ID, bảo vệ tệp đã đổi và phát lại từng bước của chiến dịch. [Thiết kế và kiểm tra màn](Levels.md) giải thích thuật toán và cách chạy kiểm thử bằng .NET.

Ô **Ghi chú thiết kế** lưu vào trường `tip` của JSON để người thiết kế ghi lại ý đồ màn chơi. Nội dung này không xuất hiện trên bàn chơi.

Khi thay đổi hai bến đầu, xem [điều kiện bật hướng dẫn](Levels.md#hướng-dẫn-hai-bến-đầu). Nếu đổi vị trí xe mẫu, hãy kiểm tra lại ví dụ trong `FirstVoyage.cs`.
