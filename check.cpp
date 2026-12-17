// Standalone tests for the camera-relative steering and notification mixer.
// clang++ -std=c++17 check.cpp -o check.exe
#include <cmath>
#include <cstdint>
#include <cstdlib>
#include <cassert>
#include <cstdio>
static constexpr unsigned baseHp=0x800c7e7a;
static int yaw,scene=2,rx=4096,rz=0;
static unsigned psx_read_byte(unsigned p){
    if(p==baseHp-0xbfc0)return scene;
    if(p==baseHp-0x152)return 1;
    return 0;
}
static unsigned psx_read_half(unsigned p){
    if(p==baseHp+0xcda6)return rx;
    if(p==baseHp+0xcdaa)return rz;
    return p==baseHp?200:0;
}
static void psx_write_half(unsigned p,uint16_t v){assert(p==baseHp-0xe0);yaw=v;}
static int g_audio_host_rate=44100;
#include "re2_sound.h"
#define RE2_DISC 1
struct PsxNetPad{uint16_t buttons;};
struct SDL_GameController{};
struct Input{SDL_GameController* handle;};
static Input g_players[1]={};
static bool savestate_input_guard_active(){return false;}
static int SDL_GameControllerGetAxis(SDL_GameController*,int){return 0;}
enum{SDL_CONTROLLER_AXIS_LEFTX,SDL_CONTROLLER_AXIS_LEFTY};
static uint16_t pad_from_keyboard(int){return 0xffff;}
#include "steering.h"
int main(){
    using namespace re2move;
    modern=true;sprint=true;dead=6553;
    auto hold=[](int x,int y){return re2move::steer(0,x,y,baseHp);};
    assert(hold(4500,0)==0);
    assert(hold(28000,0)==0x8010 && yaw==0);
    assert(hold(23000,0)==0x8010);
    assert(hold(21000,0)==16);
    assert(hold(23500,0)==16);
    assert(hold(0,30500)==0x8010 && yaw>0 && yaw<1024);
    for(int i=0;i<16;i++)hold(0,30500);
    assert(yaw==1024);
    rx=0;rz=4096;
    hold(0,30500);
    assert(yaw==1024);
    hold(0,0);hold(0,30500);
    assert(yaw==0);
    scene=6;assert(hold(31000,0)==32 && yaw==0);
    scene=2;modern=false;assert(hold(0,31000)==64);
    static int16_t samples[44100*3];
    medalSound::ring.store(true);medalSound::mix(samples,44100*3/2);
    int maximum=0;
    for(int i=0;i<44100*3;i+=2){
        assert(samples[i]==samples[i+1]);
        if(std::abs(samples[i])>maximum)maximum=std::abs(samples[i]);
    }
    assert(maximum>250 && maximum<8000 && samples[44100*3-1]==0);
    medalSound::wide=true;samples[0]=32767;samples[1]=-32768;
    medalSound::mix(samples,1);
    assert(samples[0]>28000 && samples[1]<-28000);
    std::printf("OK: steering, camera cuts, sprint, dead zone, inventory, classic controls, stereo and chime (peak %d)\n",maximum);
}
