# Âm thanh · Bến Hội An

**Đèn trên sông** là bản nhạc gốc dài 38,4 giây. Giai điệu ngũ cung (rê, mi, fa thăng, la, si) mở đầu bằng tiếng gảy mô phỏng đàn tranh. Sáo tre nhắc lại câu nhạc, rồi bộ gõ gỗ và tre đáp lời. Nhịp 12/8 tạo chuyển động đung đưa của con phà. Có 16 ô nhịp, mỗi ô gồm 4 phách lớn ở tốc độ 100 phách/phút.

[render.py](../Tools/Sound/render.py) tổng hợp cả nhạc và hiệu ứng bằng NumPy. Âm dây có tiếng móng gảy, tiếng thùng đàn và thay đổi cao độ mô phỏng động tác nhấn dây. Tiếng sáo có phần hơi thở và độ rung tăng dần khi kéo dài nốt. Trống tay, mõ gỗ và tiếng lắc nhỏ giữ nhịp. Toàn bộ âm thanh được tạo từ dao động và nhiễu đã lọc.

## Phản hồi trong game

| Tệp WAV | Âm thanh và chức năng |
| --- | --- |
| `tap` | Tiếng gõ ngắn trên gỗ sơn mài khi chạm trúng xe. |
| `drive` | Động cơ lên cao dần cùng tiếng lốp lăn qua ván cầu. |
| `park` | Tiếng chạm mạn phà, gõ gỗ và một giọt nước nảy lên. |
| `block` | Hai tiếng còi xe cổ hạ dần khi đường bị chặn. |
| `match` | Ba tiếng bật ở 0, 85 và 170 mili giây, theo sau là tiếng đàn và chuông nhỏ. |
| `win` | Câu nhạc đi lên, sáo và đàn cùng kết ở nốt rê. |
| `lose` | Giai điệu đi xuống rồi dịu dần trong tiếng sáo. |
| `undo` | Tiếng vuốt ngược kết bằng tiếng gõ tre. |
| `hint` | Ba tiếng chuông trong và cao dần gợi đèn lồng sáng lên. |
| `click` | Tiếng gõ ngắn, cao hơn tiếng chạm xe, dành cho các nút. |

Khi ghép liên tiếp, [HarborAudio](../Assets/Runtime/HarborAudio.cs) tăng cao độ lần lượt 0, 2, 4 và 7 bán âm. Khoảng cách giữa các tiếng bật bằng 85 mili giây chia cho hệ số cao độ. [Yard.Sail](../Assets/Runtime/Yard.cs) dùng cùng công thức để phát ba đợt hiệu ứng.

## Kết xuất và kiểm tra

[Nhạc và 10 hiệu ứng](../Assets/Resources/Audio) đã có sẵn dưới dạng WAV PCM 16 bit, 32 kHz. Nhạc có hai kênh, hiệu ứng có một kênh. Để chỉnh nhạc, cài Python 3 và NumPy rồi chạy từ thư mục gốc của dự án.

```sh
# Chỉ kiểm tra các tệp hiện tại
python Tools/Sound/render.py --check

# Kết xuất lại 11 tệp và tự kiểm tra sau khi ghi
python Tools/Sound/render.py
```

Bộ kiểm tra đọc lại WAV và kiểm tra định dạng, thời lượng, biên độ, điểm nối vòng và độ rõ của ba nhịp ghép xe. Bảng dưới ghi đỉnh biên độ lớn nhất khi thử 408 vị trí bắt đầu trên nền nhạc cho mỗi kịch bản. Biên độ 1 là giới hạn của tín hiệu số.

| Kịch bản | Nhạc | Hiệu ứng | Động cơ | Đỉnh đo được |
| --- | ---: | ---: | ---: | ---: |
| 6 lượt, 2 bộ ba và nhạc thắng, mở hết âm lượng | 1 | 1 | 1 | 1,078 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | 0,507 | 0,684 |
| 12 lượt nhanh, 4 bộ ba tăng cao độ và nhạc thắng | 0,38 | 0,78 | 0,507 | 0,679 |

Âm vang cuối bản nhạc tiếp tục ở đầu vòng. Biên độ thay đổi lớn nhất giữa hai mẫu tại điểm nối là 32 đơn vị PCM. Trung vị thay đổi giữa hai mẫu liền kề trong cả bản là 200 đơn vị. Số liệu trên đo từ WAV nguồn. Khi thay đổi phối âm, nên nghe lại bản WebGL sau khi Unity mã hóa tài nguyên.
