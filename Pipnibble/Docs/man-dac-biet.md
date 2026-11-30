# Màn đặc biệt: ếch rơi (30/11)

Bàn chơi chỉ có ma trận khối thức ăn. Ếch không nằm trên bàn mà lần lượt **rơi từ trên trời xuống 3 đĩa chờ**. Người chơi phải nhìn con đang ngồi và con sắp rơi để bấm khối đúng màu. Nồi đầy hạt không ai ăn thì thua, như luật thường.

## Luật (Core)

- `LevelJson.dropQueue`: màu các con sẽ rơi theo thứ tự. Rỗng = màn thường.
- `GameSession.DropFrogs`: cọc nào trống thì con kế tiếp trong hàng lên cọc ngay, ăn luôn hạt đang chờ trong nồi; no thì đi, nhường chỗ con sau (sự kiện `FrogDropped`).
- Bộ giải ưu tiên khối của con đang ngồi, rồi khối của con sắp rơi.
- Test: `Tests/EditMode/DropModeTests.cs`.

## Hiển thị

- Con mới chỉ rơi khi con cũ đã **nổ xong** và đĩa trống thật, theo đúng thứ tự trong hàng, sau một nhịp ngẫu nhiên `_dropDelay` cho bất ngờ.
- Rơi thẳng xuống `_dropHeight`, bóng trên đĩa lớn dần, tiếng vút (`DropWhoosh`), đáp có vòng sóng + bụi + sao (`FrogDropLand`), tiếng đáp (`DropLand`); con ngồi cạnh giật mình nhún.
- **Mũi tên tam giác** cùng màu con sắp rơi, lơ lửng trên đúng đĩa nó sẽ rơi xuống (`DropMarker`, cao `_markerHeight`). Chỉ hiện khi có đĩa sắp trống; đĩa được chốt một lần, mũi tên đứng yên tới lúc ếch rơi.
- HUD hiện "SPECIAL" thay cho "LVL n".
- Bong bóng cảm xúc nằm trên thanh no và hiệu ứng (canvas riêng, thứ tự 12; bảng kết quả 15).

## Vào màn

- `LevelCatalog._specials`: màn đặc biệt chen sau một level thường. Thắng level đó thì lần bấm Play kế tiếp vào màn đặc biệt (Home ghi "Special!"), thắng xong mới về level thường. Mỗi màn chỉ chơi một lần, thưởng thêm `_specialBonus` xu.
- Chơi thử ngay: menu `WTF/Levels/Play Special 1/2/3`.
- Dựng lại màn: `WTF/Levels/Build Special Levels` (thử seed tới khi bộ giải giải được và bot đạt độ khó yêu cầu). Hiệu ứng / âm / mũi tên: `WTF/Build/Special Mode`.

## Ba màn

| Màn | Sau level | Khối | Ếch | Seed | Bot thường thắng | Bot biết mẹo thắng | Bộ giải (bước) |
|---|---|---|---|---|---|---|---|
| Special_01 | 5 | 5×4 | 10 (5 màu) | 5 | 96 % | 100 % | 20 |
| Special_02 | 12 | 6×4 | 12 (6 màu) | 1 | 85 % | 98 % | 24 |
| Special_03 | 20 | 6×5 | 15 (7 màu) | 7 | 69 % | 100 % | 30 |
