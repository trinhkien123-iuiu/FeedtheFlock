# Tối ưu cho điện thoại

Đo trong Editor (màn Lv22, 1080×2280), trước → sau:

| Chỉ số mỗi khung hình | Trước | Sau |
|---|---|---|
| Tam giác | 5,35 triệu | ~0,67 triệu |
| Đỉnh | 4,3 triệu | ~0,48 triệu |
| Hạt vật lý tối đa trong nồi | 264 (22/đơn vị) | 192 (16/đơn vị) |

## Đã làm
1. **Model ếch** (`Tools/blender/build_frog.py`, mục "giảm số tam giác"): thân 144k → 9k tam giác, cả bộ 321k → 30k. Hình gần như không đổi.
2. **Nồi lá** (`LeafPotBuilder`, menu *WTF/Build/Leaf Pot - rebuild bowl mesh only*): 78k → 26k tam giác.
3. **Đổ bóng**: bỏ bóng của mắt / má / mí / miệng ếch và mảnh cỏ phẳng (Modul_Filler); bóng cứng thay vì mềm.
4. **URP-Mobile** (menu *WTF/Perf/Apply mobile optimizations*): MSAA 4x → 2x, tắt SSAO, tắt bóng đèn phụ; camera không copy màu mỗi khung (chỉ bật khi panel kết quả có nền kính mờ hiện).
5. **Vật lý**: bước vật lý 50 → 30 Hz (hạt nội suy nên vẫn mượt), giải 6 → 4 vòng; khi tua nhanh, bước vật lý giãn theo tốc độ nên số bước mỗi khung không tăng.
6. **Android**: OpenGL ES3 ưu tiên, Vulkan dự phòng. Texture Toy (ẩn sau nồi lá) 2048 → 1024.
7. **Xoá 67 asset không dùng** (sprite iPad, emoji cũ, font Figtree, icon cũ…). Giữ lại: JSON level gốc, ảnh emote, prefab gốc mà công cụ dựng còn đọc.

## Chưa làm / ghi chú
- Gộp ~630 mảnh tường thành 1 mesh (`BoardBuilder._combineWalls`) giảm ~600 draw call nhưng bản thử làm cỏ phủ lên bàn → đang tắt.
- Chưa đo trên máy thật (cần Profiler gắn vào APK Development).
