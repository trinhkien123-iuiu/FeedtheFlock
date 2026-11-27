# Kiến trúc dự án — What The Flock (Unity)

> Project: `D:\GitHub\FeedtheFlock\Pipnibble` · Unity 2022.3.62f3 · URP 14 · Unity MCP (cổng 8090)
> Nguồn tham chiếu: bản rip `prototype/assets/what the flock` (Unity 6000.3, IL2CPP, script rỗng) + video `D:\GitHub\asset\what the fock.mp4`.
> Đọc file này **trước khi sửa bất cứ thứ gì** trong project.

---

## 1. Game chơi như thế nào (rút từ video + dữ liệu level)

| Thành phần | Mô tả |
|---|---|
| **Bàn chơi** | Lưới ô (thường 7×9 ô chơi được trong khung 15×13). Ô bị chặn = tường. Cửa ra nằm **giữa mép trên**, nối lên ống dẫn vào nồi. |
| **Vật trên bàn** | `objectType 0` = **ếch**, `objectType 1` = **khối thức ăn**. `colorId` 0–5 (dữ liệu có tới 8). |
| **Chạm** | Chạm một vật → nếu có **đường đi thông** (BFS qua ô trống) tới cửa ra thì vật chạy theo đường đó ra khỏi bàn. Không có đường → lắc đầu, không có gì xảy ra. |
| **Khối thức ăn** | Lên ống → đổ vào nồi thành **hạt** cùng màu (bộ đếm `n/12`). |
| **Ếch** | Lên ống → ngồi trên mép nồi (tối đa 4 cọc ngồi), nhảy xuống ăn hạt **cùng màu**, thanh no đầy thì nhảy đi. Chưa có hạt đúng màu thì đứng chờ trên cọc. |
| **Nồi** | Sức chứa 12 đơn vị hạt. Đầy mà không ếch nào ăn được → thua. |
| **Thắng** | Mọi ếch đã ăn no và nhảy đi → "Well Done" → Next. |
| **Hòm (Crate)** | `isHiddenInChest` — vật ẩn trong hòm, chỉ lộ màu khi ô kề bên được giải phóng (từ level 4). |
| **Giếng (Well)** | Ô nhả vật từ hàng đợi `queuedObjects` theo `spawnDirection` khi ô trước giếng trống. |
| **Thang máy (Elevator)** | Khối nhiều ô có hàng đợi; vật trên cùng rời đi thì vật kế tiếp được đẩy lên. |

Tỉ lệ trong dữ liệu: **1 ếch ≈ 2 khối thức ăn**. Các con số (đơn vị hạt/khối, sức ăn/ếch, số cọc ngồi) đặt trong `GameConfig`, chưa chốt cứng trong code. Luật nào còn **suy đoán** thì ghi ở `Docs/luat-choi.md` và đánh dấu ⚠.

---

## 2. Nguyên tắc tổng

