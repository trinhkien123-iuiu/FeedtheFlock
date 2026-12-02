# UI — khôi phục từ bản gốc

Bản rip chỉ giữ **khung** của UI gốc: cây đối tượng, kích thước và vị trí RectTransform, Animator. Sprite, màu, chữ và font của Image/TextMeshPro đều rỗng, vì script UI của Unity 6 bị xuất thành "dummy". Phần nhìn được ghép lại theo video bằng **sprite và font gốc**, không vẽ mới.

## Panel = prefab + View (quy tắc UI)

| Prefab (`Assets/_Project/Prefabs/UI/{Screens,Popups,Widgets}`) | View | Ghi chú |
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

Chữ: font asset TMP **tạo lại từ file TTF gốc** `BalooBhai-Regular.ttf` (`Assets/_Project/Fonts/Baloo SDF.asset`, chế độ Dynamic), vì font asset TMP trong bản rip bị rỗng. Chữ trắng dùng material `Baloo SDF Outline` (viền tối mờ). Bộ đếm `n/12` trên bảng nồi là TMP 3D, tự co cỡ.

## UI FrogMatch (Home / Shop / Settings / Loading / Settings trong game) — 27/11/2026

Giao diện lấy từ bản rip **FrogMatch** (trừ logo tên game), theo video `D:/GitHub/asset/UICanvas.mp4`.

| Prefab (`Assets/_Project/Prefabs/UI/{Screens,Popups,Widgets}`) | View | Ghi chú |
|---|---|---|
| `FM_Home` | `HomeView` (+ `ShopView`, `ShopItemView`, `LobbySettingsView` trên từng trang) | 3 trang trượt ngang Shop / Home / Settings + thanh tab dưới dùng chung. Home: nền `ui/lobby/bg` (có sẵn biển gỗ), ếch Spine `mogu`, chữ Level trên biển, nút nhiệm vụ đếm giờ (`DayCountdown`, bấm → "Coming soon"), nút PLAY. Tim luôn "5 / Full", xu thật (`wtf.coins`). Nút "+" cạnh xu → tab Shop. Mép trên né tai thỏ bằng `SafeAreaTop` |
| `FM_Loading` | `LoadingView` | nền `Loading_level_bg` + ếch Spine `frog2` đánh đàn + "Loading..." |
| `FM_GameSettings` | `SettingsView` | popup trong game: X / Sound / Music / Haptic / Restart / Quit (về Home) |

**3 scene** (`Assets/_Project/Scenes`, đã có trong Build Settings theo thứ tự này):

| Scene | Chứa | Script |
|---|---|---|
| `Loading` | `FM_Loading` | `LoadingBootstrap` — nạp `SceneFlow.Target` ở nền (tối thiểu `_minTime`) |
| `Home` | `FM_Home`, `FM_Toast`, `Audio`, EventSystem | `HomeBootstrap` |
| `Game` | gameplay, `UI_Canvas`, `FM_GameSettings` | `GameBootstrap`, `GameUI` |

Mỗi scene UI có `FM_Canvas` (Screen Space Camera, Scale With Screen Size 1080×1920, khớp chiều ngang — đúng thông số CanvasScaler gốc).
Luồng: mở game → Loading → Home; PLAY / Restart → Loading → Game; Next (thắng) / Quit → Loading → Home (`SceneFlow.Go`); Try Again nạp lại tại chỗ. Trạng thái chung (level, xu, cài đặt) lưu PlayerPrefs.
Bấm Play trong Editor ở scene nào chạy từ scene đó (mở `Loading` để chạy cả luồng). Thắng +`_winCoins` xu; Shop bấm mua = cộng xu (cheat, chưa có thanh toán).
Privacy / Language / Contact Us → "Coming soon!". Music chỉ lưu trạng thái (`wtf.music`, game chưa có nhạc nền).

