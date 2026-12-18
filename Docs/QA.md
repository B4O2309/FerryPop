# Kiểm thử và tự đánh giá · Cảng Mây 5.9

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
- Chọn `10, 9, 8, 7, 14, 11, 12` cũng giải phóng ba chỗ nhờ ghép vàng. Trò chơi cho phép tiếp tục. Bộ giải duyệt hết 50 trạng thái và không tìm được cách thắng từ đây. Người chơi có thể dùng **Gợi ý** để phát hiện tình huống này rồi hoàn tác.

## Kiểm thử Unity

- **Ferry Pop → Tests → Level Editor** kiểm tra lưu kho booster chung độc lập với màn, từ chối ghi đè kho đã đổi, giá trị 0 đến 99, cọ viền, xoay vật cản, thay kích thước, tô trùng, ID trùng, lưu lại tiếng Việt, chống ghi đè khi tệp đã đổi và tạo màn 6 trong thư mục tạm. Mẫu 6 và 7 chỉ nằm trong [thư mục Editor](../Assets/Editor/BorderExamples).
- **Tests → Fleet** kiểm tra 5 màn với 3 đến 7 chỗ. So kích thước thật của các bản thể prefab trên lưới và phà với cùng một kích thước tính theo ô, sai số dưới 0,01 đơn vị canvas. Đã kiểm tra bố cục lề lệch, mỗi ô nhận chạm, số điểm neo và trường hợp hoàn tác. Đã thử 45 trường hợp Nam châm có một hoặc hai xe chờ, trên phà từ 3 đến 7 chỗ, kể cả phà đầy. Kiểm tra riêng các hàng dự bị có từ 3 đến 7 chỗ, vị trí chạm và khoảng trống phía trên xe ở hàng đầu của màn tự tạo. Tâm xe trên đường cong được lấy mẫu mỗi 2 đơn vị canvas để phát hiện đi xuyên viền hay vật cản.
- **Tests → Deck paths** kiểm tra các góc liên tiếp, đoạn ngắn, đích lệch, hướng đầu xe và tiếp tuyến. **Tests → Prefab links** kiểm tra tham chiếu hình ảnh, cánh quạt, UI, phông chữ và các ô đỗ.
- **Check all levels** phát lại 114 lượt, đủ 38 bộ ba. Đối chiếu bằng SHA-256 cho thấy 291 tệp nguồn Unity của dự án trùng với các tệp tương ứng trong bản sao dùng để dựng WebGL.

## Kiểm thử bản chơi

| Phép thử | Kết quả |
| --- | --- |
| Mở HTML từ ổ đĩa với chuột | Chơi liên tục từ màn 1 đến màn 5. Cả năm lần đều hiện bảng thắng, tổng 114 lượt. |
| Giải nén ZIP, chạy qua máy chủ cục bộ | Chrome ở 390 × 844 với cảm ứng mô phỏng. Qua đủ 5 màn bằng bảng chọn bến. Chạm 38 ô viền hoặc vật cản và 20 vị trí ở rìa lưới. Không xe nào lên phà. |
| Kích thước hiển thị | Đo vùng màu xe trước và sau khi đỗ ở 720 × 1280 và 390 × 844. Sai khác lớn nhất khi đo vùng sơn là 1 pixel trên máy tính và 2 pixel khi đo vùng chứa 95% số điểm màu trên màn hình nhỏ. Phép đo đến mép màu ở màn 4 từng lệch 4 pixel. Trên cùng hai ảnh, dấu cộng trên nóc xe lệch tối đa 1 pixel. Unity kiểm tra riêng kích thước hình học. |
| Giữ, kéo ra ngoài, gợi ý | Màn 1 thấy 450 pixel trắng trong vùng đo khi giữ xe, còn 0 khi hủy. Màn 5 kiểm tra thêm vệt mây tại góc rẽ. Chạm xe bị chặn hiện [thứ tự mở đường](Blockers.png). |
| Thua, hoàn tác, ghép chỗ cuối | Cả 5 màn đều đã thử đầy phà, hoàn tác và chọn một xe ghép được bộ ngay ở ô cuối. Ván tiếp tục với đúng 2, 2, 3, 4, 4 xe. Chơi lại trả về hàng đỗ trống. Dùng một lượt Hoàn tác ở mỗi màn. Sang màn 5, chỉ còn lượt cuối cùng. |
| Âm thanh | Tín hiệu Web Audio trên bản ZIP đạt đỉnh 0,116 khi bật, 0 khi tắt và 0,089 khi bật lại. Trên bản HTML, chạm thêm một xe lúc tắt tiếng vẫn cho tín hiệu 0. |
| Video | Ghi canvas WebGL và âm thanh game. Bản 5 màn dài 59,65 giây ở tốc độ 1,7972×. Bản riêng màn 5 dài 29,37 giây ở tốc độ thường. [Video booster](Boosters.mp4) dài 32,49 giây ở tốc độ thường. Cả ba bản gốc xuất H.264, 720 × 1280, 30 hình/giây, AAC stereo. Các bản xem trong repo thu về 540 × 960. |

## Kiểm thử booster

