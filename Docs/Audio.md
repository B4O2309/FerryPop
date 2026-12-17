# Âm thanh của Ferry Pop!

**Via Marina** là bản bossa nova viết riêng cho cảnh bến du thuyền. Nhạc dài 16 ô nhịp 4/4 ở tốc độ 100 BPM, tương ứng 38,4 giây. Phần guitar dây nylon và bộ gõ giai điệu thay nhau chơi trên nền bass, hợp âm rê trưởng mở rộng và tiếng chổi trống. Các nốt cao để dành khoảng trống cho tiếng báo ghép xe.

Mã [render.py](../Tools/Sound/render.py) tổng hợp tất cả âm thanh bằng NumPy. Tiếng đàn được tạo từ các họa âm thay đổi theo vị trí gảy. Nhạc nền dùng phản xạ âm thanh hai kênh nối vòng để đuôi âm của ô nhịp cuối còn vang khi quay lại đầu bài. Không dùng bản thu hay thư viện nhạc cụ bên ngoài.

## Các tín hiệu trong game

| Tệp WAV | Phản hồi |
| --- | --- |
| `tap`, `drive`, `park` | Chạm trúng xe, tiếng động cơ và lốp, rồi thân xe nảy nhẹ khi cập phà. |
| `block` | Hai tiếng còi ngắn hạ dần khi đường bị chặn. |
| `match` | Ba tiếng bật tại 0, 85 và 170 mili giây trong tệp gốc, sau đó là tiếng ngân cao. |
| `win`, `lose` | Đoạn kết bằng hợp âm guitar sáng hoặc chuỗi nốt trầm dần. |
| `undo`, `hint`, `click` | Tiếng vuốt lùi, hai nốt gợi ý và tiếng bấm nút. |

Nhạc nền stereo và 10 hiệu ứng mono đều dùng PCM 16 bit, 32 kHz. Các tệp đã có sẵn trong [Resources/Audio](../Assets/Resources/Audio). Chỉ cần Python và NumPy khi muốn thử nghiệm một bản phối khác.

## Tạo lại và kiểm tra

Từ thư mục gốc của dự án, dùng `python Tools/Sound/render.py --check` để kiểm tra các tệp hiện tại. Bỏ `--check` để dựng lại cả 11 tệp, sau đó tự chạy kiểm tra. Nên kiểm tra lại bản WebGL sau khi Unity nhập và mã hóa âm thanh.

Kết quả trên tệp WAV nguồn, thử 408 vị trí bắt đầu nhạc cho mỗi kịch bản. Biên độ tuyệt đối 1 là giới hạn của tín hiệu số.

| Kịch bản | Nhạc | Hiệu ứng | Động cơ | Đỉnh đo được |
| --- | ---: | ---: | ---: | ---: |
| 6 lượt, 2 bộ ba và nhạc thắng | 1 | 1 | 1 | 1,175 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | 0,507 | 0,722 |
| 12 lượt nhanh, 4 bộ ba tăng 0, 2, 4, 7 bán âm | 0,38 | 0,78 | 0,507 | 0,772 |

Độ thay đổi lớn nhất giữa hai mẫu ở điểm nối vòng là 148 đơn vị PCM. Trung vị thay đổi giữa hai mẫu liền kề trong cả bản nhạc là 171. Khi thử hiệu ứng ghép ở cao độ khác, lưu ý rằng Unity cũng thay đổi tốc độ phát âm thanh.
