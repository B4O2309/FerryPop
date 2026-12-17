# Ferry Pop! · Bến xe sắc màu

**Unity 6000.3.12f1 · WebGL · 5 màn · 114 xe**

Mở `FerryPop.html` bằng Chrome hoặc Edge trên máy tính. Trong Unity, mở [Harbor.unity](Assets/Scenes/Harbor.unity), chọn khung dọc 9:16 và nhấn **Play**. Chạm xe có đường trống lên phà. Ba xe cùng màu tự rời phà. Nếu cả 7 chỗ vẫn đầy sau khi xét bộ ba, bạn thua. Dọn hết xe để thắng.

### 1. Vì sao chọn Car Match?

Một lần chạm giải quyết hai việc. Nó mở đường cho xe phía sau và chiếm một chỗ trên phà. Người chơi phải cân nhắc xem có nên lấy chiếc xe trước mắt hay giữ chỗ để hoàn thành bộ ba ở làn bên cạnh. Đây là quyết định mình muốn giữ từ [Car Match của Grand Games](https://play.google.com/store/apps/details?id=com.grandgames.carmatch).

### 2. Đã làm được gì, còn thiếu gì?

Có 5 màn JSON, thắng, thua, chơi lại, hoàn tác, gợi ý theo lời giải và chọn màn ở góc trái. Xe tự rẽ qua ô trống. Viền xanh báo xe đi được. Mỗi màu có ký hiệu trên nóc. Có nhạc, phản hồi khi chạm nhầm và hiệu ứng khi ghép liên tiếp.

Phiên bản này chỉ có lối ra ở mép trên. Chưa có đường hầm hay thang máy. Đã thử bản web trong Chrome trên máy tính. Chưa đo hiệu năng trên điện thoại thật hoặc thử với người chơi mới.

### 3. Vì sao màn 5 khó hơn màn 1?

Ở màn 1, ba xe đỏ nằm ngay hàng đầu. Ở màn 5, 39 xe chia sáu màu phải đi qua hai cửa hẹp. Dù chọn đường tối ưu, có lúc người chơi vẫn phải giữ 6 xe chờ. Xe thứ bảy phải ghép được bộ ba ngay.

| Màn | 1 | 2 | 3 | 4 | 5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Số xe | 9 | 15 | 21 | 30 | 39 |
| Số xe chờ ít nhất lúc đông nhất, sau khi ghép | 2 | 3 | 4 | 5 | 6 |

### 4. Nếu có thêm một tuần?

Việc đầu tiên là mời 5 người mới chơi trên điện thoại, ghi lại lượt đầu tiên họ chạm nhầm, lúc họ cần gợi ý và vị trí thua ở màn 4–5. Sau đó thử hai cách đánh dấu đường thoát, so sánh số lần chạm nhầm và chạy lại bộ giải sau mỗi lần chỉnh màn.

**Kiểm tra** · Chọn **Ferry Pop → Check all levels** trong Unity. [Thêm màn 6 và đo độ khó](Docs/Levels.md) · [Build và cấu trúc mã](Docs/Build.md) · [Nhật ký AI](Docs/AI-log.md)

**Nguồn** · Xe, bến phà, hiệu ứng và âm thanh được tạo cho dự án bằng mã trong [Tools](Tools) và [Runtime](Assets/Runtime). Font [Nunito](https://github.com/google/fonts/tree/main/ofl/nunito) dùng theo [SIL OFL 1.1](Docs/Nunito-OFL.txt).
