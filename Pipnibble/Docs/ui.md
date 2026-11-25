# UI — khôi phục từ bản gốc

Bản rip chỉ giữ **khung** của UI gốc: cây đối tượng, kích thước và vị trí RectTransform, Animator. Sprite, màu, chữ và font của Image/TextMeshPro đều rỗng, vì script UI của Unity 6 bị xuất thành "dummy". Phần nhìn được ghép lại theo video bằng **sprite và font gốc**, không vẽ mới.

## Panel = prefab + View (quy tắc UI)

| Prefab (`Assets/_Game/Prefabs/UI`) | View | Ghi chú |
|---|---|---|
| `HudPanel` | `HudView` | nút cài đặt + nhãn `LVL n` |
| `WinPanel` | `ResultView` | "Well Done" + nút **Next**; Animator gốc `SuccessAnimationGRP` (chữ bật lên trên nồi) |
| `LosePanel` | `ResultView` | "You Failed" + nút **Try Again**; Animator gốc `LoseAnimationGRP 1` |
| `LoadingPanel` | `LoadingView` | logo + "LOADING.." che màn khi mở game và khi chuyển level |

`GameUI` (trên `UI_Canvas`) chỉ điều phối: bật/tắt panel và chuyển cảnh qua loading.

## Bảng ghép sprite ↔ Image

| Đối tượng | Sprite gốc | Kiểu |
|---|---|---|
| `LvlIndexBG`, `SettingsButtonBG` | `Asset 28` (nút bo góc xanh dương) | Sliced, viền 99px, PPU×2 |
| `SettingsIcon` | `settingssw` | Giữ tỉ lệ |
| `WellDoneImage` | `wlldone` | Giữ tỉ lệ |
| `NextButton` | `Asset 30` (xanh lá) | Sliced, PPU×1.3 |
| `LoseImage` | `Failed` | Giữ tỉ lệ |
| `TryAgainButton` | `Asset 31` (đỏ) | Sliced, PPU×1.3 |
| `LoadingPanel/BG`, `LogoType` | `Background 2`, `LogoType` | — |
| `SuccessBG` / `LoseBG` | không sprite, đen alpha 0 / 0.35 | chặn chạm xuyên |

Chữ: font asset TMP **tạo lại từ file TTF gốc** `BalooBhai-Regular.ttf` (`Assets/_Game/Art/Fonts/Baloo SDF.asset`, chế độ Dynamic), vì font asset TMP trong bản rip bị rỗng. Chữ trắng dùng material `Baloo SDF Outline` (viền tối mờ). Bộ đếm `n/12` trên bảng nồi là TMP 3D, tự co cỡ.

## Chưa làm

- Panel Settings (Sound/Vibration: đã có sprite `Sound`, `SoundOff`, `vibration`, `vibrationOff`) và Feature (giới thiệu mechanic: `ChestIcon`, `WellIcon`, `ElevatorIcon`) — vẫn đang tắt.
- Tutorial bàn tay (`handANim_*` + Animator `handANim_39AutoLoop` đã có sẵn).
- Confetti trong `WinPanel/ConfetiGRP` dùng particle gốc, chưa soi kỹ khi chạy.