**Dựng lại từ bản rip** (theo thứ tự):
1. `python -I Tools/dump_ui_graphics.py "<FrogMatch>/unpacked/assets/bin/Data" --json Tools/frogmatch_ui_dump.json UI_Panel_Lobby UI_Panel_Loading UI_Panel_Shop UI_ShopItemBundle UI_ShopItemBundleType UI_ShopItemCoin UI_ShopItemCoinType UI_Panel_LobbySetting UI_Panel_GameSetting UI_Item_coin UI_Item_tili`
2. `python -I Tools/collect_rip_assets.py --src "<FrogMatch>/unity_export/ExportedProject/Assets" --dst ArtSource/OriginalRip/FrogMatch @Tools/frogmatch_ui_seeds.txt` (+ copy `json/png/atlas→.atlas.txt` của Spine `loading/frog2`, `lobby/mogu` vào `_Original/FrogMatch/Spine`)
2b. `python Tools/prepare_spine_textures.py` — đổi atlas Spine sang straight alpha (project Linear), rồi menu `WTF/Repair/Fix Spine Textures` (sRGB, NPOT = None, không nén, Straight Alpha trên material). **Không** để Unity co atlas về lũy thừa 2: lệch ô cắt, vỡ viền, màu bạc.
3. `python -I Tools/repair_original_scripts.py --orig ArtSource/OriginalRip/FrogMatch --export "<FrogMatch>/unity_export/ExportedProject/Assets/_Project/Scripts"`
4. Menu `WTF/Repair/Apply UI Dump (FrogMatch)` — điền sprite/màu/chữ vào prefab gốc, gỡ script game thiếu. Sprite khớp theo **đường dẫn Resources** (`spritePath` trong dump) vì nhiều sprite trùng tên (vd. `bg` của lobby và gameover).
5. Menu `WTF/Build/FrogMatch UI` (script đã chuyển sang `Tools/LegacyEditor`, xem `cau-truc-du-an.md`) — ghép thành `FM_Home`, `FM_Loading`, `FM_GameSettings`, rồi `FrogMatchSceneSetup` đặt vào 3 scene và nối script (scene có sẵn thì chỉ thay các object `FM_*`). **Dựng lại sẽ ghi đè chỉnh tay trong prefab `FM_*`.**

Font: font TMP gốc của FrogMatch không gỡ được (chỉ còn atlas) → dùng `Baloo SDF` + material viền `Baloo SDF - FrogMatch Outline`.
Spine: package `spine-unity` 4.1 (git, Esoteric) — dùng thương mại cần giấy phép Spine.

## Chưa làm

- Panel Settings (Sound/Vibration: đã có sprite `Sound`, `SoundOff`, `vibration`, `vibrationOff`) và Feature (giới thiệu mechanic: `ChestIcon`, `WellIcon`, `ElevatorIcon`) — vẫn đang tắt.
- Tutorial bàn tay (`handANim_*` + Animator `handANim_39AutoLoop` đã có sẵn).
- Confetti trong `WinPanel/ConfetiGRP` dùng particle gốc, chưa soi kỹ khi chạy.

## Bong bóng cảm xúc + ếch hất nhau (27/11)

- Hình: 5 tấm `Assets/_Project/Sprites/UI/Results/emoji_*` (3 × 2 biểu cảm, không đuôi file nên Unity không nhập) được cắt ra `Sprites/Emotes/` — 6 màu × 6 biểu cảm, khung bong bóng 3 lớp và sao. **Màu cam chưa có tấm riêng**, tạo bằng cách đổi sắc bộ xanh lá.
- `Data/EmoteSet.asset`: tra hình theo id màu + biểu cảm (đắc ý, hốt hoảng, giận, khóc, nháy mắt, thèm ăn).
- `Prefabs/UI/Widgets/EmoteBubble.prefab` + object `EmoteLayer` trong `UI_Canvas` (nằm dưới panel kết quả). Số bong bóng tối đa, thời gian nghỉ, xác suất từng cảm xúc chỉnh trên `EmoteLayer`; nhịp và độ cao trên prefab.
- Khi nào hiện: nhảy vào nồi ăn → thèm ăn; no nhảy đi → nháy mắt; vào nồi mà chưa có cọc, chưa có hạt → khóc; chạm ếch khi hết cọc → giận; bị hất → hốt hoảng (hoặc con thắng đắc ý / giận); thua → khóc.
- Va chạm: `PotCrowd` trên object `EventPlayer` — tự đẩy tách ếch trong nồi, đôi khi random một con hất con kia (chùm sao `Prefabs/Effects/Gameplay/DizzyStars.prefab`, tạm ngừng ăn khoảng 1 giây). Chỉ là hiển thị, không đổi luật.
- Dựng lại từ đầu: menu `WTF/Build/Frog Emotes`.

