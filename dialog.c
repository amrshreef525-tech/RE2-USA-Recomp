// Portable build adapter. Only the movement gate uses this entry point.
extern unsigned char psx_read_byte(unsigned address);
#include "prompt_nav.h"
unsigned char re2gate(unsigned address) {
    unsigned char mode=psx_read_byte(address);
    unsigned hp=address==0x800bbebau ? 0x800c7e7au : 0x800c7c42u;
    return mode==2 && re2_dialog_active(hp) ? 0 : mode;
}
