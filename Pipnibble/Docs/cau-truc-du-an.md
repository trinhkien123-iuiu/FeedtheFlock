# Cấu trúc dự án (dành cho slide bảo vệ)

Dự án chia thư mục **theo loại asset**: muốn tìm prefab thì vào `Prefabs`, tìm âm thanh thì vào `Audio`, tìm material thì vào `Materials`.
Bên trong mỗi loại lại chia theo **tính năng** (Board, Characters, Effects, Environment, Gameplay, Pot, UI…), và tên tính năng giống nhau ở mọi loại, nên một thứ như "Celebration" nằm ở cùng một đường dẫn con trong `Prefabs/`, `Materials/`, `Meshes/`.

## 1. Sơ đồ tổng quan

```
Pipnibble/
├─ Assets/            Unity chỉ nhập thư mục này
├─ Docs/              tài liệu (kiến trúc, luật chơi, UI, âm thanh, tim & xu, màn đặc biệt)
├─ Tools/             công cụ ngoài Unity (Python, Blender, dữ liệu nguồn)
├─ ArtSource/         nguồn ảnh / bản rip nguyên gốc, Unity không nhập
├─ Packages/ · ProjectSettings/
└─ Builds/
```

## 2. Thư mục `Assets/`

Mọi thứ do nhóm làm nằm trong **`Assets/_Project/`** (dấu `_` để nó luôn đứng đầu danh sách); công cụ và thư viện của Unity nằm bên ngoài, tách biệt hẳn.

```
Assets/
├─ _Project/                  ← toàn bộ tài sản của dự án
│  ├─ Animations/    Board · Characters · Lobby · Tutorial · UI · Spine (Loading, Lobby)
│  ├─ Audio/         Music · SFX (Celebration, Environment, Gameplay, Grinder, Lives, SpecialMode, UI) · Voice/Praise
│  ├─ Data/          Config · Emotes · Levels (Normal 30 · Special 10 · Source JSON gốc · LevelCatalog) · Palettes
│  ├─ Fonts/         TTF + TMP font asset + material chữ
│  ├─ Materials/     Board · Characters · Effects · Environment · Gameplay/Vine · Physics · Pot · UI
│  ├─ Meshes/        Board · Characters · Effects · Environment · Gameplay · Pot
│  ├─ Models/        Characters/Frog.fbx · Environment
│  ├─ Prefabs/       Board · Characters · Effects · Environment · Gameplay · System · UI (Screens, Popups, Widgets) · Source
│  ├─ Scenes/        Loading · Home · Game
│  ├─ Scripts/       App · Core · Data · Presentation · UI · Editor
│  ├─ Shaders/       Characters · Effects · Environment · Toon · UI
│  ├─ Sprites/       Background · Effects · Emotes · Environment · Tutorial · UI (Common, GameOver, Hud, Icons, Lives, Loading, Lobby, Results, Settings, Shop)
│  ├─ Tests/         EditMode · PlayMode
│  └─ Textures/      Board · Effects · Environment · Pot
├─ Settings/         URP (Mobile / Balanced / Performant / HighFidelity) + UniversalRenderPipelineGlobalSettings
├─ Editor/           cấu hình Spine
└─ TextMesh Pro/     thư viện TMP (giữ nguyên vị trí theo yêu cầu của gói)
```

Quy ước:

- **Sprite** là ảnh dùng cho giao diện / 2D (importer = Sprite); **Texture** là ảnh dán lên vật 3D hoặc hạt.
- Mesh sinh bằng code nằm ở `Meshes`, mô hình nhập từ Blender / FBX nằm ở `Models`.
- Tên thư mục và file viết PascalCase tiếng Anh. Sprite gốc tiếng Trung đã đổi sang tiếng Anh (`图标底` → `IconBase`…); mọi tham chiếu theo GUID nên không hỏng.
- Prefab `Source` là prefab rip nguyên bản dùng làm nguồn dựng (`Prefabs/Source`, `Prefabs/UI/Source`), không đặt vào scene.

## 3. Thư mục `Scripts/`

```
Scripts/
├─ Core/          luật chơi thuần C#, không dùng UnityEngine (Grid, Features, Level, Meta, Pot, Session, Solver)
├─ Data/          ScriptableObject + chuyển JSON → model (Config, Levels)
├─ Presentation/  hiển thị: Audio, Boards, Flow, Input, Objects, Pot, Util
├─ UI/            panel / popup (mỗi panel một View)
├─ App/           điểm ghép: GameBootstrap, HomeBootstrap, LivesStore, ProgressStore, SceneFlow
└─ Editor/        công cụ dựng asset (menu WTF/…), mỗi nhóm một thư mục
   ├─ AssetPaths.cs   mọi đường dẫn asset ở một chỗ
   ├─ Effects/        Celebration, Finale, GrinderFx, MechanicFx, SpecialMode
   ├─ Environment/    GrassTheme, PondTheme, WaterTheme, LeafPot, FrogPad, Vine, Dew
   ├─ UI/             LivesBuilder, FrogEmoteBuilder
   ├─ Levels/         LevelImporter, SpecialLevelBuilder
   └─ Tools/          DebugWindow, GrinderTunerWindow, MobileBuild, SfxSetup
```

