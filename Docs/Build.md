# Chạy, kiểm tra và đóng gói

## Chạy dự án

1. Dùng Unity Hub thêm thư mục chứa `Assets`, `Packages` và `ProjectSettings`. Phiên bản đã kiểm tra là Unity 6000.3.12f1, đi kèm Web Build Support.
2. Mở `Assets/Scenes/Harbor.unity`. Trong Game View chọn 9:16 và nhấn **Play**. Scene có Camera và Ferry Pop. Đối tượng Ferry Pop dựng giao diện và nạp màn khi vào Play.
3. Chạm hoặc nhấp để chọn xe. **Z** hoàn tác, **H** gợi ý, **R** chơi lại. Nút bốn ô mở danh sách màn. Mỗi ngôi sao ghi nhận một màn đã thắng, lưu trên thiết bị. Khi mở game lại, màn đầu tiên luôn sẵn sàng cho người chơi mới.

## Xuất WebGL

Chọn **Ferry Pop → Build WebGL**. Công cụ xác thực JSON, tìm và phát lại lời giải trước khi xuất `Build/Web`. Các tệp trong thư mục này có thể đưa lên hosting tĩnh hỗ trợ WebGL 2 và MIME `application/wasm`. Với máy đã có Python và Node.js, chạy từ thư mục gốc dự án.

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
| [HarborGame](../Assets/Runtime/HarborGame.cs) | Nhận thao tác, quản lý trạng thái giao diện, xếp hàng các chuyển động. |
| [Yard](../Assets/Runtime/Yard.cs) | Lấy đường ngắn nhất từ logic, di chuyển xe, chèn xe cạnh màu cùng loại và thu gọn hàng. |
| [Spray](../Assets/Runtime/Spray.cs) và [HarborAudio](../Assets/Runtime/HarborAudio.cs) | Tái sử dụng hạt, phát âm thanh theo lớp và nâng cao độ khi ghép liên tiếp. |
| [Editor](../Assets/Editor) | Thiết lập nhập tài nguyên, kiểm tra lời giải, dựng WebGL. |
| [Tools/Check](../Tools/Check) | Kiểm thử luật, kiểm tra màn và mô phỏng hai chiến thuật bằng .NET 10. |

**Điểm cần lưu ý khi sửa game**. Luật được áp dụng ngay lúc chạm hợp lệ. Hàng đợi chỉ phát hoạt ảnh theo thứ tự. Hoàn tác khi xe đang chạy sẽ dừng hoạt ảnh, xóa hàng đợi và vẽ lại từ trạng thái vừa khôi phục. Khi đổi cách tính số chỗ, kiểm tra cả vị trí 7 ô trong `Tools/Harbor/render.cjs` và `Yard.Bay`.

## Dựng lại tài nguyên nếu muốn thay đổi thiết kế

Các PNG, WAV và font đã có sẵn. Lệnh bên dưới chỉ cần khi thay đổi mã tạo tài nguyên. Dùng Node.js 22+, sharp 0.35.5 và Python có NumPy.

```sh
npm install --no-save --no-package-lock sharp@0.35.5
node Tools/Cars/render.cjs
node Tools/Harbor/render.cjs
python Tools/Sound/render.py --check
```

Các đường nét vector được vẽ bằng mã, sau đó xuất PNG nền trong suốt. Âm thanh được tổng hợp từ dao động, nhiễu và các đường bao âm lượng. Hai tệp font là các bản tĩnh ở trọng lượng 750 và 900 tạo từ Nunito bằng fontTools. Dự án không tải dữ liệu từ mạng khi chơi.
