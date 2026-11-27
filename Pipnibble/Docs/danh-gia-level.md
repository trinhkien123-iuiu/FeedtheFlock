# Đánh giá 30 level — mechanics, độ khó, SFX/VFX, giữ chân người chơi

> Ngày 27/11/2026. Số liệu chạy thẳng trên Core (`GameSession`) với 30 level gốc, luật hiện tại (nồi 12, khối = 2 hạt, ếch cần 4, 3 cọc).
> Mô phỏng chỉ là **ước lượng**: bot không học, người thật sẽ khá lên sau vài ván. Dùng để thấy **chỗ dốc**, không phải tỉ lệ thắng thật.

## 1. Mechanics — chạy đúng chưa

| Mechanic | Có ở level | Trạng thái |
|---|---|---|
| Ếch + khối thức ăn, đường ra BFS | 1–30 | ✅ 30/30 level **giải được** (bộ giải + test `Level_IsSolvable`) |
| Nồi 12 / ếch cần 4 / 3 cọc | 1–30 | ✅ mỗi màu đúng 2 khối/ếch ở cả 30 level |
| Hòm (vật ẩn) | 4–9, 12, 15, 16, 18, 20, 21, 22, 25–30 | ✅ panel giới thiệu ở **lv 4** |
| Giếng (nhả vật ra ô trước) | 10–12, 15, 16, 18, 20, 23, 24, 26, 28–30 | ✅ panel giới thiệu ở **lv 10** |
| Thang máy (cột hàng đợi) | 13–15, 17, 19, 22, 23, 25, 27, 29 | ✅ panel giới thiệu ở **lv 13** |
| Chỗ ngồi: chỗ trống ngay khi ếch đủ phần, ếch mới đứng chờ mép nồi | 1–30 | ✅ mới làm 26/11 — bot thắng lv 2, kịch bản hết chỗ lv 3 |
| Băng chuyền tối đa 3 khối chờ | 1–30 | ✅ chỉ làm chậm, không đổi kết quả |
| Sau level 30 | — | ⚠ **quay lại level 1** (`LevelCatalog.Get` lấy chia dư). Bản gốc có `loopLevelStartIndex` → nên lặp từ level khó hơn |

**Chiến thuật thắng** (đúng thứ tự ưu tiên của bộ giải): ① ếch mà hạt cùng màu **đã có sẵn trong nồi** → ② khối cho ếch **đang ngồi còn đói** → ③ đào khối khác để mở đường → ④ ếch chưa có hạt (để sau cùng).
Người mới hay làm ngược: thấy ếch là bấm → **hết cọc**, hoặc bấm bừa khối → **nồi đầy** toàn màu không ai ăn.

## 2. Độ khó từng level — người chơi sẽ thua ở đâu

Cột tỉ lệ thắng (%):
- **Ngẫu nhiên**: bấm bừa.
- **Bình thường**: ưu tiên cho ếch đang ngồi ăn, 15% bấm bừa.
- **Cẩn thận**: như trên + tránh nước thua ngay.
- **Biết mẹo**: theo đúng chiến thuật ở trên, chọn ngẫu nhiên giữa các nước ngang nhau.