Mỗi thư mục cấp một của `Scripts/` là một assembly (`WTF.Core`, `WTF.Data`, `WTF.Presentation`, `WTF.UI`, `WTF.App`, `WTF.Editor`); phụ thuộc chỉ đi xuống, chi tiết ở `ARCHITECTURE.md`.

## 4. Scene và prefab (cho slide)

| Scene | Có gì | Script điều phối |
|---|---|---|
| `Loading` | màn chờ, ếch đánh đàn (Spine) | `LoadingBootstrap` |
| `Home` | `FM_Home` (Level, PLAY, tim, xu, Shop, Settings), popup tim, xu bay | `HomeBootstrap` |
| `Game` | bàn chơi, nồi, đĩa chờ, `UI_Canvas`, `FrogCelebration`, `FireworkShow`, `Audio` | `GameBootstrap`, `GameUI` |

Luồng: Loading → Home → (PLAY) → Loading → Game → Home. Chi tiết ở `ui.md`.

| Nhóm prefab | Ví dụ |
|---|---|
| `Prefabs/Board` | `GridTile`, `Modul_*` (tường), `Well`, `Elevator2/3`, `CrateBurst` |
| `Prefabs/Characters` | `Frog`, `FrogFaces/*` (6 biểu cảm) |
| `Prefabs/Gameplay` | `Food`, `Seed`, `Vine/Vine` |
| `Prefabs/Effects` | `Celebration/*` (pháo, xu, vương miện), `Gameplay/*` (bụi, sao choáng) |
| `Prefabs/Environment` | `Pond/*`, `Water/*`, `Grass/*` |
| `Prefabs/UI` | `Screens` (Home, Loading, Hud, Win, Lose), `Popups` (Settings, Feature, Tutorial, HeartDialog), `Widgets` (Combo, Emote, HeartLoss, RewardFly, SpeedBadge) |
| `Prefabs/System` | `Audio` (bảng clip của `SoundPlayer`) |

## 4b. Hierarchy của từng scene

Các object gốc được gom vào nhóm rỗng (đặt ở gốc tọa độ nên không làm lệch vị trí), tên nhóm viết thường chữ, không ký tự trang trí:

| Scene | Nhóm → nội dung |
|---|---|
| `Game` | `World` (Environment: camera, đèn, nồi, nền) · `Gameplay` (GameController, Slots, Path) · `Effects` (FrogCelebration, FireworkShow) · `Sound` (Audio, Music) · `UI` (UI_Canvas, FM_Canvas, EventSystem) |
| `Home` | Main Camera · HomeController · `UI` (FM_Canvas, EventSystem) · `Sound` (Audio, Music) |
| `Loading` | Main Camera · LoadingController · `UI` (FM_Canvas) |

`GameController` là object mang `GameBootstrap`, `EventPlayer`, `TapInput`, `BoardLayout`…; bên dưới là `Board`, `Objects`, `Pot`. Tên object điều phối của mỗi scene là `<Tên>Controller` để không trùng tên scene.

## 5. Vì sao chia như vậy

- **Tìm nhanh, đoán được:** biết loại asset là biết thư mục; biết tính năng là biết thư mục con.
- **Dễ bảo trì:** thêm một tính năng mới chỉ cần thêm một thư mục con cùng tên ở các loại cần dùng. Không còn chỗ "Art" chứa lẫn mọi thứ.
- **Của mình tách khỏi của Unity:** mọi thứ nhóm làm nằm trong `_Project`; `Settings`, `TextMesh Pro` do Unity / gói sinh ra nên để ngoài.
- **Không có đường dẫn rải rác:** công cụ editor lấy đường dẫn từ `AssetPaths`; đổi bố cục chỉ sửa một file.
- **Asset của game tham khảo và asset tự làm nằm chung:** không còn thư mục riêng cho từng game; asset chưa dùng đến thì cất ngoài `Assets/` (mục 6), nên Unity không phải nhập hơn nghìn file thừa.

## 6. Cái gì nằm ngoài `Assets/`

- `ArtSource/OriginalRip/`: bản rip nguyên gốc của game tham khảo (FeedTheFlock, FrogMatch, WhatTheFlock), gồm 1.067 file chưa dùng (chủ yếu ~890 mesh của scene gốc). Giữ cả file `.meta`, muốn dùng lại thì kéo về đúng loại thư mục, GUID vẫn nguyên.
- `Tools/`: xem `Tools/README.md`. `Tools/LegacyEditor/` giữ 4 script editor đã hoàn thành nhiệm vụ.
- `ArtReferences/`, `ArtSource/`: ảnh tham khảo và nguồn ảnh giao diện.

## 7. Số liệu của đợt sắp xếp lại (2/12)

| | Trước | Sau |
|---|---|---|
| Thư mục gốc trong `Assets/` | `_Game`, `_Original` (+ mẫu Unity) | `_Project` (14 thư mục theo loại) + Settings, Editor, TextMesh Pro |
| File asset trong `Assets/` (không tính `.meta`) | 2.024 | 952 |
| Tham chiếu GUID bị thiếu | 26 (bản rip) | 4 (chỉ trong 4 prefab nguồn ở `Prefabs/Source`, có sẵn từ bản rip) |
| Test EditMode | 138 đạt | 138 đạt |

Bảng chuyển cũ → mới của từng file: `Docs/refactor-map.tsv`. Bản sao trước khi sắp xếp: `../_backup/` (ngoài kho git).
