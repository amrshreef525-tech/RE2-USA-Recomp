#pragma once
#include "goals.h"
#include <mutex>
#include <string>
namespace studio {
static bool sounds=re2move::setting("RE2_SOUND",1,0,1);
static goals::Tracker tracker;
static std::mutex mx;
struct View {int toast=-1;ULONGLONG start=0;};
static View view;
static uint64_t owned=0,pending=0;
static bool loaded=false;
static void path(char* buf,int n){std::snprintf(buf,64,"../Awards/%02d.unlock",n);}
static void init(){
    if(loaded)return;
    loaded=true;
    for(int j=0;j<50;++j){
        char p[64];path(p,j);
        if(GetFileAttributesA(p)!=INVALID_FILE_ATTRIBUTES)owned|=1ull<<j;
    }
    if(FILE* f=std::fopen("../Awards/collection.dat","rb")){
        for(int i=1;i<=99;i++)if(std::fgetc(f)=='1')tracker.seen.set(i);
        std::fclose(f);
    }
    if(owned&8)tracker.seen.set(38);
    tracker.earned=owned;
}
static void award(int i){
    uint64_t bit=1ull<<i;
    if(owned&bit)return;
    char p[64];path(p,i);
    CreateDirectoryA("../Awards",nullptr);
    HANDLE h=CreateFileA(p,GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr);
    if(h==INVALID_HANDLE_VALUE){
        if(GetLastError()==ERROR_FILE_EXISTS)owned|=bit;
        else{static bool warned=false;if(!warned)host_osd_push("Cannot save trophies",3000);warned=true;}
        return;
    }
    const char* name=RE2_DISC==1?"Leon\n":"Claire\n";
    DWORD n=0;WriteFile(h,name,(DWORD)std::strlen(name),&n,nullptr);CloseHandle(h);
    owned|=bit;pending|=bit;
}
static void record(const goals::Snapshot& s){
    init();
    auto prev=tracker.seen;
    auto batch=tracker.evaluate(s);
    if(tracker.seen!=prev){
        CreateDirectoryA("../Awards",nullptr);
        if(auto f=std::fopen("../Awards/collection.tmp","wb")){
            for(int i=1;i<=99;i++)std::fputc(tracker.seen[i]?'1':'0',f);
            if(!std::fclose(f))MoveFileExA("../Awards/collection.tmp","../Awards/collection.dat",MOVEFILE_REPLACE_EXISTING);
        }
    }
    if(batch)for(int i=0;i<49;i++)if(batch&(1ull<<i))award(i);
    if(owned==(1ull<<49)-1)award(49);
    tracker.earned=owned;
}
#include "loadout.h"
static void tick(){
    constexpr unsigned h=re2pal::hp,b=re2pal::bag;
    auto byte=[](unsigned a){return int(psx_read_byte(a));};
    auto sh=[](unsigned a){return int((short)psx_read_half(a));};
    goals::Snapshot s={RE2_DISC,sh(h),byte(h-(RE2_DISC==1?0xbfc0:0xbf40)),byte(h-0x152),byte(h-0x151),
        sh(h-0x112),sh(h-0x10e),sh(h+0xcda6),sh(h+0xcdaa),byte(h+0x5df6)==1&&byte(h+0x5df7)==3,{}};
    for(int i=0;i<8;i++)s.bag[i]=byte(b+i*4);
    record(s);inventory(s);
    static ULONGLONG next=0;
    auto now=GetTickCount64();
    if(now>=next&&pending){
        int id=0;while(!(pending&(1ull<<id)))++id;
        pending&=~(1ull<<id);
        next=now+(id==49?5100:3550);
        if(sounds)medalSound::ring.store(id==49?2:1);
        if(!g_gl_active)host_osd_push(goals::titles[id],3100);
        std::lock_guard<std::mutex> lock(mx);view={id,now};
    }
}
struct Surface {
    HDC dc=nullptr;
    HBITMAP bmp=nullptr;
    HGDIOBJ old=nullptr;
    uint32_t *data=nullptr;
    int w=0,h=0;
    int last=-1,frame=-1;
    bool reset(int width,int height) {
        if(!dc)dc=CreateCompatibleDC(nullptr);
        if(bmp){SelectObject(dc,old);DeleteObject(bmp);}
        BITMAPINFO info={};
        w=width;h=height;
        info.bmiHeader.biSize=sizeof(BITMAPINFOHEADER);
        info.bmiHeader.biWidth=w;info.bmiHeader.biHeight=-h;
        info.bmiHeader.biPlanes=1;info.bmiHeader.biBitCount=32;
        bmp=CreateDIBSection(dc,&info,DIB_RGB_COLORS,(void**)&data,nullptr,0);
        if(!bmp)return false;
        old=SelectObject(dc,bmp);
        SetBkMode(dc,TRANSPARENT);
        box(0,0,w,h,0x081413);
        return true;
    }
    COLORREF color(int v){return RGB((v>>16)&255,(v>>8)&255,v&255);}
    void box(int x,int y,int rw,int rh,int c){
        RECT r={x,y,x+rw,y+rh};
        SetDCBrushColor(dc,color(c));FillRect(dc,&r,(HBRUSH)GetStockObject(DC_BRUSH));
    }
    
