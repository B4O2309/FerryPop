# Kiểm thử bản Cảng Mây 5.5

Ngày 18/12/2026, Unity 6000.3.12f1, Chrome trên Windows. Các lượt chơi được điều khiển tự động bằng Playwright. Kết quả dưới đây không thay thế cho việc thử trên thiết bị di động thật.

## Unity Editor

- So với bản 5.4 tại `558356b`, cả năm tệp JSON giữ nguyên. Không có ô nào được tô `X`. Đối chiếu hai lần chạy bộ giải trong Unity cho thấy cả 114 chỉ số ô trùng khớp theo thứ tự. Số chỗ lần lượt là 5, 5, 6, 7, 7. Đã kiểm tra 25 tổ hợp màn và số chỗ bằng mã C# của dự án. 15 trường hợp có lời giải và 10 trường hợp không đủ chỗ. Số chỗ tối thiểu để thắng lần lượt là 3, 4, 5, 6, 7.
- **Ferry Pop → Tests → Level Editor** kiểm tra ID trùng, chống ghi đè tệp đã thay đổi, đọc lại tiếng Việt, màn vô nghiệm, sức chứa 3–7, tệp cũ thiếu trường sức chứa, giá trị sai 0, 2, 8, mẫu màn 6 trong thư mục tạm và phát lại 114 lượt. Không thêm màn 6 vào trò chơi.
- Thử đóng hai thanh dọc và một đảo 3 × 2. Kiểm tra đúng ba cụm, hai cửa và không có ô chồng nhau. Xoay chữ L, chữ U, tẩy ô giữa, tô lặp, đặt vượt biên và đọc lại JSON. Thử cả trường hợp giữ xe nằm trong lòng chữ U. Kiểm tra mọi kích thước khối đặc từ 1 × 1 tới 7 × 7.
- **Ferry Pop → Tests → Deck paths** kiểm tra bán kính bằng 0, đoạn thẳng, điểm trùng, hai góc liên tiếp và đích lệch 4 đơn vị. Kiểm tra hướng, tốc độ theo quãng đường và điểm đầu cuối.
- **Ferry Pop → Tests → Fleet** dựng lại từng màn sau một lượt đi, so kích thước thật của xe trên lưới và phà ở cả 25 tổ hợp. Đếm đúng số chỗ đang bật, kiểm tra tâm hàng đỗ, hình boong và vùng chạm ở vị trí xe. Hướng đầu xe phải khớp chiều di chuyển đo từ hai vị trí lân cận trên đoạn thẳng, góc cua và đường vào ô lệch nhẹ.
- **Ferry Pop → Tests → Prefab links** chạy trước khi build. Đã kiểm tra hình boong phà, vùng UV của năm loại vật cản, các liên kết của HUD, sáu vùng ảnh xe trên cùng một tệp, hai trục cánh quạt độc lập, bảy điểm đặt xe trên phà, script và font trong 16 prefab.
- Ở bản 4.0, cả lần chạy đầu và lần chạy lại gặp lỗi `IOException` ở `File.Replace` trên tệp JSON tạm. Bổ sung tối đa ba lần thử lại, chờ lần lượt 30, 60 và 120 mili giây, mỗi lần đều so sánh nội dung với bản ban đầu. Bộ kiểm thử đã chạy qua cả trường hợp ghi thành công và trường hợp từ chối ghi đè tệp có thay đổi.
- Dựng WebGL trong bản sao dự án để tránh xung đột với Unity Editor. Đối chiếu các tệp thuộc `Assets`, `Packages` và `ProjectSettings` của dự án với bản dựng bằng SHA-256. Tất cả trùng khớp. Mã tạm dùng để bố trí các prefab không cần thiết để mở, chỉnh sửa hay dựng lại game.

## Viền bản đồ

