# Chạy, kiểm tra và đóng gói · Ferry Pop 7.1

## Chạy dự án

1. Dùng Unity Hub thêm thư mục chứa `Assets`, `Packages` và `ProjectSettings`. Phiên bản đã kiểm tra là Unity 6000.3.12f1, đi kèm Web Build Support.
2. Mở `Assets/Scenes/Splash.unity`. Trong Game View chọn 9:16 và nhấn **Play**. Chọn **Chơi ngay** trên trang chủ. Mở thẳng `Harbor.unity` để thử trang chủ mà bỏ qua bước tải.
3. Giữ một xe đỏ để xem đường đi qua cửa giữa. Thả trong cùng ô để đưa xe lên phà hoặc trượt ra ngoài để hủy. Chạm đủ ba xe đỏ để ghép bộ đầu. Với xe bị chặn, các số gợi ý thứ tự dọn đường mà chưa xét sức chứa. **Z** hoàn tác, **R** chơi lại. Nút bốn ô mở danh sách màn. Nhấn **Esc** để trở về ván đang chơi.

Mỗi ngôi sao trong danh sách ghi nhận một màn đã thắng trên thiết bị. [HarborGame.WinKey](../Assets/Runtime/HarborGame.cs) dùng ID, bố cục xe và vật cản, mặt nạ viền và số chỗ trên phà để nhận diện màn. Thay tên, ghi chú thiết kế hay độ dày viền vẫn giữ sao. Khi đổi cửa hoặc sức chứa, người chơi cần thắng lại để nhận sao cho bố cục mới.

Hàng dự bị dùng cùng số chỗ như phà. Chạm vào xe ở hàng dưới để đưa trở lại. Nút **Chơi lại** nằm bên phải Nam châm. Khi hết cả bốn trợ giúp, sau hai lần thua cùng một màn chưa qua, lượt chơi tiếp theo có thể hiện vệt mây tự động theo cấu hình.

## Kiểm tra trước khi xuất

