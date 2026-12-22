"""Route the steering mode check in the pinned v1.0.1 COFF objects to dialog.c."""
import struct

def adapt(data,disc):
    buf=bytearray(data)
    machine,sections,_,symbols,count,opt,_=struct.unpack_from('<HHIIIHH',buf)
    if machine!=0x8664 or opt: raise ValueError('Expected AMD64 COFF')
    offset=symbols+18*count
    mode={1:0x800bbeba,2:0x800bbd02}[disc]
    signature=bytes.fromhex('25093f0000753db9')+struct.pack('<I',mode)+bytes.fromhex('e8000000003c02752f')
    matches=[]
    for n in range(sections):
        header=20+n*40
        if buf[header:header+8].rstrip(b'\0')!=b'.text':continue
        size,raw,rels,_,nr=struct.unpack_from('<IIIIH',buf,header+16)
        for p in range(rels,rels+10*nr,10):
            site,idx,kind=struct.unpack_from('<IIH',buf,p)
            if kind!=4 or site<13 or site+8>size or buf[raw+site-13:raw+site+8]!=signature:continue
            sym=symbols+18*idx
            zero,pos=struct.unpack_from('<II',buf,sym)
            if zero or not buf.startswith(b'psx_read_byte\0',offset+pos):raise ValueError('Unexpected movement relocation')
            matches.append((p,sym))
    if len(matches)!=1:raise ValueError('Expected one pad movement check')
    p,sym=matches[0]
    struct.pack_into('<I',buf,p+4,count)
    struct.pack_into('<I',buf,12,count+1)
    buf[offset:offset]=b're2gate\0'+buf[sym+8:sym+18]
    return bytes(buf)
