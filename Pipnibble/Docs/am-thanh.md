# Âm thanh (theme ếch)

Clip gán trên prefab `Assets/_Project/Prefabs/System/Audio.prefab` (`SoundPlayer`) — đổi từng âm ngay trong Inspector
(clip, âm lượng, cao độ ngẫu nhiên, `minInterval` chống phát dồn). Menu `WTF/Build/Assign SFX` ghi lại cả bảng mặc định.

| Sự kiện | SoundId | Clip | Nguồn |
|---|---|---|---|
| Chạm ếch (rời bàn) | FrogTap | sound-canmove | FrogMatch |
| Ếch đáp lên cọc | FrogLand | sound-onpark | FrogMatch |
| Ếch bật nhảy (vào nồi, đổi chỗ, nhảy đi) | FrogJump | Houpp2 | Feed The Flock |
| Ngoạm hạt | Bite | SFX_Pop_Mouth_Med_1 | Feed The Flock |
| Ếch đủ phần | FrogFull | sound-elimination | FrogMatch |
| Ếch no nhảy đi | Pop + giọng Nice/Great… | SFX_Player_Collect_Pop_1 | What The Flock |
| Chạm khối | FoodTap | SFX_Player_Collect_Boxy_1 | Feed The Flock |
| Máy nghiền (nhịp mỗi 0,09 s, `PotView._grindTickInterval`) | Grind | grinddd | Feed The Flock |
| Bắt đầu phun hạt | SeedSpray | SFX_Rattle_Plastic_Soft_1 | Feed The Flock |
| Hạt chạm đáy | SeedLand | drop | Feed The Flock |
| Giếng / thang máy nhả vật | Spawn | bagDrop | Feed The Flock |
| Cửa thang máy mở (sau đó vật trồi lên dùng tiếng giếng/thang) | Elevator | PadlockOpensound (video gốc không tách được tiếng riêng, tự chọn) | Feed The Flock |
| Hòm vỡ | Crack | SFX_Match_Boxy_3 (chọn bằng tai: gần giống video gốc nhất) | What The Flock |
| Ếch hất nhau trong nồi | Bump | SFX_Pop_Mouth_Low_1 | Feed The Flock |
| Nút | Click | sound-uibutton | FrogMatch |
| Bị chặn | Rejected | sound-cannotmove | FrogMatch |
| Thắng | Finish | bgm-success | FrogMatch |
| Pháo giấy trên panel Win (0,5 s) | Confetti | SFX_Confetti_Explosion_1 | Feed The Flock |
| Pháo hoa trên panel Win (mỗi quả một tiếng, cao độ khác nhau — lịch trên object `FireworkShow`) | Firework | Firework | What The Flock |
| Thua | Lose | bgm-faild | FrogMatch |
| Mua trong Shop | ShopBuy | sound-shopbuy | FrogMatch |
| Tim vỡ | HeartBreak | HeartBreak.wav | tự tổng hợp |
| Tim bay vào ô đếm | HeartGain | HeartGain.wav | tự tổng hợp |

**Nhạc nền** (`MusicPlayer` trên object `Music`): Home `bgm-lobby`, Game `bgm-game`; theo nút Music; tạm ngưng khi phát nhạc thắng / thua.
Tiếng chim hót và vỗ cánh của bản gốc đã bỏ.
