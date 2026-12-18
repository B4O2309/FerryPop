# Âm thanh · Cảng Mây

**Nghe thử trong game** · Bật loa, chạm một xe rồi ghép ba xe đỏ ở Bến Nắng. Tiếng chạm ngắn, tiếng bánh xe lăn theo vệt mây, tiếng gỗ đánh dấu lúc xe chạm sàn. Khi đủ bộ ba, ba tiếng bật thay tiếng đáp sàn. Ở Cầu Gió, thử ghép liên tiếp để nghe cả câu nhạc đi lên.

## Nhạc nền và chuỗi nốt

**Chạm mây** là bản nhạc gốc dài 38,4 giây ở giọng Fa trưởng. Nhạc có 16 ô nhịp 4/4, tốc độ 100 phách/phút. Câu mở đầu nhảy từ la lên đô, rê, fa rồi đáp nhẹ xuống đô. Đoạn này xuất hiện lại ở ô nhịp 13 bằng tiếng hộp nhạc. Trong hai đoạn nghỉ ở ô nhịp 8 và 16, tiếng bass thưa dần để lộ ba nốt dẫn vào câu tiếp theo.

Bản nhạc được viết và tổng hợp trong [render.py](../Tools/Sound/render.py) bằng Python và NumPy. Marimba, hộp nhạc và dây gảy đan xen trên nền đàn phím và bass. [music.wav](../Assets/Resources/Audio/music.wav) được giữ nguyên từ bản 5.6. Không dùng mẫu Kenney trong nhạc nền.

Khi ghép ba xe, câu chính là **Đô 5 → Fa 5 → Đô 6**. Hộp nhạc đáp bằng **Fa 5 → Đô 6 → Fa 6 → Đô 7**. Nếu hai lần ghép cách nhau dưới 3,2 giây, [HarborGame](../Assets/Runtime/HarborGame.cs) tăng bậc của chuỗi. Từ lần thứ tư, cao độ giữ ở bậc cuối. Khi ngắt chuỗi, tiếng ghép trở về bậc đầu.

| Bộ ba trong chuỗi | Độ nâng | Tốc độ phát tiếng ghép | Ba mốc bật sao, tính bằng mili giây |
| --- | ---: | ---: | --- |
| 1 | 0 bán âm | 1,0000× | 0 · 85 · 170 |
| 2 | 2 bán âm | 1,1225× | 0 · 75,73 · 151,45 |
| 3 | 4 bán âm | 1,2599× | 0 · 67,46 · 134,93 |
| 4 trở đi | 7 bán âm | 1,4983× | 0 · 56,73 · 113,46 |

[HarborAudio](../Assets/Runtime/HarborAudio.cs) đổi tốc độ phát của tiếng ghép. [Yard.Sail](../Assets/Runtime/Yard.cs) lấy 85 mili giây chia cho cùng hệ số để hẹn giờ ba đợt sao. Nhạc nền luôn phát ở 1×.

## Nguồn mẫu âm thanh