## Theme "Ao sen" (27/11)

- Menu `WTF/Build/Pond Theme` đặt material ở `Materials/Environment/Pond` vào scene Game: tường cỏ xanh, đáy nước, cọc và nồi ngả xanh. Asset gốc không đổi.
- Lá sen / hoa sen: component `BoardDecorator` trên object có `BoardBuilder` (số lượng, khoảng cách, cỡ chỉnh trên Inspector; để trống danh sách = tắt). Cùng level luôn rải giống nhau.
- Quay lại theme xanh dương: gán lại material gốc `Walls`, `Ground`, `Toy`, `BirdSlot` cho các renderer trong scene và `_wallMaterial` của `BoardBuilder`, xoá `BoardDecorator`.

## Mặt nước và vệt rẽ nước (bản thử, 27/11)

- Menu `WTF/Build/Water Theme (bật)` / `(tắt)`; asset ở `*/Environment/Water` (ảnh nước và tia nước lấy từ ShipJam — game thương mại, chỉ dùng cho bản thử).
- `WakeSource` gắn trên prefab `Food` và `Frog`: vòng bọt khi đứng trên nước, vệt rẽ nước khi di chuyển, tắt bụi `FoodDust` khi còn ở trên nước. Cỡ vệt, độ cao mặt nước, vùng nước chỉnh trên Inspector.
- Vệt dựng theo thông số `Effect_ShipWaves`: prefab `WakeTrail` (3 hệ hạt, sinh theo quãng đường). `WaterDrift` làm đáy nước trôi nhẹ.

## Option theme bàn tròn (chưa áp vào game)

Ảnh `theme-ban-tron.png`: A Ngọc & kem, B Lá sen xanh, C Gỗ ấm, D Hồng sen. Mới dựng tạm trong Play để chụp, đang chờ chọn.

## Option hoạ tiết bờ cỏ (chưa áp vào game)

Ảnh `theme-bo-co.png`: A Cúc trắng & cỏ, B Bụi cây tròn (3D), C Cỏ ba lá, D Cỏ loang tối giản. Script vẽ sprite: `theme-bo-co-src/deco.py`. Đang chờ chọn để thay lá sen trong `BoardDecorator`.

## Bãi cỏ kiểu Block Jam 3D (bản thử, 27/11)

- Menu `WTF/Build/Grass Theme (bật)` / `(tắt)` (tắt = về lá sen). Asset ở `*/Environment/Grass`.
- Bờ bàn: shader `WTF/Grass Bank` (mặt cỏ loang bằng ảnh `grass_texture` gốc, mép sáng, thành đậm dần), màu cân theo ảnh mẫu.
- Hoa trắng và nhúm cỏ: mesh gốc kèm vertex color trong `Tools/blockjam-grass` (trích bằng `extract_mesh.py` từ bundle scenes của APK). Nhúm cỏ dùng `WTF/Grass Tuft` (ngọn sáng, mờ dần xuống gốc).
- Mật độ, cỡ chỉnh ở `BoardDecorator`; màu chỉnh ở `GrassBank.mat`, `GrassTuft.mat`.
- Asset của game thương mại, chỉ dùng cho bản thử.

## Bàn lá (theo bản dựng Photoshop, 27/11)

- Menu `WTF/Build/Leaf Pot (bật)` / `(tắt)`. Chỉ thêm object con `LeafPot` / `LeafSeat` và tắt renderer gốc, tắt menu là về bàn cũ.
- Hình dựng bằng mặt cắt trong `LeafPotBuilder` (toạ độ cục bộ của `Environment/Toy`, nên vật lý hạt và đường băng chuyền giữ nguyên). Mép bàn: bảng `RimAngle` / `RimValue`; mặt cắt: `BowlProfile`. Thân tự thụt vào chỗ nào che đường ray (chiếu theo góc camera 60°; đổi camera thì chạy lại menu và xem lại).
- Chất liệu `WTF/Soft Toy`, màu chỉnh ở `Materials/Pot/*.mat`. Ảnh gân lá: `Tools/leaf-pot/leaf_tex.py` (toạ độ gân trong `veins.json`, đo bằng tia từ camera qua điểm trên ảnh dựng).
- Bảng đếm được dời ra trước bụng bàn; `ShadowNest` tắt (đáy bàn đã có ảnh loang).

