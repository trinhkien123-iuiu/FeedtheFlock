# Luật chơi What The Flock (bản dựng lại)

> Nguồn: video gameplay + 30 file level gốc. ✅ = đã kiểm chứng; ⚠ = suy đoán, cần đối chiếu thêm.
> Kiểm chứng tự động: cả **30 level gốc đều giải được** với bộ luật dưới đây (test `LevelDataTests.Level_IsSolvable`).

| # | Luật | Trạng thái |
|---|---|---|
| 1 | Lưới 15×13, vùng chơi 7×9 (thường). Y tăng lên trên; **hàng trên cùng là hàng cửa ra**. | ✅ khớp video level 1, 2 |
| 2 | Chạm vật → nếu có đường (BFS 4 hướng qua ô trống) tới hàng trên cùng thì vật rời bàn theo đường đó. | ✅ |
| 3 | Khối thức ăn vào nồi = **2 đơn vị hạt** cùng màu. Nồi chứa **12** (HUD `n/12`). | ✅ đếm từ video (0→2→1→3/12) |
| 4 | Chim lên một **cọc đậu** (3 cọc — BirdSlotA/B/C trong scene gốc), ăn hạt cùng màu; ăn đủ **4 đơn vị** (= 2 khối) thì no, bay đi, nhả cọc. | ✅ dữ liệu: mỗi màu đúng 2 khối/chim ở cả 30 level |
| 5 | Chim lên trước được ăn trước. | ⚠ |
| 6 | Nồi không đủ chỗ → không chạm được khối thức ăn. Hết cọc → không chạm được chim. | ⚠ bản gốc có thể cho đổ tràn rồi thua |
| 7 | Không còn nước đi hợp lệ mà chim chưa ăn hết → **thua** (lý do: nồi đầy / hết cọc / bế tắc). | ⚠ |
| 8 | Hết chim → **thắng** ("Well Done" → Next). Thức ăn thừa không tính. | ✅ |
| 9 | **Hòm**: vật trong hòm lộ màu khi nó có đường ra cửa; chưa lộ thì không chạm được. | ⚠ |
| 10 | **Giếng**: chiếm ô, nhả vật kế tiếp ra ô phía trước (`spawnDirection`) khi ô đó trống. | ✅ cấu trúc dữ liệu |
| 11 | **Thang máy**: mỗi cột là hàng đợi, vật trên cùng rời đi thì vật kế tiếp lên đúng ô đó. | ⚠ suy từ dữ liệu, chưa xem video |

Thông số 3, 4 và số cọc nằm ở `Assets/_Game/Data/GameConfig.asset`, chỉnh trong Inspector.
