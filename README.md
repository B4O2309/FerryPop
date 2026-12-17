# Ferry Pop! · Cảng Mây 5.4

**Unity 6000.3.12f1 · WebGL · 5 màn · 114 xe** · [Năm màn trên cùng một boong](Docs/Campaign.png) · [Hai cửa trên boong](Docs/Boarding.png) · [Thứ tự mở lối](Docs/Blockers.png) · [Xe bo cua](Docs/Corner.png)

Mở `FerryPop.html` bằng Chrome hoặc Edge trên máy tính. Trong Unity, mở [Harbor.unity](Assets/Scenes/Harbor.unity), chọn khung dọc 9:16 và nhấn **Play**. Chạm xe có đường trống lên phà. Ba xe cùng màu tự rời phà. Nếu phà vẫn đầy sau khi xét bộ ba, bạn thua. Dọn hết xe để thắng.

**Vẽ viền theo màn** · Trong Unity, chọn **Ferry Pop → Level Editor**, nhấn **V**. Chỉnh độ dày cạnh boong hoặc kéo cọ từ mép vào ô trống để thu hẹp lối đi. Mở danh sách màn và chọn **Mẫu viền** để thử [Cổng Mây](Docs/SingleGate.png) hoặc [Cánh Buồm Đôi](Docs/TwinGates.png). [Hướng dẫn cho người thiết kế màn](Docs/LevelEditor.md#vẽ-viền-bản-đồ)

### 1. Vì sao chọn Car Match?

Một lần chạm giải quyết hai việc. Nó mở đường cho xe phía sau và chiếm một chỗ trên phà. Người chơi phải cân nhắc xem có nên lấy chiếc xe trước mắt hay giữ chỗ để hoàn thành bộ ba ở làn bên cạnh. Đây là quyết định mình muốn giữ từ [Car Match của Grand Games](https://play.google.com/store/apps/details?id=com.grandgames.carmatch).

### 2. Đã làm được gì, còn thiếu gì?

Cả năm màn dùng chung nền trời và thân phà. [Độ dày viền](Docs/Levels.md#bố-cục-theo-kích-thước-lưới) giảm từ 50% một ô ở [Bến Nắng](Docs/SunPier.png) xuống 6% ở Eo Song Đảo. Mỗi màn lưu thêm lề riêng cho bốn cạnh. Hai màn đầu có 5 chỗ đỗ, màn 3 có 6 chỗ và hai màn cuối có 7 chỗ.

Trò chơi có 5 màn JSON, thắng, thua, chơi lại, hoàn tác, gợi ý theo lời giải và chọn màn ở góc trái. Các cụm đệm và khoang máy chia lối ngay trên boong. Giữ xe để xem [vệt mây qua ô trống](Docs/OrangeTurn.png), thả trên xe để đi hoặc kéo ra ngoài để hủy. Mọi cửa đều dẫn tới hàng đỗ chung. Xe quay đầu theo lối ra, bo cua rồi tự đỗ cạnh xe cùng màu. Xe trên lưới và trên phà có cùng kích thước. Chạm xe bị chắn để xem thứ tự dời các xe cản đường. Sáu ký hiệu trên nóc giúp phân biệt màu xe. Mỗi bộ ba bật thành ba ngôi sao theo nhịp nhạc. Khi thắng, phà cất cánh và khinh khí cầu bay lên. Trong Unity, có thể chỉnh từ 3 đến 7 chỗ cho từng màn, vẽ vật cản bằng cọ một ô, thanh, đảo, chữ L hoặc U, xoay mẫu, kiểm tra luật, xem từng nước giải và chơi thử trước khi lưu.

Phiên bản này chỉ có lối ra ở mép trên. Chưa có đường hầm hay thang máy. Đã thử bản web trong Chrome trên máy tính. Chưa đo hiệu năng trên điện thoại thật hoặc thử với người chơi mới.

### 3. Vì sao màn 5 khó hơn màn 1?

Ở màn 1, ba xe đỏ nằm ngay hàng đầu. Ở màn 5, 39 xe chia sáu màu phải đi qua hai cửa hẹp. Dù chọn đường tối ưu, có lúc người chơi vẫn phải giữ 6 xe chờ. Xe thứ bảy phải ghép được bộ ba ngay.

| Màn | 1 | 2 | 3 | 4 | 5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Số xe | 9 | 15 | 21 | 30 | 39 |
| Số chỗ trên phà | 5 | 5 | 6 | 7 | 7 |
| Số chỗ tối thiểu để có lời giải | 3 | 4 | 5 | 6 | 7 |

### 4. Nếu có thêm một tuần?

Việc đầu tiên là mời 5 người mới chơi trên điện thoại, ghi lại lượt đầu tiên họ chạm nhầm, lúc họ cần gợi ý và vị trí thua ở màn 4–5. Sau đó so sánh số lần chạm nhầm giữa bản có đường kẻ cố định và bản dùng các cụm chắn trên boong. Kiểm tra xem người chơi có hiểu số thứ tự trên xe hay nhầm với gợi ý giải màn.

**Thiết kế màn** · Trong Unity chọn **Ferry Pop → Design workspace**. [Hướng dẫn Level Editor](Docs/LevelEditor.md) · [Định dạng JSON và độ khó](Docs/Levels.md) · [Prefab và build](Docs/Build.md) · [Kiểm thử](Docs/QA.md) · [Nhật ký AI](Docs/AI-log.md)

**Nguồn** · [Mỹ thuật Cảng Mây](Docs/Art.md) kết hợp tranh nền, xe và đạo cụ từ ImageGen với giao diện vector. [Nhạc Chạm mây và 10 hiệu ứng](Docs/Audio.md) được tổng hợp bằng NumPy. Font [Nunito](https://github.com/google/fonts/tree/main/ofl/nunito) dùng theo [SIL OFL 1.1](Docs/Nunito-OFL.txt).
