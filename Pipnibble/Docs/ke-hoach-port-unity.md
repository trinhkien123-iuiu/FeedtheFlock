# Kế hoạch port Pipnibble (bản chim) từ HTML sang Unity

> Project: `D:\GitHub\FeedtheFlock\Pipnibble` · Unity 2022.3.62f3 · URP · Unity MCP (cổng 8090).
> Nguồn chuẩn để port: `prototype/sorty-bird.html` + `sorty-bird-theme.js` + `mechanics.js` + `sfx.js` + `levels.json` (41 level) + tài liệu `docs/Feed-The-Flock-Prototype.md`.

## 1. Hướng dựng

- **Sprite 2D trên URP**, camera orthographic dọc (khung logic 480×1072 như bản HTML, quy đổi 100 px = 1 unit).
- **Vật lý bằng Physics2D**: quả/trứng = `CircleCollider2D` + `Rigidbody2D`; thành phễu = `EdgeCollider2D`; vật cản = chuỗi collider tròn lấy từ `obstacles.json` (giống bản HTML).
- Toàn bộ art dùng lại bản đang test: nền `peach2`, quả treo dây, trứng sọc sóng + trứng cầu vồng, chim Spine đã nướng thành sprite sheet, nhà chim, icon mechanic, âm thanh + giọng khen.

## 2. Nguyên tắc làm (theo quy ước của bạn)

- **Thứ hiện trên Scene phải chỉnh tay được**: vị trí phễu, tô, tổ, khe máy, HUD… đặt sẵn trong Scene/Prefab, số liệu nằm ở Inspector; code chỉ đọc vị trí đó và diễn hoạt.
- **UI**: mỗi panel (HUD, Settings, Level Map, Win, Fail, Toast) là một prefab đặt sẵn trong Hierarchy + một script `View` riêng; `GameUI` chỉ điều phối.
- Thông số gameplay gom vào `GameConfig` (ScriptableObject): sức chứa 12, 24 hạt/quả, nhịp nảy trứng 2–3 giây, thời gian chờ báo thua 4 giây…
- Mỗi bước xong đều chạy thử trong Editor (Play) qua MCP + đọc Console trước khi sang bước sau.

## 3. Cấu trúc thư mục

```
Assets/_Game/
  Art/       Background · Fruits · Eggs · Birds (sprite sheet + clip) · Nests · Obstacles · UI · FX
  Audio/     SFX · Praise
  Data/      GameConfig.asset · Levels/Level_01..41.asset · Palettes
  Prefabs/   Items (Fruit, Egg, Group, Pipe) · Bird · Nest · Seed · Funnel · Bowl · UI panels
  Scenes/    Game.unity
  Scripts/   Core · Level · Gameplay · Mechanics · Birds · UI · Audio · FX · Editor
Docs/        tài liệu .md (kế hoạch, kiến trúc, cách chỉnh level)
```

## 4. Hệ thống trong code

| Hệ thống | Việc | Tương ứng bản HTML |
|---|---|---|
| `GameManager` | trạng thái chơi / thắng / thua, phát hiện bế tắc | `checkEnd` |
| `LevelLoader` | dựng level từ `LevelData` (palette theo `ct`, màu quả ẩn theo `seed`, sức ăn từng chim, trứng→màu) | `buildLevel` + `mechanics.js` |
| `BoardScroller` | kéo bảng xuống khi hàng dưới đã thả | `updateBoard` |
| `Item` / `FruitItem` / `EggItem` | treo ghim, thả, lăn, trứng kẹt nảy, quả kẹt đứng yên | `release`, `physics` |
| `Grinder` | quả qua khe → hạt; trứng tới khe → nở | `grind`, hatch |
| `SeedPool` + `Bowl` | hạt bay vào tô, tính ô sức chứa | `updateSeeds`, `bowlUnits` |
| `Bird` + `NestSlots` | nở, nhảy vào tô, tìm hạt cùng màu, ăn, no thì bay đi, đói thì về tổ | `updateBirds` |
| Mechanics | Băng, Khóa/Chìa, Chùm quả, Ống cấp, Vật cản xoay, Chim cầu vồng | `mechanics.js` |
| `InputController` | chạm thả vật (sau này thêm vuốt cắt) | pointerdown |
| `HintController` | ngón tay gợi ý | `drawHint` |
| `AudioManager` | SFX + giọng khen theo bậc combo | `sfx.js` |
| `FxManager` | nổ sao, lông, vỏ trứng, chữ khen, confetti | `burst`, pops |
| UI Views | HUD, Settings, Level Map (badge mechanic), Win, Fail | `drawHUD`, `drawPanel`, `drawOverlay` |
| `ProgressStore` | lưu level đã qua, xu (PlayerPrefs) | localStorage |

## 5. Các mốc (mỗi mốc chạy được, kiểm tra xong mới sang mốc sau)

1. **Nền móng**: thư mục, cài đặt URP cho 2D, camera dọc, nhập art + âm thanh, công cụ Editor chuyển `levels.json` → 41 `LevelData`.
2. **Vòng chơi lõi**: phễu + vật lý, chạm thả quả, máy → hạt → tô, chim nở/ăn/về tổ/bay đi, sức chứa, thắng/thua. Chơi được level 1–3.
3. **Đủ luật gốc**: trứng kẹt nảy, quả kẹt đứng yên, quả ẩn "?", vật cản, bảng trượt xuống, level 4 thử thách.
4. **6 mechanic** + kiểm tra bằng bot như bản HTML.
5. **UI**: HUD, Settings, Level Map (badge + chú giải), Win/Fail, lưu tiến trình.
6. **Hoàn thiện cảm giác**: âm thanh, giọng khen, combo, hiệu ứng, ngày–đêm theo chặng, hướng dẫn.
7. **Build thử Android** + tài liệu `.md` tổng kết.

## 6. Chưa đưa vào đợt này

Vuốt cắt hàng loạt (đang bàn), booster, quả sâu. Cấu trúc code chừa sẵn chỗ để thêm sau.
