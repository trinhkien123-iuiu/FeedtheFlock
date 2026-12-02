# Công cụ editor đã hoàn thành nhiệm vụ

Bốn script này dựng UI FrogMatch và sửa asset rip từ bản gốc. Kết quả đã nằm trong prefab / scene nên không cần chạy lại,
và chúng dựa vào thư mục rip cũ (`Assets/_Original/...`, tên sprite tiếng Trung) đã được sắp xếp lại theo loại asset
(xem `Docs/cau-truc-du-an.md`). Giữ lại để tham khảo cách dựng; muốn dùng lại thì đổi đuôi `.cs.txt` → `.cs`, đặt vào
`Assets/_Project/Scripts/Editor/` và sửa đường dẫn theo `AssetPaths`.

| File | Việc đã làm |
|---|---|
| `FrogMatchUiBuilder` | ghép prefab UI Home / Loading / Settings từ rip FrogMatch |
| `FrogMatchSceneSetup` | tạo scene Loading, Home và nối script |
| `RipUiDumpApplier` | áp bố cục / font từ bản dump UI vào prefab rip |
| `OriginalAssetRepair` | đổi material particle Built-in sang URP, nhập sprite trích từ APK, sửa texture Spine |
