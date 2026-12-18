# Ferry Pop! · Cảng Mây

**Unity 6000.3.12f1 · WebGL 7.1 · 5 màn · 114 xe** · [Video 1 phút](Docs/Demo.mp4) · [Nhận quà](Docs/Rewards.mp4) · [4 booster](Docs/Boosters.md) · [Nhật ký AI](Docs/AI-log.md) · [Thiết kế màn](Docs/LevelEditor.md) · [Kiểm thử](Docs/QA.md)

Mở `FerryPop.html` trong gói chơi bằng Chrome hoặc Edge, hoặc nhấn **Play** từ [Splash.unity](Assets/Scenes/Splash.unity) trong Unity. [Hướng dẫn tự build](Docs/Build.md).

![Tải game, trang chủ, cách chơi và hai bài hướng dẫn](Docs/Launch.png)

Chọn **Chơi ngay**. Ở Bến Nắng, chạm ba xe đỏ để ghép bộ đầu. Ở Cầu Gió, thử đưa lên phà một xe xanh, một xe vàng rồi hai xe xanh. **Ba xe xanh vẫn ghép được, còn xe vàng tiếp tục chờ.** Bạn có thể bỏ qua bài hướng dẫn hoặc mở **Cách chơi → Thử từ màn 1** để tập lại.

Dọn sạch bãi, phà và dự bị để thắng. Nếu phà vẫn đầy sau khi xét bộ ba, bạn có thể cứu lượt hoặc chơi lại. Giữ xe để xem đường, kéo ra ngoài để hủy. Có thể chạm nhanh hoặc dùng nhiều ngón. Xe cùng lối tự giữ khoảng cách.

![Năm bến từ cửa giữa đến ngã ba chữ T](Docs/Campaign.png)

[Xem nhiều xe lên phà](Docs/Traffic.mp4) · [Giao diện Cảng Mây](Docs/Dialogs.png) · [Chọn bến](Docs/Picker.png) · [Cứu phà đầy](Docs/Rescue.png)

### 1. Vì sao mình chọn Car Match?

Điều mình thích ở [Car Match của Grand Games](https://play.google.com/store/apps/details?id=com.grandgames.carmatch) là mỗi lần chạm đều có cái giá của nó. Dời một xe có thể mở đường cho ba xe khác, nhưng cũng chiếm chỗ cuối cùng mình cần. Mình chọn cơ chế này vì có thể dạy bằng ba lần chạm ở màn đầu, rồi dùng chính luật đó để tạo một quyết định khó ở màn cuối.

### 2. Mình đã làm được gì, còn thiếu gì?

Có thắng, thua, chơi lại và chọn màn. Bốn trợ giúp nằm cùng một hàng, nút **Chơi lại** ở ngoài cùng bên phải. Khi chỉ còn một chỗ, phà hiện cảnh báo. Viền phà và đệm chắn chia lối ra. Mọi cửa đều dẫn vào hàng đỗ chung. Xe giữ nguyên kích thước khi lên phà. Chạm xe bị chặn để xem [thứ tự mở lối](Docs/Blockers.png).

Bốn nút dưới cùng cho phép **Hoàn tác**, **Tráo xe** khi có lời giải, chuyển xe xuống **Dự bị** và dùng **Nam châm** ghép đủ ba xe theo màu ở chỗ cuối đang có xe trên phà. Số trên nút là số lượt còn lại. Cả 5 màn dùng chung **3 Hoàn tác, 1 Tráo xe, 1 Dự bị và 1 Nam châm** lúc bắt đầu. [Quà lần đầu vượt bến](Docs/Reward.png) bổ sung tổng cộng 6 lượt ở bốn màn đầu. Màn 5 có [cúp Cảng Mây](Docs/Trophy.png). Khi hết cả bốn loại, người chơi có thể nhận [hỗ trợ khi thua](Docs/Boosters.md#hỗ-trợ-khi-thua).

Mỗi màn là [một tệp JSON](Assets/Resources/Levels). Trong **Ferry Pop → Level Editor**, có thể vẽ màn 6, kiểm tra lời giải, chơi thử rồi lưu mà không cần sửa mã. Mình mới kiểm tra bằng trình duyệt trên máy tính và cảm ứng mô phỏng. Chưa đo hiệu năng trên điện thoại thật hoặc thử với người chơi mới.

### 3. Màn 5 khó hơn màn 1 ở đâu?

Khi chơi không dùng booster, màn 1 mở sẵn ba xe đỏ. Mình tăng dần số màu, đặt vật cản để xe phải đi vòng và điều chỉnh số chỗ. Ở màn 5, chỉ một xe đi được lúc đầu. Phải dùng đến chỗ thứ bảy mới ghép được bộ đầu tiên. Trong [tình huống này](Docs/Boarding.png), xe lam đi được nhưng sẽ làm đầy phà. Xe cam đi vòng xa hơn lại ghép được bộ ba và mở đường thắng. Trong 502 cách chọn bảy xe đầu, chỉ 10 cách còn đường thắng mà không cần hoàn tác.

| Màn | 1 | 2 | 3 | 4 | 5 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Số xe | 9 | 15 | 21 | 30 | 39 |
| Số chỗ trên phà | 5 | 5 | 6 | 7 | 7 |
| [Số chỗ tối thiểu để thắng](Docs/Levels.md) | 3 | 4 | 5 | 6 | 7 |

### 4. Nếu có thêm một tuần, mình sẽ làm gì trước?

Mình sẽ đưa điện thoại cho 5 người chưa biết luật, không hướng dẫn và ghi lại họ mất bao lâu để ghép bộ đầu tiên. Ở màn 5, mình sẽ hỏi họ dự tính lấy xe nào khi chỉ còn một chỗ. Nếu nhiều người nhìn nhầm cửa ra thành ô đỗ riêng, mình sẽ thử hai cách hiển thị vệt mây rồi so số lần chạm nhầm trước khi chỉnh độ khó.

### Nguồn tài nguyên

- **Nhạc nền** · *Chạm mây* là nhạc gốc của dự án, viết bằng [Python và NumPy](Tools/Sound/render.py). Khi ghép liên tiếp, tiếng ghép tăng 0, 2, 4 rồi 7 bán âm. Nhạc nền giữ nguyên tốc độ và cao độ.
- **Hiệu ứng âm thanh** · 15 mẫu của **Kenney** theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) từ [Interface Sounds](https://kenney.nl/assets/interface-sounds), [UI Audio](https://kenney.nl/assets/ui-audio), [Impact Sounds](https://kenney.nl/assets/impact-sounds) và [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds). Mẫu đã được cắt, lọc, đổi cao độ và phối cùng âm tổng hợp cho 13 hiệu ứng. Hai âm mở hộp và nhận quà được tổng hợp riêng theo tông nhạc nền. Xem [từng mẫu và hiệu ứng sử dụng](Docs/Audio.md) cùng [tệp nguồn và giấy phép](Tools/Sound/Kenney).
- **Hình ảnh và chữ** · [Mỹ thuật](Docs/Art.md) từ ImageGen và mã dựng giao diện. [Nunito](https://github.com/google/fonts/tree/main/ofl/nunito) theo [SIL OFL 1.1](Docs/Nunito-OFL.txt).