Cả 15 mẫu dưới đây do **Kenney** phát hành theo [Creative Commons Zero 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Liên kết theo tên gói dẫn đến trang tác giả. Cột cuối dẫn tới bản giấy phép kèm trong từng gói.

| Gói gốc | Số mẫu | Tệp OGG trong thư mục `Audio/`, lược đuôi tệp | Giấy phép |
| --- | ---: | --- | --- |
| [Interface Sounds](https://kenney.nl/assets/interface-sounds) | 6 | `drop_002`, `drop_003`, `glass_001`, `pluck_001`, `bong_001`, `select_002` | [CC0](../Tools/Sound/Kenney/interface-sounds/License.txt) |
| [UI Audio](https://kenney.nl/assets/ui-audio) | 2 | `click1`, `rollover5` | [CC0](../Tools/Sound/Kenney/ui-audio/License.txt) |
| [Impact Sounds](https://kenney.nl/assets/impact-sounds) | 4 | `impactWood_light_000`, `impactSoft_medium_000`, `impactGlass_light_000`, `footstep_carpet_003` | [CC0](../Tools/Sound/Kenney/impact-sounds/License.txt) |
| [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | 3 | `spaceEngineSmall_002`, `thrusterFire_000`, `engineCircular_000` | [CC0](../Tools/Sound/Kenney/sci-fi-sounds/License.txt) |

[Danh mục nguồn](../Tools/Sound/Kenney/sources.json) lưu tác giả, đường dẫn, giấy phép và SHA-256 của gói ZIP, tệp OGG gốc cùng WAV dùng để phối. FFmpeg giải mã mẫu sang PCM 16 bit một kênh ở 32 kHz. [Bộ xử lý mẫu](../Tools/Sound/samples.py) cắt, lọc, đảo chiều hoặc đổi tốc độ từng lớp trước khi phối với các nốt tổng hợp. Các mẫu nằm ngoài thư mục Unity Assets. Game dùng bản phối sẵn và hoạt động ngoại tuyến.

## Từ thao tác đến âm thanh

| Tệp WAV | Điểm phát và cách phối | Mẫu Kenney |
| --- | --- | --- |
| `tap` | Vòng sáng khi chọn xe. Một tiếng bật ngắn trên nền gỗ. | `drop_002`, `impactWood_light_000`, `click1` |
| `drive` | Xe xoay xong mới có tiếng lăn bánh. Tám tiếng bánh nhỏ xen dưới tiếng máy và luồng gió. Tốc độ phát bằng 0,37 giây chia cho thời gian lăn, giới hạn từ 0,75× đến 1,85× để giữ chất âm. | `spaceEngineSmall_002`, `thrusterFire_000`, `footstep_carpet_003` |
| `park` | Khi sàn phà nảy, một tiếng gỗ trầm theo sau bằng hai tiếng nhẹ ở 45 và 91 mili giây. | `impactSoft_medium_000`, `impactWood_light_000`, `bong_001`, `drop_003` |
| `block` | Hai tiếng còi đồ chơi đi xuống khi xe bị chặn. | `select_002`, `bong_001` |
| `match` | Ba tiếng bật theo ba xe, thêm tiếng kính ở đuôi hộp nhạc. | `drop_003`, `impactGlass_light_000`, `impactSoft_medium_000`, `glass_001` |
| `win` | Cánh quạt tăng tốc, ba nốt sáng ở 90, 210 và 330 mili giây đón ba sao. Kết bằng hợp âm Fa trưởng thêm nốt rê. | `engineCircular_000`, `thrusterFire_000`, `drop_003`, `glass_001` |
| [`reveal`](../Assets/Resources/Audio/reveal.wav) | Nắp hộp bật mở cùng tiếng lò xo, một làn gió ngắn và câu Fa 5 → La 5 → Đô 6 → Rê 6 → Fa 6 trên hộp nhạc. Marimba đệm thấp hơn một quãng tám. | Tổng hợp gốc |
| [`collect`](../Assets/Resources/Audio/collect.wav) | Mỗi biểu tượng chạm nút phát một tiếng leng keng dài 220 mili giây. Nốt Fa 6 vang sau tiếng chạm đầu 39 mili giây. | Tổng hợp gốc |
| `lose` | Khi phà đầy, dây gảy đi xuống nốt rê rồi tắt dần. | `pluck_001`, `bong_001` |
| `undo` | Đảo tiếng kính và gió rồi khép bằng một tiếng bật gỗ. | `glass_001`, `thrusterFire_000`, `drop_002`, `impactWood_light_000` |
| `hint` | Nốt fa, đô, fa khi nhận hỗ trợ tự động sau chuỗi thua. | `glass_001`, `pluck_001` |
| `click` | Nút giao diện phát tiếng khấc ngắn, cao và khô hơn khi chạm xe. | `click1`, `rollover5`, `impactWood_light_000` |
| `stow` | Tiếng gió và giọt nước hạ từ đô xuống fa trong 320 mili giây khi xe xuống hàng dự bị. Tiếng đỗ đánh dấu lúc chiếc cuối chạm sàn. | `drop_002`, `thrusterFire_000` |
| `shuffle` | Trong 640 mili giây, hai luồng gió đi chéo và tám nốt sáng theo các xe đổi chỗ. | `thrusterFire_000`, `glass_001`, `rollover5` |
| `magnet` | Xung hút dồn nhịp trong 570 mili giây, nối vào `match` khi đủ ba xe. | `engineCircular_000`, `select_002`, `glass_001` |

## Dựng lại và kiểm tra

[16 tệp WAV](../Assets/Resources/Audio) dùng PCM 16 bit, 32 kHz. Nhạc có hai kênh, hiệu ứng có một kênh. Python 3.12 và NumPy 2.3.5 được dùng cho bản này. Chạy từ thư mục gốc dự án.

```sh
# Kiểm tra tệp đang có, giấy phép, mã băm và mốc ghép xe
python Tools/Sound/render.py --check

# Phối lại 13 hiệu ứng có mẫu Kenney và 2 hiệu ứng thưởng gốc rồi kiểm tra
python Tools/Sound/render.py

# Chỉ dựng lại nhạc nền gốc khi cần
python Tools/Sound/render.py --theme
```

Mỗi kịch bản dưới đây được thử tại 408 vị trí bắt đầu khác nhau của vòng nhạc. Đỉnh 1 là giới hạn tín hiệu số. Các số đo lấy từ WAV trước khi Unity mã hóa.

| Kịch bản | Nhạc | Hiệu ứng | Động cơ | Đỉnh đo được |
| --- | ---: | ---: | ---: | ---: |
| 6 lượt, 2 bộ ba và nhạc thắng, các kênh mở tối đa | 1 | 1 | 1 | 0,941 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | 0,507 | 0,579 |
| 12 lượt nhanh, 4 bộ ba tăng cao độ và nhạc thắng | 0,38 | 0,78 | 0,507 | 0,590 |
| Thắng, mở hộp và nhận 4 loại booster, các kênh mở tối đa | 1 | 1 | — | 0,959 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | — | 0,617 |
| Thua, mở hộp và nhận 4 loại booster, các kênh mở tối đa | 1 | 1 | — | 0,755 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | — | 0,446 |

Trong phép thử chồng âm, `reveal` bắt đầu 820 mili giây sau `win` hoặc `lose`. Bốn tiếng `collect` cách nhau 90 mili giây, bắt đầu khi âm mở hộp mới phát được 360 mili giây. Kịch bản này kiểm tra trường hợp người chơi nhận quà sớm và phần thưởng có đủ bốn loại. Hai hiệu ứng thưởng có bộ tạo số ngẫu nhiên riêng để giữ nguyên bản phối của nhạc và 13 hiệu ứng cũ.

[Kiểm tra trên Chrome](../Tools/Sound/web-audio.cjs) dùng Playwright với bản [HTML đã đóng gói](Build.md). Bài thử bật và tắt tiếng ở màn 1, chơi 15 lượt ở màn 2 và đọc tốc độ của các nguồn Web Audio. Thêm `--pause` để ngắt chuỗi sau bộ ba thứ hai và kiểm tra việc trở về cao độ gốc. Xem [kết quả kiểm thử](QA.md).

```sh
npm install --no-save --no-package-lock playwright@1.62.1
node Tools/Sound/web-audio.cjs Build/FerryPop.html
node Tools/Sound/web-audio.cjs Build/FerryPop.html --pause
```