- Ba ghế được lùi ra sau thành bàn (`SeatBack`, `SeatDown` trong `LeafPotBuilder`); điểm ếch ngồi là con của ghế nên đi theo, tắt menu thì ghế về chỗ cũ.
- Mép bàn (bản sau): mặt cắt dẹt có rãnh ngoài và thành trong đứng (`BowlProfile`); đường mép vẽ bằng điểm trên mặt bằng trong `Notch` (đo từ ảnh dựng, có mũi gấp cạnh máng). Bệ phẳng hai bậc: `Tier(...)`, ảnh `PotStep.png`.
- Thân cạnh khúc gấp thụt theo bảng `BodyFold` (ăn suốt từ vành xuống đáy). Cả chậu, bệ, ghế, bảng đếm, tâm nồi, thành vật lý và chỗ đứng chờ được dời theo `PotShift` để không đè đường ray; ảnh trời lùi `SkyBack` theo hướng nhìn. Đổi các số này thì chạy menu (tắt) trước rồi mới sửa code và (bật) lại.
- Lòng nồi theo hình bàn lá: menu (bật) thay 28 thành tròn bằng `LeafWalls` đi theo viền trong (kể cả mũi gấp), gắn `PotShape` (viền + gizmo) vào `PotView._shape`, tăng `_aimRadius` lên 1,8. Hạt, chỗ rơi và chỗ ếch đứng đều được kéo vào trong viền (`_shapeStandMargin`). Menu (tắt) trả thành tròn.

## Panel kết quả: lớp phủ và thứ tự vẽ (28/11)

- Lớp phủ là ảnh đen alpha 0,62 (`SuccessBG` / `LoseBG`), chỉnh ngay trên Image.
- `WinPanel` và `LosePanel` có Canvas riêng (override sorting 15, kèm GraphicRaycaster) để nằm trên HUD và các hiệu ứng trong bàn (thanh no của ếch, sao choáng, bụi, vệt nước có sorting order 1–5, trước đây vẽ đè lên lớp phủ). Hạt pháo trong WinPanel nâng order lên 17. Thêm hiệu ứng mới trong bàn thì giữ order dưới 15.

## Lá sen dưới ếch trên bàn (28/11)

- Menu `WTF/Build/Frog Pads (bật)` / `(tắt)`. `LilyPadSource` trên prefab `Frog`: ếch đứng yên trên nước thì có lá, rời đi thì lá chìm (mỗi con một lá). Prefab `Art/Theme/Water/FrogPad` (`LilyPadView`: thời gian chìm, độ nghiêng, vòng sóng, cao độ tiếng).
- Âm `SoundId.PadSink` (clip `PadSink.wav`, lấy từ Block Jam 3D, chỉ dùng cho bản thử); tiếng khác để chọn ở `Docs/sfx-la-sen`.

## Nút Next ở panel thắng (28/11)

Next → về Home (qua Loading); bấm PLAY ở Home mới vào level mới. Đang ép level để test (`_forceLevelIndex`) thì vẫn nạp thẳng level kế.

## Hòm giấu vật và ống giếng (28/11)

- Vật trong hòm không được lộ gì: không lá sen, không vòng bọt, không bóng chân; hòm quay theo prefab nên hòm giấu ếch và giấu khối giống hệt nhau (`BoardObjectView.Hidden`).
- Ống giếng (`WellView`): trong ống có mô hình vật sắp nhả (nằm trong kính, sát miệng ống, vành miệng che một phần), đổi theo hàng đợi. Vị trí tách theo hướng: miệng quay xuống (`_previewPosition`, `_badgePosition`) và ngang / lên (`_sidePreviewPosition`, `_sideBadgePosition`); cỡ `_frogScale`, `_foodScale`, `_badgeSize`.
- Phần `Rotater/Hole` của prefab giếng đã tắt (không có stencil nên chỉ còn viền đen mảnh trên nước).
- Khối thức ăn trong ống đặt thấp hơn ếch ở ống quay xuống / quay lên: `_foodShiftDown`, `_foodShiftUp`.

