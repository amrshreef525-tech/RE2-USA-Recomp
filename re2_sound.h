#pragma once
#include <atomic>
#include <cmath>
namespace medalSound {
static std::atomic<int> ring{0};
static bool wide=std::getenv("RE2_AUDIO") && *std::getenv("RE2_AUDIO")=='1';
static int16_t limit(double n) {
    double a=std::abs(n);
    if(a>28500) a=28500+4200*(a-28500)/(4200+a-28500);
    return (int16_t)(n<0?-a:a);
}
static void mix(int16_t* data,int frames) {
    static int pos=-1,kind=1;
    int signal=ring.exchange(0);if(signal){pos=0;kind=signal;}
    if(!wide && pos<0) return;
    const int rate=g_audio_host_rate>8000?g_audio_host_rate:44100;
    for(int i=0;i<frames;i++) {
        double l=data[i*2],r=data[i*2+1],a=0;
        if(wide){double s=(l-r)*.075;l+=s;r-=s;}
        if(pos>=0) {
            const double t=double(pos++)/rate;
            const double notes[]={659.255,987.767,1318.51,1479.98,1975.53,2637.02};
            for(int j=0;j<(kind==2?6:3);j++){
                double u=t-j*.091-(j>=3?.14:0.);
                if(u<0) break;
                double phi=6.28318530718*notes[j]*u;
                a+=(std::sin(phi)+.12*std::sin(phi*2.002))*std::exp(-6.6*u)*(1-std::exp(-330*u))*2350;
            }
            if(t>(kind==2?1.76:1.24))pos=-1;
        }
        data[i*2]=limit(l+a);data[i*2+1]=limit(r+a);
    }
}
}
