# Tim (mạng) và xu (1/12)

## Luật tim

- Tối đa **5 tim**, hồi 1 tim mỗi **30 phút** (kể cả khi tắt game), mua đầy tim **100 xu**. Ba số này chỉnh ở `Data/GameConfig.asset`.
- Mất 1 tim khi: thua; Quit hoặc Restart giữa chừng (có hỏi lại); tắt app / dừng Play khi đang dở màn.
- "Dở màn" = đã chạm hợp lệ ít nhất một lần. Vào rồi thoát ngay không mất tim.
- Hết tim: Play ở Home và Try Again ở màn thua mở popup mua tim.
- Gói trong Shop có tim vô hạn ("1h", "3h"…): trong thời gian đó không mất tim, icon đổi sang tim ∞.
- Chỉnh lùi đồng hồ máy: bộ đếm hồi tim đếm lại tối đa một chu kỳ.

Luật thuần C# ở `Core/Meta/Lives.cs` (test `LivesTests`), lưu bằng `App/LivesStore.cs`.

## Xu

- Thắng màn: xu cộng như cũ; về Home thấy xu bay vào ô đếm (`ProgressStore.ShownCoins`).
- Mua gói ở Shop (chưa nối thanh toán): xu bay vào ô đếm.
- Tiêu: mua đầy tim.

## Hiển thị

| Thành phần | Prefab / script |
|---|---|
| Popup tim (hết tim, bỏ màn) | `Prefabs/UI/Popups/HeartDialog`, `DialogView` |
| Tim vỡ làm đôi, "-1" | `Prefabs/UI/Widgets/HeartLoss`, `HeartLossView` |
| Xu / tim bay vào ô đếm | `Prefabs/UI/Widgets/RewardFly`, `RewardFlyView` |
| Dấu + cạnh tim và xu ở Home | `HomeView._heartButtons` |

Hình tim, khung popup, nút lấy từ FrogMatch; hai nửa tim ở `Sprites/UI/Lives`; tiếng `HeartBreak`, `HeartGain` ở `Audio/SFX/Lives`.
Menu `WTF/Build/Lives & Speed` dựng lại phần còn thiếu và nối vào scene Home, Game.

# Giữ tay để tua nhanh

Giữ tay quá 0,28 s trên **đất ngoài bàn chơi** của level (ô bị chặn hoặc ngoài lưới; không tính ô nước, khối, ếch, giếng, thang máy trong bàn và vùng nồi): game chạy **x1,4** tới khi nhấc tay, hiện nhãn "x1.4" (`Prefabs/UI/SpeedBadge`).
Chạm xuống là chọn ô ngay. Không tua trong đoạn kết màn và khi bảng kết quả đang mở.
Chỉnh: `TapInput._holdTime`, `GameBootstrap._fastScale`.
