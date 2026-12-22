#include <initializer_list>
#include <cmath>
#include <cstdint>
#include <cstdlib>
#include <cassert>
#include <cstdio>
constexpr unsigned hp=RE2_DISC==1?0x800c7e7au:0x800c7c42u;
int writes=0;
bool dialog=false;
unsigned psx_read_byte(unsigned a){if(a==hp+0x7d47)return dialog;if(a==hp-0x16f)return dialog?255:0;if(a==hp-(RE2_DISC==1?0xbfc0:0xbf40)) return 2; if(a==hp-0x152)return 1;assert(a==hp-0x151);return 0;}
unsigned psx_read_half(unsigned a){if(a==hp)return 200;if(a==hp+0xcda6)return 4096;assert(a==hp-0x15a||a==hp+0xcdaa);return 0;}
void psx_write_half(unsigned a,uint16_t v){assert(a==hp-0xe0);++writes;}
struct PsxNetPad{uint16_t buttons;};
bool guard=false;
bool savestate_input_guard_active(){return guard;}
struct SDL_GameController{} gamepad;
struct Player {SDL_GameController* handle;} g_players[]={{&gamepad}};
enum{SDL_CONTROLLER_AXIS_LEFTX,SDL_CONTROLLER_AXIS_LEFTY};
int joy=0;uint16_t keys=65535;
int SDL_GameControllerGetAxis(SDL_GameController*,int axis){return axis==0?joy:0;}
uint16_t pad_from_keyboard(int i){return keys;}
#include "steering.h"
int sample(int device,int value){
    PsxNetPad pad{65535};joy=0;keys=65535;
    if(device==0)keys=~value;
    else if(device==2 && value==32)joy=32000;
    else if(device==2 && value==128)joy=-32000;
    else pad.buttons=~value;
    re2move::sample(pad);return uint16_t(~pad.buttons);
}
int main(){
 for(int device=0;device<3;device++)for(int dir:{32,128}){
    re2move::modern=false;writes=0;sample(device,0x4000);sample(device,0);
    for(int i=0;i<120;i++)assert(sample(device,dir)==dir);
    assert(writes==0);sample(device,0);
    dialog=true;re2move::modern=true;sample(device,0x4000);sample(device,0);
    int count=0;for(int i=0;i<120;i++)if(sample(device,dir)==dir)++count;
    assert(count==120 && writes==0);dialog=false;sample(device,0);assert((sample(device,dir)&0xf0)==16 && writes==1);printf("disc %d, device %d, direction %d: Classic 120/120, Free %d/120\n",RE2_DISC,device,dir,count);sample(device,0);
 }
}
