# Tools

Công cụ ngoài Unity (Python, Blender, dữ liệu nguồn). Không nằm trong `Assets/` nên không bị Unity import.

| Thư mục / file | Dùng để |
|---|---|
| `ShaderRipper/` | rip GLSL của game gốc và dịch sang HLSL giữ GUID (xem README trong thư mục) |
| `blockjam-grass/` | mesh cỏ rip từ Block Jam 3D, đọc bởi `GrassThemeBuilder` |
| `leaf-pot/` | nguồn dựng bàn lá |
| `blender/build_frog.py` | dựng model ếch (thân, mắt, miệng, tay, chân…) và xuất `Assets/_Project/Models/Characters/Frog/Frog.fbx`: `blender --background --factory-startup --python Tools/blender/build_frog.py -- <Frog.fbx> [<thư mục render>]`. Tay chân là miếng bẹt bo tròn có rãnh (`ARM_*`, `FOOT_*`, `FOOT_DIR` ở đoạn "TAY, CHÂN") |
| `collect_rip_assets.py`, `dump_*.py`, `extract_apk_sprites.py`, `repair_original_*.py`, `prepare_spine_textures.py` | quy trình rip asset từ bản gốc. Đầu ra ghi vào `ArtSource/OriginalRip/` (thư mục lưu bản rip nguyên gốc, ngoài `Assets/`); phần đang dùng đã được chọn lọc và xếp vào thư mục theo loại trong `Assets/` |
| `make_bg_layers.py` | tách nền thành hai lớp trời / mây (`Assets/_Project/Textures/Environment/Background`) |
| `frogmatch_ui_dump.json`, `frogmatch_ui_seeds.txt`, `extracted_sprites.json` | dữ liệu trung gian của quy trình rip UI |
| `LegacyEditor/` | bốn script editor đã hoàn thành nhiệm vụ (xem README bên trong) |

## fix_baloo_vietnamese.py
Font Baloo Bhai (bản rip) vẽ sai "ạ/Ạ" (dấu chấm nằm trên chữ, đọc thành "ả"). Script dời dấu chấm xuống dưới, ghi đè `Assets/_Project/Fonts/BalooBhai-Regular.ttf` (bản gốc ở `Tools/fonts/BalooBhai-Regular.original.ttf`). Sau khi chạy: refresh Unity và `ClearFontAssetData` trên `Baloo SDF.asset`.

## meshy/ — ếch từ Meshy
- `make_tint_texture.py <map.png> <out.png> [size]`: texture Meshy → texture tô màu (thân xanh thành xám sáng, alpha = vùng nhận màu ếch; mắt/miệng/má/bụng giữ màu). Shader `WTF/Soft Toy` bật `_TintMask`.
- `build_meshy_frog.py` (chạy bằng Blender): chuẩn hoá cỡ/hướng, tạo Gape (miệng giãn khi ăn), EyeLid + SleepLine (ngủ), MouthPoint, Tongue (đặt biến môi trường `FROG_TONGUE=<lưỡi.fbx>`; gốc ở miệng, dài theo Z — FrogMotion kéo dài lưỡi tới hạt mỗi nhát ngoạm); xuất `Assets/_Project/Models/Characters/Frog/Frog.fbx`.
- Nguồn: `D:\GitHub\asset\model` (chubby_frog_optimized.fbx + textures).