- Thân phà dùng duy nhất một đối tượng `Hull`. Trong các màn có viền, kiểm tra material `FerryPop/Cloud Hull`, ảnh bề mặt và thuộc tính bỏ qua thao tác chạm. Xác nhận các màn không còn đối tượng `Deck perimeter` riêng.
- Đối chiếu ảnh WebGL của năm màn với phiên bản trước. Kiểm tra hai dải đỏ qua điểm nối trái và phải, phần mạn cong dưới buồng lái và vùng từ hàng xe cuối đến đáy phà. Mép trong có một vùng bóng tiếp xúc, không còn đường bóng thứ hai ở đáy.

- **Level Editor** thử cọ viền, cọ xe và vật cản ở ô trùng nhau, thử tách mảng viền khỏi mép, chặn nốt cửa cuối, thay kích thước, kiểm tra JSON và phát lại các bước ra khỏi một cửa.
- **Fleet** kiểm tra mức lề tối đa, lề lệch hai bên, kích thước xe và tâm ô chạm. Với cả năm màn chính và hai mẫu, kiểm tra vị trí trên các đường cong mỗi 2 đơn vị canvas từ lúc rời ô đến khi ra khỏi lưới. Không có tâm xe nào đi vào ô viền hoặc khối chắn.
- **Bản thử riêng trên WebGL 5.5** có [Cổng Mây](SingleGate.png) và [Cánh Buồm Đôi](TwinGates.png). Chạm cả 8 và 12 ô viền rồi kiểm tra hàng đỗ vẫn trống. Giữ xe để xem đường gợi ý, thả xe, đo phần sơn trước và sau khi đỗ. Phát lại lần lượt 15 và 27 nước đều thắng. Hai bản nháp nằm ngoài bộ năm màn chơi chính.

## Bản WebGL 5.5

| Phép thử | Kết quả quan sát |
| --- | --- |
| Mở tệp HTML trực tiếp từ ổ đĩa | Hiện Màn 1 (Bến Nắng), có đủ 9 xe, 5 chỗ trống, chữ tiếng Việt và âm thanh sau tương tác. |
| Phát lại từng lời giải bằng chuột | Nhận trạng thái thắng sau 9, 15, 21, 30 và 39 lượt. Tổng cộng 114 xe và 38 bộ ba. |
| Giải nén gói web và chạy máy chủ cục bộ | Chrome ở khung 390 × 844 nhận thao tác cảm ứng, mở được danh sách màn, đi lượt đầu và hoàn tác ở cả năm màn. |
| Chạm ngoài lưới | Mỗi màn thử chạm vào viền trái, phải, dưới và khoảng trống trước cửa lên phà. Sau 20 lần chạm, không xe nào bị chọn nhầm. |
| Chạm xe bị chắn | [Các số trên xe](Blockers.png) gợi ý thứ tự dọn đường từ cổng vào. Kiểm tra đường ít xe nhất, đi vòng, chặn bởi vật cản và lối đã mở trong `Tools/Check`. |
| So xe trước và sau khi đỗ | Đo xe đầu tiên trong [cả năm màn](Campaign.png). Unity kiểm tra khung xe với sai số cho phép dưới 0,01 đơn vị canvas. Trên ảnh chụp ở 540 × 960 và 390 × 844, phần sơn đo theo ngưỡng màu chênh lệch tối đa 1 pixel theo mỗi chiều. |
| [Cầu Gió](WindBridge.png) | Lưới 4 × 4 có 15 xe, chừa một ô trống. Hàng cuối nằm trong đường bo của phà. Xe và ô đỗ dùng cùng tỉ lệ như màn 1. |
| Giữ xe rồi kéo ra ngoài | Màn 1 dùng cảm ứng mô phỏng. Vùng đo trên vệt mây có 294 pixel trắng khi giữ và 0 khi hủy. Không có xe lên phà. Gợi ý sau đó hiện đường màu vàng. |
| Màn 1, chạm 0, 1, 3, 4 rồi chọn ô 5 | Phà đầy 5 chỗ. Hoàn tác về 4 xe, chọn ô 2 để ghép đỏ, còn 2 xe chờ. |
| Màn 3, chạm 0, 1, 3, 6, 8 rồi chọn ô 4 | Phà đầy 6 chỗ. Hoàn tác về 5 xe, chọn ô 13 để ghép vàng, còn 3 xe chờ. |
| Màn 5, chạm ô 1, 5, 8, 12, 15, 22, 16 theo chỉ số từ 0 | Bảy xe chờ, không có bộ ba. Hiện Kẹt bến. Hoàn tác trả lại 6 xe chờ, chơi lại trả về 39 xe trên bãi. |
| Cùng 6 lượt đầu nhưng chọn ô 29 ở lượt thứ 7 | Bộ xanh lá rời phà. Ván tiếp tục với 4 xe chờ. |
| Sau 7 lượt trên, giữ xe lam ô 19 | [Hai lối ra](Boarding.png) đều thông. Vệt mây dẫn qua các ô 12 và 5 rồi dừng ở khoảng trống dưới bảy chỗ đỗ. Xe đỏ đứng yên cho tới khi thả xe lam. |
| Đưa xe lam lên phà rồi giữ xe cam ô 18 | [Vệt mây của xe cam](OrangeTurn.png) rẽ phải qua 19, 12, 5. Xe tự vào chỗ thứ 6 sau khi thả tay. [Ảnh giữa lượt đi](Corner.png) cho thấy đầu xe xoay sang phải để vào cột trống, đèn hậu và vệt mây ở phía sau. Hoàn tác hai lần đưa xe lam về chỗ, chặn xe cam như cũ. |
| [Khoang dọc](Tower.png) và [khoang ngang](Boarding.png) | So ảnh màn 4 và 5 sau khi tách hai phiên bản. Hai cửa màn 5 vẫn ở cột 2 và 6. |
| Clip bo cua, ghi ở bản 5.5 | Giữ tốc độ chơi thật, 20,73 giây. Thử xe cam khi bị chặn, mở cửa bên phải, đưa xe qua cửa, hoàn tác rồi dùng cửa trái. |
| Video demo 5 màn, ghi ở bản 5.5 | Bản ghi canvas và âm thanh trò chơi được phát ở tốc độ 1,522×, dài 59,51 giây. 720 × 1280, 30 hình/giây. |

