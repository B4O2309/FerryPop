# Âm thanh · Cảng Mây

**Chạm mây** là bản nhạc gốc dài 38,4 giây ở giọng Fa trưởng. Nhạc có 16 ô nhịp 4/4, tốc độ 100 phách/phút. Câu mở đầu nhảy từ la lên đô, rê, fa rồi đáp nhẹ xuống đô. Đoạn này xuất hiện lại ở ô nhịp 13 bằng tiếng hộp nhạc. Trong hai đoạn nghỉ ở ô nhịp 8 và 16, tiếng bass thưa dần để lộ ba nốt dẫn vào câu tiếp theo.

[render.py](../Tools/Sound/render.py) tổng hợp tất cả âm thanh từ dao động và nhiễu đã lọc bằng NumPy. Tiếng marimba và hộp nhạc có các thành phần bồi âm tắt dần với tốc độ khác nhau. Tiếng dây gảy ngắn xen giữa các nốt chính, trên nền đàn phím và tiếng bass nảy nhẹ. Một số nốt móc kép trễ 19 mili giây để tạo độ lơi cho nhịp.

## Phản hồi trong game

| Tệp WAV | Âm thanh và chức năng |
| --- | --- |
| `tap` | Tiếng bật của nút cao su khi chọn xe. |
| `drive` | Tiếng động cơ đồ chơi với các nhịp bánh răng chạy nhanh dần rồi thả trôi. |
| `park` | Tiếng đệm lún xuống, sau đó bật lại hai nhịp nhỏ khi xe đến chỗ đỗ. |
| `block` | Hai tiếng còi đồ chơi hạ từ fa xuống đô báo đường bị chặn. |
| `match` | Ba tiếng bật ở 0, 85 và 170 mili giây trên các nốt đô, fa, đô. Đuôi âm là một chuỗi tiếng hộp nhạc cao dần. |
| `win` | Giai điệu đi lên kết bằng hợp âm Fa trưởng thêm nốt rê và một lượt chuông lướt lên cao. |
| `lose` | Marimba và dây gảy đáp xuống nốt rê, âm cuối hạ thấp và dịu dần. |
| `undo` | Một luồng gió ngược, sau đó là tiếng nảy gọn khi xe về lại ô. |
| `hint` | Ba nốt hộp nhạc fa, đô, fa gợi bóng đèn sáng lên. |
| `click` | Tiếng lẫy ngắn, rõ và khô khi bấm nút giao diện. |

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
| 6 lượt, 2 bộ ba và nhạc thắng, mở hết âm lượng | 1 | 1 | 1 | 1,014 |
| Cùng chuỗi, dùng âm lượng trong game | 0,38 | 0,78 | 0,507 | 0,638 |
| 12 lượt nhanh, 4 bộ ba tăng cao độ và nhạc thắng | 0,38 | 0,78 | 0,507 | 0,703 |

Âm vang cuối bản nhạc tiếp tục ở đầu vòng. Biên độ thay đổi lớn nhất giữa hai mẫu tại điểm nối là 5 đơn vị PCM. Trung vị thay đổi giữa hai mẫu liền kề trong cả bản là 102 đơn vị. Số liệu trên đo từ WAV nguồn. Khi thay đổi phối âm, nên nghe lại bản WebGL sau khi Unity mã hóa tài nguyên.
