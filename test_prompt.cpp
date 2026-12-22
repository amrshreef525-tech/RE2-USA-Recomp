#include <cassert>
static unsigned base,mode,control,dialog;
extern "C" unsigned char psx_read_byte(unsigned a){
    if(a==base+0x7d47)return dialog;
    if(a==base-0x16f)return control;
    assert(a==(base==0x800c7e7a?0x800bbeba:0x800bbd02));
    return mode;
}
extern "C" unsigned char re2gate(unsigned);
int main(){
 for(int disc=1;disc<=2;disc++){
    base=disc==1?0x800c7e7a:0x800c7c42;
    unsigned addr=disc==1?0x800bbeba:0x800bbd02;
    for(mode=0;mode<=3;mode++)for(int i=0;i<4;i++){
        dialog=i&1;control=i&2?255:0;
        assert(re2gate(addr)==(i==3 && mode==2?0:mode));
    }
 }
}
