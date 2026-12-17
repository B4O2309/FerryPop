# Nhật ký dùng AI · Ferry Pop! Bến Hội An

Người làm bài chọn Car Match, Unity, yêu cầu giữ nguyên năm màn cùng hướng Prefab + Level Editor + JSON, sau đó chọn concept Hội An và đề nghị giảm bớt chi tiết nền. Codex hỗ trợ thiết kế, lập trình, tạo tài nguyên, kiểm thử và soạn tài liệu. Cột cuối ghi các thay đổi và phép thử do AI thực hiện trong phiên. Video phát lại lời giải tự động. Chưa có dữ liệu từ người chơi thật.

| Việc | Công cụ | AI làm gì | Vấn đề và cách kiểm tra |
| --- | --- | --- | --- |
| Chỗ cuối | Codex, C# | Viết luật đưa xe lên phà và xóa bộ ba. | Phải xét bộ ba trước khi báo thua. Từ 6 xe chờ, thử hai lựa chọn ở lượt 7. Ghép được thì còn 4 xe, chọn sai thì thua. |
| Độ khó | Codex, .NET | Tìm đường thắng với số chỗ chờ giới hạn. | Bản đầu cần 3, 3, 3, 3, 4 chỗ. Đổi cửa ra và vị trí xe để đạt dãy 2, 3, 4, 5, 6. Chạy lại sau khi đổi giao diện, kết quả giữ nguyên. |
| Kiểm màn | Codex, Unity | Đưa bộ giải vào trình vẽ màn. | Đủ bộ ba vẫn có thể vô nghiệm. Thử hàng thùng ### chắn hàng xe RRR. Phân biệt bị chặn với trường hợp hết lượt tìm kiếm. |
| Lưu JSON | Codex, C# | Tạo bản nháp và chức năng nhân bản. | Tránh ghi đè khi tệp bị sửa bên ngoài. Thử đổi tệp sau khi mở, kiểm tra công cụ chặn lưu và giữ nguyên dữ liệu mới. |
| Chơi thử | Codex, Unity | Chạy bản nháp trong scene Harbor. | Bàn vẽ phóng to che mất game. Chuyển sang Game View khi Play. Thử lại màn 5 và xác nhận khi dừng, bàn vẽ hiện lại. |
| Phố cổ | ImageGen, Codex | Vẽ phà gỗ, bến và nền Hội An theo bản đã chọn. | Dãy nhà sau phà hơi rối. Rút xuống hai mái nhà một bên, cầu ở bên kia, giảm số đèn và để thoáng phần trời giữa ảnh. |
| Sáu xe | Codex, Unity | Tạo một ảnh chung cho sáu màu xe. | Ở lưới 7 × 7, viền xe nhỏ bị răng cưa. Bật mipmap cho xe và thùng. Bàn vẽ dùng chung vùng ảnh với game để khớp màu. |
| Phối âm | Codex, NumPy | Viết nhạc Đèn trên sông và 10 âm thao tác. | Các lớp âm thanh cộng lại vượt ngưỡng 1,0. Chỉnh âm lượng và thử 408 điểm bắt đầu. Đỉnh giảm từ 1,078 còn 0,684. |
| Chạm nhanh | Codex, Chrome | Xếp hàng hoạt ảnh theo thứ tự chạm. | Chạm nhanh ba xe đỏ rồi hoàn tác lúc xe đang chạy. Còn hai xe trên phà. Thử hoàn tác sau khi thua, phà trở về 6 xe. |
| Giữ luật | Codex, Git | So sánh mã và phát lại lời giải trên WebGL. | So với bản đầu, luật và 5 JSON không đổi. Bản HTML báo thắng sau 9, 15, 21, 30 và 39 lượt, tổng cộng 114 xe. |

Xem [các bước thử](QA.md), [hướng dẫn trình vẽ màn](LevelEditor.md), [prompt mỹ thuật](Art.md) và [số liệu âm thanh](Audio.md).