Dùng .NET SDK 10 tại thư mục dự án để kiểm tra luật, đối chiếu [năm bố cục](Levels.md#bố-cục-theo-kích-thước-lưới) và mô phỏng hai chiến thuật.

```sh
dotnet run --project Tools/Check -c Release -- --campaign --simulate
```

Với một bản nháp riêng, truyền đường dẫn tệp thay hai tùy chọn trên. Trong Unity, chạy **Ferry Pop → Tests → Level Editor** để kiểm tra quá trình vẽ, lưu, nạp và phát lại. **Fleet** trong cùng menu kiểm tra kích thước xe thực tế, hướng xe, viền, đường cong và cách ghi nhận sao. [Hướng dẫn kiểm thử](QA.md) có các bước thao tác trực tiếp.

## Khởi động và tiến độ

Build Settings đặt [Splash](../Assets/Scenes/Splash.unity) trước [Harbor](../Assets/Scenes/Harbor.unity). Trên WebGL, trang tải hiển thị tiến độ khởi tạo Unity tới 90%. [HarborSplash](../Assets/Runtime/HarborSplash.cs) tải Harbor bất đồng bộ và cập nhật đoạn cuối tới khi [sẵn sàng lên phà](Splash.png). Home và bàn chơi cùng nằm trong Harbor.

- Home đề xuất bến đầu chưa hoàn thành. Từ ván đang chơi, mở danh sách bến rồi về trang chủ. **Tiếp tục** khôi phục đúng ván trong phiên đó. Tải lại trang sẽ bắt đầu lại bến đề xuất. Tiến độ qua bến, kho trợ giúp và trạng thái từng bài hướng dẫn được lưu cục bộ.
- Ở hai bến đầu, thử làm theo bàn tay hoặc chọn **Bỏ qua** để mở ngay thanh trợ giúp. Mở **Cách chơi → Thử từ màn 1** để bắt đầu lại từ Bến Nắng. Chơi thử bằng Level Editor đưa thẳng tới bãi đã chọn.

Để kiểm thử từ một hồ sơ Chrome trống sau khi đóng gói, dùng Node.js có `playwright` và `sharp`, chạy `node Tools/Check/web-home.cjs` hoặc thêm `--mobile`. [Kịch bản](../Tools/Check/web-home.cjs) kiểm tra thứ tự scene, âm thanh, quay lại ván dở, tập lại, ghép xen màu và nạp lại trang. Ảnh cùng kết quả nằm trong `Build/Tests/Home`.

## Xuất WebGL

Chọn **Ferry Pop → Build WebGL**. Sau khi xuất, Unity nhúng ảnh WebP từ `ArtSource/Launch` vào trang tải. Nếu đổi logo hoặc phà, xuất lại ảnh giao diện rồi chạy `node Tools/Harbor/loading.cjs` trước khi build. Công cụ kiểm tra các liên kết prefab, xác thực JSON, tìm và phát lại lời giải trước khi xuất `Build/Web`. Các tệp trong thư mục này có thể đưa lên hosting tĩnh hỗ trợ WebGL 2 và MIME `application/wasm`. Với máy đã có Python và Node.js, chạy từ thư mục gốc dự án.

```sh
# Chỉ phục vụ trên máy cục bộ
python -m http.server 8080 --bind 127.0.0.1 --directory Build/Web
```

Mở [địa chỉ cục bộ](http://127.0.0.1:8080/). Muốn mở trực tiếp từ ổ đĩa, chạy `node Tools/pack.cjs` rồi mở `Build/FerryPop.html`. Tệp này nhúng chính WebAssembly, dữ liệu và trình nạp vừa build. Không cần máy chủ. Bản build và bộ nhớ đệm Unity không nằm trong Git.

## Tổ chức dự án

| Thành phần | Trách nhiệm |
| --- | --- |
| [Core](../Assets/Core) | Luật và tìm đường bằng C# thuần. Bộ giải và trò chơi dùng chung quy tắc chuyển trạng thái. |
| [Resources/Levels](../Assets/Resources/Levels) | Một JSON mỗi màn. Xem [mẫu màn 6](Levels.md). |
| [Catalog](../Assets/Runtime/Catalog.cs) | Đọc tất cả màn, sắp xếp và kiểm tra mã trùng. |
| [Lưu tiến độ](../Assets/Core/CampaignProgress.cs) và [nhận quà](../Assets/Runtime/HarborGameRewards.cs) | Lưu chênh lệch số lượt so với kho ban đầu, bến đã thắng và các mốc trợ giúp trong một bản ghi PlayerPrefs. Tách việc cộng quà khỏi hoạt ảnh mở nắp và bay về nút. |
| [Điều khiển booster](../Assets/Runtime/HarborGameBoosters.cs) và [chuyển động](../Assets/Runtime/YardBoosters.cs) | Chờ xe cập phà, thực hiện thao tác, cập nhật số lượt ở thanh nút và bảng cứu lượt, rồi phát hiệu ứng. [Quy tắc và kiểm thử](Boosters.md). |
| [HarborGame](../Assets/Runtime/HarborGame.cs) | Nhận thao tác, quản lý trạng thái giao diện, xếp hàng các chuyển động. |
| [Yard](../Assets/Runtime/Yard.cs) | Lấy đường ngắn nhất từ logic, di chuyển xe, chèn xe cạnh màu cùng loại và thu gọn hàng. |
| [RoadGraphic](../Assets/Runtime/Views/RoadGraphic.cs) | Vẽ vệt mây khi giữ xe, học luật hoặc nhận trợ giúp tự động. Vệt mây kết thúc trước hàng đỗ. |
| [DeckPath](../Assets/Runtime/DeckPath.cs) | Bo góc theo chiều dài đoạn, lấy vị trí và tiếp tuyến theo quãng đường. |
| [DeckBlocks](../Assets/Runtime/DeckBlocks.cs) | Ghép vật cản, chọn ảnh và vùng UV cho cả trình vẽ lẫn game. |
| [Spray](../Assets/Runtime/Spray.cs) và [HarborAudio](../Assets/Runtime/HarborAudio.cs) | Tái sử dụng hạt, phát âm thanh theo lớp và nâng cao độ khi ghép liên tiếp. |
| [Prefabs](../Assets/Prefabs) và [Views](../Assets/Runtime/Views) | Các thành phần hiển thị và những tham chiếu chỉnh được trong Inspector. |
| [Editor](../Assets/Editor) | [Vẽ và chơi thử màn](LevelEditor.md), thiết lập nhập tài nguyên, kiểm tra liên kết, phát lại lời giải và dựng WebGL. |
| [Tools/Check](../Tools/Check) | Kiểm thử luật, kiểm tra màn và mô phỏng hai chiến thuật bằng .NET 10. |

### Điều phối nhiều xe

[HarborGameInput](../Assets/Runtime/HarborGameInput.cs) giữ từng ngón riêng. Bắt đầu chạm để xem đường và thả ngay trên xe để xác nhận. Mỗi lần thả kiểm tra lại đường đi và trạng thái phà. Trong Unity, nếu nhiều ngón thả trong cùng khung hình thì game ưu tiên thứ tự bắt đầu chạm. Trên web, [HarborContacts.jslib](../Assets/Plugins/WebGL/HarborContacts.jslib) gom sự kiện con trỏ theo đúng thứ tự trình duyệt phát để giữ cả các lần thả xảy ra giữa hai khung hình. Hai ngón chạm cùng xe cũng chỉ tạo một lượt.

[BoardingLane](../Assets/Runtime/BoardingLane.cs) cho xe trên các lối trống di chuyển song song. Mỗi xe phía sau kiểm tra khoảng cách tới **đoạn đường còn lại** của các xe đi trước. Khi hai xe vào cùng nút giao, xe đến lượt sau chờ ngay trước vùng xung đột. Khi xe trước đi qua, nó có thể tiếp tục. [DeckPath](../Assets/Runtime/DeckPath.cs) chia góc cua thành các đoạn ngắn. Mỗi bước chuyển động cũng được chia nhỏ để tránh nhảy qua vùng cần nhường đường khi tốc độ khung hình giảm.

[Yard](../Assets/Runtime/Yard.cs) cho tối đa 7 xe hoạt động một lúc. Lượt tiếp theo vẫn được ghi nhận ngay nếu hợp lệ. Xe tới đoạn cuối phải đợi đến lượt và có ô trống. Phần dồn hàng, hiệu ứng ghép, nhịp âm thanh và tính thắng thua giữ thứ tự đã xác nhận. Khi dùng Dự bị, xe ở hàng dưới dùng chung đoạn chuyển hàng nên đi lần lượt. Hoàn tác giữa đường dựng lại bàn theo trạng thái trước lượt vừa chọn. Bộ giải và luật ghép không phụ thuộc tốc độ hiển thị.

Chạy **Ferry Pop → Tests → Traffic** để thử cùng lúc toàn bộ lượt của từng lời giải ở ba tốc độ khung hình. Mã kiểm tra nằm ở [TrafficTests](../Assets/Editor/TrafficTests.cs). Sau khi đóng gói HTML, cài Playwright trong môi trường thử có Chrome, rồi chạy `node Tools/Check/web-traffic.cjs` tại thư mục dự án để thử thao tác đa chạm trên bản WebGL. [Kịch bản](../Tools/Check/web-traffic.cjs) dùng hồ sơ trình duyệt mới và bố cục mặc định ở Bến Nắng.

### Chuyển tiến độ từ 5.9

Khi lần đầu mở bản từ 6.0 trở đi trong cùng vùng lưu, [HarborGameBoosters](../Assets/Runtime/HarborGameBoosters.cs) đọc các sao và số lần dùng trước đây. Số dư mới bằng kho ban đầu cộng quà của các bến đã thắng rồi trừ lượt từng dùng, tối thiểu là 0 cho từng loại. Người chưa qua đủ bốn bến đầu có thể thấy ít lượt hơn trước. Phần còn lại sẽ mở khi thắng các bến tương ứng. Dữ liệu mới dùng khóa `ferrypop.campaign.1`.

## Chỉnh 16 prefab

Mở prefab trong Project để sửa các màn cùng lúc. Thay đổi vị trí từng xe và vật cản trên một màn riêng trong **Ferry Pop → Design workspace**. JSON lưu ký hiệu theo ô. Khi vào game, `Yard` đặt các bản thể từ prefab dựa theo lưới và số hàng, cột.

| Nhóm | Tệp | Cách chỉnh |
| --- | --- | --- |
| [Gameplay](../Assets/Prefabs/Gameplay) | Car, Obstacle, ParkingSlot | Trong CarView, chỉnh vùng UV của Fleet.png theo thứ tự `R B Y G P O`, tỉ lệ cao/rộng (`Height Ratio`), độ đầy ô (`Footprint`) và màu xe bị chặn. Obstacle và ParkingSlot giữ bóng và viền gợi ý. |
| [Gameplay](../Assets/Prefabs/Gameplay) | Dock, Ferry | DockView định nghĩa vùng lưới, kích thước ô tối đa, vị trí vùng đón xe (`Exit`) và bán kính bo góc theo kích thước ô (`Turn Radius`, mặc định 0,44). FerryView có 7 điểm neo, hai trục cánh quạt và một thân phà `Airship` dùng chung. Trò chơi bật đúng số chỗ đỗ theo `trayCapacity` rồi căn giữa hàng đỗ. Giữ các điểm này là con trực tiếp của phà. Chỉnh tốc độ quay khi chờ và khi cất cánh trong Inspector. |
| [UI](../Assets/Prefabs/UI) | GameplayHUD, LevelPicker, WinPopup, LosePopup | Các tham chiếu và vùng chạm thuộc prefab. [Bố cục trong ván](../Assets/Runtime/HarborGameHud.cs) và [hộp thoại](../Assets/Runtime/HarborGameDialogs.cs) áp dụng kích thước khi khởi tạo. HarborHud giữ liên kết tới các prefab còn lại. Khi thay hình nút, kiểm tra lại cả vùng nhận chạm. |
| [VFX](../Assets/Prefabs/VFX) | Confetti, Flash, MatchSpark, Ripple, Streamer, Trail, Balloon | Sửa ảnh của mỗi hạt. `Spray` quản lý chuyển động và tái sử dụng hạt. `Yard.Sail` phát ba đợt nổ theo cao độ của âm ghép. |

[CarView.SizeFor](../Assets/Runtime/Views/CarView.cs) tính một kích thước chung theo ô lưới, các ô đỗ đang dùng và khoảng cách giữa các tâm ô. Trên canvas 900 × 1600, kích thước xe lần lượt là 122,30 × 130,87 ở màn 1, 109,76 × 117,44 ở màn 2 và 3 và 94,08 × 100,67 ở hai màn cuối. Thay đổi `Footprint` sẽ áp dụng đồng thời cho xe đang chờ, đang chạy và đã đỗ. Khi thay hình, để đầu xe hướng lên trên. Tọa độ lưới tăng dần xuống dưới, nên `DeckPath` đổi dấu trục dọc khi tính góc quay.

Trên canvas 900 × 1600, `DockView` dùng khung `Grid` 746 × 746 với tâm tại (450, 898), tính từ góc trên trái. `Max Cell` giới hạn mỗi ô ở 250 × 250 trước khi trừ viền. Cả năm màn dùng cùng prefab. Để đổi khoảng cách giữa các xe ở một màn, chỉnh [độ dày viền trong Level Editor](LevelEditor.md#cân-bố-cục-mà-vẫn-giữ-đường-đi). [Bảng thông số](Levels.md#bố-cục-theo-kích-thước-lưới) liệt kê kích thước ô sau khi trừ viền.

`FerryView` chia lại chỗ đỗ dựa theo số chỗ, số cột và số hàng cộng một làn rẽ. `Max Berth Scale` giới hạn độ phóng to để xe tránh mép boong. Đổi trường **Số chỗ trên phà** trong trình vẽ khi muốn cân bằng độ khó từng màn.

[MapBorder](../Assets/Core/MapBorder.cs) lưu độ dày theo tỉ lệ của ô và các ô thuộc viền. Khi `border` có hiệu lực, `DockView` trừ phần viền khỏi diện tích lưới. [DeckRim](../Assets/Runtime/DeckRim.cs) tạo bề mặt viền cho [CloudHull.shader](../Assets/Resources/Art/Harbor/CloudHull.shader) trên chính `Ferry/Hull`. Khi hoàn tác, trò chơi dùng lại material và texture này. [Yard](../Assets/Runtime/Yard.cs) bỏ vùng viền khỏi phép nhận chạm. `Puzzle` bỏ các ô này khi tính đường đi và khi tìm thứ tự dời xe. [Hai bản nháp](../Assets/Editor/BorderExamples/) chỉ được tải từ Level Editor. Muốn đưa một bản nháp vào bộ màn, hãy chơi thử rồi chọn **Lưu JSON**.

Sau khi chỉnh prefab, chọn **Ferry Pop → Tests → Prefab links** để phát hiện liên kết thiếu, font bị mất hoặc sai số vị trí đỗ. Dùng **Ferry Pop → Tests → Deck paths** để thử đường có góc cua và hai chỗ đỗ gần thẳng hàng. Chọn **Ferry Pop → Check all levels** để phát lại lời giải cho tất cả màn đã lưu.

## Dựng lại tài nguyên

Các PNG, WAV và font đã có sẵn. Chỉ chạy các lệnh tương ứng khi muốn xuất lại tài nguyên từ mã. Công cụ tạo ảnh giao diện dùng Node.js 22+ và sharp 0.35.5. Phần âm thanh dùng Python 3 và NumPy. Lệnh mặc định phối lại 13 hiệu ứng từ [15 mẫu CC0 của Kenney](../Tools/Sound/Kenney/sources.json) và dựng hai âm nhận quà. Lệnh `python Tools/Sound/render.py --theme` dành riêng cho việc dựng lại nhạc nền. Để kiểm tra bản có sẵn, chỉ cần chạy lệnh cuối.

```sh
npm install --no-save --no-package-lock sharp@0.35.5
node Tools/Harbor/render.cjs
node Tools/Harbor/loading.cjs
python Tools/Sound/render.py
python Tools/Sound/render.py --check
```

Các ảnh môi trường, xe và đạo cụ được lưu trực tiếp trong dự án, xem [mô tả và prompt ImageGen](Art.md). Công cụ Harbor xuất phần giao diện và hạt. [Hướng dẫn âm thanh](Audio.md) có số liệu kiểm tra phối âm. Hai tệp font là các bản tĩnh ở trọng lượng 750 và 900 tạo từ Nunito bằng fontTools. Dự án không tải dữ liệu từ mạng khi chơi.