## Ếch ăn no ăn mừng và ếch vương miện (28/11)

![Ếch vương miện nổ mưa xu](ech-vuong-mien.png)

- Ếch no không bay đi nữa (`FrogCelebration`). Từ 30/11 có hai cỡ:
  - Chưa phải con cuối: bật nhẹ ngay trên bàn, khoe biểu cảm, nổ pháo cỡ nhỏ; ếch vương miện thì xu rơi quanh chỗ đó (`_local*`).
  - Con cuối của màn thắng: tiết mục kết màn (mục bên dưới).
- 5 kiểu pháo của ếch thường (`_bursts`, chọn ngẫu nhiên, mỗi lần một kiểu): phép + ngôi sao, ruy băng, pháo sáng, pháo vòng, pháo dải (`CelebrationBursts.cs`).
- 6 biểu cảm, chọn ngẫu nhiên, không lặp liền nhau (danh sách `_looks`): nháy mắt lè lưỡi, cười híp mắt, mắt sao, mắt tim, đeo kính ngầu, lác mắt lêu lêu. Mỗi cái có dáng riêng (`Move`). Mảnh mặt ở `Art/Celebrate/Faces/`, dựng bằng `CelebrationFaces.cs`; thêm / bớt biểu cảm ngay trong Inspector.

  ![Sáu biểu cảm](ech-bieu-cam.png)
  - Ếch thường: nổ phép + pháo giấy + 4 chùm pháo nhỏ (`MagicBurst`).
  - Ếch vương miện: tiếng nổ `Firework` hai phát (phát sau trầm hơn, trễ `_echoDelay`) + pháo hoa vàng (`CoinBurst`) + mưa xu; xu rơi xuống ô nước thì bắn nước và chìm, rơi lên cỏ / khối / hòm thì nảy keng keng rồi lấp lánh biến mất.
- Chỉnh trên object `FrogCelebration` (scene Game): chỗ nổ `_apexHeight` / `_apexCentering`, thời gian `_jumpTime` / `_poseTime`, cỡ `_apexScale`, xu `_coinCount` / `_arc` / `_fallTime`.
- Vương miện: `GameBootstrap` → `Crowns` (`CrownRule`): cứ mỗi 3 level có một đợt, số con 1 → 4 rồi lặp (level 3, 6, 9, 12 = 1, 2, 3, 4). Ưu tiên ếch đang lộ và xa cửa ra. Mỗi con ăn no thưởng 15 xu, cộng vào màn thắng. Còn trong hòm thì vương miện ẩn cùng thân.
- Asset ở `*/Effects/Celebration/`, âm thanh ở `Audio/SFX/Celebration/` (4 âm trong `Audio.prefab`). Menu `WTF/Build/Celebration` chỉ tạo phần còn thiếu; `Celebration (dựng lại hiệu ứng)` dựng đè các prefab hạt theo số trong code.

## Tiết mục kết màn (con ếch cuối, 30/11)

Theo video Block Jam 3D (`D:/GitHub/asset/winAnim.mp4`), thứ tự:

1. HUD và bong bóng cảm xúc dẹp đi (`FrogCelebration.FinaleStarted` → `GameUI.ClearStage`).
2. Ếch vọt từ chỗ ngồi lên cao, xoay một vòng và to dần (`_jumpArc`, `_jumpTime`, `_apexScale`).
3. Cùng lúc đó nền phủ đen mờ một lần rồi giữ nguyên (`_dimTime`, `_dimAlpha` 0,62 = lớp tối của bảng thắng, nên lúc bảng hiện không đổi sắc).
4. Ếch làm duyên, phồng to dần và rung (`_zoom*`, quầng sáng `_glowWidth`).
5. Nổ: loé trắng (`_flash*`) + `MagicBurst` + tiếng đoàng; ếch vương miện thì `CoinBurst` + xu bắn tung rồi rơi khỏi đáy màn.
6. Bảng thắng hiện, `FireworkShow` bắn pháo hoa quanh bảng: 8 quả theo lịch (giờ, chỗ, cỡ, màu, cao độ tiếng) rồi 7 quả lai rai. Chỉnh trên object `FireworkShow`.