Khi khởi động trong Chrome, Unity báo truy vấn độ dài âm thanh trong lúc tải mẫu. Đã kiểm tra tín hiệu âm thanh trong lúc chơi, khi tắt tiếng và sau khi bật lại. Đỉnh đo sau mã hóa video 5 màn là −3,4 dB. Sau lần chạm đầu không có đoạn nào dưới −55 dB kéo dài từ 0,2 giây trở lên. Không có ngoại lệ C# làm gián đoạn 5 màn.

Hai mẫu trong [hướng dẫn vẽ màn](LevelEditor.md) được kiểm tra riêng bằng `Tools/Check` trong thư mục tạm. Lối chữ S và vòng đảo đều có lời giải 12 lượt, lần lượt cần 2 và 3 chỗ chờ. Các ví dụ này không nằm trong `Resources/Levels`.

## Kiểm tra sau khi sửa màn

1. Chọn **Ferry Pop → Check all levels**. Với màn vô nghiệm hoặc hết giới hạn tìm kiếm, kiểm tra riêng bằng công cụ trong [hướng dẫn màn](Levels.md).
2. Dùng lệnh `dotnet run --project Tools/Check -c Release -- --simulate`. Kiểm tra mức chờ tối thiểu và hai tỉ lệ thắng mô phỏng, sau đó tự chơi để đánh giá cảm giác.
3. Dùng **Ferry Pop → Build WebGL**, chạy lại `node Tools/pack.cjs`. Thử cả nhánh thua và nhánh thắng khi còn một chỗ.
4. Để kiểm tra phân trang, thêm tệp màn 6 theo ví dụ trong tài liệu, mở lại Play và chọn **Chọn bến → Sau**. Nếu phát hành, build lại để nhúng dữ liệu mới.
