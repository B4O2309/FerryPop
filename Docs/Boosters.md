# Bốn booster trên phà Cảng Mây

[Xem video 4 booster](Boosters.mp4) · [Hàng dự bị 7 chỗ](Reserve.png) · [Cứu phà khi đầy](Rescue.png)

Mỗi nút ở thanh dưới dùng được nhiều lần. Hai nút nhỏ cạnh lời nhắc mở **Gợi ý** và **Chơi lại**. Muốn thử độ khó gốc, hãy giải cả năm màn mà không dùng booster. Cả năm lời giải chuẩn vẫn chỉ dùng thao tác đưa xe lên phà.

| Nút | Tác dụng | Giới hạn |
| --- | --- | --- |
| Hoàn tác | Khôi phục trạng thái trước thao tác gần nhất. Một lần hút hai xe cũng chỉ cần hoàn tác một lần. | Khi chưa có thao tác, bàn giữ nguyên. |
| Tráo xe | Hoán đổi màu giữa các ô đang có xe trên bãi. Giữ nguyên viền, vật cản, khoảng trống và xe ở cả hai hàng trên phà. | Chỉ áp dụng khi tìm được lời giải trọn vẹn mà không cần booster khác. Nếu không tìm được cách tráo hợp lệ, không thay đổi ván hay lịch sử. |
| Dự bị | Đưa xe trên phà xuống hàng viền xanh ngọc. Chạm một xe bên dưới để đưa nó trở lại hàng trên. | Nếu hàng dưới chỉ còn `k` chỗ thì lấy tối đa `k` xe cuối hàng trên. Khi cả hàng dưới đã đầy, cần lấy bớt xe ra trước. |
| Nam châm | Chọn màu ở ô cuối đang có xe trên phà. Một xe đang chờ thì hút thêm hai, hai xe đang chờ thì hút thêm một. | Có thể lấy xe đang bị chặn. Lấy xe trên bãi trước. Nếu thiếu, lấy thêm xe cùng màu từ hàng dự bị. |

## Thử ngay ở Bến Nắng

1. Chạm hai xe đỏ ở hai bên lối ra rồi bấm **Dự bị**. Cả hai chuyển xuống dưới, hàng trên trống.
2. Chạm một xe đỏ dự bị, sau đó chạm xe đỏ còn lại trên bãi. Lúc này có hai xe đỏ trên phà.
3. Chạm xe đỏ cuối ở hàng dự bị để ghép ba. Hàng dưới tự thu lại.
4. Chạm một xe lam rồi bấm **Nam châm**. Hai xe lam còn lại hợp thành bộ với xe trên phà.
5. Bấm **Hoàn tác** để kiểm tra cả hai xe vừa hút đều trở về đúng ô. Thử **Tráo xe** khi còn nhiều màu trên bãi.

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

Giả sử hàng trên đang có đỏ và lam. Bạn chạm thêm một xe đỏ. Nó được xếp cạnh xe đỏ cũ, nên thứ tự mới là **đỏ, đỏ, lam**. Nam châm vẫn hút **hai xe lam** vì lam ở cuối hàng. Game xử lý cả bộ trong một thao tác, kể cả khi không còn đủ hai ô trống. Khi phà đầy, bảng Kẹt bến cho phép hoàn tác, chơi lại hoặc dùng Dự bị và Nam châm nếu phù hợp.

## Kiểm tra cách triển khai

- [Puzzle](../Assets/Core/Puzzle.cs) lưu vị trí, màu xe, hàng chính, các ô dự bị và bộ đếm trong cùng một bước hoàn tác. Chỉ thắng khi cả ba khu vực trống.
- [Solver](../Assets/Core/Solver.cs) xét xe có đường ra và xe người chơi có thể gọi lại từ dự bị. Chỉ số âm `-1-i` biểu diễn ô dự bị `i` tính từ 0. Cùng một tập xe trên bản đồ có thể dẫn tới các trạng thái dự bị khác nhau.
- Khi tráo, game thử tối đa bốn cách chia ngẫu nhiên và hai cách ưu tiên màu đang chờ ở các lối ra. Mỗi phương án được thử tới 256 trạng thái để giới hạn thời gian chờ. Hết lượt thử chỉ có nghĩa chưa tìm được cách tráo, không kết luận ván vô nghiệm.
- [HarborGame](../Assets/Runtime/HarborGameBoosters.cs) chờ các xe đã chọn cập phà rồi mới chạy booster. [Yard](../Assets/Runtime/YardBoosters.cs) điều khiển sàn phụ, đường bay và hiệu ứng. [Âm thanh](Audio.md) giữ nguyên nhạc nền và chuỗi nốt ghép.
- [Bài kiểm thử](../Tools/Check/BoosterTests.cs) bao gồm các ô trống xen kẽ, trạng thái đầy, lời giải sau khi tráo, kéo xe bị chắn, hoàn tác và chơi đến hết năm màn.

```sh
dotnet run --project Tools/Check -c Release -- --campaign --simulate
```
