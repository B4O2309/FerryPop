# Nhật ký dùng AI · Ferry Pop! Cảng Mây

Người làm bài chọn Car Match, Unity, yêu cầu giữ nguyên năm màn cùng hướng Prefab + Level Editor + JSON, sau đó đổi từ Bến Hội An sang concept 02 Cảng Mây. Codex hỗ trợ thiết kế, lập trình, tạo tài nguyên, kiểm thử và soạn tài liệu. Cột cuối ghi các thay đổi và phép thử do AI thực hiện trong phiên. Video phát lại lời giải tự động. Chưa có dữ liệu từ người chơi thật.

| Việc | Công cụ | AI làm gì | Vấn đề và cách kiểm tra |
| --- | --- | --- | --- |
| Chỗ cuối | Codex, C# | Xét ghép bộ trước khi báo thua. | Đổi số chỗ theo từng màn khiến mốc cảnh báo cũ không còn đúng. Thử phà 5, 6 và 7 chỗ, mỗi lần chọn sai ở ô cuối rồi hoàn tác và ghép đúng. |
| Độ khó | Codex, .NET | Thử 3–7 chỗ cho từng màn. | Giảm số chỗ có thể khiến màn vô nghiệm. Chạy 25 tổ hợp, tìm được mức tối thiểu 3, 4, 5, 6, 7. Giữ 5, 5, 6, 7, 7 để có chỗ dự phòng ở bốn màn đầu. |
| Kiểm màn | Codex, Unity | Đưa bộ giải vào trình vẽ màn. | Đủ bộ ba vẫn có thể vô nghiệm. Thử hàng thùng ### chắn hàng xe RRR. Phân biệt bị chặn với trường hợp hết lượt tìm kiếm. |
| Lưu JSON | Codex, Unity | Thử lưu lại một màn tạm. | Unity hai lần báo lỗi thay tệp. Thêm tối đa ba lần thử lại, đọc lại tệp mỗi lần. Kiểm tra lưu thành công và vẫn chặn ghi đè khi nội dung đã đổi. |
| Chơi thử | Codex, Unity | Chạy bản nháp trong scene Harbor. | Bàn vẽ phóng to che mất game. Chuyển sang Game View khi Play. Thử lại màn 5 và xác nhận khi dừng, bàn vẽ hiện lại. |
| Phà bay | ImageGen, Unity | Tách phà, cánh quạt và vị trí đỗ. | Ảnh mẫu có cánh quạt và 7 ô cố định. Vẽ thân phà trống, cho hai cánh quạt quay ngược chiều và kiểm tra đủ 7 điểm đỗ trong prefab. |
| Khoang máy | ImageGen, Unity | Dựng hai phiên bản ngang và dọc. | Dùng ảnh 3 × 2 cho khối 2 × 3 ở màn 4 làm ngôi sao bị kéo dài. Dựng riêng khoang dọc, đổi hướng đai và so ảnh chơi thật với màn 5. |
| Phối âm | Codex, NumPy | Viết nhạc Chạm mây và 10 âm thao tác. | Các lớp âm thanh cộng lại vượt ngưỡng 1,0. Chỉnh âm lượng và thử 408 điểm bắt đầu. Đỉnh giảm từ 1,014 còn 0,638. |
| Chạm nhanh | Codex, Chrome | Xếp hàng hoạt ảnh theo thứ tự chạm. | Chạm nhanh ba xe đỏ rồi hoàn tác lúc xe đang chạy. Còn hai xe trên phà. Thử hoàn tác sau khi thua, phà trở về 6 xe. |
| Lối lên phà | Codex, Unity | Gộp bãi và phà thành một boong. | Đường kẻ khiến người chơi dễ hiểu nhầm mỗi lối dẫn tới một ô riêng. Giữ xe chỉ hiện vệt mây tới khu chung. Kiểm tra xe đang đỗ đứng yên. |
| Vật cản | Codex, Unity | Vẽ cụm bằng cọ xoay, lưu theo ô. | Ghép theo khung bao có thể bít miệng chữ U. Chỉ ghép các ô đặc. Thử bốn hướng xoay, tẩy một ô giữa đảo và đọc lại JSON. |
| Bo cua | Codex, C# | Bo góc và xoay xe theo hướng chạy. | Hai góc gần nhau dễ làm xe giật. Giới hạn bán kính theo đoạn ngắn hơn, kiểm tra góc sát chỗ đỗ và điểm cuối hành trình. |
| Vẽ viền | Codex, Unity | Cho chỉnh độ dày và tô viền trong editor. | Viền có thể thu hẹp cửa ra. Cho bộ giải và thao tác chạm dùng chung lớp ô cấm. Thử 20 ô viền và phát lại 42 lượt trên hai bản nháp. |
| Hướng và cỡ xe | ImageGen, Unity | Đặt đèn pha ở đầu ảnh và dùng chung cỡ xe. | Xe trông như chạy lùi và nhỏ đi khi đỗ. Dựng lại sáu hình, xoay theo hướng chạy và đo xe trên lưới, trên phà, sau hoàn tác. |
| Một nền | Codex, Unity | Dùng chung thân phà, chỉnh từng cạnh viền. | Hai màn đầu đổi hẳn kiểu phà. Giảm dần độ dày viền từ 50% xuống 6% một ô. So với bản cũ, cả 114 lượt giải giữ nguyên. |

Xem [các bước thử](QA.md), [hướng dẫn trình vẽ màn](LevelEditor.md), [prompt mỹ thuật](Art.md) và [số liệu âm thanh](Audio.md).