    void text(const char* msg,int x,int y,int height,int sz,int c){
        HFONT f=CreateFontW(-sz,0,0,0,FW_BOLD,FALSE,FALSE,FALSE,DEFAULT_CHARSET,OUT_DEFAULT_PRECIS,CLIP_DEFAULT_PRECIS,ANTIALIASED_QUALITY,DEFAULT_PITCH,L"Segoe UI");
        auto saved=SelectObject(dc,f);SetTextColor(dc,color(c));RECT r={x,y,779,y+height};
        DrawTextA(dc,msg,-1,&r,DT_SINGLELINE|DT_VCENTER|DT_NOPREFIX|DT_END_ELLIPSIS);
        SelectObject(dc,saved);DeleteObject(f);
    }
    void disc(int x,int y,int r,int c){
        SetDCBrushColor(dc,color(c));Ellipse(dc,x-r,y-r,x+r,y+r);
    }
    int blend(int a,int b,double u){
        if(u<0)u=0;if(u>1)u=1;
        int r=0;for(int i=0;i<24;i+=8)r|=int(((a>>i)&255)*(1-u)+((b>>i)&255)*u)<<i;
        return r;
    }
    void paint(int id,double t){
        const char grade=goals::grades[id];bool plat=grade=='P';
        int col=plat?0x72ecff:grade=='G'?0xffce5c:grade=='S'?0xbacde0:0xf5a978;
        auto pn=SelectObject(dc,GetStockObject(NULL_PEN));auto br=SelectObject(dc,GetStockObject(DC_BRUSH));
        for(int j=0;j<160;j++)box(0,j,800,1,blend(0x1a293e,0x090f1e,j/159.));
        box(0,0,8,160,col);box(8,0,792,2,blend(col,0x0c1725,.35));
        int cy=79+int(14*std::exp(-6*t)*std::cos(19*t));
        int cx=91;
        if(plat){
            for(int i=0;i<30;i++){
                double phase=std::fmod(t*.56+i*.618,1.);
                int x=int(800*phase),y=5+(i*97)%147;
                int len=8+int(22*std::sin(phase*3.14159));
                box(x,y,len,2,blend(0x112136,0x449abc,.4*std::sin(phase*3.14159)));
            }
        }
        for(int k=77;k>=54;k-=2)disc(cx,cy,k,blend(0x101d30,col,(78-k)*.013));
        disc(cx,cy,56,col);disc(cx,cy,52,0x122037);
        for(int j=-1;j<=1;j+=2){disc(cx+23*j,cy-9,17,col);disc(cx+23*j,cy-10,11,0x122037);}
        disc(cx,cy-6,25,col);box(cx-25,cy-26,50,21,col);box(cx-28,cy-30,56,6,0xf5fbff);
        box(cx-5,cy+14,10,16,col);box(cx-15,cy+27,30,4,col);box(cx-21,cy+31,42,6,col);
        POINT jewel[]={{cx,cy-19},{cx+9,cy-7},{cx,cy+6},{cx-9,cy-7}};
        SetDCBrushColor(dc,color(plat?0x2268b9:0x483326));Polygon(dc,jewel,4);
        for(int j=0;j<(plat?12:5);++j){
            double a=t*.91+j*2.4,glow=std::sin(t*5+j*3.76);
            int x=cx+int(63*std::cos(a)),y=cy+int(63*std::sin(a)),r=int(5+glow*4);
            box(x-r,y-1,2*r,2,0xf8fdff);box(x-1,y-r,2,2*r,0xf8fdff);
        }
        text(plat?"PLATINUM   /   ALL TROPHIES":grade=='G'?"GOLD   /   TROPHY EARNED":grade=='S'?"SILVER   /   TROPHY EARNED":"BRONZE   /   TROPHY EARNED",184,16,48,28,col);
        text(goals::titles[id],182,53,84,49,0xf6fbff);
        box(184,142,585,3,0x344259);box(184,142,int(585*(1-t/(plat?4.9:3.35))),3,col);
        SelectObject(dc,br);SelectObject(dc,pn);GdiFlush();
        double glow=plat?.43:.22;
        for(int y=0;y<160;y++){
            int pos=int((t-.18)*870)-y/2;
            if(plat && t>1.7)pos=int((t-1.85)*760)-y/2;
            for(int x=0;x<800;x++){
                unsigned& p=data[y*800+x];int d=std::abs(x-pos);
                if(d<71)p=blend(p,0xe2faff,glow*(1-d/71.));
                p|=0xff000000u;
            }
        }
    }
};
}
extern "C" const uint32_t* re2_overlay(int layer,int* w,int* h,int* rect){
    using namespace studio;
    if(layer==0){
        Loadout d;{std::lock_guard<std::mutex> guard(mx);d=bagView;}
        if(!d.visible)return nullptr;
        static Surface panel;static Loadout last;
        if(!panel.data&&!panel.reset(800,328))return nullptr;
        bool changed=!last.visible || d.hp!=last.hp || d.sel!=last.sel || std::memcmp(d.slot,last.slot,sizeof d.slot)!=0;
        if(changed){
            last=d;
            int accent=d.hp>100?0x78efc0:d.hp>40?0xffd47e:0xff7a76;
            panel.box(0,0,800,328,0x09141c);
            panel.box(0,0,5,328,accent);
            panel.text(RE2_DISC==1?"LEON   /   FIELD KIT":"CLAIRE   /   FIELD KIT",25,0,58,26,0xe6f4f6);
            char label[50];
            std::snprintf(label,sizeof label,"HP   %03d",d.hp);
            panel.text(label,425,0,58,24,accent);
            panel.box(562,26,210,6,0x29404b);panel.box(562,26,210*d.hp/200,6,accent);
            int rows=(d.slot[8]||d.slot[9]||d.sel>=8)?5:4;
            for(int i=0;i<rows*2;i++){
                int id=d.slot[i]&255,n=d.slot[i]>>8,x=23+386*(i%2),dy=260/rows,y=59+i/2*dy;
                bool cur=d.sel==i;
                panel.box(x,y,374,dy-7,cur?0x204742:0x112530);
                if(cur)panel.box(x,y,5,dy-7,accent);
                std::snprintf(label,sizeof label,"%02d",i+1);
                panel.text(label,x+14,y,dy-7,20,cur?accent:0x7895a3);
                panel.text(itemName(id),x+57,y,dy-7,24,id?0xf3fafc:0x738794);
                if(id>=2 && id<=30 && n){
                    std::snprintf(label,sizeof label,"%03d",n);
                    panel.text(n==255?"MAX":label,x+305,y,dy-7,23,0xe7c379);
                }
            }
            GdiFlush();for(int i=0;i<800*328;i++)panel.data[i]|=0xff000000u;
        }
        rect[0]=8;rect[1]=80;rect[2]=208;rect[3]=85;
        *w=800;*h=328;return panel.data;
    }
    if(layer!=1)return nullptr;
    View v;{std::lock_guard<std::mutex> lock(mx);v=view;}
    if(v.toast<0)return nullptr;
    auto now=GetTickCount64();double t=now<v.start?0.0:(now-v.start)*.001;
    double duration=v.toast==49?4.9:3.35;
    if(t>=duration)return nullptr;
    double p=t<.37?t/.37:t>duration-.31?(duration-t)/.31:1.;
    p=p*p*(3-2*p);
    rect[2]=int(122*(.18+.82*p));rect[3]=int(24*(.18+.82*p));
    rect[0]=315-rect[2];rect[1]=8+(24-rect[3])/2;
    static Surface cache;
    if(!cache.data&&!cache.reset(800,160))return nullptr;
    int frame=int(t*60);
    if(v.toast!=cache.last||cache.frame!=frame){
        cache.paint(v.toast,t);cache.last=v.toast;cache.frame=frame;
    }
    *w=800;*h=160;return cache.data;
}
