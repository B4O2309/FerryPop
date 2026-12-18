# Kiểm thử và tự đánh giá · Cảng Mây 7.1

Ngày 18/12/2026. Unity 6000.3.12f1, .NET 10 và Chrome trên Windows. Thao tác trình duyệt được phát tự động với Playwright. [Video 5 màn](Demo.mp4) ghi hình và âm thanh trực tiếp từ bản WebGL.

## Kết quả theo mục tiêu thiết kế

| Màn | Số xe có đường lúc đầu | Số lượt thắng | Số chỗ tối thiểu / trên phà | Thắng khi ưu tiên ghép |
| --- | ---: | ---: | ---: | ---: |
| Bến Nắng | 3 | 9 | 3 / 5 | 1.000 / 1.000 |
| Cầu Gió | 5 | 15 | 4 / 5 | 851 / 1.000 |
| Vịnh San Hô | 2 | 21 | 5 / 6 | 488 / 1.000 |
| Đảo Vẹt | 5 | 30 | 6 / 7 | 197 / 1.000 |
| Eo Song Đảo | 1 | 39 | 7 / 7 | 94 / 1.000 |

Các phép đo độ khó bắt đầu từ bãi nguyên vẹn và không dùng booster. Trong điều kiện đó, mỗi lượt lấy đúng một xe và mọi lời giải dài bằng số xe. Để đánh giá độ khó, bộ kiểm thử thay sức chứa từ 3 đến 7 rồi thử giải từng màn. Có 15 tổ hợp giải được và 10 tổ hợp vô nghiệm. [Cách mô phỏng](Levels.md#đo-độ-khó) ưu tiên màu đã có nhiều xe chờ trên phà và chọn ngẫu nhiên khi hòa. Tỉ lệ trên chỉ phản ánh chiến thuật này. Mỗi màn chạy thêm 1.000 ván chọn ngẫu nhiên, tổng cộng 10.000 ván cho hai chiến thuật.

### Tình huống đáng thử ở màn 5

Bộ kiểm thử duyệt toàn bộ thứ tự chạm hợp lệ đến lượt thứ bảy, đếm riêng những thứ tự khác nhau dù chúng có thể dẫn tới cùng một trạng thái. Không chuỗi nào tạo bộ trước lượt 7. Trong 502 chuỗi, 477 chuỗi làm đầy phà, 25 chuỗi ghép được bộ. Chỉ 10 trong 25 chuỗi còn ít nhất một cách đi tới đích mà không hoàn tác.

- Chọn `10, 9, 8, 15, 22, 23` theo chỉ số ô tính từ 0. Lúc này còn đúng một chỗ. Chọn xe lam ở ô 11 thì thua. Nhấn **Hoàn tác** rồi chọn xe cam ở ô 24. [Vệt mây](Boarding.png) đi vòng đầu trái thanh chắn. Phà còn 4 xe sau khi ghép. Đã xác nhận có thể thắng trong 32 lượt nữa.
- Chọn `10, 9, 8, 7, 14, 11, 12` cũng giải phóng ba chỗ nhờ ghép vàng. Trò chơi cho phép tiếp tục. Bộ giải duyệt hết 50 trạng thái và không tìm được cách thắng từ đây. Có thể dùng Hoàn tác để đổi lựa chọn hoặc chơi lại.

## Kiểm thử Unity

- **Ferry Pop → Tests → Level Editor** kiểm tra lưu quà mỗi bến, bật tắt hỗ trợ, thứ tự mốc, lưu kho booster chung độc lập với màn, từ chối ghi đè kho đã đổi, giá trị 0 đến 99, cọ viền, xoay vật cản, thay kích thước, tô trùng, ID trùng, lưu lại tiếng Việt, chống ghi đè khi tệp đã đổi và tạo màn 6 trong thư mục tạm. Mẫu 6 và 7 chỉ nằm trong [thư mục Editor](../Assets/Editor/BorderExamples).
- **Tests → Fleet** kiểm tra 5 màn với 3 đến 7 chỗ. So kích thước thật của các bản thể prefab trên lưới và phà với cùng một kích thước tính theo ô, sai số dưới 0,01 đơn vị canvas. Đã kiểm tra bố cục lề lệch, mỗi ô nhận chạm, số điểm neo và trường hợp hoàn tác. Đã thử 45 trường hợp Nam châm có một hoặc hai xe chờ, trên phà từ 3 đến 7 chỗ, kể cả phà đầy. Kiểm tra riêng các hàng dự bị có từ 3 đến 7 chỗ, vị trí chạm và khoảng trống phía trên xe ở hàng đầu của màn tự tạo. Tâm xe trên đường cong được lấy mẫu mỗi 2 đơn vị canvas để phát hiện đi xuyên viền hay vật cản.
- **Tests → Deck paths** kiểm tra các góc liên tiếp, đoạn ngắn, đích lệch, hướng đầu xe và tiếp tuyến. **Tests → Prefab links** kiểm tra tham chiếu hình ảnh, cánh quạt, UI, phông chữ và các ô đỗ.
- **Check all levels** phát lại 114 lượt, đủ 38 bộ ba. Đối chiếu bằng SHA-256 cho thấy 382 tệp đầu vào trùng với các tệp tương ứng trong bản sao dùng để dựng WebGL.

## Xe chạy đồng thời

- [Tests → Traffic](../Assets/Editor/TrafficTests.cs) dồn toàn bộ các lượt của từng màn vào bộ điều phối trước bước thời gian đầu tiên. Chạy 114 lượt ở mỗi mức 12, 30 và 60 FPS. Mỗi màn có ít nhất hai xe cùng chuyển động, cập phà theo đúng thứ tự và không đi qua vùng chờ khi cửa đang đóng. Không lượt nào phải chờ quá 3 giây kể từ lần cập phà trước.
- Tại từng khung hình mô phỏng, bài thử đo khoảng cách giữa tâm mọi cặp xe với ngưỡng do [Yard](../Assets/Runtime/Yard.cs) tính từ kích thước ô và chiều dài xe. Dung sai là 1,5 đơn vị canvas. Đây là phép đo hình học trên quỹ đạo. Hiệu ứng của booster bay qua bãi có hoạt ảnh riêng.
- [Thử cảm ứng](../Tools/Check/web-traffic.cjs) ở 390 × 844. Hai ngón cùng chạm một xe, ngón thứ ba kéo ra khỏi một xe khác. Bấm Dự bị khi xe đang chạy. Chỉ một xe xuống hàng dưới. Chơi lại, chạm ba xe đỏ cùng lúc rồi chọn nhanh sáu xe tiếp theo. Game báo thắng sau đúng chín lượt.
- [Video thao tác nhanh](Traffic.mp4) ghi lại 54 lượt ở Bến Nắng, Cầu Gió và Đảo Vẹt. Khi dùng Hoàn tác trong lúc hai xe cùng đi, trên phà còn một xe.
- Một bản thử từng bỏ sót một trong ba lần thả liên tiếp trên trình duyệt. Đã chuyển sang nhận từng sự kiện con trỏ trên canvas và kiểm tra lại cả kéo hủy lẫn chạm đồng thời.

### Tốc độ ở Bến Nắng

Cùng một máy và Chrome, mỗi bản chạy ba lần với 9 lượt theo lời giải, cách nhau 310 mili giây. Tính từ lần nhấn đầu đến lúc game báo thắng. Bản 6.0 mất 6,176 / 6,161 / 6,050 giây. Bản 6.1 mất 3,691 / 3,656 / 3,692 giây. Trung vị giảm khoảng 40% trong phép thử này. Kết quả phụ thuộc thiết bị và nhịp thao tác.

## Từ Splash đến bộ ba đầu tiên

[Ảnh chụp bản chơi](Launch.png) gồm Loading, Home, Cách chơi và hai tình huống hướng dẫn. Tại Bến Nắng, chọn ba xe đỏ, chơi hết bến và nhận thưởng. Tại Cầu Gió, chọn xanh → vàng → xanh → xanh. Sau lượt thứ tư, [ba xe xanh rời phà và đúng một xe vàng ở lại](AfterMatch.png). Sau khi tải lại trang, bến đầu chưa thắng là Cầu Gió. Cả hai bài đã học không tự bật lại.

[Kiểm thử Home](../Tools/Check/web-home.cjs) xác nhận Splash chạy trước Home. Một bản thử từng bỏ qua Splash vì lệnh xuất WebGL chỉ đóng gói Harbor. Đã sửa để dùng cùng danh sách scene với Build Settings.

Kiểm tra riêng nút âm thanh trên Home, mở và đóng Cách chơi, về Home từ bến 3 rồi tiếp tục với xe vàng vẫn ở chỗ đầu. Chọn Thử từ màn 1, bỏ qua, chơi lại rồi vào Cách chơi để gọi lại bài đầu.

## Giao diện buồng lái

Thanh dưới có bốn booster và Chơi lại. Thử chạm vị trí cũ của bóng đèn và nhấn H. Không xuất hiện vệt mây và số xe trên phà giữ nguyên. Khi chỉ còn một chỗ, cảnh báo vẫn hiện. Khi hỗ trợ sau hai lần thua đang chờ, mở Cách chơi và thử lại màn 1 vẫn vào đúng bài học. Ở lần chơi thường, chạm xe bị chắn sẽ tạm ẩn vệt chỉ đường. Khi các số thứ tự mờ đi, đường tự hiện lại.

Đã xem [bảng điều khiển và các hộp thoại](Dialogs.png) trong bản WebGL. Khung chơi 720 × 1280 và khung trình duyệt 390 × 844 đều dùng cùng vị trí chạm tính theo vùng chơi. Ở màn hình dài, phần trời xanh ngoài vùng chơi không nhận thao tác.

- Mở danh sách, chọn và đóng bến. Kiểm tra dấu sao đã thắng, số bến đã qua và tên dài ở màn 5.
- Thắng Bến Nắng, nhận một Hoàn tác rồi chọn chơi lại. Lần thắng tiếp theo không có ô quà. Đối chiếu kho khi sang Cầu Gió.
- Dùng hết trợ giúp, xếp đầy phà. Khi hết lượt Hoàn tác, Chơi lại trở thành nút chính. Sau lần thua thứ ba, quà bay về thanh công cụ và nút Hoàn tác hiện một lượt.

## Kiểm thử bản chơi

| Phép thử | Kết quả |
| --- | --- |
| Mở HTML từ ổ đĩa với chuột | Chơi liên tục từ màn 1 đến màn 5. Cả năm lần đều hiện bảng thắng, tổng 114 lượt. |
| Giải nén ZIP, chạy qua máy chủ cục bộ | Chrome ở 390 × 844 với cảm ứng mô phỏng. Qua đủ 5 màn bằng bảng chọn bến. Chạm 38 ô viền hoặc vật cản và 20 vị trí ở rìa lưới. Không xe nào lên phà. |
| Kích thước hiển thị | Đo vùng màu xe trước và sau khi đỗ ở 720 × 1280 (màn 3–5) và 390 × 844 (màn 1–5). Sai khác lớn nhất khi đo vùng sơn là 3 pixel trên máy tính và 1 pixel khi đo vùng chứa 95% số điểm màu trên màn hình nhỏ. Unity kiểm tra riêng kích thước hình học. |
| Giữ, kéo ra ngoài, hủy | Màn 1 thấy 457 pixel trắng trong vùng đo khi giữ xe, còn 0 khi hủy. Màn 5 kiểm tra thêm vệt mây tại góc rẽ. Chạm xe bị chặn hiện [thứ tự mở đường](Blockers.png). |
| Thua, hoàn tác, ghép chỗ cuối | Đã làm đầy phà ở 5 màn. Dùng Hoàn tác ở 3 màn đầu. Màn 4 dùng Dự bị để đưa 7 xe xuống hàng dưới. Màn 5 dùng Nam châm để ghép bộ khi phà đầy. Thử lại nhánh ghép ở chỗ cuối, cả 5 ván tiếp tục với đúng 2, 2, 3, 4, 4 xe. |
| Âm thanh | Tín hiệu Web Audio trên bản ZIP đạt đỉnh 0,107 khi bật, 0 khi tắt và 0,089 khi bật lại. Trên bản HTML, chạm thêm một xe lúc tắt tiếng vẫn cho tín hiệu 0. |
| Video | Ghi trực tiếp từ bản WebGL 7.1. Video chính phát lại lời giải từ trang chủ, qua Cách chơi và 5 màn đến cảnh nhận cúp. Bản 5 màn dài 59,60 giây ở tốc độ 1,4905×. Bản riêng màn 5 dài 27,97 giây ở tốc độ thường. [Video booster](Boosters.mp4) dài 39,40 giây ở tốc độ thường. [Video nhận quà](Rewards.mp4) dài 35,20 giây, từ lúc nhận gợi ý đến khi cứu ván và sang màn 2. Bản đa chạm dài 42,27 giây. Cả năm bản gốc xuất H.264, 720 × 1280, 30 hình/giây, AAC stereo. Các bản xem trong repo thu về 540 × 960. |

## Kiểm thử booster

- [Kiểm thử C#](../Tools/Check/BoosterTests.cs) kiểm tra kho dùng chung qua 5 màn, chơi lại, bản sao và thao tác thất bại. Thử phát lại lời giải sau khi tráo. Kiểm tra rằng chỉ bước đưa xe lên phà mới được hoàn tác, kể cả bước gọi xe từ hàng dự bị. Không thể lùi qua lần sử dụng booster gần nhất.
- **Kho chung trên WebGL** bắt đầu với 3 Hoàn tác, 1 Tráo xe, 1 Dự bị và 1 Nam châm. Ở Bến Nắng, dùng một lần mỗi loại, hoàn thành màn rồi nhận 1 Hoàn tác. Khi sang màn 2 còn 3, 0, 0, 0 lượt. [Ba xe lam ghép đúng tâm ba ô](Magnet.png).

## Thử thưởng lần đầu và hỗ trợ khi thua

- [Kiểm thử tiến độ](../Tools/Check/ProgressTests.cs) kiểm tra mốc tùy chỉnh, tắt trợ giúp, kho chưa cạn, mất ván, chơi lại, lưu và nạp. [Kiểm thử chiến dịch](../Tools/Check/CampaignTests.cs) chạy hết 5 màn hai lần, nạp lại tiến độ giữa các màn. Cả hai vòng đều kết thúc với 5, 2, 3, 2 lượt.
- Ở bản 6.1 trên Chrome, dùng cạn kho rồi thua 6 ván ở màn 1. Tải lại sau lần thứ 2 vẫn nhận gợi ý. Lần thứ 3 [nhận Hoàn tác](Assist.png) và dùng ngay. Chọn lại xe sai trong cùng ván, bộ đếm vẫn là 3. Lần thứ 5 nhận Dự bị và chuyển cả 5 xe xuống dưới. Lần thứ 6 không phát thêm quà.
- Ở bản 6.1, thắng màn 1 rồi tải lại lúc hộp đang mở. Còn đúng 1 Hoàn tác. Dùng lượt vừa nhận, thắng lại rồi sang màn 2. Cả bốn loại vẫn bằng 0.
- Đã mở 5.9 và 6.0 lần lượt trên cùng địa chỉ cục bộ bằng Chrome. Ở 5.9 dùng một Hoàn tác rồi thắng màn 1. Bản 6.0 ghi nhận đã thắng, số dư là 3, 1, 1, 1 và giữ nguyên sau khi chơi lại.
- Kiểm tra [hộp thưởng hai loại](Reward.png), [cúp tổng kết](Trophy.png), [bảng chọn bến](Picker.png) và [phương án cứu phà](Rescue.png).

## Kiểm thử âm thanh

- Đã đối chiếu trực tiếp 5 tệp JSON màn chơi và 16 tệp WAV với [bản 6.0](https://github.com/B4O2309/FerryPop/commit/26893b4). Nội dung trùng khớp. Tiếng động cơ tự giảm âm lượng khi có thêm xe cùng chạy.
- Đối chiếu 15 mẫu của Kenney với danh sách nguồn và giấy phép CC0. Thử [các tổ hợp chồng âm](Audio.md) tại 408 vị trí trên vòng nhạc. Khi thắng, mở hộp và nhận 4 loại booster, tín hiệu đỉnh là 0,959 nếu đặt tất cả kênh ở mức tối đa và 0,617 ở mức chơi bình thường.
- **Nhịp ghép và sao**. Ở cả bốn bậc, ba điểm bắt đầu trong tín hiệu PCM cách các mốc hẹn của hiệu ứng dưới 1 mili giây. Phép đo này không bao gồm độ trễ loa hay thời gian chờ khung hình.
- **Nghe trên trình duyệt**. [Bài thử Web Audio](../Tools/Sound/web-audio.cjs) ghi nhận 15 tiếng động cơ cho 15 xe ở Cầu Gió. Năm bộ ba liên tiếp tăng 0, 2, 4, 7, 7 bán âm. Khi tạm dừng sau bộ thứ hai, kết quả là 0, 2, 0, 2, 4. Cả hai lần nhạc nền đều chạy ở 1×.
- **Cảnh báo lúc khởi động**. Unity WebGL truy vấn độ dài khi 16 tệp còn đang nạp. Cảnh báo này cũng có ở bản 5.6. Trên Chrome đã thử, âm thanh phát từ lần chạm đầu, tắt và bật lại được.

## Tự đánh giá và sửa sau khi thử

- **Dễ hiểu ở lần đầu.** Ba xe đỏ cùng đi được. Thêm chỉ dẫn chạm ở màn 1 và thao tác giữ ở màn 2. Vệt mây từ bãi kết thúc ở vùng chung để tránh gắn mỗi cửa với một chỗ cố định.
- **Độ khó.** Có thể hoàn thành cả năm màn. Thử thách tăng theo sức chứa tối thiểu và mức giảm số ván thắng mô phỏng. Màn 5 có thể quá khắt khe với người mới vì có cả những bộ ba dẫn vào ngõ cụt. Người chơi có thể hoàn tác, dùng trợ giúp còn lại hoặc chơi lại.
- **Độ ổn định.** Tách sao hoàn thành theo bố cục để màn mới không nhận sao của màn cũ. Đổi ghi chú thiết kế hoặc độ dày viền vẫn giữ sao. Kiểm tra đóng nhanh bảng chọn trong lúc hoạt ảnh đang chạy ba lần. Không ghi nhận ngoại lệ. Khi cập nhật màu xe, dùng kết quả tìm đường đã tính sẵn để tránh tạo lại đường cho từng xe.
- **Giới hạn.** Cần thử với người mới và đo hiệu năng trên điện thoại thật. Các lần chạy tự động chưa cho biết người chơi hiểu thứ tự dời xe hay không.

## Cách chạy lại

Từ thư mục gốc dự án, dùng .NET 10 với lệnh sau.

```sh
dotnet run --project Tools/Check -c Release -- --campaign --simulate
python Tools/Sound/render.py --check
```

Các kiểm tra Unity nằm trong menu **Ferry Pop**. Xem [cách dựng WebGL](Build.md), [cách tự tạo màn](LevelEditor.md) và [tình huống lượt thứ bảy](Levels.md#màn-5-và-quyết-định-ở-lượt-thứ-bảy).