| Lv | Ếch | Màu | Hòm | Giếng (vật) | Thang | Bước | Ngẫu nhiên | Bình thường | Cẩn thận | Biết mẹo | Đánh giá |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 3 | 3 | – | – | – | 9 | 100 | 100 | 100 | 100 | tutorial |
| 2 | 5 | 3 | – | – | – | 15 | 100 | 100 | 100 | 100 | dễ |
| 3 | 7 | 4 | – | – | – | 21 | 91 | 100 | 100 | 100 | dễ |
| 4 | 8 | 4 | 20 | – | – | 24 | 88 | 99 | 100 | 100 | dễ (mở Hòm) |
| 5 | 9 | 4 | 20 | – | – | 27 | 52 | 88 | 95 | 100 | vừa |
| 6 | 8 | 4 | 18 | – | – | 24 | 66 | 46 | 62 | 72 | **khó sớm** — thua vì *hết cọc* |
| 7 | 7 | 4 | 10 | – | – | 21 | 66 | 82 | 82 | 100 | vừa |
| 8 | 8 | 4 | 17 | – | – | 24 | 69 | 99 | 100 | 100 | dễ |
| 9 | 12 | 5 | 16 | – | – | 36 | 19 | 91 | 92 | 82 | vừa |
| 10 | 6 | 5 | – | 6 (18) | – | 18 | 100 | 100 | 100 | 100 | dễ (mở Giếng) |
| 11 | 8 | 5 | – | 4 (10) | – | 24 | 82 | 93 | 97 | 100 | dễ |
| 12 | 12 | 4 | 15 | 3 (6) | – | 36 | 15 | 19 | 52 | 19 | **KHÓ** — nồi đầy |
| 13 | 8 | 4 | – | (4) | 2 | 24 | 53 | 70 | 62 | 100 | vừa (mở Thang máy) |
| 14 | 18 | 4 | – | (24) | 12 | 54 | 0 | 0 | 0 | 2 | **TƯỜNG** — khó nhất cả 30 level, quá sớm |
| 15 | 14 | 4 | 12 | 5 (16) | 4 | 42 | 5 | 56 | 70 | 50 | khó |
| 16 | 11 | 5 | 17 | 2 (4) | – | 33 | 30 | 91 | 85 | 76 | vừa |
| 17 | 17 | 5 | – | (15) | 8 | 51 | 0 | 4 | 5 | 6 | **TƯỜNG** |
| 18 | 13 | 5 | 22 | 6 (12) | – | 39 | 0 | 2 | 5 | 0 | **TƯỜNG** |
| 19 | 14 | 5 | – | (20) | 10 | 42 | 0 | 11 | 15 | 29 | **KHÓ** |
| 20 | 8 | 5 | 12 | 6 (10) | – | 24 | 96 | 100 | 100 | 100 | nghỉ |
| 21 | 8 | 5 | 15 | – | – | 24 | 100 | 100 | 100 | 100 | nghỉ |
| 22 | 12 | 5 | 8 | (8) | 4 | 36 | 1 | 11 | 10 | 7 | **TƯỜNG** |
| 23 | 16 | 5 | – | 2 (21) | 8 | 48 | 0 | 0 | 2 | 0 | **TƯỜNG** |
| 24 | 11 | 5 | – | 4 (9) | – | 33 | 0 | 3 | 7 | 0 | **TƯỜNG** |
| 25 | 18 | 5 | 20 | 2 (16) | 6 | 54 | 0 | 6 | 20 | 21 | **KHÓ** |
| 26 | 10 | 6 | 10 | 4 (10) | – | 30 | 16 | 29 | 60 | 70 | vừa–khó |
| 27 | 14 | 6 | 28 | (12) | 6 | 42 | 0 | 1 | 7 | 10 | **TƯỜNG** |
| 28 | 12 | 6 | 8 | 8 (8) | – | 36 | 5 | 32 | 82 | 84 | vừa |
| 29 | 17 | 6 | 14 | 4 (23) | 8 | 51 | 4 | 3 | 32 | 33 | **KHÓ** |
| 30 | 17 | 6 | 29 | 2 (10) | – | 51 | 37 | 81 | 80 | 97 | vừa (kết) |

**Lý do thua** (kiểu bình thường): gần như toàn **nồi đầy** (bấm khối màu chưa có ếch ngồi). Riêng **lv 6, 13, 14, 23** thua chủ yếu vì **hết cọc** (bấm ếch khi chưa có hạt). Ván thua thường kết thúc ở **bước 7–15** (giữa đầu level), tức người chơi thua sớm chứ không phải sát đích.

### Nhận xét đường cong độ khó
- **1–11 ổn**: dạy dần, mỗi cơ chế mới (4, 10, 13) đều có level dễ đi kèm. Lv 6 hơi gắt so với vị trí (thử dời ra sau lv 8).
- **Lv 12 → 14 dốc quá sớm**: 12 khó, 14 là level khó nhất cả game, ngay sau khi vừa mở Thang máy (13). Đây là chỗ **rớt người chơi lớn nhất**.
- **17–19 và 22–25, 27** là chuỗi tường liên tiếp, chỉ có 20–21 để nghỉ. Không có hint / hồi sinh / undo → người chơi kẹt là bỏ.
- Nhịp nên là **khó – dễ – vừa – khó** (nghỉ sau mỗi tường), hiện đang có đoạn 22→25 bốn tường liền.

## 3. SFX / VFX — đủ chưa

