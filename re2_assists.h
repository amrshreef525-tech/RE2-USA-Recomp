// One edition per executable. Addresses are in the private, simulated PS1 RAM.
// Only player data is changed, never the executable, item IDs, or the disc.
#pragma once
namespace re2pal {
#if RE2_DISC == 1
static constexpr uint32_t hp=0x800C7E7Au, bag=0x800CCB68u;
#elif RE2_DISC == 2
static constexpr uint32_t hp=0x800C7C42u, bag=0x800CC930u;
#else
#error Unsupported RE2 region or disc
#endif
static int options() {
    const char* v=std::getenv("RE2_CHEATS");
    return v && v[0]>='0' && v[0]<='7' && !v[1] ? *v-'0' : 0;
}
static bool healthEnabled=(options()&1)!=0;
static int stock=options()>>1;
static uint16_t prior[10]={};
static void setStock(int s) {
    stock=s&3;
    std::memset(prior,0,sizeof(prior));
}
static bool onKey(SDL_Keycode k) {
    switch(k) {
    case SDLK_F1:
        healthEnabled=!healthEnabled;
        host_osd_push(healthEnabled?"Health lock ON":"Health lock OFF",1500);
        return true;
    case SDLK_F2:
        setStock(stock^1);
        host_osd_push(stock&1?"Infinite ammo ON":"Infinite ammo OFF",1500);
        return true;
    case SDLK_F3:
        setStock(stock^2);
        host_osd_push(stock&2?"Ink ribbons ON":"Ink ribbons OFF",1500);
        return true;
    default:return false;
    }
}
static void tick() {
    if (!healthEnabled && !stock) return;
    unsigned h=psx_read_half(hp);
    if(psx_read_byte(hp-(RE2_DISC==1?0xbfc0:0xbf40))!=2 || psx_read_byte(hp-0x152)!=1 || !h || h>200) {std::memset(prior,0,sizeof(prior));return;}
    if(healthEnabled && h<200) psx_write_half(hp,200);
    if(!stock) return;
    for (int i=0; i!=10; ++i) {
        const uint32_t addr=bag+4*i;
        uint16_t v=psx_read_half(addr);
        unsigned id=v&255,q=v>>8,next=q;
        // Preserve a loaded item's own count across consumption. No empty slot
        // replacement, key-item changes, or artificial limit on upgraded items.
        if ((stock&1) && id>=2 && id<=0x12 && (prior[i]&255)==id) {
            unsigned last=prior[i]>>8;
            if (last && last!=255 && q<last && last-q<=6) next=last;
        }
        if ((stock&2) && id==0x1E && q>=1 && q<99) next=99;
        if (next!=q) {
            psx_write_byte(addr+1,(uint8_t)next);
            v=(uint16_t)((next<<8)|id);
        }
        prior[i]=v;
    }
}
}
