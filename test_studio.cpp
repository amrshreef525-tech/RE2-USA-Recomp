// Run only inside a fresh temporary child folder. Never use the Play tree.
#define NOMINMAX
#include <windows.h>
#include <cstdlib>
#include <cstdio>
#include <cstdint>
#include <cassert>
#include <cstring>
#include <cmath>
#include <filesystem>
#define RE2_DISC 1
namespace re2move {int setting(const char*,int d,int,int){ return d; }}
namespace re2pal {constexpr unsigned hp=0x800c7e7a,bag=0x800ccb68;}
int g_audio_host_rate=48000;
bool g_gl_active=true;
unsigned psx_read_half(unsigned){return 0;}
unsigned psx_read_byte(unsigned){return 0;}
void host_osd_push(const char*,int){}
#include "re2_sound.h"
#include "studio.h"
int main(){
    using namespace studio;
    if(std::filesystem::exists("../Awards")||std::filesystem::exists("../Saves"))return 2;
    goals::Snapshot s={1,200,2,1,2,0,0,4096,0,false,{}};
    for(int i=0;i<15;++i) record(s);
    assert(owned==1);
    for(int i=1;i<100;i++){
        s.bag[0]=i;s.bag[1]=38;s.bag[2]=39;s.bag[3]=40;s.bag[4]=30;s.bag[5]=1;s.bag[6]=35;s.bag[7]=20;record(s);
    }
    for(int i=0;i<3;i++){
        s.scene=6;s.inventory=true;
        for(int j=0;j<10;j++)record(s);
        s.scene=2;s.inventory=false;
        for(int j=0;j<15;j++)record(s);
    }
    s.life=25;
    for(int i=0;i<54100;i++){s.rx=4096-i%23;s.x=24*(i%20);record(s);}
    assert(!(owned&(1ull<<49)));s.disc=2;record(s);
    assert(owned==goals::all);
    for(int id=0;id<50;id++){
        char p[64];path(p,id);assert(std::filesystem::exists(p));
    }
    loaded=false;owned=0;init();assert(owned==goals::all);
    for(int m:{1,2}){
        static int16_t samples[48000*4];std::memset(samples,0,sizeof samples);
        medalSound::ring.store(m);medalSound::mix(samples,96000);
        int peak=0,tail=0;
        for(int i=0;i<96000;i++){peak=std::max(peak,std::abs((int)samples[2*i]));if(i>60480)tail=std::max(tail,std::abs((int)samples[2*i]));}
        assert(peak>100&&peak<9000);assert(m==1?tail==0:tail>0);
        std::printf("Chime %d: peak %d late peak %d\n",m,peak,tail);
        int id=m==1?1:49;
        for(int ms:{60,250,710,1170,2350,3150,4050,4980}){
            view={id,GetTickCount64()-ms};int w=0,h=0,r[4]={};
            auto img=re2_overlay(1,&w,&h,r);
            assert((img!=nullptr)==(ms<(m==1?3350:4900)));
            if(img){assert(w==800&&h==160&&r[2]>0&&r[3]>0);if(ms==1170){auto f=std::fopen(m==1?"normal.raw":"platinum.raw","wb");std::fwrite(img,4,w*h,f);std::fclose(f);}}
        }
    }
    std::puts("50/50 persisted, platinum gated, animations and two chimes passed.");
}
