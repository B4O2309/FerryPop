# Nhật ký dùng AI · Ferry Pop! Cảng Mây

Người làm bài chọn Car Match, Unity, yêu cầu giữ nguyên năm màn cùng hướng Prefab + Level Editor + JSON, sau đó đổi từ Bến Hội An sang concept 02 Cảng Mây. Codex hỗ trợ thiết kế, lập trình, tạo tài nguyên, kiểm thử và soạn tài liệu. Cột cuối ghi các thay đổi và phép thử do AI thực hiện trong phiên. Video phát lại lời giải tự động. Chưa có dữ liệu từ người chơi thật.

| Việc | Công cụ | AI làm gì | Vấn đề và cách kiểm tra |
| --- | --- | --- | --- |
| Chỗ cuối | Codex, C# | Viết luật đưa xe lên phà và xóa bộ ba. | Phải xét bộ ba trước khi báo thua. Từ 6 xe chờ, thử hai lựa chọn ở lượt 7. Ghép được thì còn 4 xe, chọn sai thì thua. |
| Độ khó | Codex, .NET | Tìm đường thắng với số chỗ chờ giới hạn. | Bản đầu cần 3, 3, 3, 3, 4 chỗ. Đổi cửa ra và vị trí xe để đạt dãy 2, 3, 4, 5, 6. Chạy lại sau khi đổi giao diện, kết quả giữ nguyên. |
| Kiểm màn | Codex, Unity | Đưa bộ giải vào trình vẽ màn. | Đủ bộ ba vẫn có thể vô nghiệm. Thử hàng thùng ### chắn hàng xe RRR. Phân biệt bị chặn với trường hợp hết lượt tìm kiếm. |
| Lưu JSON | Codex, Unity | Thử lưu lại một màn tạm. | Unity hai lần báo lỗi thay tệp. Thêm tối đa ba lần thử lại, đọc lại tệp mỗi lần. Kiểm tra lưu thành công và vẫn chặn ghi đè khi nội dung đã đổi. |
| Chơi thử | Codex, Unity | Chạy bản nháp trong scene Harbor. | Bàn vẽ phóng to che mất game. Chuyển sang Game View khi Play. Thử lại màn 5 và xác nhận khi dừng, bàn vẽ hiện lại. |
| Phà bay | ImageGen, Unity | Tách phà, cánh quạt và vị trí đỗ. | Ảnh mẫu có cánh quạt và 7 ô cố định. Vẽ thân phà trống, cho hai cánh quạt quay ngược chiều và kiểm tra đủ 7 điểm đỗ trong prefab. |
| Sáu xe | Codex, Unity | Tạo một ảnh chung cho sáu màu xe. | Ở lưới 7 × 7, viền xe nhỏ bị răng cưa. Bật mipmap cho xe và thùng. Bàn vẽ dùng chung vùng ảnh với game để khớp màu. |
| Phối âm | Codex, NumPy | Viết nhạc Chạm mây và 10 âm thao tác. | Các lớp âm thanh cộng lại vượt ngưỡng 1,0. Chỉnh âm lượng và thử 408 điểm bắt đầu. Đỉnh giảm từ 1,014 còn 0,638. |
| Chạm nhanh | Codex, Chrome | Xếp hàng hoạt ảnh theo thứ tự chạm. | Chạm nhanh ba xe đỏ rồi hoàn tác lúc xe đang chạy. Còn hai xe trên phà. Thử hoàn tác sau khi thua, phà trở về 6 xe. |
| Lối lên phà | Codex, Unity | Dùng cùng một tuyến cho hình đường và xe chạy. | Người làm bài thấy viền sáng và đường tới cổng còn khó hiểu. Nối thêm đường ngang tới đúng ô trên phà. Kiểm tra xe cam rẽ phải ở màn 5. |
| Thứ tự xe | Codex, C# | Tìm một cách dời ít xe nhất để mở lối. | Số thứ tự chỉ giúp dọn đường. Phà vẫn có thể đầy. Thử xe bị chặn, giữ xem trước, kéo ra để hủy và kiểm tra bàn không đổi. |
| Giữ luật | Codex, Git | So sánh mã và phát lại lời giải trên WebGL. | Giữ nguyên luật và 5 JSON khi thêm chức năng xem trước. Bản HTML báo thắng sau 9, 15, 21, 30 và 39 lượt, tổng cộng 114 xe. |

Xem [các bước thử](QA.md), [hướng dẫn trình vẽ màn](LevelEditor.md), [prompt mỹ thuật](Art.md) và [số liệu âm thanh](Audio.md).
