# Thiết kế và kiểm tra màn · Ferry Pop 5.5

**[Cấu hình viền trong JSON](#cấu-hình-viền-trong-json)** · [Vẽ trực tiếp trong Unity](LevelEditor.md#vẽ-viền-bản-đồ) · [Đo độ khó](#đo-độ-khó)

## Thêm màn 6

Lưu ví dụ dưới đây thành [`Assets/Resources/Levels/06.json`](../Assets/Resources/Levels/) với mã hóa UTF-8. Unity đọc các tệp khi khởi động và sắp theo `id`. Dừng và bật lại Play để thấy màn mới. Bản WebGL cần được build lại để nhúng tệp.

```json
{
  "id": 6,
  "title": "Cảng Trăng",
  "tip": "Mở lối ở giữa để đón xe bên dưới.",
  "trayCapacity": 5,
  "rows": [
    "BB#YR",
    "G...B",
    "YRGYG",
    "##R##"
  ]
}
```

Mỗi màn cần `id` nguyên dương duy nhất, tên ngắn và các hàng dài bằng nhau. Tối đa 7 hàng và 7 cột. Hàng đầu giáp bến. Một xe đi được khi có đường lên mép trên qua các ô trống, chỉ rẽ ngang hoặc dọc. Hai cạnh bên và mép dưới không phải lối ra.

Trường `trayCapacity` là số chỗ trên phà của riêng màn đó. Chọn số nguyên từ **3 đến 7**. Tệp cũ thiếu trường này mặc định có 7 chỗ. Giá trị ghi rõ như `0`, `2` hoặc `8` sẽ bị từ chối khi kiểm tra. Trong [Level Editor](LevelEditor.md), chỉnh **Số chỗ trên phà** rồi bấm **Kiểm tra** trước khi lưu.

| Ký hiệu | Ý nghĩa |
| --- | --- |
| `R B Y G P O` | Đỏ, xanh dương, vàng, xanh lá, tím, cam |
| `.` | Đường trống |
| `#` | Chướng ngại cố định |

Mỗi màu xuất hiện theo bội số của 3. Điều kiện này chưa đủ để bảo đảm có lời giải. Chẳng hạn, `["###", "RRR"]` đủ ba xe đỏ nhưng bị chặn hết lối ra.

## Cấu hình viền trong JSON

Mỗi màn có thể thêm trường `border`. Khi bỏ qua trường này, bốn cạnh có độ dày bổ sung bằng 0 và xe được đi qua mọi ô trống còn thông. Muốn thử nhanh trong Unity, mở **Ferry Pop → Level Editor**, bấm tên màn rồi chọn **Mẫu viền**. Hai tệp [Cổng Mây](../Assets/Editor/BorderExamples/06.json) và [Cánh Buồm Đôi](../Assets/Editor/BorderExamples/07.json) mở thành bản nháp. Chỉ **Lưu JSON** mới đưa chúng vào `Assets/Resources/Levels`.

Ví dụ sau dùng lưới 5 × 4. Bốn ô đầu hàng trên là viền, chỉ còn cửa ra ở cột 5. Cả ba xe đỏ phải đi qua cửa đó. Tọa độ xe và vật cản vẫn lấy từ `rows`.

```json
{
  "id": 8,
  "title": "Một cửa",
  "tip": "Đưa xe vòng qua cửa bên phải.",
  "trayCapacity": 5,
  "rows": [".....", ".#...", "RRR..", "....."],
  "border": {
    "thickness": 10,
    "left": 25,
    "right": 5,
    "top": 18,
    "bottom": 30,
    "mask": ["XXXX.", ".....", ".....", "....."]
  }
}
```

| Trường trong `border` | Quy ước |
| --- | --- |
| `thickness` | Độ dày chung cho cả bốn cạnh. Số nguyên từ 0 đến 50, theo phần trăm cạnh một ô. |
| `left`, `right`, `top`, `bottom` | Mỗi cạnh được cộng thêm từ 0 đến 50 theo cùng đơn vị. Cạnh trái trong ví dụ là 10 + 25 = 35% một ô. |
| `mask` | Có thể bỏ qua hoặc để `[]`. Khi vẽ viền theo ô, cần đúng số hàng và số cột của `rows`. Mỗi `X` dành một ô cho viền. Dấu `.` để ô đó theo quy tắc của `rows`. |

**Độ dày** làm thay đổi vùng hiển thị và vùng nhận chạm. Nếu chỉ đổi độ dày, thứ tự ô và đường giải theo ô vẫn giữ nguyên. **Mặt nạ** thay đổi các lối đi được phép. Đổi một ký tự `X` có thể làm thay đổi lời giải.

Chỉ đặt `X` lên dấu `.` trong `rows`. Mỗi cụm `X` phải nối theo chiều ngang hoặc dọc tới ít nhất một cạnh ngoài. Một đảo ở giữa lưới dùng `#` trong `rows`. Hàng đầu của `mask` cần ít nhất một dấu `.`. Bộ giải kiểm tra thêm lối đi thực sự vì vật cản vẫn có thể chắn cửa đó. [MapBorder](../Assets/Core/MapBorder.cs) kiểm tra các điều kiện của viền khi nạp và lưu.

## Bố cục theo kích thước lưới

Cả năm màn dùng chung nền Cảng Mây (`Airship`). Viền dày gom chín xe của Bến Nắng vào giữa boong. Viền mỏng ở Eo Song Đảo dành chỗ cho bảy cột xe và hai lối ra. Các màn đều dùng `"mask": []` để giữ nguyên đường đi qua các ô trống trong `rows`.

Năm cột từ **Toàn viền** đến **Dưới** ghi đúng giá trị thanh trượt trong [Level Editor](LevelEditor.md#cân-bố-cục-mà-vẫn-giữ-đường-đi). Bốn cạnh ghi phần cộng thêm, theo phần trăm cạnh một ô. Kích thước ô tính theo chiều rộng × chiều cao trên canvas 900 × 1600.

| Màn | Toàn viền | Trái | Phải | Trên | Dưới | Kích thước ô |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [1 · Bến Nắng](../Assets/Resources/Levels/01.json) | 50 | 15 | 15 | 2 | 17 | 173,49 × 178,04 |
| [2 · Cầu Gió](../Assets/Resources/Levels/02.json) | 42 | 8 | 8 | 0 | 8 | 149,20 × 151,63 |
| [3 · Vịnh San Hô](../Assets/Resources/Levels/03.json) | 30 | 2 | 2 | 0 | 4 | 132,27 × 132,27 |
| [4 · Đảo Vẹt](../Assets/Resources/Levels/04.json) | 17 | 1 | 1 | 0 | 2 | 117,30 × 117,30 |
| [5 · Eo Song Đảo](../Assets/Resources/Levels/05.json) | 6 | 2 | 2 | 0 | 4 | 104,19 × 104,19 |

[DockView](../Assets/Runtime/Views/DockView.cs) chia khung 746 × 746 cho số ô và phần viền của từng trục. Ví dụ, Bến Nắng có ba cột và mỗi bên dành 0,65 ô cho viền. Mỗi ô rộng `746 / (3 + 0,65 + 0,65) ≈ 173,49`. Xe, vật cản, vùng nhận chạm và đường chạy dùng chung lưới sau khi trừ viền.

[FerryView](../Assets/Runtime/Views/FerryView.cs) căn giữa đúng số ô đỗ, chừa một làn để xe rẽ phía trên lưới. [CarView](../Assets/Runtime/Views/CarView.cs) tính một cỡ xe vừa cả ô lưới lẫn ô đỗ. So với màn 4 và 5, xe ở màn 1 và 2 lớn hơn 30%, xe ở màn 3 lớn hơn khoảng 17%. Trong cùng một màn, xe giữ nguyên cỡ từ lúc rời lưới đến khi đỗ, kể cả khi hoàn tác.

## Kiểm tra

Trong Unity chọn **Ferry Pop → Check all levels**. Console in đường giải theo thứ tự ô, bắt đầu từ 0 ở góc trên trái. Chỉ số ô bằng `hàng × chiều rộng + cột`, cả hai tính từ 0.

Để chạy kiểm thử, kiểm tra một tệp hoặc đo độ khó, dùng .NET SDK 10 từ thư mục gốc của repo.

```sh
dotnet run --project Tools/Check -c Release
dotnet run --project Tools/Check -c Release -- Assets/Resources/Levels/05.json
dotnet run --project Tools/Check -c Release -- Assets/Editor/BorderExamples/06.json
dotnet run --project Tools/Check -c Release -- Assets/Editor/BorderExamples/07.json
dotnet run --project Tools/Check -c Release -- --simulate
```

Công cụ trả về mã lỗi khác 0 nếu dữ liệu sai, màn vô nghiệm hoặc hết ngân sách tìm kiếm. `UNKNOWN` nghĩa là chưa đủ dữ kiện. `UNSOLVABLE` nghĩa là đã duyệt hết các trạng thái có thể đến với số chỗ đã chọn mà không tìm được đường thắng. Ví dụ **Cảng Trăng** có lời giải 12 lượt với 5 chỗ và chỉ cần tối thiểu 3 chỗ. Các mẫu **Cổng Mây**, **Cánh Buồm Đôi** và **Một cửa** có lời giải lần lượt là 15, 27 và 3 lượt.

## Đo độ khó

Mỗi lượt lấy đúng một xe nên mọi cách thắng đều cần số lượt bằng số xe. Công cụ đo thêm hai đại lượng để đánh giá độ khó khi giữ chỗ.

- **Số xe chờ lúc đông nhất** (`min peak`) được tính theo cách thắng tiết kiệm chỗ nhất. Mỗi lượt, nếu đủ bộ ba thì xóa bộ trước khi đếm. Công cụ thử giải với tối đa 2 xe chờ, sau đó tăng dần giới hạn đến khi có lời giải.
- **Số chỗ tối thiểu** (`min berths`) bằng số xe chờ lúc đông nhất cộng 1. Phải chừa một chỗ để nhận xe tiếp theo, kể cả khi xe đó hoàn thành bộ ba. Đây là chỉ số **Cần ít nhất … chỗ** trong Level Editor.

| Màn | Lưới | Xe | Chỗ trên phà | Xe chờ lúc đông nhất | Chỗ tối thiểu | Thắng khi chọn đều | Thắng khi ưu tiên ghép |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 · Bến Nắng | 3 × 3 | 9 | 5 | 2 | 3 | 636 | 1.000 |
| 2 · Cầu Gió | 4 × 4 | 15 | 5 | 3 | 4 | 18 | 895 |
| 3 · Vịnh San Hô | 5 × 5 | 21 | 6 | 4 | 5 | 1 | 384 |
| 4 · Đảo Vẹt | 6 × 6 | 30 | 7 | 5 | 6 | 1 | 182 |
| 5 · Eo Song Đảo | 7 × 7 | 39 | 7 | 6 | 7 | 0 | 89 |

Hai cột cuối là số ván thắng trên 1.000 ván mô phỏng cho từng chiến thuật và từng màn. Mỗi lượt, chiến thuật chọn đều rút ngẫu nhiên một xe có đường đi. Chiến thuật ưu tiên ghép chọn màu đang có nhiều xe chờ nhất trong các màu đi được, rồi rút ngẫu nhiên khi hòa. Cả hai dùng `System.Random(2026 + id)` trên .NET 10 và không hoàn tác. Các số liệu đánh giá hai chiến thuật tự động, chưa đo hành vi người chơi thật.

Màn 1 dạy ghép ba xe đỏ ngay hàng đầu. Màn 2 cho người chơi rẽ qua ô trống để lấy xe cùng màu. Dù cả hai phà đều có 5 chỗ, màn 2 chỉ dư một chỗ so với mức tối thiểu. Màn 3 yêu cầu đi vòng qua vật cản. Màn 4 có sáu màu chia thành hai nhánh.

Màn 5 có hai cửa hẹp và buộc người chơi có lúc giữ sáu xe. Khi đó, xe thứ bảy chỉ an toàn nếu tạo thành bộ ba. Ví dụ một mở đầu hợp lệ là chạm lần lượt vào các ô `1, 5, 8, 12, 15, 22, 29`. Xe ở ô 29 hoàn thành bộ xanh lá và giải phóng ba chỗ.

## Vì sao có thể kiểm tra nhanh?

- [Puzzle](../Assets/Core/Puzzle.cs) tìm đường theo chiều rộng từ các cửa ở mép trên, bỏ qua ô viền `X` và vật cản `#`. Khi gặp xe, thuật toán đánh dấu xe đó rồi dừng nhánh. Dãy ô nối ngược về mép trên cũng chính là đường cho hoạt ảnh.
- [Solver](../Assets/Core/Solver.cs) thử theo chiều sâu, ưu tiên màu có sẵn hai xe chờ. Khi gặp ngõ cụt, thuật toán hoàn tác và thử lựa chọn khác. Bản sao bàn chơi bảo đảm gợi ý không thay đổi ván hiện tại.
- Tối đa 49 ô vừa trong một số 64 bit. Mỗi bit đánh dấu còn xe hay không. Cùng bố cục ban đầu và cùng tập xe còn lại thì số xe mỗi màu trên bến bằng số xe đã lấy của màu đó chia dư cho 3. Thứ tự trên bến không ảnh hưởng lượt hợp lệ. Nhờ vậy việc bỏ qua trạng thái đã thăm không làm mất lời giải.
- [Bộ kiểm thử](../Tools/Check/RuleTests.cs) phát lại đường giải, kiểm tra từng ô đi qua, các sức chứa từ 3 đến 7, trường hợp ghép vào chỗ cuối, hoàn tác lúc thắng hoặc thua, đường bị chặn và giới hạn tìm kiếm.
