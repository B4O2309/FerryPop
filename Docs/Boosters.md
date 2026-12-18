# Bốn booster trên phà Cảng Mây

[Xem cảnh cứu phà rồi nhận quà](Rewards.mp4) · [Xem video 4 booster](Boosters.mp4) · [Hàng dự bị](Reserve.png) · [Cứu phà khi đầy](Rescue.png)

Con số ở góc mỗi nút cho biết còn bao nhiêu lượt cho toàn bộ chiến dịch. Khi về 0, nút mờ đi. Hai nút nhỏ cạnh lời nhắc mở **Gợi ý** và **Chơi lại**. Muốn thử độ khó gốc, hãy giải cả năm màn mà không dùng booster. Cả năm lời giải chuẩn vẫn chỉ dùng thao tác đưa xe lên phà.

| Nút | Tác dụng | Giới hạn |
| --- | --- | --- |
| Hoàn tác | Đưa xe vừa lên phà về ô cũ trên bãi hoặc ở hàng dự bị. Nếu bước đó tạo bộ ba, hai xe còn lại cũng về đúng chỗ trên phà. | Chỉ lùi từng bước đưa xe kể từ lần dùng Tráo xe, Dự bị hoặc Nam châm gần nhất. |
| Tráo xe | Hoán đổi màu giữa các ô đang có xe trên bãi. Giữ nguyên viền, vật cản, khoảng trống và xe ở cả hai hàng trên phà. | Chỉ áp dụng khi tìm được lời giải trọn vẹn mà không cần booster khác. Nếu không tìm được cách tráo hợp lệ, không thay đổi ván hay lịch sử. |
| Dự bị | Đưa xe trên phà xuống hàng viền xanh ngọc. Chạm một xe bên dưới để đưa nó trở lại hàng trên. | Nếu hàng dưới chỉ còn `k` chỗ thì lấy tối đa `k` xe cuối hàng trên. Khi cả hàng dưới đã đầy, cần lấy bớt xe ra trước. |
| Nam châm | Chọn màu ở ô cuối đang có xe trên phà. Một xe đang chờ thì hút thêm hai, hai xe đang chờ thì hút thêm một. | Có thể lấy xe đang bị chặn. Lấy xe trên bãi trước. Nếu thiếu, lấy thêm xe cùng màu từ hàng dự bị. |

## Cách tính lượt

