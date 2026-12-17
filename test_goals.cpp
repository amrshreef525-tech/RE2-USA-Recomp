// clang++ -std=c++17 test_goals.cpp -o test_goals.exe
#include "goals.h"
#include <cassert>
#include <cstdio>
static uint64_t flag(int n){return 1ull<<n;}
int main(){
    goals::Tracker t;
    goals::Snapshot s={1,0,25,0,0,0,0,4096,0,false,{}};
    auto step=[&](int n){uint64_t added=0;while(n--){auto bits=t.evaluate(s);assert(!(bits&t.earned));added|=bits;t.earned|=bits;}return added;};
    for(int j=0;j<8;++j)s.bag[j]=j+30;
    assert(!step(200));
    s.life=200;s.control=1;s.scene=2;
    for(auto& i:s.bag)i=0;
    s.bag[0]=2;s.bag[1]=1;
    assert(!step(11));assert(step(1)==flag(0));assert(!step(200));
    s.inventory=true;s.scene=6;
    assert(!step(7));assert(step(1)==flag(2));assert(!step(30));
    for(int j=0;j<2;++j){s.scene=2;step(20);s.scene=6;step(20);}
    assert(t.earned&flag(16));
    s.scene=2;s.inventory=false;
    step(16);s.motion=2;
    for(int j=0;j<300;++j){s.x=(s.x+24)%504;step(2);}
    assert(t.earned&flag(11));assert(t.earned&flag(12));
    assert(!(t.earned&flag(15)));s.life=100;step(2);
    for(int j=0;j<899;++j){s.x=(s.x+24)%504;step(2);}
    assert(!(t.earned&flag(15)));s.x+=4;step(2);assert(t.earned&flag(15));
    for(int i=0;i<20;i++){s.rx=4096-i;step(2);}
    s.bag[1]=38;s.bag[2]=39;s.bag[3]=40;s.bag[4]=30;s.bag[5]=1;s.bag[6]=35;s.bag[7]=20;
    for(int i=1;i<100;i++){s.bag[0]=i;step(2);}
    s.life=30;step(10);
    for(int k=0;k<2500;k++){s.x=(s.x+24)%504;step(2);}
    step(54000);
    assert(!(t.earned&flag(10)));assert(!(t.earned&flag(49)));
    s.disc=2;assert(step(2)==(flag(1)|flag(10)));
    assert(t.earned==(flag(49)-1));
    std::puts("All 49 prerequisites reached, no menu awards, duplicate alerts or early platinum.");
}
