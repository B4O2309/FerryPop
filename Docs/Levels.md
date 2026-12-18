# Thiết kế và kiểm tra màn · Ferry Pop 7.1

[Kho booster chung](LevelEditor.md#kho-booster-chung) và mốc hỗ trợ khi thua nằm trong tệp riêng. Mỗi màn lưu quà thắng lần đầu trong `firstClearRewards`. Bốn trường `undo`, `shuffle`, `reserve` và `magnet` nhận số nguyên từ 0 đến 99. Màn cũ thiếu phần này sẽ không phát quà. Các số liệu dưới đây đo độ khó khi chơi từ đầu, không dùng [booster](Boosters.md). Khi thử trong game, Dự bị và Nam châm có thể mở thêm cơ hội cứu lượt.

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

[Năm màn](Campaign.png) dùng chung nền Cảng Mây và thân phà `Airship`. Mặt nạ `border.mask` tạo cửa trên viền. Vật cản `#` trong `rows` chia nhánh bên trong. Mọi cửa đều dẫn tới khoảng trống chung trước hàng đỗ. Số cột dưới đây đếm từ trái sang phải, bắt đầu từ 1.

| Màn | Viền hàng đầu | Cột mở | Thiết kế | Xe đi được lúc đầu |
| --- | --- | --- | --- | ---: |
| [Bến Nắng](SunPier.png) | `XX.XX` | 3 | Một cửa giữa, đệm ở cuối lưới | 3 |
| [Cầu Gió](WindBridge.png) | `X.X.X` | 2 và 4 | Hai cửa cách nhau một ô viền, đệm ở giữa | 5 |
| [Vịnh San Hô](CloudPort.png) | `X..XXX` | 2–3 | Một cửa rộng lệch trái, thanh ngang hai ô | 2 |
| [Đảo Vẹt](Tower.png) | `X.X.X.X` | 2, 4 và 6 | Ba cửa, hai đệm dọc dài hai ô | 5 |
| [Eo Song Đảo](Boarding.png) | `XXX.XXX` | 4 | Hai nhánh quanh thanh chắn ba ô, cùng ra cửa giữa | 1 |

Năm cột từ **Toàn viền** đến **Dưới** ghi đúng giá trị thanh trượt trong [Level Editor](LevelEditor.md#cân-bố-cục-mà-vẫn-giữ-đường-đi). Bốn cạnh ghi phần cộng thêm, theo phần trăm cạnh một ô. Kích thước ô tính theo chiều rộng × chiều cao trên canvas 900 × 1600.

| Màn | Toàn viền | Trái | Phải | Trên | Dưới | Kích thước ô |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| [1 · Bến Nắng](../Assets/Resources/Levels/01.json) | 16 | 6 | 6 | 46 | 50 | 137,13 × 141,29 |
| [2 · Cầu Gió](../Assets/Resources/Levels/02.json) | 24 | 2 | 2 | 0 | 6 | 135,14 × 134,66 |
| [3 · Vịnh San Hô](../Assets/Resources/Levels/03.json) | 14 | 5 | 5 | 36 | 43 | 116,93 × 122,90 |
| [4 · Đảo Vẹt](../Assets/Resources/Levels/04.json) | 4 | 2 | 2 | 34 | 41 | 104,78 × 109,22 |
| [5 · Eo Song Đảo](../Assets/Resources/Levels/05.json) | 6 | 2 | 2 | 0 | 4 | 104,19 × 104,19 |

[DockView](../Assets/Runtime/Views/DockView.cs) chia khung 746 × 746 cho số ô và phần viền của từng trục. Ví dụ, Bến Nắng có năm cột và mỗi bên dành 0,22 ô cho viền. Mỗi ô rộng `746 / (5 + 0,22 + 0,22) ≈ 137,13`. Xe, vật cản, vùng nhận chạm và đường chạy dùng chung lưới sau khi trừ viền.

[FerryView](../Assets/Runtime/Views/FerryView.cs) căn giữa đúng số ô đỗ, chừa một làn để xe rẽ phía trên lưới. [CarView](../Assets/Runtime/Views/CarView.cs) tính một cỡ xe vừa cả ô lưới lẫn ô đỗ. Chiều rộng xe trên canvas là 122,30 ở màn 1, 109,76 ở màn 2 và 3, 94,08 ở màn 4 và 5. Trong cùng một màn, xe giữ nguyên cỡ từ lúc rời lưới đến khi đỗ, kể cả khi hoàn tác.

## Kiểm tra

Trong Unity chọn **Ferry Pop → Check all levels**. Console in đường giải theo thứ tự ô, bắt đầu từ 0 ở góc trên trái. Chỉ số ô bằng `hàng × chiều rộng + cột`, cả hai tính từ 0.

Để chạy kiểm thử, kiểm tra một tệp hoặc đo độ khó, dùng .NET SDK 10 từ thư mục gốc của repo.

```sh
dotnet run --project Tools/Check -c Release
dotnet run --project Tools/Check -c Release -- Assets/Resources/Levels/05.json
dotnet run --project Tools/Check -c Release -- Assets/Editor/BorderExamples/06.json
dotnet run --project Tools/Check -c Release -- Assets/Editor/BorderExamples/07.json
dotnet run --project Tools/Check -c Release -- --campaign --simulate
```

`--campaign` đối chiếu năm màn có ID 1–5 với [các mục tiêu thiết kế](../Tools/Check/CampaignTests.cs), gồm cửa ra, xe mở đầu và số chỗ tối thiểu. Công cụ thử cả 25 tổ hợp màn và sức chứa từ 3 đến 7. Có 15 tổ hợp giải được và 10 tổ hợp vô nghiệm. Bỏ tùy chọn này khi chỉ kiểm tra một bản nháp. `--simulate` bật mô phỏng bên dưới.

Công cụ trả về mã lỗi khác 0 nếu dữ liệu sai, màn vô nghiệm hoặc hết ngân sách tìm kiếm. `UNKNOWN` nghĩa là chưa đủ dữ kiện. `UNSOLVABLE` nghĩa là đã duyệt hết các trạng thái có thể đến với số chỗ đã chọn mà không tìm được đường thắng. Ví dụ **Cảng Trăng** có lời giải 12 lượt với 5 chỗ và chỉ cần tối thiểu 3 chỗ. Các mẫu **Cổng Mây**, **Cánh Buồm Đôi** và **Một cửa** có lời giải lần lượt là 15, 27 và 3 lượt.

## Đo độ khó

Mỗi lượt lấy đúng một xe nên mọi cách thắng đều cần số lượt bằng số xe. Công cụ đo thêm hai đại lượng để đánh giá độ khó khi giữ chỗ.

- **Số xe chờ lúc đông nhất** (`min peak`) được tính theo cách thắng tiết kiệm chỗ nhất. Mỗi lượt, nếu đủ bộ ba thì xóa bộ trước khi đếm. Công cụ thử giải với tối đa 2 xe chờ, sau đó tăng dần giới hạn đến khi có lời giải.
- **Số chỗ tối thiểu** (`min berths`) bằng số xe chờ lúc đông nhất cộng 1. Phải chừa một chỗ để nhận xe tiếp theo, kể cả khi xe đó hoàn thành bộ ba. Đây là chỉ số **Cần ít nhất … chỗ** trong Level Editor.

| Màn | Lưới | Xe | Chỗ trên phà | Xe chờ lúc đông nhất | Chỗ tối thiểu | Thắng khi chọn đều | Thắng khi ưu tiên ghép |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 · Bến Nắng | 5 × 4 | 9 | 5 | 2 | 3 | 729 | 1.000 |
| 2 · Cầu Gió | 5 × 5 | 15 | 5 | 3 | 4 | 46 | 851 |
| 3 · Vịnh San Hô | 6 × 5 | 21 | 6 | 4 | 5 | 7 | 488 |
| 4 · Đảo Vẹt | 7 × 6 | 30 | 7 | 5 | 6 | 0 | 197 |
| 5 · Eo Song Đảo | 7 × 7 | 39 | 7 | 6 | 7 | 0 | 94 |

Hai cột cuối là số ván thắng trên 1.000 ván mô phỏng cho từng chiến thuật và từng màn. Mỗi lượt, chiến thuật chọn đều rút ngẫu nhiên một xe có đường đi. Chiến thuật ưu tiên ghép chọn màu đang có nhiều xe chờ nhất trong các màu đi được, rồi rút ngẫu nhiên khi hòa. Cả hai dùng `System.Random(2026 + id)` trên .NET 10 và không hoàn tác. Các số liệu đánh giá hai chiến thuật tự động, chưa đo hành vi người chơi thật.

Màn 1 chỉ có ba xe đỏ đi được ngay từ đầu. Chọn cả ba để học cách giải phóng chỗ. Màn 2 có hai cửa và vẫn có 5 chỗ nhưng chỉ còn dư một chỗ so với mức tối thiểu. Ở màn 3, người chơi mở đường vòng qua thanh chắn. Sang màn 4, người chơi phải cân nhắc sáu màu xe đi qua ba cửa khác nhau.

### Màn 5 và quyết định ở lượt thứ bảy

Xe cam đầu tiên mở hai nhánh. Thử cùng một khởi đầu `10, 9, 8` (cam, tím, lục), sau đó chọn một trong ba chuỗi dưới đây. Chỉ số ô tính từ 0, giữ nguyên cả sau khi xe rời đi.

| Bốn lượt tiếp theo | Kết quả sau lượt 7 |
| --- | --- |
| `15, 22, 23, 11` | Xe lam lấp chỗ cuối mà chưa ghép được bộ. Phà đầy, người chơi thua và có thể hoàn tác. |
| `15, 22, 23, 24` | [Xe cam thứ ba](OrangeTurn.png) đi qua các ô `24, 23, 22, 15, 8, 9, 10, 3` để ghép bộ. Phà còn 4 xe, có đường thắng trong 32 lượt tiếp theo. |
| `7, 14, 11, 12` | Xe vàng thứ ba cũng giải phóng 3 chỗ. Ván vẫn tiếp diễn nhưng bộ giải xác nhận từ đây không thể thắng nếu chỉ đưa xe lên phà. |

Hai lần ghép đều giải phóng cùng số chỗ. Khác biệt nằm ở những xe được mở đường cho lượt sau. Đó là lý do cần tính xa hơn bộ ba gần nhất.

[Kiểm thử màn 5](../Tools/Check/CampaignTests.cs) duyệt hết 502 thứ tự chạm hợp lệ trong bảy lượt đầu. Không thể ghép sớm hơn lượt 7. Có 25 chuỗi ghép được bộ ở lượt 7, trong đó 10 chuỗi cho phép thắng mà không cần hoàn tác. Hai thứ tự khác nhau có thể dẫn tới cùng một trạng thái. Đây là số chuỗi nước đi, không đo tỉ lệ thắng của người chơi.

## Vì sao có thể kiểm tra nhanh?

- [Puzzle](../Assets/Core/Puzzle.cs) tìm đường theo chiều rộng từ các cửa ở mép trên, bỏ qua ô viền `X` và vật cản `#`. Khi gặp xe, thuật toán đánh dấu xe đó rồi dừng nhánh. Dãy ô nối ngược về mép trên cũng chính là đường cho hoạt ảnh.
- [Solver](../Assets/Core/Solver.cs) thử theo chiều sâu, ưu tiên màu có sẵn hai xe chờ. Khi gặp ngõ cụt, thuật toán hoàn tác và thử lựa chọn khác. Bộ giải làm việc trên bản sao nên không thay đổi ván hiện tại.
- Tối đa 49 ô vừa trong một số 64 bit. Mỗi bit đánh dấu còn xe hay không. Bộ giải lưu cặp gồm tập xe còn trên bãi và dãy ô dự bị. Với mỗi màu, lấy số xe ban đầu trừ số còn trên bãi và số ở hàng dưới rồi chia lấy dư cho 3 sẽ biết số đang đợi trên phà. Bộ giải chỉ dùng thao tác đưa xe lên phà. Thứ tự xe trên phà không ảnh hưởng các nước đó.
- [Bộ kiểm thử](../Tools/Check/RuleTests.cs) phát lại đường giải, kiểm tra từng ô đi qua, các sức chứa từ 3 đến 7, trường hợp ghép vào chỗ cuối, hoàn tác lúc thắng hoặc thua, đường bị chặn và giới hạn tìm kiếm.

## Hướng dẫn hai bến đầu

[FirstVoyage](../Assets/Core/FirstVoyage.cs) thử các ô 6, 8, 12 ở màn 1 và 5, 9, 7, 13 ở màn 2 trên bản sao của bàn. Ô được đánh số từ 0. Bài hướng dẫn chỉ bật khi đúng màu, có thể đi, ghép được bộ đầu ở bước cuối, còn đúng số xe dự kiến trên phà và bộ giải tìm thấy đường thắng. Nếu dữ liệu mới không còn khớp, game bỏ qua bài đó. Chơi thử trong Level Editor luôn bỏ qua hướng dẫn. Để thử như người mới, chạy từ Splash rồi chọn **Cách chơi → Thử từ màn 1**.
