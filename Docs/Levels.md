# Thiết kế và kiểm tra màn

## Thêm màn 6

Lưu ví dụ dưới đây thành [`Assets/Resources/Levels/06.json`](../Assets/Resources/Levels/) với mã hóa UTF-8. Unity đọc các tệp khi khởi động và sắp theo `id`. Dừng và bật lại Play để thấy màn mới. Bản WebGL cần được build lại để nhúng tệp.

```json
{
  "id": 6,
  "title": "Cảng Trăng",
  "tip": "Mở lối ở giữa để đón xe bên dưới.",
  "rows": [
    "BB#YR",
    "G...B",
    "YRGYG",
    "##R##"
  ]
}
```

Mỗi màn cần `id` nguyên dương duy nhất, tên ngắn và các hàng dài bằng nhau. Tối đa 7 hàng và 7 cột. Hàng đầu giáp bến. Một xe đi được khi có đường lên mép trên qua các ô trống, chỉ rẽ ngang hoặc dọc. Hai cạnh bên và mép dưới không phải lối ra.

| Ký hiệu | Ý nghĩa |
| --- | --- |
| `R B Y G P O` | Đỏ, xanh dương, vàng, xanh lá, tím, cam |
| `.` | Đường trống |
| `#` | Chướng ngại cố định |

Mỗi màu xuất hiện theo bội số của 3. Điều kiện này chưa đủ để bảo đảm có lời giải. Chẳng hạn, `["###", "RRR"]` đủ ba xe đỏ nhưng bị chặn hết lối ra.

## Kiểm tra

Trong Unity chọn **Ferry Pop → Check all levels**. Console in đường giải theo thứ tự ô, bắt đầu từ 0 ở góc trên trái. Chỉ số ô bằng `hàng × chiều rộng + cột`, cả hai tính từ 0.

Để chạy kiểm thử, kiểm tra một tệp hoặc đo độ khó, dùng .NET SDK 10 từ thư mục gốc của repo.

```sh
dotnet run --project Tools/Check -c Release
dotnet run --project Tools/Check -c Release -- Assets/Resources/Levels/05.json
dotnet run --project Tools/Check -c Release -- --simulate
```

Công cụ trả về mã lỗi khác 0 nếu dữ liệu sai, màn vô nghiệm hoặc hết ngân sách tìm kiếm. `UNKNOWN` nghĩa là chưa đủ dữ kiện. `UNSOLVABLE` nghĩa là đã duyệt hết các trạng thái có thể đến mà không tìm được đường thắng. Ví dụ màn 6 ở trên có lời giải 12 lượt.

## Đo độ khó

Mỗi lượt lấy đúng một xe nên mọi lời giải thắng của một màn đều dài bằng số xe. Để đo việc giữ chỗ, công cụ tính **số xe chờ tối thiểu ở thời điểm đông nhất**. Sau mỗi lượt, ba xe cùng màu rời bến ngay, rồi mới đếm số xe chờ. Công cụ thử giải với tối đa 2 xe chờ, sau đó tăng dần giới hạn đến khi tìm được lời giải.

| Màn | Thử thách mới | Xe | Số xe chờ tối thiểu lúc đông nhất | Thắng khi chọn đều | Thắng khi ưu tiên ghép |
| --- | --- | ---: | ---: | ---: | ---: |
| 1 · Bến Nắng | Học ghép 3 xe đỏ ngay hàng đầu | 9 | 2 | 1.000 | 1.000 |
| 2 · Cầu Gió | Rẽ qua đường trống để lấy xe cùng màu | 15 | 3 | 504 | 1.000 |
| 3 · Vịnh San Hô | Đi vòng qua chướng ngại | 21 | 4 | 72 | 584 |
| 4 · Đảo Vẹt | Phối hợp sáu màu giữa hai nhánh | 30 | 5 | 1 | 182 |
| 5 · Eo Song Đảo | Chỉ có hai lối hẹp, phải tính trước bộ cứu chỗ cuối | 39 | 6 | 0 | 89 |

Hai cột cuối là số ván thắng trên 1.000 ván mô phỏng cho từng chiến thuật và từng màn. Mỗi lượt, chiến thuật chọn đều rút ngẫu nhiên một xe có đường đi. Chiến thuật ưu tiên ghép chọn màu đang có nhiều xe chờ nhất trong các màu đi được, rồi rút ngẫu nhiên khi hòa. Cả hai dùng `System.Random(2026 + id)` trên .NET 10 và không hoàn tác. Các số liệu đánh giá hai chiến thuật tự động, chưa đo hành vi người chơi thật.

Màn 5 buộc người chơi có lúc giữ sáu xe. Khi đó, xe thứ bảy chỉ an toàn nếu tạo thành bộ ba. Ví dụ một mở đầu hợp lệ là chạm lần lượt vào các ô `1, 5, 8, 12, 15, 22, 29`. Xe ở ô 29 hoàn thành bộ xanh lá và giải phóng ba chỗ.

## Vì sao có thể kiểm tra nhanh?

- [Puzzle](../Assets/Core/Puzzle.cs) tìm đường theo chiều rộng từ tất cả ô ở mép trên. Khi gặp xe, thuật toán đánh dấu xe đó rồi dừng nhánh. Dãy ô nối ngược về mép trên cũng chính là đường cho hoạt ảnh.
- [Solver](../Assets/Core/Solver.cs) thử theo chiều sâu, ưu tiên màu có sẵn hai xe chờ. Khi gặp ngõ cụt, thuật toán hoàn tác và thử lựa chọn khác. Bản sao bàn chơi bảo đảm gợi ý không thay đổi ván hiện tại.
- Tối đa 49 ô vừa trong một số 64 bit. Mỗi bit đánh dấu còn xe hay không. Cùng bố cục ban đầu và cùng tập xe còn lại thì số xe mỗi màu trên bến bằng số xe đã lấy của màu đó chia dư cho 3. Thứ tự trên bến không ảnh hưởng lượt hợp lệ. Nhờ vậy việc bỏ qua trạng thái đã thăm không làm mất lời giải.
- [Bộ kiểm thử](../Tools/Check/RuleTests.cs) phát lại đường giải, kiểm tra từng ô đi qua, trường hợp ghép vào chỗ thứ bảy, hoàn tác lúc thắng hoặc thua, đường bị chặn và giới hạn tìm kiếm.
