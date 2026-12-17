# Kiểm thử bản Cảng Mây 4.1

Ngày 17/12/2026, Unity 6000.3.12f1, Chrome trên Windows. Các lượt chơi được điều khiển tự động bằng Playwright. Kết quả dưới đây không thay thế cho việc thử trên thiết bị di động thật.

## Unity Editor

- Đối chiếu `Assets/Resources/Levels` với bản 4.0 tại `f9f2d8e` bằng Git. Năm tệp JSON giữ nguyên. `Puzzle.TryPlan` dự đoán lối đi, vị trí đỗ và kết quả ghép. Kiểm tra thao tác xem trước giữ nguyên trạng thái, sau đó so sánh với lượt đi thật. Bộ kiểm thử .NET xác nhận mức chờ tối thiểu 2, 3, 4, 5, 6.
- **Ferry Pop → Tests → Level Editor** kiểm tra ID trùng, chống ghi đè tệp đã thay đổi, đọc lại tiếng Việt, màn vô nghiệm, mẫu màn 6 trong thư mục tạm và phát lại 114 lượt. Không thêm màn 6 vào trò chơi.
- **Ferry Pop → Tests → Prefab links** chạy trước khi build. Đã kiểm tra các liên kết của HUD, sáu vùng ảnh xe trên cùng một tệp, hai trục cánh quạt độc lập, bảy điểm đặt xe trên phà, script và font trong 16 prefab.
- Ở bản 4.0, cả lần chạy đầu và lần chạy lại gặp lỗi `IOException` ở `File.Replace` trên tệp JSON tạm. Bổ sung tối đa ba lần thử lại, chờ lần lượt 30, 60 và 120 mili giây, mỗi lần đều so sánh nội dung với bản ban đầu. Bộ kiểm thử đã chạy qua cả trường hợp ghi thành công và trường hợp từ chối ghi đè tệp có thay đổi.
- Dựng WebGL trong bản sao dự án để tránh xung đột với Unity Editor. Đối chiếu 236 tệp thuộc `Assets`, `Packages` và `ProjectSettings` của dự án với bản dựng bằng SHA-256. Tất cả trùng khớp. Mã tạm dùng để bố trí các prefab không cần thiết để mở, chỉnh sửa hay dựng lại game.

## Bản WebGL

| Phép thử | Kết quả quan sát |
| --- | --- |
| Mở tệp HTML trực tiếp từ ổ đĩa | Hiện Màn 1 (Bến Nắng), có đủ 9 xe, 7 chỗ trống, chữ tiếng Việt và âm thanh sau tương tác. |
| Phát lại từng lời giải bằng chuột | Nhận trạng thái thắng sau 9, 15, 21, 30 và 39 lượt. Tổng cộng 114 xe và 38 bộ ba. |
| Giải nén gói web và chạy máy chủ cục bộ | Chrome ở khung 390 × 844 nhận thao tác cảm ứng, mở được danh sách màn và nút bật tắt âm thanh. |
| Chạm xe bị chắn | [Các số trên kính xe](Blockers.png) gợi ý thứ tự dọn đường từ cổng vào. Kiểm tra đường ít xe nhất, đi vòng, chặn bởi thùng và lối đã mở trong `Tools/Check`. |
| Giữ xe rồi kéo ra ngoài | Dấu đích và vạch vàng biến mất. Xe vẫn ở ô cũ. Ở màn 5, vùng xe và vùng đường trùng khớp với ảnh trước khi nhấn. |
| Chạm nhanh 3 xe đỏ rồi hoàn tác lúc xe đang chạy | Còn hai xe đỏ trên phà và một xe đỏ ở hàng đầu. Không có hoạt ảnh cũ chen vào lượt tiếp. |
| Màn 5, chạm ô 1, 5, 8, 12, 15, 22, 16 theo chỉ số từ 0 | Bảy xe chờ, không có bộ ba. Hiện Kẹt bến. Hoàn tác trả lại 6 xe chờ, chơi lại trả về 39 xe trên bãi. |
| Cùng 6 lượt đầu nhưng chọn ô 29 ở lượt thứ 7 | Bộ xanh lá rời phà. Ván tiếp tục với 4 xe chờ. |
| Sau 7 lượt trên, giữ xe lam ô 19 | [Vạch vàng liên tục](Boarding.png) dẫn qua 12 và 5, sau đó rẽ trái tới chỗ đỗ thứ 4. Xe đỏ đang đỗ nhường chỗ. |
| Đưa xe lam lên phà rồi giữ xe cam ô 18 | Mở ba lối vào ở các ô 18, 20, 26. [Xe cam rẽ phải](OrangeTurn.png) qua 19, 12, 5 rồi lên phà ở vị trí thứ 6. Hoàn tác hai lần đưa xe lam về chỗ, chặn xe cam như cũ. |
| Video demo | Bản ghi canvas và âm thanh trò chơi được phát ở tốc độ 1,237× để vừa 60 giây. 720 × 1280, 30 hình/giây. |

Chrome chạy tự động với SwiftShader có cảnh báo `INVALID_ENUM` khi truy vấn định dạng WebGL lúc khởi động. Unity cũng báo truy vấn độ dài âm thanh trong lúc tải mẫu. Bản ghi thu được cả nhạc và hiệu ứng. Đỉnh đo sau mã hóa là −4,2 dB. Sau lần chạm đầu không có đoạn nào dưới −55 dB kéo dài từ 0,2 giây trở lên. Không có ngoại lệ C# làm gián đoạn 5 màn.

## Kiểm tra sau khi sửa màn

1. Chọn **Ferry Pop → Check all levels**. Với màn vô nghiệm hoặc hết giới hạn tìm kiếm, kiểm tra riêng bằng công cụ trong [hướng dẫn màn](Levels.md).
2. Dùng lệnh `dotnet run --project Tools/Check -c Release -- --simulate`. Kiểm tra mức chờ tối thiểu và hai tỉ lệ thắng mô phỏng, sau đó tự chơi để đánh giá cảm giác.
3. Dùng **Ferry Pop → Build WebGL**, chạy lại `node Tools/pack.cjs`. Thử cả nhánh thua và nhánh thắng khi còn một chỗ.
4. Để kiểm tra phân trang, thêm tệp màn 6 theo ví dụ trong tài liệu, mở lại Play và chọn **Chọn bến → Sau**. Nếu phát hành, build lại để nhúng dữ liệu mới.