Bắt đầu với **3 Hoàn tác, 1 Tráo xe, 1 Dự bị và 1 Nam châm**. Mỗi loại có số dư riêng, dùng được bao nhiêu lượt tùy ý trong cùng một màn nếu còn trong kho. Khi chơi lại hoặc đổi bến, số dư đi theo người chơi. [Chỉnh kho, quà và mốc trợ giúp](LevelEditor.md#kho-booster-chung).

- Chỉ trừ lượt sau khi thao tác thành công. Hút khi phà trống, chuyển thêm xe xuống hàng đã đầy hoặc tráo không tìm được lời giải đều giữ nguyên số lượt và lịch sử bước đi.
- Chuyển nhiều xe xuống cùng lúc tốn một lượt Dự bị. Gọi từng xe lên lại miễn phí. Gợi ý cũng miễn phí.
- Hoàn tác tốn một lượt cho mỗi bước đưa xe lên phà. Sau khi dùng Tráo xe, Dự bị hay Nam châm, phải đưa xe lên phà mới có bước để lùi. Không thể dùng Hoàn tác để lấy lại lượt booster.
- Bảng **Kẹt bến** chỉ hiện những cách cứu còn dùng được. Lượt trên bảng này và ở hàng nút dưới lấy từ cùng một kho. Luôn có thể chơi lại.
- Bản WebGL lưu số dư, tiến độ và lịch sử nhận quà bằng PlayerPrefs, cùng phạm vi lưu trữ của trình duyệt. Dữ liệu không đồng bộ giữa thiết bị, trình duyệt hoặc giữa bản HTML và bản chạy trên trang web. Xóa dữ liệu trang sẽ xóa cả tiến độ cục bộ.

## Quà vượt bến

| Màn | Quà khi thắng lần đầu | Tổng số lượt trong kho nếu chưa dùng |
| --- | --- | ---: |
| 1 · Bến Nắng | 1 Hoàn tác | 7 |
| 2 · Cầu Gió | 1 Dự bị | 8 |
| 3 · Vịnh San Hô | 1 Hoàn tác và 1 Tráo xe | 10 |
| 4 · Đảo Vẹt | 1 Dự bị và 1 Nam châm | 12 |
| 5 · Eo Song Đảo | [Cúp Cảng Mây](Trophy.png) | 12 |

Khi thắng, game lưu quà cùng dấu đã nhận, sau đó mới [mở hộp](Reward.png). Dù đóng trang lúc nắp hộp vừa bật, số lượt vẫn được cộng khi mở lại. Chơi lại cùng màn để thử cách giải khác sẽ giữ thành tích và không tặng thêm quà.

Mình dành nhiều lượt cho sửa sai. Nam châm có thể kéo cả xe bị chặn để hoàn tất một bộ. Trong 38 bộ ba, người chơi chỉ có thể dùng hai Nam châm từ kho đầu và quà vượt bến. Lượt thứ hai đến ngay trước màn có ít chỗ xoay xở nhất. Cần thử với người chơi mới để đánh giá mức hỗ trợ này.

## Hỗ trợ khi thua

Khi **cả bốn loại cùng hết** và bến chưa từng được vượt qua, mỗi ván thua tại bến đó được tính một lần. Lần thua thứ hai mở gợi ý đầu ván sau. Lần thứ ba tặng [1 Hoàn tác](Assist.png), lần thứ năm tặng 1 Dự bị. Người chơi có thể dùng ngay lượt được tặng để cứu phà. Mỗi mốc chỉ kích hoạt một lần ở mỗi bến.

Mở lại bảng thua sau khi cứu trong cùng ván vẫn chỉ tính một lần. Đổi bến giữ bộ đếm riêng của từng bến. Thắng sẽ xóa chuỗi thua và ngừng hỗ trợ cho bến đã vượt qua. Gợi ý thủ công và chơi lại luôn miễn phí.

## Thử ngay ở Bến Nắng

1. Chạm hai xe đỏ ở hai bên lối ra rồi bấm **Dự bị**. Cả hai chuyển xuống dưới, hàng trên trống.
2. Chạm một xe đỏ dự bị, sau đó chạm xe đỏ còn lại trên bãi. Lúc này có hai xe đỏ trên phà.
3. Chạm xe đỏ cuối ở hàng dự bị để ghép ba. Hàng dưới tự thu lại.
4. Chạm một xe lam rồi bấm **Nam châm**. Hai xe lam còn lại hợp thành bộ với xe trên phà.
5. Bấm **Hoàn tác** ngay sau Nam châm. Bộ ba giữ nguyên và lượt Hoàn tác không đổi. Chạm xe vàng rồi bấm **Hoàn tác**. Xe vàng về chỗ cũ và số lượt Hoàn tác giảm một.

## Hai ô dự bị trống ở giữa

Mỗi ô dưới nằm thẳng hàng với một ô trên. Xe ở hàng dưới giữ nguyên vị trí cho đến khi được lấy ra. Nếu vừa lấy xe ra ở nhiều chỗ, các xe mới chuyển xuống lấp khoảng trống từ trái sang phải.

| Trạng thái | Ô 1 | Ô 2 | Ô 3 | Ô 4 | Ô 5 |
| --- | --- | --- | --- | --- | --- |
| Phà trước khi chuyển | Đỏ | Đỏ | Lam | — | — |
| Dự bị trước khi chuyển | Đỏ | — | Lam | — | Vàng |
| Phà sau khi chuyển | Đỏ | — | — | — | — |
| Dự bị sau khi chuyển | Đỏ | Đỏ | Lam | Lam | Vàng |

Trong ví dụ này, ô 2 và ô 4 ở hàng dưới nhận hai xe cuối của hàng trên. Ba xe đã ở dưới giữ nguyên. Xe ở dưới chưa được tính là đã ghép. Khi chạm để gọi một xe lên, game xếp nó cạnh xe cùng màu trên phà và kiểm tra bộ ba trước khi xét đầy chỗ.

## Nam châm chọn màu nào?

Giả sử hàng trên đang có đỏ và lam. Bạn chạm thêm một xe đỏ. Nó được xếp cạnh xe đỏ cũ, nên thứ tự mới là **đỏ, đỏ, lam**. Nam châm vẫn hút **hai xe lam** vì lam ở cuối hàng. Game xử lý cả bộ trong một thao tác, kể cả khi không còn đủ hai ô trống. [Ba xe ghép ngay trên tâm ba ô liên tiếp](Magnet.png). Khi thiếu chỗ, một hoặc hai xe nằm sát bên trái nhóm sẽ thu nhỏ tạm thời, rồi hiện lại ở đúng ô cũ. Các xe đó không chuyển xuống Dự bị.

## Kiểm tra cách triển khai

- [CampaignProgress](../Assets/Core/CampaignProgress.cs) quản lý số dư và từng mốc nhận quà. [Kiểm thử tiến độ](../Tools/Check/ProgressTests.cs) chạy lại chiến dịch, đóng mở dữ liệu và kiểm tra mốc thua.
- [Puzzle](../Assets/Core/Puzzle.cs) lưu vị trí, hàng chính, các ô dự bị và số xe trên bãi trước từng bước đưa xe. Kho booster được lưu riêng. Chỉ thắng khi cả ba khu vực trống.
- [Solver](../Assets/Core/Solver.cs) xét xe có đường ra và xe người chơi có thể gọi lại từ dự bị. Việc quay lui để thử nhánh khác không dùng lượt Hoàn tác. Chỉ số âm `-1-i` biểu diễn ô dự bị `i` tính từ 0. Cùng một tập xe trên bản đồ có thể dẫn tới các trạng thái dự bị khác nhau.
- Khi tráo, game thử tối đa bốn cách chia ngẫu nhiên và hai cách ưu tiên màu đang chờ ở các lối ra. Mỗi phương án được thử tới 256 trạng thái để giới hạn thời gian chờ. Hết lượt thử chỉ có nghĩa chưa tìm được cách tráo, không kết luận ván vô nghiệm.
- [HarborGame](../Assets/Runtime/HarborGameBoosters.cs) chờ các xe đã chọn cập phà rồi mới chạy booster. [Yard](../Assets/Runtime/YardBoosters.cs) điều khiển sàn phụ, đường bay và hiệu ứng. [Âm thanh](Audio.md) giữ nguyên nhạc nền và chuỗi nốt ghép.
- [Bài kiểm thử](../Tools/Check/BoosterTests.cs) bao gồm các ô trống xen kẽ, trạng thái đầy, lời giải sau khi tráo, kéo xe bị chắn, hoàn tác và chơi đến hết năm màn.

```sh
dotnet run --project Tools/Check -c Release -- --campaign --simulate
```
