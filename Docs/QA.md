# Kiểm thử bản 1.0

Ngày 17/12/2026, Unity 6000.3.12f1, Chrome trên Windows. Các lượt chơi được điều khiển tự động bằng Playwright. Kết quả dưới đây không thay thế cho việc thử trên thiết bị di động thật.

## Bản WebGL

| Phép thử | Kết quả quan sát |
| --- | --- |
| Mở tệp HTML trực tiếp từ ổ đĩa | Hiện màn Bến Nắng, có đủ 9 xe, 7 chỗ trống, chữ tiếng Việt và âm thanh sau tương tác. |
| Phát lại từng lời giải bằng chuột | Nhận trạng thái thắng sau 9, 15, 21, 30 và 39 lượt. Tổng cộng 114 xe và 38 bộ ba. |
| Giải nén gói web và chạy máy chủ cục bộ | Chrome ở khung 390 × 844 nhận thao tác cảm ứng, mở được danh sách màn và nút bật tắt âm thanh. |
| Chạm xe giữa ở đầu màn 1 | Xe bị chặn rung tại chỗ. Nút gợi ý đánh dấu xe đỏ có đường đi. |
| Chạm nhanh 3 xe đỏ rồi hoàn tác lúc xe đang chạy | Còn hai xe đỏ trên phà và một xe đỏ ở hàng đầu. Không có hoạt ảnh cũ chen vào lượt tiếp. |
| Màn 5, chạm ô 1, 5, 8, 12, 15, 22, 16 theo chỉ số từ 0 | Bảy xe chờ, không có bộ ba. Hiện Kẹt bến. Hoàn tác trả lại 6 xe chờ, chơi lại trả về 39 xe trên bãi. |
| Cùng 6 lượt đầu nhưng chọn ô 29 ở lượt thứ 7 | Bộ xanh lá rời phà. Ván tiếp tục với 4 xe chờ. |
| Video demo | Bản ghi canvas và âm thanh trò chơi được chỉnh tốc độ nhẹ để vừa 60 giây. 720 × 1280, 30 hình/giây. |

Ở Chrome chạy tự động, Unity có thể in thông báo truy vấn độ dài âm thanh khi các mẫu đang được giải mã lúc khởi động. Bản ghi thu được cả nhạc và hiệu ứng, với đỉnh âm lượng sau mã hóa khoảng −1,9 dB. Không có ngoại lệ C# làm gián đoạn 5 màn.

## Kiểm tra sau khi sửa màn

1. Chọn **Ferry Pop → Check all levels**. Với màn vô nghiệm hoặc hết giới hạn tìm kiếm, kiểm tra riêng bằng công cụ trong [hướng dẫn màn](Levels.md).
2. Dùng lệnh `dotnet run --project Tools/Check -c Release -- --simulate`. Kiểm tra mức chờ tối thiểu và hai tỉ lệ thắng mô phỏng, sau đó tự chơi để đánh giá cảm giác.
3. Dùng **Ferry Pop → Build WebGL**, chạy lại `node Tools/pack.cjs`. Thử cả nhánh thua và nhánh thắng khi còn một chỗ.
4. Để kiểm tra phân trang, thêm tệp màn 6 theo ví dụ trong tài liệu, mở lại Play và chọn **Chọn bến → Sau**. Nếu phát hành, build lại để nhúng dữ liệu mới.
