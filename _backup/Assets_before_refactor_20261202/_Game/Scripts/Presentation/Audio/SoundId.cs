namespace WTF.Presentation.Audio
{
    /// <summary>
    /// Âm thanh của game. Giá trị số = vị trí trong danh sách <c>AudioManager</c> của bản gốc
    /// (đọc từ dữ liệu thô bằng Tools/dump_ui_graphics.py / dump_monobehaviour.py) — không đổi thứ tự.
    /// Tên do mình đặt theo clip + chỗ dùng, bản gốc chỉ còn số.
    /// </summary>
    public enum SoundId
    {
        FrogTap = 0,          // chạm ếch: ếch rời bàn
        Click = 1,          // bấm nút
        Rejected = 2,       // chạm vật bị chặn
        Bite = 3,           // mỗi nhát ngoạm
        Crack = 4,          // crack2 — thùng mở
        Reserved5 = 5,          // ô trống: bản gốc để tiếng loop cho nhân vật cũ, mình không dùng (giữ để không lệch số thứ tự)
        Reserved6 = 6,
        Reserved7 = 7,
        Pop = 8,            // SFX_Player_Collect_Pop_1 — feedback khi ếch ăn no nhảy đi (cao độ tăng theo combo)
        FoodTap = 9,        // chạm khối thức ăn
        Finish = 10,        // panel Win
        PanelAppear = 11,   // SFX_UI_Appear_2 — panel hiện
        Firework = 12,      // Firework — thắng màn
        FrogLand = 13,      // ếch đáp xuống cọc
        FrogJump = 14,      // ếch bật nhảy (vào nồi, đổi chỗ, nhảy đi)
        FrogFull = 15,      // ếch đủ phần
        Grind = 16,         // nhịp răng nghiền
        SeedSpray = 17,     // bắt đầu phun mẻ hạt
        SeedLand = 18,      // hạt chạm đáy
        Spawn = 19,         // giếng / thang máy nhả vật
        Lose = 20,          // panel Thua
        ShopBuy = 21,       // mua trong Shop
        Confetti = 22,      // pháo giấy bung trên panel Win
        Bump = 23,          // ếch hất nhau trong nồi
        Elevator = 24,      // cửa thang máy mở
        PadSink = 25,       // lá sen ngụp xuống nước khi ếch rời đi
        MagicPop = 26,      // ếch no nổ phép trên không
        CoinBurst = 27,     // ếch vương miện nổ pháo hoa xu
        CoinClink = 28,     // một đồng xu chạm nước / cỏ
        Wink = 29,          // ếch nháy mắt
        DropWhoosh = 30,    // màn ếch rơi: tiếng vút khi ếch rơi từ trên xuống
        DropLand = 31,      // màn ếch rơi: ếch đáp xuống đĩa chờ
        GrindCrunch = 32,   // khối bị con lăn cắn vào (rắc)
        HeartBreak = 33,    // mất một tim
        HeartGain = 34,     // một tim bay vào ô đếm
    }
}
