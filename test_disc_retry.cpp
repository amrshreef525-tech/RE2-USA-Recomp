#include <cassert>
#include <cstdint>
#include <map>
static std::map<uint32_t,uint32_t> memory;
static unsigned writes;
static uint32_t psx_read_word(uint32_t p) { return memory.at(p); }
static uint8_t psx_read_byte(uint32_t p) { return uint8_t(memory.at(p)); }
static void psx_write_byte(uint32_t p, uint8_t v) {
    assert(memory.at(p)==1 && v==6);
    memory.at(p)=v;
    ++writes;
}
#include "re2_disc_retry.h"

int main() {
    using namespace re2disc;
    const auto r=request;
    memory={{r,1},{r+8,191432},{r+12,191432},{r+16,0},{r+20,70224},
            {r+24,94},{r+40,70224},{r+48,0x8011a65c},{task+0x50,waiting}};
    const auto stalled=memory;
    auto step=[](int frames){while(frames--) watch.tick();};
    for (auto offset : {8,12,16,20,24,40,48}) {
        memory=stalled;
        memory[r+offset]=offset==16 ? 2048 : 0;
        step(360);
        assert(!writes);
    }
    memory=stalled;
    memory[task+0x50]=0;
    step(360);
    assert(!writes);
    for (unsigned i=0;i<3;++i) {
        memory=stalled;
        step(179);
        assert(writes==i);
        step(1);
        assert(writes==i+1 && memory[r]==6);
        step(2);
    }
    memory=stalled;
    step(360);
    assert(writes==3);
    memory[r]=0;
    step(1);
    memory=stalled;
    step(178);
    memory[r+16]=2048;
    step(1);
    memory=stalled;
    step(179);
    assert(writes==3);
    step(1);
    assert(writes==4);
}
