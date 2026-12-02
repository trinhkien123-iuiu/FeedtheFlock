# Màn đặc biệt: ếch rơi (30/11, cập nhật 1/12)

Bàn chơi là ma trận khối thức ăn, từ màn đặc biệt thứ hai có thêm hòm, tường đá, giếng, thang máy. Ếch không nằm trên bàn mà lần lượt **rơi từ trên trời xuống 3 đĩa chờ**. Người chơi phải nhìn con đang ngồi và con sắp rơi để bấm khối đúng màu. Nồi đầy hạt không ai ăn thì thua, như luật thường.

## Luật (Core)

- `LevelJson.dropQueue`: màu các con sẽ rơi theo thứ tự. Rỗng = màn thường.
- `GameSession.DropFrogs`: cọc nào trống thì con kế tiếp trong hàng lên cọc ngay, ăn luôn hạt đang chờ trong nồi; no thì đi, nhường chỗ con sau (sự kiện `FrogDropped`).
- Bộ giải ưu tiên khối của con đang ngồi, rồi khối của con sắp rơi.
- Test: `Tests/EditMode/DropModeTests.cs`.

## Hiển thị

- Con mới chỉ rơi khi con cũ đã **nổ xong** và đĩa trống thật, theo đúng thứ tự trong hàng, sau một nhịp ngẫu nhiên `_dropDelay` cho bất ngờ.
- Rơi thẳng xuống `_dropHeight`, bóng trên đĩa lớn dần, tiếng vút (`DropWhoosh`), đáp có vòng sóng + bụi + sao (`FrogDropLand`), tiếng đáp (`DropLand`); con ngồi cạnh giật mình nhún.
- **Mũi tên tam giác** cùng màu con sắp rơi, lơ lửng trên đúng đĩa nó sẽ rơi xuống (`DropMarker`, cao `_markerHeight`). Chỉ hiện khi có đĩa sắp trống; đĩa được chốt một lần, mũi tên đứng yên tới lúc ếch rơi.
- HUD vẫn ghi "LVL n" nhưng **nền đỏ**; ở Home nút PLAY chuyển đỏ.
- Bong bóng cảm xúc nằm trên thanh no và hiệu ứng (canvas riêng, thứ tự 12; bảng kết quả 15).

## Vào màn và đánh số

- Cứ **3 level thường có 1 màn đặc biệt** (`LevelCatalog._specials`). Thắng level đó thì lần bấm Play kế tiếp vào màn đặc biệt, thắng xong mới về level thường. Mỗi màn chỉ chơi một lần, thưởng thêm `_specialBonus` xu.
- Màn đặc biệt chiếm một số trong dãy level: 1, 2, 3, **4**, 5, 6, 7, **8**… (`LevelCatalog.DisplayNumber`). Số level nội bộ (mở tính năng, vương miện) giữ nguyên.
- Cơ chế chỉ xuất hiện sau khi level thường đã giới thiệu: hòm (level 4), giếng (10), thang máy (13).
- Chơi thử ngay: menu `WTF/Levels/Play Special 1…10`.
- Dựng lại màn: `WTF/Levels/Build Special Levels` (thử seed tới khi bộ giải giải được và bot đạt độ khó yêu cầu; không đạt hẳn thì lấy seed gần nhất và cảnh báo). Hiệu ứng / âm / mũi tên: `WTF/Build/Special Mode`.

## Mười màn

| Màn | Sau level | Khối | Ếch | Cơ chế | Seed | Bot thường thắng | Bot biết mẹo thắng | Bộ giải (bước) |
|---|---|---|---|---|---|---|---|---|
| Special_01 | 3 | 4×4 | 8 (4 màu) | — | 1 | 100 % | 100 % | 16 |
| Special_02 | 6 | 5×4 | 10 (5 màu) | hòm | 1 | 95 % | 100 % | 20 |
| Special_03 | 9 | 6×4 | 11 (5 màu) | hòm, tường | 4 | 78 % | 99 % | 22 |
| Special_04 | 12 | 5×4 | 12 (5 màu) | 1 giếng | 4 | 71 % | 95 % | 24 |
| Special_05 | 15 | 6×4 | 14 (5 màu) | thang máy | 9 | 89 % | 95 % | 28 |
| Special_06 | 18 | 6×4 | 15 (6 màu) | hòm, 2 giếng | 1 | 59 % | 94 % | 30 |
| Special_07 | 21 | 6×4 | 13 (6 màu) | tường, thang máy | 14 | 63 % | 89 % | 26 |
| Special_08 | 24 | 6×5 | 17 (6 màu) | hòm, thang máy | 12 | 65 % | 80 % | 34 |
| Special_09 | 27 | 6×5 | 17 (6 màu) | hòm, tường, 2 giếng | 7 | 53 % | 89 % | 34 |
| Special_10 | 30 | 6×5 | 19 (7 màu) | hòm, tường, 2 giếng, thang máy | 10 | 40 % | 78 % | 38 |
