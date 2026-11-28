# Build ra điện thoại (28/11)

## Cách build

- Menu `WTF/Build/Android APK`: file cài thử, ra `Builds/Pipnibble.apk`.
- Menu `WTF/Build/Android AAB (Google Play)`: ra `Builds/Pipnibble.aab`.
- Build qua hai menu này ghi thêm `Builds/build-report.txt` (kết quả, lỗi, 40 asset nặng nhất). Build bằng Build Settings như thường cũng được.
- Chưa build thử lần nào sau đợt chỉnh này.

## Trước khi đưa lên Google Play

- Đặt keystore riêng (Project Settings → Player → Publishing Settings) và giữ kỹ file + mật khẩu. Chưa đặt thì ký bằng khoá debug, Play không nhận.
- Tên gói đang là `com.pipnibble.game`, công ty `Pipnibble`. Muốn đổi thì đổi **trước** lần phát hành đầu.
- Chưa có icon app (đang là icon mặc định của Unity).

## Đã cài cho máy

| Mục | Giá trị |
|---|---|
| Khung hình | 60, tắt vSync, không tự tắt màn (`App/MobileSettings.cs`) |
| Độ phân giải 3D | cạnh ngắn tối đa 1080 (`MobileSettings`), UI vẫn vẽ theo canvas |
| Đồ hoạ | `Assets/Settings/URP-Mobile` (mức chất lượng `Mobile`, mặc định của Android và của editor): MSAA 4x, không HDR, không SSAO, bóng mềm 2048, xa 90, không đèn phụ |
| Chiều màn hình | chỉ dọc |
| Mã máy | IL2CPP, ARM64 + ARMv7, managed stripping Low, strip engine code |
| Giao diện | mọi canvas 1080×1920, kiểu **Expand** (máy dài hay máy tính bảng đều không bị cắt) |
| Camera màn chơi | `CameraFit`: màn hẹp hơn thiết kế thì lùi ra cho đủ bề ngang 8.5 |
| Ảnh nền Home / Loading | `CoverParent`: tự phủ kín khung |

## Giảm dung lượng

- `_Original/FrogMatch/Resources` đổi tên thành `RipResources` (mọi thứ trong `Resources` đều bị đóng vào bản build, kể cả không dùng). GUID giữ nguyên; các tool dựng lại UI / âm thanh đã đổi đường dẫn theo.
- Gỡ package không dùng: Visual Scripting, Timeline, Collab, VS Code.

## Cần kiểm trên máy thật

- Bóng đổ, khử răng cưa, màu các hiệu ứng nổ (mới so trong editor).
- Độ mượt và độ nóng máy khi nhiều ếch nổ liên tiếp.
- Rung, âm thanh, vùng tai thỏ ở nút level và nút cài đặt.
