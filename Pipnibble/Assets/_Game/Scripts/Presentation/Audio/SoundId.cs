namespace WTF.Presentation.Audio
{
    /// <summary>
    /// Âm thanh của game. Giá trị số = vị trí trong danh sách <c>AudioManager</c> của bản gốc
    /// (đọc từ dữ liệu thô bằng Tools/dump_ui_graphics.py / dump_monobehaviour.py) — không đổi thứ tự.
    /// Tên do mình đặt theo clip + chỗ dùng, bản gốc chỉ còn số.
    /// </summary>
    public enum SoundId
    {
        Chirp = 0,          // chirpping — chim rời bàn / bay đi
        Click = 1,          // SFX_UI_Button_Click_Generic_2 — bấm nút
        Rejected = 2,       // SFX_UI_Button_Click_Generic_Negative_3 — chạm vật bị chặn
        Peck = 3,           // eat-small-pop-2 — mỗi nhát mổ
        Crack = 4,          // crack2 — thùng mở
        Flap1 = 5,          // bird_flapping (loop) — 3 kênh cho nhiều chim bay cùng lúc
        Flap2 = 6,
        Flap3 = 7,
        Pop = 8,            // SFX_Player_Collect_Pop_1 — feedback khi chim ăn no bay đi (cao độ tăng theo combo)
        FoodTap = 9,        // SFX_Match_Boxy_3 — chạm khối thức ăn
        Finish = 10,        // finish — panel Win
        PanelAppear = 11,   // SFX_UI_Appear_2 — panel hiện
        Firework = 12,      // Firework — thắng màn
    }
}
