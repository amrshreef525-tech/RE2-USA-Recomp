#pragma once
#include <cmath>
#include "prompt_nav.h"
namespace re2move {
static int setting(const char *name,int def,int lo,int hi) {
    const char* s=std::getenv(name);
    if(!s||!*s) return def;
    char *end=nullptr;
    long v=std::strtol(s,&end,10);
    return end && !*end && v>=lo && v<=hi ? int(v):def;
}
static bool modern=setting("RE2_MOVE",1,0,1)!=0;
static bool sprint=setting("RE2_RUN",1,0,1)!=0;
static int dead=setting("RE2_DEAD",20,8,40)*32767/100;
static bool engaged=false;
static double base=0,prev=0,cutDir=0;
static int cameraX=0,cameraZ=0;
static bool cut=false;
// Domain: positive-right stick X, positive-down Y; pressed bits are high here.
// Keep the game's collision, animations, interactions and acceleration. Change
// only facing and the pad, once the player has control in an active room.
static uint16_t steer(uint16_t held,int ax,int ay,unsigned hp) {
    const double len=std::hypot((double)ax,(double)ay);
    static bool inRun=false;
    static int facing=0;
    const bool stick=len>(engaged?dead*0.76:dead);
    double x=stick?ax:((held&32)!=0)-((held&128)!=0);
    double y=stick?ay:((held&64)!=0)-((held&16)!=0);
    if(!x&&!y) {engaged=false;return held;}
    if(stick) {
        held&=~0xf0u;
        if(std::abs(x)>len*0.42) held|=x>0?32:128;
        if(std::abs(y)>len*0.42) held|=y>0?64:16;
    }
    if(!modern || (held&0x3f09) || psx_read_byte(hp-(RE2_DISC==1?0xbfc0:0xbf40))!=2 ||
       psx_read_byte(hp-0x152)!=1 || psx_read_byte(hp-0x151)>3 ||
       re2_dialog_active(hp) || psx_read_half(hp-0x15a)!=0 || !psx_read_half(hp) || psx_read_half(hp)>255) {
        engaged=false; return held;
    }
    const unsigned m=hp+0xcda6;
    int rx=(short)psx_read_half(m),rz=(short)psx_read_half(m+4);
    double nl=std::hypot((double)rx,(double)rz);
    if(nl<3550 || nl>4260) {engaged=false;return held;}
    double angle=std::atan2(y,x);
    if(engaged && (rx!=cameraX || rz!=cameraZ) && !cut) {
        cut=true;
        cutDir=prev;
    }
    if(!engaged || (cut && std::cos(angle-cutDir)<0.92)) cut=false;
    if(!cut) base=std::atan2(-(double)rz,(double)rx);
    const bool moving=engaged;
    prev=angle;cameraX=rx;cameraZ=rz;engaged=true;
    const int yaw=(int)std::lround((base+angle)*651.8986469044033);
    int delta=((yaw-facing+2048)&4095)-2048;
    // Immediate start, then follow the shorter arc. Avoid a long turn on a reversal.
    if(!moving || std::abs(delta)>1710 || std::abs(delta)<12) facing=yaw;
    else facing+=int(std::round(delta*(std::abs(delta)>900?0.46:0.34)));
    facing&=4095;
    psx_write_half(hp-0xe0,(uint16_t)facing);
    held=(held&~0xf0u)|16u;
    inRun=stick && sprint && len>=(inRun && moving?22000:26000);
    if(inRun) held|=0x8000;
    return held;
}
static void sample(PsxNetPad& pad) {
    if(savestate_input_guard_active()) {engaged=false;return;}
    SDL_GameController* h=g_players[0].handle;
    int x=h?SDL_GameControllerGetAxis(h,SDL_CONTROLLER_AXIS_LEFTX):0;
    int y=h?SDL_GameControllerGetAxis(h,SDL_CONTROLLER_AXIS_LEFTY):0;
    const uint16_t held=~(pad.buttons&pad_from_keyboard(1));
#if RE2_DISC == 1
    pad.buttons=~steer(held,x,y,0x800c7e7au);
#else
    pad.buttons=~steer(held,x,y,0x800c7c42u);
#endif
}
}