| Sự kiện | SFX | VFX / diễn hoạt | Ghi chú |
|---|---|---|---|
| Chạm khối thức ăn | ✅ SFX_Match_Boxy_3 | ✅ nhún + bụi khối (FoodDust) | |
| Chạm bị chặn (không đường / hết chỗ / băng chuyền đầy) | ✅ Negative_3 + rung | ✅ lắc vật, nhắc "All seats taken!" | |
| Ếch rời bàn / bay lên cọc | ⚠ chirpping + bird_flapping | ✅ lăn như bánh xe (ếch) | **Ếch đang kêu tiếng chim + tiếng vỗ cánh** |
| Khối lên băng chuyền / vào máy nghiền | ❌ không có | ✅ băng chuyền, con lăn quay, khối bị ép | thiếu tiếng máy nghiền |
| Phun hạt vào nồi | ❌ không có | ✅ dòng hạt bay + rơi | thiếu tiếng hạt rơi lách tách |
| Ếch nhảy xuống / ngoạm | ✅ eat-small-pop mỗi nhát | ✅ há to, cúi người, ngoạm, phồng má | thiếu tiếng "ộp" / tiếng đáp |
| Đủ phần | ❌ | ✅ vạch vàng nhấp nháy + nhún | có thể thêm tiếng "ding" nhỏ |
| No, nhảy đi | ✅ Pop (cao độ theo combo) + giọng Nice/Great… | ✅ chữ combo bật nảy | |
| Hòm mở | ✅ crack2 | ✅ hòm vỡ | |
| Giếng / thang máy nhả vật | ❌ | ✅ trượt ra | thiếu tiếng "pop" ra |
| Thắng | ✅ finish + Firework | ✅ confetti + pháo hoa (WinPanel) | |
| Thua | ⚠ chỉ tiếng panel hiện | ⚠ panel + dòng lý do | thiếu tiếng thua riêng |
| Ếch (prefab) | — | ⚠ prefab Frog có hạt **Feathers**, Frog chưa có hạt riêng (vd. giọt nước/lá khi đáp) | |

Cả **12 file âm thanh gốc** đều đã dùng — mấy chỗ ❌ ở trên là bản gốc cũng **không có file**, muốn thêm thì phải có âm thanh mới (bạn gửi file, mình gắn).

## 4. Giữ chân người chơi — đủ chưa

**Chưa đủ.** Hiện chỉ có: chơi → thắng/thua → level kế. Thiếu:

| Mức | Thiếu gì | Vì sao quan trọng | Gợi ý |
|---|---|---|---|
| Cao | **Hồi sinh trước khi thua** | Bản gốc có (`OfferReviveBeforeFail`, `RunRevive` đổi màu khối để cứu 1 ếch). Ở 10 level "tường" người chơi sẽ thua nhiều lần | Thua → "Cứu 1 chú ếch?" (xem quảng cáo / xu) → đổi màu một khối cho ếch đang ngồi |
| Cao | **Gợi ý** | Bộ giải đã có sẵn `LevelSolver.Hint` | Nút 💡 làm sáng nước đi tiếp theo |
| Cao | **Sắp lại độ khó** | Lv 14 quá sớm; 22–25 bốn tường liền | Đổi chỗ 14 ↔ 21; xen level dễ vào chuỗi 22–25 |
| Vừa | **Lặp sau level 30** | Đang về lv 1 (quá dễ, chán) | Lặp từ lv 10 trở đi như `loopLevelStartIndex` gốc |
| Vừa | Hoàn tác 1 bước / xáo khối | Giảm cảm giác "thua oan" khi bấm nhầm | Booster giới hạn lượt |
| Vừa | Xu + phần thưởng khi thắng | Có thứ để tích luỹ, dùng cho hồi sinh/gợi ý | Thắng +xu, combo cao +xu |
| Thấp | Bản đồ level, chuỗi ngày, mở theme (ếch/ếch) | Mục tiêu dài hạn | Theme ếch có thể là phần thưởng mở khoá |
| Thấp | Hướng dẫn chiến thuật | Người mới không biết "đào khối trước, gọi ếch sau" | Tip ở lv 5–6: "Chỉ gọi ếch khi đã có hạt cùng màu" |

## 5. Việc nên làm tiếp (theo thứ tự)
1. Hồi sinh + gợi ý (dùng bộ giải sẵn có).
2. Sắp lại thứ tự level (14, 22–25) + lặp từ lv 10 sau lv 30.
3. Tip chiến thuật ở lv 5–6.
4. SFX còn thiếu (máy nghiền, hạt rơi, tiếng ếch, thua) — cần file âm thanh.
5. Hạt hiệu ứng riêng cho ếch.
