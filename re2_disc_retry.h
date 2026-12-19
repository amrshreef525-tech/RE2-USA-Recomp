#pragma once
#include <cstdint>
#include <cstdio>

namespace re2disc {
// Original US discs only. The scheduler records the caller of its frame
// wait at task + 0x50. Match the file reader's exact yield point in task 0.
#if RE2_DISC == 1
constexpr uint32_t request=0x800cd380, task=0x800cf71c, waiting=0x80012eb4;
#elif RE2_DISC == 2
constexpr uint32_t request=0x800cd148, task=0x800cf4e4, waiting=0x80012e50;
#else
#error Unsupported disc
#endif

struct Watch {
    uint32_t sector=0, size=0, destination=0;
    unsigned frames=0, attempts=0;

    void tick() {
        if (psx_read_byte(request)!=1) {
            // State 6 is consumed by the game on resuming its read loop.
            if (psx_read_byte(request)==0) *this=Watch{};
            frames=0;
            return;
        }
        const auto length=psx_read_word(request+8);
        const auto lba=psx_read_word(request+20);
        const auto dst=psx_read_word(request+48);
        if (sector!=lba || size!=length || destination!=dst) {
            sector=lba; size=length; destination=dst;
            frames=attempts=0;
        }
        // Only retry a known, completely unstarted transfer. Never skip a
        // sector, mark data ready, or restart a partially filled buffer.
        if (attempts>=3 || !lba || !length || length>0x200000u ||
            dst<0x80000000u || dst>0x80200000u-length ||
            psx_read_word(request+12)!=length || psx_read_word(request+16)!=0 ||
            psx_read_word(request+24)!=(length+2047u)/2048u ||
            psx_read_word(request+40)!=lba || psx_read_word(task+0x50)!=waiting) {
            frames=0;
            return;
        }
        if (++frames<180) return;
        frames=0;
        ++attempts;
        // The game's own error path uses 6 to reissue the same file read.
        psx_write_byte(request,6);
        std::fprintf(stderr,"RE2 disc %d: retry %u at sector %u after 180 idle frames\n",
                     RE2_DISC,attempts,sector);
    }
};
static Watch watch;
}
