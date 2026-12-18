# Nhật ký dùng AI · Ferry Pop! Cảng Mây

Mình chọn Car Match và Unity, chốt bối cảnh Cảng Mây sau khi xem các bản thử. Mình yêu cầu giữ luật ghép ba, xe cùng cỡ và duyệt bố cục bằng ảnh trước khi thay dữ liệu. Codex hỗ trợ từ thiết kế, viết và sửa mã đến kiểm thử, ghi hình và soạn tài liệu. Các phép đo dưới đây do công cụ chạy tự động.

| Việc | Công cụ | AI làm gì | Mình yêu cầu sửa gì và cách kiểm tra |
| --- | --- | --- | --- |
| Tạo màn | Codex, Unity | Tách prefab, dữ liệu JSON và trình vẽ màn. | Mình muốn chỉnh màn như các dự án puzzle trước. Thử thêm màn 6 trong thư mục tạm, đọc lại và chạy lời giải. |
| Chỉ lối | Codex | Thử tô sáng xe rồi vẽ đường lên phà. | Đường cố định dễ khiến mình nghĩ mỗi xe có một ô đỗ riêng. Mình chọn vệt mây dừng ở vùng chung khi giữ xe. |
| Hướng xe | ImageGen, Codex | Dựng lại hình xe và xoay theo đường đi. | Mình thấy xe như chạy lùi. Đổi hướng đèn pha và so hướng đầu xe với hướng di chuyển ở góc cua. |
| Cỡ xe | Codex, Unity | Tính kích thước chung cho lưới và hàng đỗ. | Mình yêu cầu xe lên phà không bị thu nhỏ. Kiểm tra cả xe đang chờ và xe đã đỗ trên 5 màn với 3 đến 7 chỗ. |
| Thân phà | Codex, Unity | Tô viền theo từng ô trên cùng thân phà. | Mình thấy hai lớp viền chồng nhau. Giữ một đường bao ngoài và kiểm tra xe không đi xuyên phần viền mới. |
| Bố cục | Codex | Dựng ảnh thử 5 cách kết hợp viền và vật cản. | Mình duyệt từng lối ra trước khi áp dụng. Đối chiếu số xe từng màu và số chỗ với bộ màn cũ. |
| Độ khó | Codex, .NET | Chạy bộ giải ở 25 tổ hợp màn và số chỗ. | Tăng số xe chưa đủ để chứng minh màn khó hơn. Số chỗ ít nhất để thắng tăng từ 3 lên 7. |
| Chỗ cuối | Codex, .NET | So các nhánh ở lượt 7 của màn 5. | Có nhánh ghép được ba xe vàng nhưng hết đường thắng. Kiểm tra đến cuối ván và lưu cả hai nhánh làm ca kiểm thử. |
| Âm thanh | Codex, Unity | Phối 15 mẫu Kenney CC0 cho 13 hiệu ứng. | Mình muốn giữ nhạc và nốt ghép tăng dần. So mã băm nhạc gốc và đo cao độ từng bộ ba trên web. |
| Booster | Codex, Unity | Tách kho chung và lịch sử bước đi. | Mình yêu cầu Hoàn tác chỉ lùi bước đi. Chỉ lưu bước đưa xe. Sửa Nam châm lệch ô và thử lúc phà đầy. |
| Quà | Codex, Chrome | Lưu quà cùng tiến độ trước khi mở hộp. | Mình chọn kho chung và cho chỉnh từng bến. Thử đóng trang lúc mở quà, chơi lại và thua liên tiếp khi cạn kho. |
| Đa chạm | Codex, Unity | Tách chuyển động khỏi việc cập phà. | Mình muốn chọn liên tục mà xe vẫn giữ khoảng cách. Thử dồn mọi lượt của mỗi màn ở 12, 30 và 60 FPS. |
| Giao diện | Codex, Unity | Dựng nút nổi và huy hiệu bằng mã. | Mình muốn bảng chọn màn và kết quả cùng phong cách với phà. Dùng chung màu men, đinh tán và sọc đỏ. Xem lại từng trạng thái khi còn và hết lượt trợ giúp. |
| Học luật | Codex, Unity | Dựng Home và hai bài hướng dẫn. | Mình muốn người chơi thấy xe khác màu có thể xen giữa. Thử xanh, vàng, xanh, xanh rồi kiểm tra xe vàng ở lại và màn vẫn giải được. |
| Bàn giao | Codex, Chrome | Phát lại lời giải, ghi hình và âm thanh game. | Kiểm tra thêm nhánh thua, hoàn tác và chơi lại. Tách số liệu mô phỏng khỏi nhận xét của người chơi thật. |

[Kiểm thử](QA.md) · [Cách tái hiện hai nhánh ở màn 5](Levels.md) · [Nguồn và cách tạo tài nguyên](Art.md) · [Nguồn âm thanh](Audio.md)