- [Kiểm thử C#](../Tools/Check/BoosterTests.cs) kiểm tra kho dùng chung qua 5 màn, chơi lại, bản sao và thao tác thất bại. Thử phát lại lời giải sau khi tráo. Kiểm tra rằng chỉ bước đưa xe lên phà mới được hoàn tác, kể cả bước gọi xe từ hàng dự bị. Không thể lùi qua lần sử dụng booster gần nhất.
- **Kho chung trên WebGL**. Bắt đầu với 5 Hoàn tác, 2 Tráo xe, 3 Dự bị và 2 Nam châm. Dùng một lần mỗi loại, sang màn 2 rồi chọn lại màn 1. Còn 4, 1, 2, 1 lượt. Sau khi dùng hết Dự bị và Nam châm, tải lại bản HTML vẫn còn 4, 1, 0, 0. Thử dùng hết lượt, bấm phím Z và cứu phà đầy. Khi hết cả ba cách cứu, bảng thua chỉ còn Chơi lại.
- **Kiểm tra giới hạn**. Trên một bản thử riêng, cấu hình 0, 0, 0, 99. Dùng Nam châm ba lần liên tiếp trong cùng màn. Xác nhận sang màn 2 còn 96 lượt.
- Trên Chrome, dùng Dự bị khi phà có 5 xe, lấy lại xe thứ hai và thứ tư, sau đó chuyển tiếp khi hàng trên có 3 xe. Hai xe cuối xuống đúng hai ô vừa trống. Thử thêm khi hàng dưới đầy, khi đang có xe chạy và khi cần hoàn tác việc lấy xe từ hàng dự bị.
- Với hàng đỗ đỏ, đỏ, lam hình thành sau khi chạm thêm một xe đỏ, Nam châm hút đúng hai xe lam. Thử tiếp ở Eo Song Đảo với cả hai xe mục tiêu bị chặn. Đã thử cả Dự bị và Nam châm trên bảng thua và thử tráo xe ở màn có hàng dự bị. Khi [ghép ở phà đầy](Magnet.png), ba xe vàng nằm đúng ba ô cuối. Hai xe lam hiện lại đúng cột rồi ghép được tiếp.

## Kiểm thử âm thanh 5.9

- **Giữ nguyên nhạc và màn chơi**. So với [bản 5.8](https://github.com/B4O2309/FerryPop/commit/cc3ca8f), cả 5 tệp JSON của màn và 14 tệp WAV giống từng byte. Kho chung nằm trong [một tệp riêng](../Assets/Resources/BoosterStock.json).
- **Nguồn và âm lượng**. Đối chiếu 15 mẫu của Kenney với OGG trong 4 gói gốc và giấy phép CC0. Thử [ba cách chồng âm](Audio.md) tại 408 vị trí trên vòng nhạc. Đỉnh cao nhất khi mở mọi kênh tối đa là 0,941. Đỉnh khi chơi nhanh ở mức âm lượng trong game là 0,590.
- **Nhịp ghép và sao**. Ở cả bốn bậc, ba điểm bắt đầu trong tín hiệu PCM cách các mốc hẹn của hiệu ứng dưới 1 mili giây. Phép đo này không bao gồm độ trễ loa hay thời gian chờ khung hình.
- **Nghe trên trình duyệt**. [Bài thử Web Audio](../Tools/Sound/web-audio.cjs) ghi nhận 15 tiếng động cơ cho 15 xe ở Cầu Gió. Năm bộ ba liên tiếp tăng 0, 2, 4, 7, 7 bán âm. Khi tạm dừng sau bộ thứ hai, kết quả là 0, 2, 0, 2, 4. Cả hai lần nhạc nền đều chạy ở 1×.
- **Cảnh báo lúc khởi động**. Unity WebGL truy vấn độ dài khi 14 tệp còn đang nạp. Cảnh báo này cũng có ở bản 5.6. Trên Chrome đã thử, âm thanh phát từ lần chạm đầu, tắt và bật lại được.

## Tự đánh giá và sửa sau khi thử

- **Dễ hiểu ở lần đầu.** Ba xe đỏ cùng đi được. Thêm chỉ dẫn chạm ở màn 1 và thao tác giữ ở màn 2. Vệt mây từ bãi kết thúc ở vùng chung để tránh gắn mỗi cửa với một chỗ cố định.
- **Độ khó.** Có thể hoàn thành cả năm màn. Thử thách tăng theo sức chứa tối thiểu và mức giảm số ván thắng mô phỏng. Màn 5 có thể quá khắt khe với người mới vì có cả những bộ ba dẫn vào ngõ cụt. Giữ bố cục đã chọn, cho phép hoàn tác và kiểm tra lại bằng gợi ý.
- **Độ ổn định.** Tách sao hoàn thành theo bố cục để màn mới không nhận sao của màn cũ. Đổi câu hướng dẫn hoặc lề vẫn giữ sao. Kiểm tra đóng nhanh bảng chọn trong lúc hoạt ảnh đang chạy ba lần. Không ghi nhận ngoại lệ. Khi cập nhật màu xe, dùng kết quả tìm đường đã tính sẵn để tránh tạo lại đường cho từng xe.
- **Giới hạn.** Cần thử với người mới và đo hiệu năng trên điện thoại thật. Các lần chạy tự động chưa cho biết người chơi hiểu thứ tự dời xe hay không.

## Cách chạy lại

Từ thư mục gốc dự án, dùng .NET 10 với lệnh sau.

```sh
dotnet run --project Tools/Check -c Release -- --campaign --simulate
python Tools/Sound/render.py --check
```

Các kiểm tra Unity nằm trong menu **Ferry Pop**. Xem [cách dựng WebGL](Build.md), [cách tự tạo màn](LevelEditor.md) và [tình huống lượt thứ bảy](Levels.md#màn-5-và-quyết-định-ở-lượt-thứ-bảy).
