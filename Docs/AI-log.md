# Nhật ký dùng AI · Ferry Pop!

Người làm bài chọn Car Match, Unity và hướng mỹ thuật. Codex hỗ trợ thiết kế, viết mã, tạo tài nguyên, dựng bản chơi, kiểm thử và soạn tài liệu. Cột cuối ghi các sửa đổi và phép kiểm tra đã thực hiện trong phiên làm việc với AI. Các thao tác kiểm thử và lượt chơi trong video được tự động hóa, chưa có kết quả thử với người chơi thật.

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì / cách kiểm tra |
| --- | --- | --- | --- |
| Luật chỗ cuối | Codex, C# | Viết logic đưa xe lên phà và xóa bộ ba. | Xét bộ ba trước khi báo thua. Từ 6 xe chờ, thử cả hai nhánh của lượt thứ 7 trong `CheckLastSlot`. Một nhánh còn 4 xe, nhánh kia thua với 7 xe. |
| Kiểm màn | Codex, .NET | Kiểm số xe từng màu và viết bộ giải. | Đếm đủ bộ vẫn có thể vô nghiệm. Dùng màn `["###","RRR"]` để kiểm tra đường bị chặn. Phân biệt hết ngân sách tìm kiếm với vô nghiệm. |
| Tăng độ khó | Codex, Python | Tạo 5 bố cục rồi tìm đường thắng. | Bản đầu cần tối thiểu 3, 3, 3, 3, 4 chỗ chờ lúc đông nhất. Đổi cửa ra và vị trí xe. Hai bộ giải độc lập xác nhận dãy 2, 3, 4, 5, 6. |
| Nhận diện xe | Codex, sharp | Vẽ xe bằng đường nét vector và gắn biểu tượng lên nóc. | Ngôi sao trắng chìm trên xe vàng ở chiều rộng 52 px. Thêm viền đậm, xem lại ở thang xám và kiểm tra viền trong suốt của cả 7 mẫu. |
| Phối âm | Codex, NumPy | Tổng hợp nhạc và 10 âm thanh thao tác. | Các lớp phát cùng lúc vượt ngưỡng 1,0. Giảm nhạc xuống 0,38 và hiệu ứng xuống 0,78, riêng tiếng xe là 0,507. Đỉnh đo ở 204 vị trí giảm từ 1,420 còn 0,895. |
| Biên dịch | Codex, Unity | Viết hàm chuyển mã màu giao diện. | Unity báo CS0117 do gọi `TryParseHtml`. Dùng `ColorUtility.TryParseHtmlString` rồi biên dịch lại. |
| Hiển thị WebGL | Codex, Chrome | Tạo giao diện khi chạy và xuất bản WebGL. | Game nhận chạm nhưng màn hình hồng. Giữ `UI/Default` và `UI/Default Font` trong build. Mở lại HTML và kiểm tra cả dấu tiếng Việt. |
| Chạm liên tiếp | Codex, Playwright | Xếp hàng chuyển động theo thứ tự chọn xe. | Thử chạm dồn, hoàn tác sau ghép và làm đầy phà ở màn 5. Kiểm tra hoàn tác từ trạng thái thua trả lại 6 xe chờ và chơi lại dọn sạch phà. |
| Chơi trọn bộ | Codex, Chrome | Phát lại đường giải bằng thao tác chuột trên bản HTML. | Đọc trạng thái thắng từng màn và đối chiếu video. Cả 5 màn kết thúc sau lần lượt 9, 15, 21, 30, 39 lượt, tổng 114 lượt chọn xe. |

Có thể chạy lại các phép kiểm tra với [hướng dẫn màn chơi](Levels.md) và [hướng dẫn dựng dự án](Build.md).
