#pragma once
#include <cmath>
#include <cstdint>
#include <bitset>
#include <set>
#include <cstdlib>
#include <cstring>
namespace goals {
constexpr int count=50;
constexpr uint64_t all=(1ull<<count)-1;
constexpr const char* titles[]={
    "Rookie on Duty",
    "Looking for Chris",
    "Quick Check",
    "First Aid",
    "Ink for the Road",
    "Ready for Anything",
    "A Good Mix",
    "Statue Secret",
    "Eagle and Wolf",
    "Clearance Granted",
    "Two Survivors",
    "On the Move",
    "Run for It",
    "New Angles",
    "Street Explorer",
    "Still Standing",
    "Double Check",
    "No Room Left",
    "Emergency Kit",
    "Seeing Red",
    "Antidote",
    "Herbalist",
    "Safety First",
    "Spare Ammo",
    "Kendo's Legacy",
    "More Firepower",
    "Workshop",
    "Custom Built",
    "Behind the Door",
    "Red Glint",
    "Access Control",
    "Darkroom",
    "Pressure Valve",
    "Checkmate",
    "Stone Collector",
    "Clock Tower",
    "Below the City",
    "Power Restored",
    "Digital Evidence",
    "Raccoon Regular",
    "Long Night",
    "Field Research",
    "Quartermaster",
    "Full Spectrum",
    "Last Breath",
    "Master Key",
    "Field Medic",
    "Against the Clock",
    "The Archivist",
    "Raccoon City Legend",
};
constexpr char grades[]="BBBBBBBBSGBBBBSSBBBBBBBBBSSSBBBBBSSSSSSBSSGSSSGGGP";
static_assert(sizeof(titles)/sizeof(titles[0])==count && sizeof(grades)==count+1);
struct Snapshot {
    int disc,life,scene,control,motion,x,z,rx,rz;
    bool inventory;
    unsigned char bag[8];
};
struct Tracker {
    uint64_t earned=0;
    std::bitset<100> seen;
    std::set<uint32_t> cameras;
    unsigned consecutive=0,inv=0,opens=0,playing=0,walk=0,run=0,unhurt=0;
    int lastX=0,lastZ=0,lastHP=0;
    bool started=false,bagLatch=false;
    uint64_t evaluate(const Snapshot& s) {
        uint64_t mask=0;
        auto give=[&](int id){mask|=1ull<<id;};
        if(s.scene==25&&s.life==0){started=false;unhurt=0;}
        bool live=s.life>0&&s.life<=200;
        bool game=s.scene==2&&live&&s.control==1;
        if(!live || (lastHP && s.life<lastHP))unhurt=0;
        lastHP=s.life;
        consecutive=game?(consecutive<12?consecutive+1:12):0;
        bool bag=started && live && s.scene==6 && s.inventory;
        inv=bag?(inv<8?inv+1:8):0;
        if(consecutive==12){
            started=true;bagLatch=false;
            give(s.disc-1);
            if(s.life<=30)give(44);
            if(++playing>=18000)give(39);
            if(playing>=54000)give(40);
            int dx=s.x-lastX,dz=s.z-lastZ;
            if(std::abs(dx)<800 && std::abs(dz)<800 && dx*dx+dz*dz>=9 && s.motion<=3){
                // A single NTSC logic step normally spans two fields.
                walk+=2;unhurt+=2;if(s.motion==2)run+=2;
                if(run>=7200)give(47);
                if(walk>=600)give(11);
                if(run>=600)give(12);
                if(unhurt>=1800)give(15);
            }
            double n=std::hypot((double)s.rx,(double)s.rz);
            if(n>3550&&n<4260&&cameras.size()<20)cameras.insert((uint32_t(uint16_t(s.rx))<<16)|uint16_t(s.rz));
            if(cameras.size()>=5)give(13);
            if(cameras.size()>=20)give(14);
        }
        lastX=s.x;lastZ=s.z;
        if(inv==8){
            if(!bagLatch){++opens;bagLatch=true;}
            give(2);if(opens>=3)give(16);
        }
        if(inv==8 || consecutive==12){
            std::bitset<100> now;int used=0;
            for(int i:s.bag){
                if(i<1||i>99)continue;
                now.set(i);++used;
            }
            seen|=now;
            auto has=[&](int lo,int hi){for(int j=lo;j<=hi;++j)if(now[j])return true;return false;};
            if(now[38])give(3);
            if(now[30])give(4);
            if(used>=5)give(5);
            if(has(41,46))give(6);
            if(now[71])give(7);
            if(now[72]||now[73])give(8);
            if(now[97])give(9);
            if(used==8)give(17);
            if(now[35])give(18);
            if(now[39])give(19);
            if(now[40])give(20);
            if(now[38]&&now[39])give(21);
            if(now[30]&&(now[35]||now[38]||has(41,46)))give(22);
            if(now[20])give(23);
            if(now[7]||now[8]||now[12])give(24);
            if(now[5]||now[6]||has(9,11))give(25);
            if(has(32,34))give(26);
            if(now[4]||now[6]||now[8])give(27);
            if(has(89,92))give(28);
            if(now[51])give(29);
            if(now[52]||now[53])give(30);
            if(has(68,70)||now[80]||now[87])give(31);
            if(now[50])give(32);
            if(has(59,62))give(33);
            if(now[54]||now[55]||now[58])give(34);
            if(now[74])give(35);
            if(now[75])give(36);
            if(now[76])give(37);
            if(now[96])give(38);
            if(seen[89]&&seen[90]&&seen[91]&&seen[92])give(45);
            if(seen[35]&&seen[38]&&seen[39]&&seen[40]&&seen[41]&&seen[42]&&seen[43]&&seen[44]&&seen[45]&&seen[46])give(46);
            if(seen.count()>=50)give(48);
            if(seen.count()>=15)give(41);
            if(seen.count()>=30)give(42);
            if(seen[38]&&seen[39]&&seen[40])give(43);
            if(((earned|mask)&3)==3)give(10);
        }
        return mask&~earned;
    }
};
}
