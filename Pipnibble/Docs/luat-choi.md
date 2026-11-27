# Luật chơi What The Flock (bản dựng lại)

> Nguồn: video gameplay + 30 file level gốc. ✅ = đã kiểm chứng; ⚠ = suy đoán, cần đối chiếu thêm.
> Kiểm chứng tự động: cả **30 level gốc đều giải được** với bộ luật dưới đây (test `LevelDataTests.Level_IsSolvable`).

| # | Luật | Trạng thái |
|---|---|---|
| 1 | Lưới 15×13, vùng chơi 7×9 (thường). Y tăng lên trên; **hàng trên cùng là hàng cửa ra**. | ✅ khớp video level 1, 2 |
| 2 | Chạm vật → nếu có đường (BFS 4 hướng qua ô trống) tới hàng trên cùng thì vật rời bàn theo đường đó. | ✅ |
| 3 | Khối thức ăn vào nồi = **2 đơn vị hạt** cùng màu. Nồi chứa **12** (HUD `n/12`). | ✅ đếm từ video (0→2→1→3/12) |
| 4 | Ếch lên một **cọc ngồi** (3 cọc — SeatA/B/C trong scene gốc), ăn hạt cùng màu; ăn đủ **4 đơn vị** (= 2 khối) thì no, nhảy đi, nhả cọc. | ✅ dữ liệu: mỗi màu đúng 2 khối/ếch ở cả 30 level |
| 5 | Ếch lên trước được ăn trước. | ⚠ |
| 6 | Nồi không đủ chỗ → không chạm được khối thức ăn. Hết cọc → không chạm được ếch. | ⚠ bản gốc có thể cho đổ tràn rồi thua |
| 7 | Không còn nước đi hợp lệ mà ếch chưa ăn hết → **thua** (lý do: nồi đầy / hết cọc / bế tắc). Không chuỗi chạm khối nào đưa thêm được ếch lên cọc hay đưa được hạt cho ếch đang ngồi → thua ngay, dù còn khối chạm được (tránh cảm giác tắc game). | ⚠ |
| 8 | Hết ếch → **thắng** ("Well Done" → Next). Thức ăn thừa không tính. | ✅ |
| 9 | **Hòm**: vật trong hòm lộ màu khi nó có đường ra cửa; chưa lộ thì không chạm được. | ⚠ |
| 10 | **Giếng**: chiếm ô, nhả vật kế tiếp ra ô phía trước (`spawnDirection`) khi ô đó trống. | ✅ cấu trúc dữ liệu |
| 11 | **Thang máy**: sàn vuông (2×2) có hai cánh cửa, vật đứng ngay trên sàn. Dọn trống **hết** các ô thì cửa mở, cả lượt chờ (`queuedObjects`, x = cột, y = hàng) trồi lên cùng lúc; mỗi thang một lượt rồi biến mất. | ✅ video level 14 (`asset/mechanics thang máy.mp4`) khớp dữ liệu |

Thông số 3, 4 và số cọc nằm ở `Assets/_Game/Data/GameConfig.asset`, chỉnh trong Inspector.