Tấm nền tối là canvas theo camera đặt giữa bàn chơi và ếch (`_dimDepth` 44, ếch ở `_frogDepth` 32, order `_dimOrder` 8).
Menu `WTF/Build/Finale` dựng prefab `Prefabs/Effects/Celebration/FireworkShell` và object `FireworkShow` nếu còn thiếu.

## Màu, bóng đổ, thanh no (30/11)

- Bảng màu ếch (`Data/ColorPalette.asset`) lấy sắc độ từ video Car Match cho dịu mắt; vàng và xanh lá nâng nhẹ để không lẫn với cam / bờ cỏ.
- Chỉ ếch đổi: dùng shader `WTF/Soft Toy` (không nhân cường độ đèn nên không cháy sáng; có viền sáng và vệt bóng). Khối và hạt giữ chất liệu, bóng và màu cũ (`Data/FoodPalette.asset`).
- Bàn grid chỉ có bóng chân gốc: renderer `HolderShadow` (ếch, khối) và `WellTestShadow` (ống nhả); tắt renderer trong prefab nếu muốn bỏ hẳn.
- Thanh no: `HungerBarLayout` đặt trên đỉnh đầu (cao hơn khi đội vương miện), chồng nhau thì xếp tầng; phần báo trước là bản nhạt của màu ếch.
- Ăn mừng tại bàn (30/11): độ nhảy `_localHop` 1.2, xu ếch vương miện văng rộng khắp bàn tròn (`_localRainRadius` 3.4, `_localCoinCount` 28, `_localCoinBurstScale` 0.7).
- Khối trong ống quay xuống đặt sâu hơn theo hướng nhìn (`_foodShiftDown`) để không nhô ra trước mặt kính; vị trí trên màn hình không đổi.
- Xu nổ tại bàn: `_fallOffShare` (0.4) số xu văng qua vành rồi rơi xuống nước / cỏ phía dưới (`_rimHeight`, `_rimReach`, `_fallZone`, `_dropTime`); phần còn lại nằm trong viền `PotShape` (`_table`).

## Dây leo trên khối chưa có đường (30/11)

![Dây leo quấn khối bị chặn](day-leo.png)

- Khối chưa có đường ra (và không nằm trong hòm) bị dây leo quấn: gốc dưới nước, leo mặt trước, uốn trên nóc, ngọn là lá sen (`VineBind`, prefab `Art/Vine/Vine.prefab`, gắn ở `Food.prefab` → `_vinePrefab`). Khối chạm được vẫn nhún lắc như cũ.
- Có đường ra: ngọn nhấc nhẹ, dây trườn ngược theo đường nó bò, uốn lượn rồi chui xuống nước, để lại một vòng sóng. Bị chặn lại thì mọc lên từ nước. Khối được bấm lúc dây chưa rút hết thì dây ở lại chỗ cũ và rút nốt.
- Chỉnh trên prefab: `_retractTime`, `_growTime`, `_stagger`, `_writhe`, `_tipLift`, đường đi `_path`. Menu `WTF/Build/Vines (dựng lại)` dựng đè theo số trong `VineBuilder.cs`.

## Điều chỉnh 1/12

- Kết màn nhanh hơn (bảng thắng hiện sau khoảng 1,6 s): `_jumpTime` 0,55, `_poseTime` 0,42, `_zoomTime` 0,4. Bảng thắng chạy anim x1,4 (`ResultView._animationSpeed`), tắt hai chùm pháo bắn muộn trong prefab, `FireworkShow` còn 6 quả trong 1,1 s, không bắn lẻ.
- Dây leo có **giọt sương** (`WTF/Dew Drop`, `Shaders/Effects/DewDrop.shader`, `Meshes/Gameplay/Vine/DewDrop`) thay viên trắng; khoảng 55% dây có sương, vị trí ngẫu nhiên (`VineBind._dewVines`, `_dewEach`). Menu `WTF/Build/Vines (giọt sương)`.
- Tim, xu, tua nhanh: xem `tim-xu.md`.
