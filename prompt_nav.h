#pragma once
// US SLUS-00421 / SLUS-00592. Both indicators are relative to player HP.
// Dialogue stays active through repeated choices even with a mobile player.
// No timeout or button history, so a failed interaction cannot arm the guard.
static inline int re2_dialog_active(unsigned hp) {
    return psx_read_byte(hp+0x7d47u)==1 && psx_read_byte(hp-0x16fu)==255;
}