1. **Logic thuần tách khỏi hiển thị.** Luật chơi nằm ở `Core` (C# thuần, không `UnityEngine`), nên test được trong vài mili-giây và đổi theme không đụng tới luật.
2. **Hiển thị chỉ diễn lại sự kiện.** `Core` trả về danh sách sự kiện (`ObjectExited`, `SeedsAdded`, `FrogAte`…), còn tầng `Presentation` dựng tween/animation/âm thanh cho từng sự kiện.
3. **Thứ hiện trên Scene phải chỉnh tay được.** Vị trí nồi, ống, cọc ngồi, camera, HUD… đặt sẵn trong Scene/Prefab. Số liệu nằm ở Inspector hoặc ScriptableObject. Code **không** tự đặt vị trí cố định.
4. **UI = 1 prefab/panel + 1 script View.** `GameUI` chỉ điều phối, không chứa logic hiển thị của panel.
5. **Asset gốc là bất khả xâm phạm** (mục 5).
6. **Mỗi thay đổi đều được kiểm chứng**: test xanh + Play qua MCP + Console sạch.

---

## 3. Phân tầng & assembly (asmdef)

```
            ┌──────────────┐
            │  WTF.Editor  │  (chỉ Editor: importer level, tool sửa asset gốc, validator)
            └──────┬───────┘
                   │
┌─────────┐  ┌─────▼────────┐  ┌──────────┐
│ WTF.UI  │─►│WTF.Presenta- │◄─│ WTF.App  │  (composition root: GameBootstrap, nối mọi thứ)
└────┬────┘  │    tion      │  └────┬─────┘
     │       └─────┬────────┘       │
     │       ┌─────▼────────┐       │
     └──────►│  WTF.Data    │◄──────┘  (ScriptableObject: GameConfig, Theme, LevelAsset; DTO JSON)
             └─────┬────────┘
             ┌─────▼────────┐
             │  WTF.Core    │  noEngineReferences = true  ← KHÔNG được tham chiếu UnityEngine
             └──────────────┘
Tests:  WTF.Core.Tests (EditMode) → Core, Data
        WTF.PlayTests   (PlayMode) → App, Presentation, UI
```

**Chiều phụ thuộc chỉ đi xuống.** `Core` không biết ai dùng nó. `Data` biết `Core` (để chuyển DTO → model). `Presentation`/`UI` không gọi nhau vòng tròn. Nếu cần trao đổi thì đi qua interface hoặc event ở tầng dưới.

| Assembly | Chứa | Cấm |
|---|---|---|
| `WTF.Core` | `Grid`, `Cell`, `BoardObject`, `PathFinder` (BFS), `Pot`, `Seats`, `Frog`/`Food` rules, `Well`, `Elevator`, `Crate`, `LevelModel`, `GameSession` (máy trạng thái), `IGameEvent`s, `IRandom` | `UnityEngine`, `static` mutable, I/O, thời gian thực |
| `WTF.Data` | `GameConfig`, `ThemeConfig`, `ColorPalette`, `LevelAsset`, `LevelJsonDto`, `LevelMapper` | logic luật chơi |
| `WTF.Presentation` | `BoardView`, `CellView`, `FrogView`, `FoodView`, `PotView`, `SeatView`, `SeedPool`, `TapInput`, `EventPlayer` (hàng đợi diễn sự kiện), `AudioService`, `FxService` | quyết định thắng/thua, sửa state Core |
| `WTF.UI` | `GameUI` (điều phối), `HudView`, `WinView`, `LoseView`, `SettingsView`, `LoadingView` | logic gameplay |
| `WTF.App` | `GameBootstrap`, `LevelFlow` (load → play → win/lose → next), `ProgressStore` | logic hiển thị chi tiết |
| `WTF.Editor` | `LevelImporter` (JSON → `LevelAsset`), `OriginalAssetRepair`, `LevelValidator`, menu `WTF/…` | chạy lúc runtime |

Namespace = tên assembly (`WTF.Core.Board`, `WTF.Presentation.Frogs`…).

---

## 4. SOLID áp dụng cụ thể

| Nguyên tắc | Áp vào dự án |
|---|---|
| **S** — Single Responsibility | `PathFinder` chỉ tìm đường; `Pot` chỉ giữ hạt và sức chứa; `Seats` chỉ quản lý chỗ ngồi; `GameSession` chỉ điều phối luật. View chỉ hiển thị một thứ. |
| **O** — Open/Closed | Mechanic mới (giếng, thang máy, hòm, sau này băng/khóa) implement `IBoardFeature` (hook `OnObjectLeft`, `OnTurnResolved`) và được đăng ký vào session. **Không sửa** `GameSession` để thêm mechanic. |
| **L** — Liskov | Mọi `BoardObject` (ếch/thức ăn/vật trong hòm) đều đi qua `PathFinder` và `Exit` như nhau; khác biệt nằm ở `IExitBehaviour` khi tới nồi. |
| **I** — Interface Segregation | `ITapTarget`, `IEventPlayable`, `IThemeable` nhỏ, tách riêng; view chỉ implement cái nó cần. |
| **D** — Dependency Inversion | `GameSession` nhận `IRandom`, `GameRules` (POCO từ `GameConfig`) qua constructor. Presentation nhận `IGameSessionReadOnly`. Chỉ `GameBootstrap` biết lớp cụ thể (composition root, **không** dùng Singleton/`FindObjectOfType`). |

### Luồng một lượt chạm

```
TapInput ──(cell)──► GameSession.Tap(cell)
                        ├─ PathFinder.Find(cell → exit)       (không có đường → TapRejected)
                        ├─ Board.Remove(obj) → các IBoardFeature phản ứng (hòm lộ, giếng nhả, thang đẩy)
                        ├─ Pot.Add / Seats.Seat
                        ├─ ResolveFeeding()  (ếch ăn hạt cùng màu)
                        └─ CheckEnd()        (Win / Lose)
                     ◄── IReadOnlyList<IGameEvent>
EventPlayer ── diễn tuần tự / song song từng event bằng View tương ứng ──► UI cập nhật
```

Core **quyết định ngay** kết quả; Presentation **diễn chậm** cho đẹp. Input bị khoá theo vật (không theo cả bàn) nên người chơi chạm nhanh liên tiếp vẫn mượt như bản gốc.

---

## 5. Vùng thư mục — cái được sửa, cái không được động

```
Assets/
  _Original/WhatTheFlock/   🔒 ASSET GỐC (rip) — CHỈ ĐỌC
  _Game/                    ✏️ toàn bộ việc của mình
    Art/        Materials (bản đã sửa/override) · Themes · UI · FX
    Audio/
    Data/       GameConfig.asset · Themes/ · Levels/Level_001..030.asset
    Prefabs/    Board · Objects · Pot · UI panels
    Scenes/     Loading.unity · Home.unity · Game.unity   (SceneFlow, xem Docs/ui.md)
    Scripts/    Core · Data · Presentation · UI · App · Editor   (mỗi thư mục = 1 asmdef)
    Tests/      EditMode · PlayMode
  Plugins/ ThirdParty/      📦 thư viện ngoài — không sửa, chỉ nâng phiên bản
Docs/                       📄 tài liệu .md (kiến trúc, luật chơi, cách làm level, thuyết trình)
Tools/                      🐍 script Python ngoài Unity (collect_rip_assets.py …)
```

### 🔒 Không được động tới

- `Assets/_Original/**`: không sửa tay, không đổi tên, không đổi GUID. Prefab/mesh/material gốc chỉ được **dùng lại** (tham chiếu, prefab variant) hoặc được sửa bằng **tool có ghi lại** (`WTF.Editor.OriginalAssetRepair`), chạy lại được từ đầu.
- File `.meta` (GUID): không xoá hay tạo tay.
- `Packages/manifest.json`: chỉ sửa khi có lý do và ghi vào `Docs/CHANGELOG.md`.
- `ProjectSettings/`: chỉ đổi qua Editor, ghi lý do.
- Code trong `WTF.Core`: không thêm `using UnityEngine`. Assembly đã bật `noEngineReferences`, có vi phạm là compile lỗi ngay.

### 🔧 Tool sửa `_Original` (chạy lại theo đúng thứ tự này nếu copy lại bản rip)

| Bước | Lệnh | Làm gì |
|---|---|---|
| 1 | `python -I Tools/collect_rip_assets.py <seed…>` | Copy asset gốc + phụ thuộc (giữ GUID). **Không ghi đè** file đã có. |
| 2 | `python -I Tools/repair_original_shaders.py` | Trỏ material từ shader URP "dummy" sang shader thật của package, xoá dummy (tránh trùng tên). |
| 3 | `python Tools/ShaderRipper/shader_ripper.py "<apk>/assets/bin/Data" -o D:/toolGame/shader_rip_wtf -f "Hybrid Shader 2"` rồi `python Tools/ShaderRipper/glsl_to_unity.py D:/toolGame/shader_rip_wtf -o Assets/_Original/WhatTheFlock/Shader --file-map Tools/ShaderRipper/wtf_filemap.json --urp` | Dịch máy shader **Toony Colors Pro 2 Hybrid** từ GLSL gốc sang HLSL, ghi đè đúng file dummy (giữ GUID). Pass ShadowCaster/DepthOnly chỉ có dạng Vulkan nên dùng pass chuẩn của URP. |
| 4 | `python -I Tools/repair_original_scripts.py` | Trỏ component UI/TMP/URP (Image, Button, TextMeshProUGUI, Volume, dữ liệu URP của camera/đèn…) từ script "dummy" của AssetRipper sang script thật của package (tra theo tên lớp). Script game riêng vẫn Missing. |
| 5 | Menu `WTF/Repair/Convert Built-in Particle Materials` | Material dùng `Particles/Standard Unlit` (bóng mờ, bụi, confetti) → URP Particles/Unlit. |
| 6 | Menu `WTF/Repair/Fix Sprite Animation Bindings` | Clip đổi sprite theo khung (bàn tay hướng dẫn `HandClickAnimation 1`) bị rip nối vào thuộc tính MonoBehaviour mã hoá `script_0x…` → nối lại vào `Image.m_Sprite` (giữ khung, thời gian). |
| — | UI FrogMatch (Home/Shop/Settings/Loading) | 5 bước dump → copy → sửa script → `WTF/Repair/Apply UI Dump (FrogMatch)` → `WTF/Build/FrogMatch UI`, xem `Docs/ui.md`. |
| — | `python -I Tools/make_bg_layers.py` | Tách nền gốc `bg 1.png` thành `bg_sky.png` (trời + đồi, bỏ mây) và `bg_clouds.png` (mây trong suốt, lặp liền mép) trong `_Game/Art/Background` → lớp `BG_Clouds` trôi bằng `UvScroll` như bản gốc (mây ~13 px/s trên khung 480). |
| — | `python -I Tools/dump_monobehaviour.py "<Data>" <TênScript>` | Đọc dữ liệu thô của script IL2CPP (theme, timing…) để tra thông số gốc. |

**Prefab dùng trong game** nằm ở `Assets/_Game/Prefabs/{Objects,Board}`: bản copy đã tách khỏi prefab gốc và bỏ script game rỗng (Unity không cho lưu prefab còn Missing Script). Mesh, material và animator vẫn trỏ về asset gốc.

Cài đặt URP bắt buộc để khớp variant shader đã chọn: **Main Light Shadows bật, 1 cascade, Light Layers bật** (đã đặt trong `Assets/Settings/URP-*.asset`).

Theme gốc: 4 bộ material `X` (xanh, mặc định), `X_0` (xám), `X_1` (tím), `X_2` (cam hồng) cho 19 phần môi trường (Walls, Ground, Tiles, Grinder, BirdSlot, Toy…).

### ✏️ Được sửa thoải mái

- Mọi thứ trong `Assets/_Game/**`, `Docs/**`, `Tools/**`.
- Thông số chơi: `GameConfig.asset`. Màu và theme: `Data/Themes/*`. Bố cục: prefab trong Scene.

### Thêm mới thì đặt ở đâu

| Muốn thêm | Đặt ở |
|---|---|
| Luật / mechanic | `Scripts/Core/Features/` + test trong `Tests/EditMode/` |
| Hình ảnh / diễn hoạt cho mechanic | `Scripts/Presentation/Features/` + prefab trong `Prefabs/` |
| Panel UI | prefab `Prefabs/UI/XxxPanel` + `Scripts/UI/XxxView.cs`, đăng ký trong `GameUI` |
| Theme mới | `Data/Themes/ThemeXxx.asset` (palette, material, prefab skin). **Không sửa code.** |

---

## 6. Dữ liệu level

- Nguồn: `_Original/WhatTheFlock/Levels/Level_001…030.json` (30 level thật; `Level_01…09` là khung rỗng, không dùng).
- `WTF/Levels/Import All` (Editor) đọc JSON → `LevelAsset` (ScriptableObject) trong `_Game/Data/Levels/`. Import lại được nhiều lần, giữ GUID asset cũ.
- Schema JSON: `width, height, playableWidth, playableHeight, gridOffsetX/Y, blockedCells[], objects[{objectType, colorId, gridPosition, isHiddenInChest, isLocked}], wells[{gridPosition, spawnDirection, capacity, queuedObjects[]}], elevators[]`.
- `LevelValidator`: kiểm tra mọi level **giải được** bằng solver (BFS/DFS trên `GameSession`) và đếm ếch/thức ăn khớp màu. Chạy trong test EditMode.

---

## 7. Cách test

| Loại | Ở đâu | Kiểm cái gì | Khi nào chạy |
|---|---|---|---|
| **Unit (EditMode)** | `Tests/EditMode` → `WTF.Core.Tests` | PathFinder, Pot sức chứa, Seats, ếch ăn đúng màu, hòm lộ, giếng nhả, thang đẩy, thắng/thua | Sau mỗi lần sửa Core |
| **Data (EditMode)** | cùng assembly | 30 level import đủ, không vật nằm trên ô chặn, màu cân bằng, **solver giải được** | Sau khi import / sửa level |
| **Smoke (PlayMode)** | `Tests/PlayMode` → `WTF.PlayTests` | Load `Game.unity`, chơi tự động level 1–3 bằng solver, thấy Win panel, không có lỗi Console | Trước mỗi mốc / build |
| **Thủ công qua MCP** | Editor | Play, chụp màn hình so với video, đọc Console | Sau mỗi thay đổi nhìn thấy được |

Quy ước test: tên `Method_Condition_Expected` (vd. `Tap_FoodWithClearPath_AddsSeedsToPot`). Dựng bàn bằng **chuỗi ASCII** cho dễ đọc:

```csharp
var board = BoardBuilder.FromAscii(
    "#.#",
    "#F#",   // F = food, B = frog, # = tường, . = trống, ^ = cửa ra
    "#B#");
```

Định nghĩa "xong": **compile sạch → test xanh → Play OK → Console không lỗi/cảnh báo mới**.

---

## 8. Quy ước code

- C# 9 (Unity 2022.3). Field `[SerializeField] private` + property chỉ đọc; không để field `public` cho Inspector.
- Không `FindObjectOfType` / `GameObject.Find` / Singleton toàn cục. Phụ thuộc nối trong `GameBootstrap` hoặc kéo trong Inspector.
- `Update()` chỉ có ở input và các bộ chạy tween. View không tự poll state Core.
- Event C# (`event Action<…>`) chỉ dùng trong tầng Presentation/UI. Core trả về danh sách event, không gọi callback ra ngoài.
- Không magic number: hằng số chơi nằm ở `GameConfig`, hằng số hiển thị nằm ở Inspector của View.
- Mỗi file một lớp public, tên file = tên lớp. Comment bằng tiếng Việt cho phần luật chơi.
- Random luôn qua `IRandom` có seed, để test và replay tái lập được.

---

## 9. Đổi theme sau này (mục tiêu sáng tạo)

Theme = `ThemeConfig` (palette màu, bộ prefab skin cho ếch/thức ăn/nồi/nền, âm thanh). Đổi theme chỉ cần thay asset trong `GameBootstrap`, **không đụng Core, không đụng level**. Đây là lý do tách Core ⟂ Presentation ngay từ đầu.

---

## 10. Quy trình làm việc

1. Đọc `ARCHITECTURE.md` + `Docs/luat-choi.md`.
2. Luật mới → viết test đỏ → code Core → test xanh.
3. Diễn hoạt → prefab/View → Play qua MCP → so khung hình video.
4. Cập nhật `Docs/CHANGELOG.md` (ngày, việc, file).
