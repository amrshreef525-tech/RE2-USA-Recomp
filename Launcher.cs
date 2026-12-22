using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;

static class Entry {
    [STAThread] static int Main(string[] args){
#if PORTABLE
        if(args.Contains("--prepare"))return DiscSetup.Prepare(args);
#endif
        return Studio.StartUI(args.Contains("--play"),args.Contains("--show-menu"));
    }
}
sealed class Studio : Form {
    [DllImport("RE2-Pad.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern IntPtr pollPad([Out] int[] values);
    [DllImport("RE2-Pad.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern void releasePad();
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    static Color C(int hex){return Color.FromArgb((hex>>16)&255,(hex>>8)&255,hex&255);}
    static Color bg=C(0x071210),ink=C(0xEEFBE7),dim=C(0xBBD5C7),sub=C(0x878995),rail=C(0x0C1A17),card=C(0x10211E),edge=C(0x2E4740),red=C(0xFF595B),accent=C(0xE84046),mint=C(0x80FFC3);
    static string[] names={"Leon","Claire"},full={"Leon S. Kennedy","Claire Redfield"};
    static string[] pages={"Play","Display","Controls","Cheats","Shortcuts","Trophies","Advanced","Graphics Mods"};
    static string[] headings={"Select a campaign","Display & performance","Controller setup","Cheats","Shortcuts","Trophy collection","Advanced settings","Graphics mods"};
    static string[] scales={"1×","3×","5×","6×","9×  4K"},modes={"Windowed","Maximized","Fullscreen"};
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc,int index);
    static int ScreenHz(){
        using(var gr=Graphics.FromHwnd(IntPtr.Zero)){
            var h=gr.GetHdc();int rate=GetDeviceCaps(h,116);gr.ReleaseHdc(h);
            return rate<60?60:Math.Min(rate,144);
        }
    }
    static int[] factors={1,3,5,6,9},fps={60,75,90,120,144,ScreenHz()},dz={10,15,20,25,30};
    static string[] keys={"scale","fps","filter","smooth","window","osd","move","run","dead","disc","flow","renderer","perspective","fxaa","pgxp","interp","mix","skip","legacy","chime","rcas","grade","vibrance","curves","film","kit"};
    int[] settings={4,4,1,1,1,0,1,1,2,0,1,0,1,1,1,1,0,0,0,1,1,1,1,1,0,1};
    int[] caps={4,5,1,1,2,1,1,1,4,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
    int flags,page,hover=-1,focus=-1,pressed=-1,wasPad,holdStart;
    string root,padName="";
    bool missing,primed,classicOnce;
    readonly int[] pad=new int[7];
    Image[] covers=new Image[2];
    Process game;
    Timer pulse=new Timer();
    Graphics g;
    class Hit { public int id; public Rectangle r; public Action action; }
    List<Hit> hits=new List<Hit>();
    Dictionary<string,Font> fonts=new Dictionary<string,Font>();
    static bool Ready(string p){return names.All(n=>File.Exists(Path.Combine(p,n,"RE2-"+n+".exe")));}
    static string Find(){
        string here=AppDomain.CurrentDomain.BaseDirectory;
        foreach(string p in new string[]{here,Path.Combine(here,"Play")})
            if(Ready(p))return p;
        using(var f=new FolderBrowserDialog()){
            f.Description="Select the Play folder containing Leon, Claire and Discs.";
            f.ShowNewFolderButton=false;
            if(f.ShowDialog()==DialogResult.OK && Ready(f.SelectedPath))return f.SelectedPath;
        }
        return null;
    }
    string file(string s){return Path.Combine(root,s);}
    void Read(){
        int n;
        if(File.Exists(file("launcher.ini")) && int.TryParse(File.ReadAllText(file("launcher.ini")),out n))flags=n&7;
        if(!File.Exists(file("display.ini")))return;
        foreach(string row in File.ReadAllLines(file("display.ini"))){
            string[] a=row.Split('=');
            if(a.Length==2 && a[0].Trim()=="crt"){crt=a[1].Trim()!="0";continue;}
            int i=Array.IndexOf(keys,a[0].Trim());
            if(i>=0 && a.Length==2 && int.TryParse(a[1],out n) && n>=0 && n<=caps[i])settings[i]=n;
        }
    }
    void Save(){
#if !QA
        try{
            File.WriteAllText(file("launcher.ini"),flags.ToString());
            File.WriteAllLines(file("display.ini"),keys.Select((k,i)=>k+"="+settings[i]).Concat(new[]{"crt="+(crt?"1":"0")}));
        }catch(Exception e){Warn(e.Message);}
#endif
    }
    void Change(int key,int value){settings[key]=value;if(page!=6)Save();Invalidate();}
    void Toggle(int i){flags^=1<<i;Save();Invalidate();}
    void Warn(string msg){MessageBox.Show(msg,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    void Page(int p){
        if(page==6 && snapshot!=null)settings=snapshot;
        editor=false;listening=-1;
        page=(p+pages.Length)%pages.Length;
        if(page==6){snapshot=(int[])settings.Clone();editing=(string[])binds.Clone();}focus=hover=pressed=-1;Invalidate();}
    static string U8(IntPtr ptr){
        if(ptr==IntPtr.Zero)return "";
        int n=0;while(n<255 && Marshal.ReadByte(ptr,n)!=0)n++;
        byte[] b=new byte[n];Marshal.Copy(ptr,b,0,n);return System.Text.Encoding.UTF8.GetString(b);
    }
    void ClosePad(){if(!missing)try{releasePad();}catch{}primed=false;padName="";}
    void CheckPad(){
        if(missing)return;
        try{
            string s=U8(pollPad(pad));
            if(s!=padName || page==2){padName=s;Invalidate();}
            int down=primed?pad[0]&~wasPad:0;wasPad=pad[0];primed=true;
            if(page==2){holdStart=(pad[0]&64)!=0?holdStart+1:0;if(holdStart>=18){holdStart=0;Page(0);}return;}
            if(page==5 && (down&(8192|16384))!=0){Book((down&8192)!=0?-1:1);return;}
            if((down&512)!=0)Page(page-1);
            else if((down&1024)!=0)Page(page+1);
            else if((down&2)!=0)Page(0);
            else if(page==0){
                if((down&8192)!=0)Change(9,0);
                if((down&16384)!=0)Change(9,1);
                if((down&8)!=0){classicOnce=!classicOnce;Invalidate();}
                if((down&65)!=0)Launch(settings[9]);
            }else{
                if((down&((1<<11)|(1<<13)))!=0)Cycle(-1);
                if((down&((1<<12)|(1<<14)))!=0)Cycle(1);
                if((down&1)!=0)InvokeHit(focus);
            }
        }catch(DllNotFoundException){missing=true;}catch(EntryPointNotFoundException){missing=true;}
        catch(BadImageFormatException){missing=true;}
    }
    void Tick(object sender,EventArgs e){
        if(game!=null){
            if(!game.HasExited)return;
            int code=game.ExitCode;Note("Exit code "+code);game.Dispose();game=null;Enabled=true;
            Reload();Show();Activate();primed=false;Invalidate();
            if(code!=0)Warn("The game exited with code "+code+". Try a lower resolution in Display.");
        }
        if(flash>0){flash--;tick++;Invalidate();}
        if(ContainsFocus && WindowState!=FormWindowState.Minimized) CheckPad();
        else primed=false;
    }
    ProcessStartInfo Config(int i){
        string dir=file(names[i]);var p=new ProcessStartInfo(Path.Combine(dir,"RE2-"+names[i]+".exe"),"--game game.toml --no-launcher --memcard-dir ../Saves");
        string cue=Path.Combine(root,"Discs",names[i],"Resident Evil 2 (USA) (Disc "+(i+1)+").cue");
        p.Arguments+=" --disc \""+cue+"\"";
        p.WorkingDirectory=dir;p.UseShellExecute=false;p.CreateNoWindow=true;
        string[] envKeys={"RE2_SCALE","RE2_FPS","RE2_FILTER","RE2_SMOOTH","RE2_FULL","PSX_FPS_OSD","RE2_MOVE","RE2_RUN","RE2_DEAD","RE2_WIN","RE2_CHEATS","RE2_FLOW"};
        int[] values={factors[settings[0]],fps[settings[1]],settings[2],settings[3],settings[4]==2?1:0,settings[5],settings[6],settings[7],dz[settings[8]],settings[4]==0?1:0,flags,settings[10]};
        for(int j=0;j<values.Length;j++)p.EnvironmentVariables[envKeys[j]]=values[j].ToString();
        string[] more={"PSX_PERSPECTIVE_TEXTURING","PSX_GEOMETRY_CORRECTION","RE2_AUDIO","RE2_SKIP","SDL_JOYSTICK_DIRECTINPUT","RE2_SOUND"};
        int[] ids={12,14,16,17,18,19};
        for(int j=0;j<ids.Length;j++)p.EnvironmentVariables[more[j]]=settings[ids[j]].ToString();
        if(settings[11]!=0)p.Arguments+=" --renderer software";
        if(settings[15]==0)p.EnvironmentVariables["RE2_FPS"]="60";
        p.EnvironmentVariables["RE2_KIT"]=settings[25].ToString();
        p.EnvironmentVariables["PSX_POSTFX_ENABLED"]="1";
        int fx=settings[20]+settings[22]*2+settings[23]*4+settings[24]*8;
        p.EnvironmentVariables["RE2_FX"]=fx.ToString();
        p.EnvironmentVariables["PSX_POSTFX"]="aa="+(settings[13]==1?"fxaa":"off")+
            (settings[21]==1?";contrast=102;saturation=101;gamma=104;dedither=1":"");
        return p;
    }
    void Note(string line){
        try{
            string dir=Directory.CreateDirectory(file("Logs")).FullName;
            string log=Path.Combine(dir,"session.log");
            if(new FileInfo(log).Exists && new FileInfo(log).Length>65536){
                File.Copy(log,Path.Combine(dir,"previous.log"),true);File.Delete(log);
            }
            File.AppendAllText(log,DateTime.UtcNow.ToString("o")+" "+line+Environment.NewLine);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void Launch(int i,bool direct=false){
        if(game!=null)return;
        try{
            string media=Path.Combine(root,"Discs",names[i]);
            if(!Directory.Exists(media)||Directory.GetFiles(media,"*.bin").Length<2||Directory.GetFiles(media,"*.cue").Length<1)
                throw new IOException("Missing disc files in "+media);
            string save=Directory.CreateDirectory(file("Saves")).FullName;
            string cardPath=Path.Combine(save,"card1.mcd");
            if(File.Exists(cardPath)){
                string backup=Directory.CreateDirectory(Path.Combine(save,"Backups")).FullName;
                string id=File.GetLastWriteTimeUtc(cardPath).ToString("yyyyMMdd-HHmmss-fff");
                string path=Path.Combine(backup,"card1-"+id+".mcd");
                if(!File.Exists(path))File.Copy(cardPath,path);
            }
            if(!direct){Change(9,i);ClosePad();}
            var request=Config(i);
            if(classicOnce)request.EnvironmentVariables["RE2_MOVE"]="0";
            game=Process.Start(request);
            Note(names[i]+" start, movement="+request.EnvironmentVariables["RE2_MOVE"]+", renderer="+settings[11]);
            classicOnce=false;if(!direct){Hide();Enabled=false;}
        }catch(Exception ex){if(direct)Note("Launch failed: "+ex.GetType().Name);else Warn(ex.Message);}
    }
    void Browse(){try{Process.Start(new ProcessStartInfo{FileName=Directory.CreateDirectory(file("Saves")).FullName,UseShellExecute=true});}catch(Exception ex){Warn(ex.Message);}}
    const int W=1040,H=690;
    float zoom=1;
    Studio(string folder){
        root=folder;Read();Reload();
        Environment.SetEnvironmentVariable("SDL_JOYSTICK_DIRECTINPUT",settings[18].ToString());
        Text="Resident Evil 2   USA    /    Recomp by Amr Shreef";
        BackColor=bg;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        var area=Screen.PrimaryScreen.WorkingArea;
        zoom=Math.Min(1.45f,Math.Min((area.Width-36f)/TVW,(area.Height-76f)/TVH));
        if(zoom>1 && area.Width<1900)zoom=1;
#if QA
        zoom=1;
#endif
        ClientSize=new Size((int)(TVW*zoom),(int)(TVH*zoom));
        for(int i=0;i<2;i++){
            string path=file("Media\\"+names[i]+".bmp");
            if(File.Exists(file(@"Media\HD.png")))path=file(@"Media\HD.png");
            if(File.Exists(path))try{covers[i]=new Bitmap(path);}catch(ArgumentException){}
        }
        pulse.Interval=40;pulse.Tick+=Tick;
        Shown+=delegate{pulse.Start();};
        FormClosed+=delegate{pulse.Stop();pulse.Dispose();ClosePad();foreach(var im in covers)if(im!=null)im.Dispose();foreach(var f in fonts.Values)f.Dispose();};
    }
    int At(Point p){foreach(Hit h in hits)if(h.r.Contains((int)(p.X/zoom)-36,(int)(p.Y/zoom)-32))return h.id;return -1;}
    void InvokeHit(int id){Hit h=hits.FirstOrDefault(x=>x.id==id);if(h!=null)h.action();}
    void Cycle(int d){
        int n=hits.Count;if(n==0)return;
        int p=hits.FindIndex(h=>h.id==focus);
        focus=hits[p<0?(d>0?0:n-1):(p+d+n)%n].id;Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        int a=At(e.Location);if(hover!=a){hover=a;Cursor=a<0?Cursors.Default:Cursors.Hand;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){focus=-1;pressed=At(e.Location);Invalidate();}}
    protected override void OnMouseUp(MouseEventArgs e){int a=pressed;pressed=-1;Invalidate();if(e.Button==MouseButtons.Left && a>=0 && a==At(e.Location))InvokeHit(a);}
    protected override bool ProcessCmdKey(ref Message msg,Keys kd){
        Keys k=kd&Keys.KeyCode;
        if(listening>=0){SetKey(k);return true;}
        if(k==Keys.Escape && editor){editor=false;Invalidate();return true;}
        if(page==6 && k>=Keys.F1 && k<=Keys.F4 && (kd&Keys.Alt)==0)return true;
        if(page==5 && (k==Keys.Left || k==Keys.Right)){Book(k==Keys.Left?-1:1);return true;}
        if(kd==Keys.Tab||kd==(Keys.Tab|Keys.Shift)){Cycle(kd==Keys.Tab?1:-1);return true;}
        if(k==Keys.Enter||k==Keys.Space){if(focus>=0)InvokeHit(focus);else if(page==0)Launch(settings[9]);return true;}
        if(k==Keys.Escape){Page(0);return true;}
        if(k==Keys.PageUp||k==Keys.PageDown){Page(page+(k==Keys.PageUp?-1:1));return true;}
        if(k>=Keys.F1 && k<=Keys.F3){Toggle((int)k-(int)Keys.F1);Page(3);return true;}
        if(k==Keys.F4 && (kd&Keys.Alt)==0){Change(6,1-settings[6]);Page(2);return true;}
        if(k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down){
            if(page==0 && (k==Keys.Left||k==Keys.Right)){focus=-1;Change(9,k==Keys.Left?0:1);}
            else Cycle(k==Keys.Left||k==Keys.Up?-1:1);
            return true;
        }
        return base.ProcessCmdKey(ref msg,kd);
    }

    static GraphicsPath Round(int x,int y,int w,int h,int r){
        GraphicsPath p=new GraphicsPath();int d=r*2;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
        p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
    void Box(int x,int y,int w,int h,int r,Color color,Color? stroke=null,float width=1){
        using(var path=Round(x,y,w,h,r)){
            using(var b=new SolidBrush(color))g.FillPath(b,path);
            if(stroke.HasValue)using(var p=new Pen(stroke.Value,width))g.DrawPath(p,path);
        }
    }
    void L(int x,int y,int xx,int yy,Color c,float w=1){using(var p=new Pen(c,w)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,xx,yy);}}
    void Dot(int x,int y,int r,Color c){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);}
    void T(string s,int x,int y,int w,int h,int size,Color c,bool bold=false,int align=0,string family="Segoe UI"){
        bool ar=s.Any(z=>z>=0x600 && z<=0x6ff);
        string id=family+size+bold;Font f;
        if(!fonts.TryGetValue(id,out f))fonts[id]=f=new Font(family,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        using(var fmt=new StringFormat())using(var b=new SolidBrush(c)){
            fmt.FormatFlags=StringFormatFlags.NoWrap|(ar?StringFormatFlags.DirectionRightToLeft:0);
            fmt.Trimming=StringTrimming.EllipsisCharacter;
            fmt.LineAlignment=StringAlignment.Center;
            fmt.Alignment=align==1?StringAlignment.Center:((align==2)!=ar?StringAlignment.Far:StringAlignment.Near);
            #if QA
            if(g.MeasureString(s,f,4096,fmt).Width>w+1)Console.WriteLine("Check "+w+" "+s);
#endif
            g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
        }
    }
    void RightLabel(string s,int x,int y,int w,int h,int size,Color c,bool bold=false){T(s,x,y,w,h,size,c,bold,2);}
    void Mono(string s,int x,int y,int w,int h,int size,Color c){T(s,x,y,w,h,size,c,true,0,"Consolas");}
    bool Button(int id,int x,int y,int w,int h,Action a){
        hits.Add(new Hit{id=id,r=new Rectangle(x,y,w,h),action=a});return hover==id||pressed==id||focus==id;
    }
    void Triangle(int x,int y,int r,Color c){
        using(var b=new SolidBrush(c))g.FillPolygon(b,new Point[]{new Point(x-r*2/3,y-r),new Point(x+r,y),new Point(x-r*2/3,y+r)});
    }
    void Glyph(int n,int x,int y,Color c){
        if(n==0){using(var p=new Pen(c,1.6f))g.DrawEllipse(p,x-11,y-11,22,22);Triangle(x+1,y,5,c);}
        if(n==1){Box(x-11,y-9,22,15,3,Color.Transparent,c,1.7f);L(x-5,y+10,x+5,y+10,c,2);L(x,y+6,x,y+10,c,2);}
        if(n==2){Box(x-12,y-7,24,15,6,Color.Transparent,c,1.7f);L(x-8,y,x-2,y,c,1.6f);L(x-5,y-3,x-5,y+3,c,1.6f);Dot(x+4,y+2,2,c);Dot(x+8,y-2,2,c);}
        if(n==3){for(int j=-1;j<2;j++){L(x-10,y+7*j,x+10,y+7*j,c,1.4f);Dot(x+(j==0?5:-4),y+7*j,3,c);}}
        if(n==4){Box(x-12,y-8,24,16,3,Color.Transparent,c,1.6f);for(int j=-1;j<=1;j++)Dot(x+6*j,y-3,1,c);L(x-6,y+3,x+6,y+3,c,2);}
        if(n==5){L(x-7,y-9,x+7,y-9,c,2);L(x-6,y-7,x-3,y+1,c,3);L(x+6,y-7,x+3,y+1,c,3);L(x-3,y+1,x+3,y+1,c,3);L(x,y+3,x,y+8,c,2);L(x-5,y+9,x+5,y+9,c,2);L(x-10,y-6,x-8,y-1,c,2);L(x+10,y-6,x+8,y-1,c,2);}
        if(n==6){using(var p=new Pen(c,2)){g.DrawEllipse(p,x-9,y-9,18,18);g.DrawEllipse(p,x-3,y-3,6,6);}for(int j=0;j<8;j++)Dot(x+(int)(11*Math.Sin(j*Math.PI/4)),y+(int)(11*Math.Cos(j*Math.PI/4)),2,c);}
        if(n==7){for(int j=-1;j<=1;j++){int a=y+j*6;L(x-11,a,x,a+5,c,1.8f);L(x,a+5,x+11,a,c,1.8f);}L(x-11,y-6,x,y-11,c,1.8f);L(x,y-11,x+11,y-6,c,1.8f);}
        if(n==8){Box(x-11,y-8,22,17,3,Color.Transparent,c,1.6f);L(x-8,y-10,x-2,y-10,c,2);L(x-7,y-3,x+7,y-3,c,1.3f);}
    }
    void Pulse(int x,int y,Color color){
        int[] coord={0,0,25,0,30,-4,35,0,46,0,52,9,62,-24,69,16,75,-2,81,0,95,0,101,-6,106,0,151,0};
        for(int i=2;i<coord.Length;i+=2)L(x+coord[i-2],y+coord[i-1],x+coord[i],y+coord[i+1],color,1.7f);
    }
    void Rail(){
        using(var brush=new SolidBrush(rail))g.FillRectangle(brush,816,0,224,H);
        L(816,0,816,H,edge);
        T("RESIDENT",842,26,144,35,25,ink,true,0,"Bahnschrift");
        T("EVIL",842,56,100,39,36,ink,true,0,"Bahnschrift");
        T("2",954,19,69,85,72,red,true,1,"Bahnschrift");
        Mono("PS1   /   USA   NTSC-U",844,103,184,18,13,sub);
        L(839,144,1017,144,edge);
        for(int i=0;i<pages.Length;i++){
            int j=i,y=149+45*i;
            bool hot=Button(10+i,832,y,192,44,delegate{Page(j);});
            if(page==i||hot)Box(832,y,192,44,9,page==i?C(0x382126):C(0x22242D));
            if(page==i)Box(833,y+11,4,27,2,red);
            T(pages[i],880,y,140,44,17,page==i?ink:dim,true);
            Glyph(i,856,y+22,page==i?red:dim);
        }
        L(839,509,1017,509,edge);
        bool sv=Button(18,832,519,192,49,Browse);
        if(sv)Box(832,519,192,49,8,edge);
        Glyph(8,856,543,sv?ink:dim);T("Save folder",880,519,134,46,17,sv?ink:dim,true);
        Pulse(852,606,padName.Length>0?mint:sub);
        Mono("AV  01   •   NTSC   US",845,636,172,24,13,sub);
    }
    void Title(){
        T(headings[page],34,20,500,57,32,ink,true);
        T(new[]{"Choose a character to load their disc.","Changes apply the next time you start the game.","Connect a controller to test its buttons and sticks.","Choose which assists to start with on both discs.","Use your keyboard and controller together.","Earn local trophies across both campaigns.","Save your changes before leaving this screen.","These OpenGL effects apply to both discs."}[page],35,76,740,28,16,dim);
        bool live=padName!="";
        bool hot=Button(1,538,32,244,46,delegate{Page(2);});
        Box(538,32,244,46,23,hot?edge:card,hot?dim:edge);
        Dot(560,55,8,live?C(0x1F473C):edge);Dot(560,55,4,live?mint:dim);
        T(live?padName:missing?"Controller unavailable":"Keyboard ready",575,32,192,45,15,live?mint:dim,true);
    }
    void Hero(int i,int x){
        int y=129;
        bool hot=Button(30+i,x,y,365,321,delegate{Launch(i);});
        bool selected=hot||settings[9]==i;
        using(var p=Round(x,y,365,321,16)){
            var state=g.Save();g.SetClip(p);
            using(var b=new LinearGradientBrush(new Rectangle(x,y,365,321),i==0?C(0x30405B):C(0x572631),card,90f))g.FillRectangle(b,x,y,365,321);
            if(covers[i]!=null){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                int expand=hot?8:0;
                g.DrawImage(covers[i],new Rectangle(x-44-expand,y-1-expand,454+2*expand,228+expand*2),covers[i].Width>400?new Rectangle(0,i*covers[i].Height/2,covers[i].Width,covers[i].Height/2):new Rectangle(0,40,320,160),GraphicsUnit.Pixel);
            }else{
                T("0"+(i+1),x+22,y-19,324,215,164,Color.FromArgb(35,ink),true,2,"Bahnschrift");
                Pulse(x+108,y+116,red);
            }
            using(var b=new LinearGradientBrush(new Rectangle(x,y+100,365,130),Color.Transparent,card,90f))g.FillRectangle(b,x,y+100,365,130);
            using(var b=new SolidBrush(card))g.FillRectangle(b,x,y+229,365,98);
            g.Restore(state);
        }
        Box(x,y,365,321,16,Color.Transparent,selected?red:edge,selected?2:1);
        Box(x+17,y+17,88,27,6,Color.FromArgb(210,bg));
        Mono("DISC  0"+(i+1),x+26,y+17,78,27,14,ink);
        T(full[i],x+15,y+180,327,48,30,ink,true,0,"Bahnschrift");
        Mono(i==0?"SLUS-00421":"SLUS-00592",x+18,y+221,166,23,14,dim);
        Mono("NTSC-U",x+283,y+221,75,23,14,dim);
        Box(x+18,y+257,329,46,9,pressed==30+i?C(0xBA313A):selected?accent:C(0x30333F));
        T(i==0?"Play as Leon":"Play as Claire",x+85,y+254,160,48,19,Color.White,true,1);Triangle(x+244,y+280,7,Color.White);
    }
    void Home(){
        Hero(0,34);Hero(1,417);
        bool medal=Button(51,34,465,278,45,delegate{Page(5);});
        Box(34,465,278,45,10,medal?edge:card,edge);
        Glyph(5,62,487,C(0xFFCF77));Mono(got.Count(t=>t).ToString("00")+" / 50",91,465,104,44,17,C(0xFFCF77));
        RightLabel("Trophies",175,464,115,44,17,ink,true);
        Act(52,329,466,453,classicOnce?"Next launch: Classic  /  Cancel":"Outfit choices: Classic for one launch",delegate{classicOnce=!classicOnce;Invalidate();},classicOnce);
        string[] titles={"Resolution","Display target","Movement","Cheats"};
        int count=(flags&1)+((flags>>1)&1)+((flags>>2)&1);
        string[] values={settings[11]==1?"Software":settings[0]==4?"4K  ·  9×":scales[settings[0]]+"   /   "+(240*factors[settings[0]])+"p",
            settings[11]==1?"Software":settings[15]==0?"60 Hz":fps[settings[1]]+" Hz",settings[6]>0?"Free":"Classic",count==0?"Off":count+" / 3"};
        for(int i=0;i<4;i++){
            int x=34+190*i,j=i;
            bool hot=Button(40+i,x,521,178,83,delegate{Page(j<2?1:j);});
            Box(x,521,178,83,11,hot?edge:card,hot?sub:edge);
            T(titles[i],x+14,529,151,24,15,dim);
            T(values[i],x+14,554,154,38,i==0?19:21,i==2&&settings[6]==1?mint:ink,true);
            L(x+160,546,x+155,541,sub,1.4f);L(x+160,546,x+155,551,sub,1.4f);
        }
    }

    void Seg(int key,string[] labels,int x,int y,int w,int h){
        Box(x,y,w,h,10,bg);
        for(int j=0;j<labels.Length;j++){
            int a=x+w*j/labels.Length,b=x+w*(j+1)/labels.Length,t=j;
            bool hot=Button(100+10*key+j,a,y,b-a,h,delegate{Change(key,t);});
            bool on=settings[key]==j;
            if(on||hot)Box(a+3,y+3,b-a-6,h-6,8,on?C(0x57282E):edge,on?C(0xA3424A):edge);
            T(labels[j],a,y,b-a,h,16,on?ink:dim,true,1);
        }
    }
    void Switch(int key,int x,int y,string label,int w,int bit=-1){
        bool on=bit<0?settings[key]>0:(flags&(1<<bit))!=0;
        bool hot=Button(bit<0?230+key:250+bit,x,y,w,47,delegate{if(bit<0)Change(key,on?0:1);else Toggle(bit);});
        T(label,x+56,y,w-56,46,17,hot?ink:dim,true);
        Box(x,y+11,44,25,12,on?accent:hot?sub:C(0x424652));
        Dot(x+(on?31:13),y+23,9,ink);
    }
    void Video(){
        Box(34,123,748,125,13,card,edge);
        RightLabel("Internal resolution",492,132,269,36,20,ink,true);
        Mono((320*factors[settings[0]])+" x "+(240*factors[settings[0]])+"    /    4:3",54,137,310,30,16,mint);
        Seg(0,scales,54,173,708,42);
        T(settings[0]==4?"9\u00d7 renders 320 \u00d7 240 scenes at 2880 \u00d7 2160, preserving the original 4:3 aspect ratio.":"Higher scales improve 3D geometry. Backgrounds and videos retain their original detail.",54,215,719,28,15,dim);
        Box(34,260,748,126,13,card,edge);
        RightLabel("Display target",500,268,261,35,20,ink,true);
        Mono(settings[1]==0?"ORIGINAL  /  NTSC":settings[10]>0?"MOTION INTERPOLATION":"FRAME BLENDING",54,273,340,28,15,settings[1]==0?dim:mint);
        Seg(1,new[]{"60 Hz","75 Hz","90 Hz","120 Hz","144 Hz","Auto"},54,309,708,42);
        T(settings[15]==0?"Frame interpolation is off in Advanced. Output follows the original NTSC timing.":settings[1]==0?"Original US timing at approximately 60 Hz.":"Targets above 60 Hz use intermediate frames. Game speed stays the same.",54,351,721,29,15,dim);
        Box(34,398,748,207,13,card,edge);
        RightLabel("Window mode",524,410,238,44,18,ink,true);
        Seg(4,modes,54,411,422,42);
        L(54,466,761,466,edge);
        Switch(2,438,478,"Texture filtering",322);
        Switch(3,54,478,"Anti-aliasing",321);
        Switch(5,438,536,"Show frame counter",322);
        Switch(10,54,536,"Motion estimation",321);
    }
    void Stick(int cx,int cy,string label,int n){
        int ax=pad[n],ay=pad[n+1];
        bool active=Math.Sqrt((double)ax*ax+(double)ay*ay)>32767*dz[settings[8]]/100.0;
        Dot(cx,cy,44,bg);Dot(cx,cy,44*dz[settings[8]]/100,C(0x32232B));
        L(cx-41,cy,cx+41,cy,edge);L(cx,cy-41,cx,cy+41,edge);
        Dot(cx+ax*35/32767,cy+ay*35/32767,9,active?mint:sub);
        T(label,cx-60,cy+45,120,24,13,dim,true,1,"Consolas");
    }
    void ControlsPage(){
        Box(34,123,748,205,13,card,edge);
        Mono("LIVE INPUT",54,135,200,28,15,padName==""?sub:mint);
        RightLabel(padName!=""?"Controller connected":"Waiting for a controller",430,130,332,34,19,ink,true);
        Stick(120,234,"LEFT",1);Stick(242,234,"RIGHT",3);
        string[] btns={"A","B","X","Y","LB","RB","LT","RT","BACK","START","LS","RS","UP","DOWN","LEFT","RIGHT"};
        int[] bits={0,1,2,3,9,10,15,16,4,6,7,8,11,12,13,14};
        for(int i=0;i<16;i++){
            int x=337+107*(i%4),y=174+35*(i/4),k=bits[i];
            bool on=k<15?(pad[0]&(1<<k))!=0:pad[k-10]>7000;
            Box(x,y,99,29,6,on?mint:bg);
            T(btns[i],x,y,99,29,14,on?bg:dim,true,1,"Consolas");
        }
        Box(34,341,748,264,13,card,edge);
        RightLabel("Movement style",490,355,272,45,19,ink,true);
        Seg(6,new[]{"Classic","Camera-relative"},54,358,339,43);
        T(settings[6]==1?"Move with the left stick or arrows. After a camera cut, release or turn to realign.":"Left and right turn. Up and down move forward and back. Press F4 to switch in game.",54,409,714,38,15,dim);
        L(54,457,760,457,edge);
        RightLabel("Stick dead zone",482,470,280,41,17,ink,true);
        Seg(8,new[]{"10%","15%","20%","25%","30%"},54,470,404,41);
        Switch(7,54,538,"Run automatically at full stick tilt in camera-relative mode",706);
    }
    void Cheats(){
        string[] title={"Health lock","Unlimited ammo","Ink ribbons"};
        string[] desc={"Restore health to 200 while you have control and are still alive.","Keep the ammunition already loaded in your weapon.","Carry 99 ink ribbons once you have at least one."};
        for(int i=0;i<3;i++){
            int y=125+135*i,k=i;
            bool on=(flags&(1<<i))!=0;
            bool hot=Button(260+i,34,y,748,121,delegate{Toggle(k);});
            Box(34,y,748,121,13,hot?C(0x252631):card,on?C(0x954449):edge);
            Box(55,y+42,67,36,8,bg,edge);
            T("F"+(i+1),55,y+42,67,36,19,ink,true,1,"Consolas");
            Box(145,y+47,48,26,13,on?accent:C(0x484B56));Dot(on?179:158,y+60,9,ink);
            T(title[i],217,y+16,540,42,22,on?red:ink,true);
            T(desc[i],217,y+62,540,37,16,dim);
        }
        T("Press Home in game to open the menu, or toggle cheats with F1, F2 and F3.",36,545,739,38,17,dim);
    }
    void Help(){
        Box(34,124,748,480,13,card,edge);
        string[] rows={"Move","Confirm / interact","Run / cancel","Inventory","Aim","Start / pause","Game tools","Switch movement","Quick save","Quick load","Save slots"};
        string[] buttons={"LS  /  D-Pad","A","X","B","RB","Start","Start + Back","","","",""};
        string[] kb={binds[0]+"/"+binds[1],binds[4],binds[6],binds[5],binds[9],binds[12],"Home","F4","F5","F9","F7"};
        T("Action",57,131,236,37,17,dim,true);T("Keyboard",322,131,198,37,17,dim,true);T("Controller",546,131,210,37,17,dim,true);
        for(int i=0;i<rows.Length;i++){
            int y=174+35*i;
            L(56,y-1,759,y-1,edge);T(rows[i],57,y,240,36,16,ink,true);
            T(buttons[i]==""?"—":buttons[i],546,y,210,36,16,buttons[i]==""?sub:mint,true,0,"Consolas");
            T(kb[i],322,y,203,36,16,ink,true,0,"Consolas");
        }
    }

    const int TVW=1112,TVH=812;
    int flash=0,tick,oldSelection=-1;
    bool crt=true;
    void Case(){
        g.Clear(C(0x141512));
        Box(1,1,1109,809,29,C(0x464540),C(0x817F74),2);
        using(var p=Round(6,6,1100,798,26))
        using(var b=new LinearGradientBrush(new Rectangle(5,5,1102,800),C(0x746E60),C(0x353531),90f)){
            g.FillPath(b,p);
        }
        Box(13,12,1086,730,48,C(0x21221F),C(0x958D7B),2);
        Box(21,19,1070,716,45,C(0x080A09),C(0x111210),5);
        Box(29,25,1054,704,39,C(0x101A19),C(0x39413B),1);
        Box(20,750,1072,48,10,C(0x242522),C(0x66645B));
        for(int i=0;i<43;i++) {
            int x=39+i*6;L(x,760,x,787,C(0x121310),3);L(x+2,761,x+2,786,C(0x41403C));
        }
        Mono("RECOMP BY",335,760,110,26,16,C(0xAAA695));
        T("Amr Shreef",446,755,218,36,25,C(0xF1E5C8),true,0,"Bahnschrift");
        for(int i=0;i<2;i++){
            int x=750+i*111;Mono(i==0?"CRT":"CH",x-53,758,46,30,15,hover==310+i?mint:C(0xBFBBA9));
            Dot(x,775,20,C(0x0E0F0E));Dot(x,773,17,C(0x858173));Dot(x,775,16,C(0x35352E));
            double a=i==0?(crt?-1.15:-2.6):-2.9+page*.65;
            L(x,774,x+(int)(13*Math.Cos(a)),774+(int)(13*Math.Sin(a)),C(0xF0EAD6),2);
        }
        L(921,757,921,790,C(0x47473F));Dot(955,774,10,C(0x364735));Dot(955,774,5,mint);
        Mono("POWER",972,757,69,32,15,hover==312?red:C(0xBFBBA9));
        Box(1039,759,34,29,5,C(0x151613),C(0x58584F));Box(1042,761,28,22,4,C(0x5A594F));
    }
    
    static string[] medals={"Rookie on Duty","Looking for Chris","Quick Check","First Aid","Ink for the Road","Ready for Anything","A Good Mix","Statue Secret","Eagle and Wolf","Clearance Granted","Two Survivors","On the Move","Run for It","New Angles","Street Explorer","Still Standing","Double Check","No Room Left","Emergency Kit","Seeing Red","Antidote","Herbalist","Safety First","Spare Ammo","Kendo's Legacy","More Firepower","Workshop","Custom Built","Behind the Door","Red Glint","Access Control","Darkroom","Pressure Valve","Checkmate","Stone Collector","Clock Tower","Below the City","Power Restored","Digital Evidence","Raccoon Regular","Long Night","Field Research","Quartermaster","Full Spectrum","Last Breath","Master Key","Field Medic","Against the Clock","The Archivist","Raccoon City Legend"};
    static string[] tasks={"Start playing as Leon.","Start playing as Claire.","Open your inventory during play.","Carry a green herb.","Find an ink ribbon.","Fill five inventory slots.","Carry a mixed herb.","Find the unicorn medal.","Find the eagle or wolf medal.","Get the lab card key.","Play as both Leon and Claire.","Move for 10 seconds in one session.","Run for 10 seconds in one session.","See 5 camera angles in one session.","See 20 camera angles in one session.","Move for 30 seconds without losing health.","Open your inventory 3 times in one session.","Fill the first 8 inventory slots.","Carry a first aid spray.","Find a red herb.","Find a blue herb.","Carry red and green herbs together.","Carry a healing item and an ink ribbon.","Carry handgun ammo.","Carry a shotgun or bow gun.","Find a magnum or grenade launcher.","Find a weapon upgrade part.","Carry a customized weapon.","Obtain a police station key.","Find a red jewel.","Find a red or blue key card.","Find a roll of film.","Obtain the valve handle.","Carry any chess plug.","Find the serpent, jaguar or eagle stone.","Obtain the gold cogwheel.","Find the manhole opener.","Obtain the main fuse.","Find the MO disk.","Control a character for 5 minutes in one session.","Control a character for 15 minutes in one session.","Collect 15 different items across both discs.","Collect 30 different items across both discs.","Find all three herb colors across both discs.","Play with 30 HP or less.","Collect all four police station keys.","Collect all herbs, mixtures and first aid spray.","Run for 2 minutes in one session.","Collect 50 different items across both discs.","Earn the other 49 trophies."};
    static string[] bindNames={"up","down","left","right","cross","circle","square","triangle","l1","r1","l2","r2","start","select","l3","r3"};
    static string[] defaults={"Up","Down","Left","Right","X","S","Z","A","Q","W","E","R","Return","Right Shift","T","Y"};
    string[] binds,editing;
    bool editor=false;
    int listening=-1;
    int[] snapshot;
    bool[] got=new bool[50];
    void Reload(){
        for(int j=0;j<50;++j)got[j]=File.Exists(file("Awards\\"+j.ToString("00")+".unlock"));
        binds=(string[])defaults.Clone();
        string ini=file(@"Leon\keybinds.ini");
        if(File.Exists(ini))foreach(var row in File.ReadLines(ini).SkipWhile(s=>s.Trim()!="[player1]").Skip(1).TakeWhile(s=>!s.StartsWith("["))){
            var a=row.Split('=');
            int j=Array.IndexOf(bindNames,a[0].Trim());if(a.Length==2&&j>=0)binds[j]=a[1].Trim();
        }
    }
    string[] Map(string[] lines){
        bool first=false;
        return lines.Select(row=>{
            if(row.StartsWith("["))first=row.Trim()=="[player1]";
            if(!first)return row;
            var a=row.Split('=');string k=a[0].Trim();
            int i=Array.IndexOf(bindNames,k.StartsWith("ls_")?k.Substring(3):k);
            if(i<0||a.Length!=2)return row;
            if(k.StartsWith("ls_") && !a[1].Trim().Equals(binds[i],StringComparison.OrdinalIgnoreCase))return row;
            return a[0]+"= "+editing[i];
        }).ToArray();
    }
    void Apply(){
#if !QA
        if(!binds.SequenceEqual(editing)){
            var paths=names.Select(n=>file(n+@"\keybinds.ini")).ToArray();
            try{
                foreach(string path in paths)if(!File.Exists(path))File.WriteAllLines(path,new[]{"[player1]"}.Concat(bindNames.Select((n,j)=>n+" = "+defaults[j])));
                var lines=paths.Select(path=>Map(File.ReadAllLines(path))).ToArray();
                for(int i=0;i<2;i++){
                    if(!File.Exists(paths[i]+".bak"))File.Copy(paths[i],paths[i]+".bak");
                    File.WriteAllLines(paths[i]+".tmp",lines[i]);
                }
                File.Replace(paths[0]+".tmp",paths[0],paths[0]+".prev");
                try{File.Replace(paths[1]+".tmp",paths[1],paths[1]+".prev");}
                catch{File.Copy(paths[0]+".prev",paths[0],true);throw;}
            }catch(Exception ex){Warn(ex.Message);return;}
        }
#endif
        if(snapshot!=null && settings[18]!=snapshot[18]){
            ClosePad();Environment.SetEnvironmentVariable("SDL_JOYSTICK_DIRECTINPUT",settings[18].ToString());
        }
        binds=editing;snapshot=null;Save();Page(0);
    }
    void SetKey(Keys k){
        if(k==Keys.Escape){listening=-1;Invalidate();return;}
        string key=null;
        if((k>=Keys.A&&k<=Keys.Z)||k==Keys.Left||k==Keys.Up||k==Keys.Right||k==Keys.Down||k==Keys.Space||k==Keys.Tab)key=k.ToString();
        if(k>=Keys.D0&&k<=Keys.D9)key=((int)k-(int)Keys.D0).ToString();
        if(k==Keys.Enter)key="Return";if(k==Keys.Back)key="Backspace";
        if(k==Keys.ShiftKey)key="Right Shift";if(k==Keys.ControlKey)key="Left Ctrl";
        if(key==null)return;
        int p=Array.FindIndex(editing,z=>z.Equals(key,StringComparison.OrdinalIgnoreCase));
        if(p>=0)editing[p]=editing[listening];
        editing[listening]=key;listening=-1;Invalidate();
    }
    void Act(int id,int x,int y,int w,string text,Action fn,bool primary=false){
        bool hot=Button(id,x,y,w,43,fn);
        Box(x,y,w,43,8,primary?hot?red:accent:hot?edge:card,primary?accent:edge);
        T(text,x,y-1,w,43,17,ink,true,1);
    }
    int sheet=0;
    const string grades="BBBBBBBBSGBBBBSSBBBBBBBBBSSSBBBBBSSSSSSBSSGSSSGGGP";
    void Book(int d){sheet=(sheet+d+10)%10;focus=-1;Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e){if(page==5)Book(e.Delta>0?-1:1);else base.OnMouseWheel(e);}
    void Awards(){
        int total=got.Count(t=>t);
        Color gold=C(0xFFCF78);
        Mono(total.ToString("00")+" / 50",35,111,132,41,22,gold);
        Box(162,129,367,7,3,edge);
        if(total>0)Box(162,129,367*total/50,7,3,gold);
        Switch(19,563,108,"Trophy sound",216);
        for(int j=0;j<5;j++){
            int id=sheet*5+j,y=165+j*78;char tier=grades[id];
            bool open=got[id],p=tier=='P';
            Color metal=p?C(0x76DDFF):tier=='G'?gold:tier=='S'?C(0xC4DAE7):C(0xF5B085);
            Color panel=p?C(0x102C3B):open?C(0x152D27):card;
            Box(34,y,748,69,10,panel,open||p?metal:edge);
            Box(50,y+13,43,43,21,bg,metal);
            Glyph(5,71,y+34,metal);
            Mono(p?"PLATINUM":tier=='G'?"GOLD":tier=='S'?"SILVER":"BRONZE",109,y+6,132,27,16,metal);
            Mono("#"+(id+1).ToString("00"),109,y+33,110,26,15,dim);
            L(223,y+15,223,y+54,edge);
            RightLabel(open?"Earned":p?"Final trophy":tier=='B'?"Easy":tier=='G'?"Hard":"Medium",231,y+5,119,57,16,open?mint:dim,true);
            T(medals[id],372,y+1,395,35,20,open?mint:p?metal:ink,true);
            T(tasks[id],372,y+33,400,29,15,dim);
            if(open){L(244,y+35,249,y+40,mint,2);L(249,y+40,260,y+25,mint,2);}
        }
        for(int i=0;i<10;i++){
            int j=i,x=34+i*75;
            bool hot=Button(600+i,x,566,69,42,delegate{sheet=j;Invalidate();});
            Box(x,566,69,42,8,i==sheet?accent:hot?edge:card,i==sheet?red:edge);
            T((i+1).ToString(),x,566,69,40,18,ink,true,1);
        }
    }
    void Mods(){
        int[] ix={20,22,23,24};
        string[] name={"AMD FidelityFX   /   RCAS","SweetFX   /   Vibrance","SweetFX   /   Curves","SweetFX   /   Technicolor 2"};
        string[] desc={"Sharpen fine detail while limiting bright halos around edges.","Lift muted colors without oversaturating vivid areas.","Adjust the contrast between shadows and highlights.","Apply a cinematic color grade with stronger color separation."};
        for(int i=0;i<4;i++){
            int y=122+103*i,k=ix[i];
            Box(34,y,748,93,11,card,settings[k]==1?C(0x3B695C):edge);
            T(name[i],54,y+8,466,38,20,ink,true);
            T(desc[i],52,y+46,706,32,17,dim);
            Switch(k,566,y+3,settings[k]==1?"Enabled":"Disabled",192);
        }
        Act(570,34,548,183,"Recommended",delegate{settings[20]=settings[22]=settings[23]=1;settings[24]=0;settings[11]=0;Save();Invalidate();},true);
        Act(572,228,548,121,"Cinema",delegate{settings[11]=0;settings[20]=settings[23]=settings[24]=1;settings[22]=0;Save();Invalidate();}); Act(571,360,548,122,"All off",delegate{foreach(int k in ix)settings[k]=0;Save();Invalidate();});
        RightLabel(settings[11]==0?ix.Sum(k=>settings[k])+" / 4 enabled at launch":"Requires OpenGL",490,547,285,46,16,settings[11]==0?mint:red,true);
    }
    void Advanced(){
        if(editor){
            for(int j=0;j<16;j++){
                int k=j,x=34+j%2*380,y=122+j/2*52;
                Act(500+j,x,y,366,bindNames[j].ToUpperInvariant()+"      /      "+(listening==j?"...":editing[j]),delegate{listening=k;Invalidate();},listening==j);
            }
            Act(520,34,557,167,"Done",delegate{editor=false;listening=-1;Invalidate();},true);
            Act(521,212,557,184,"Reset keys",delegate{editing=(string[])defaults.Clone();listening=-1;Invalidate();});
            RightLabel("Press a key or use Esc to cancel.",404,554,379,47,16,dim);
            return;
        }
        Box(34,120,748,215,12,card,edge);
        RightLabel("Renderer",549,131,212,43,19,ink,true);
        Seg(11,new[]{"OpenGL  ★","Software"},54,131,427,40);
        Switch(12,430,181,"Perspective correction",330);
        Switch(13,54,181,"FXAA",330);
        Switch(14,430,232,"PGXP geometry correction",330);
        Switch(15,54,232,"Frame interpolation",330);
        T(settings[11]==0?"Choose a target in Display. Use 3\u00d7 or higher for geometry correction.":"Software mode disables OpenGL effects, the inventory panel and animated trophies.",54,282,711,39,15,settings[11]==0?dim:red);
        Box(34,346,748,151,12,card,edge);
        Switch(16,430,350,"Wider stereo mix",330);
        Switch(17,54,350,"Skip movies automatically",330);
        Switch(18,430,397,"Legacy pads (DirectInput)",330);
        Switch(19,54,397,"Trophy sound",330);
        Switch(21,430,444,"Lighting and contrast",330);
        Switch(25,54,444,"Inventory panel (F10)",330);
        Act(400,34,508,366,"Edit keyboard bindings",delegate{editor=true;Invalidate();});
        Act(401,416,508,366,"Open save folder",Browse);
        Act(402,34,568,234,"Reset defaults",delegate{
            settings[25]=1;int[] def={0,1,1,1,1,0,0,0,1,1,1};for(int i=0;i<def.Length;i++)if(i!=9)settings[11+i]=def[i];
            editing=(string[])defaults.Clone();Invalidate();
        });
        Act(403,402,568,175,"Cancel",delegate{Page(0);});
        Act(404,587,568,195,"Save changes",Apply,true);
    }

    void Glass(){
        int target=hover>=0?hover:focus>=0?focus:page==0?30+settings[9]:page+10;
        if(target!=oldSelection){flash=crt?7:0;oldSelection=target;}
        if(!crt)return;
        Hit hit=hits.FirstOrDefault(v=>v.id==target);
        if(hit!=null){
            var r=hit.r;
            if(flash>0){
                var state=g.Save();g.SetClip(r,CombineMode.Intersect);
                int scan=r.Y+(7-flash)*r.Height/7;
                using(var brush=new SolidBrush(Color.FromArgb(flash*5,125,255,191)))g.FillRectangle(brush,r);
                L(r.Left,scan,r.Right,scan,Color.FromArgb(130,167,255,216),3);
                for(int j=0;j<6;j++){
                    int y=r.Y+((j*139+tick*17)%r.Height);
                    L(r.Left,y,r.Right,y,Color.FromArgb(62,j%2==0?mint:red),1);
                }
                g.Restore(state);
            }
            L(r.Left+2,r.Top+10,r.Left+2,r.Bottom-10,mint,3);
        }
        var aa=g.SmoothingMode;g.SmoothingMode=SmoothingMode.None;
        using(var scanPen=new Pen(Color.FromArgb(15,0,5,3),1))for(int y=1;y<H;y+=3)g.DrawLine(scanPen,0,y,W,y);
        using(var haze=new LinearGradientBrush(new Rectangle(0,0,TVW,TVH),Color.FromArgb(22,163,241,210),Color.FromArgb(1,30,83,71),78f))
            g.FillRectangle(haze,0,0,W,H);
        g.SmoothingMode=aa;
        for(int i=0;i<14;i++)Box(i,i,W-2*i,H-2*i,Math.Max(18,35-i),Color.Transparent,Color.FromArgb(70-i*4,0,0,0),2);
        L(69,4,730,4,Color.FromArgb(62,229,255,239),2);
    }

    protected override void OnPaint(PaintEventArgs e){
        hits.Clear();g=e.Graphics;g.ScaleTransform(zoom,zoom);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        Case();g.TranslateTransform(36,32);using(var mask=Round(0,0,W,H,35))g.SetClip(mask);
        using(var b=new SolidBrush(bg))g.FillRectangle(b,0,0,W,H);Rail();Title();
        switch(page){case 0:Home();break;case 1:Video();break;case 2:ControlsPage();break;case 3:Cheats();break;case 4:Help();break;case 5:Awards();break;case 6:Advanced();break;case 7:Mods();break;}
        L(34,627,782,627,edge);
        if(page==0){
            Mono("ENTER   /   "+names[settings[9]].ToUpperInvariant(),34,639,220,35,15,dim);
            RightLabel("Use \u2190 or \u2192 to choose. Press Enter or A to play.",290,636,494,39,16,dim);
        }else{
            bool hot=Button(99,34,636,157,42,delegate{Page(0);});
            Box(34,636,157,42,8,hot?red:accent);
            T("Back to Play",34,635,157,42,17,Color.White,true,1);
            RightLabel(page==6?"Leaving now discards unsaved changes.":page==5?"Use \u2190 or \u2192 or the mouse wheel to change pages.":page==2?"Hold Start or press Esc to return.":"Your settings are saved automatically.",269,635,512,42,16,dim);
        }
        foreach(var h in hits)if(h.id==focus)Box(h.r.X-2,h.r.Y-2,h.r.Width+4,h.r.Height+4,10,Color.Transparent,mint,2);
        Glass();
        Button(310,654,720,98,44,delegate{crt=!crt;Save();Invalidate();});
        Button(311,765,720,96,44,delegate{Page(page+1);});
        Button(312,906,720,136,44,delegate{Close();});
    }
    internal static int StartUI(bool play,bool showMenu){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        bool fresh;
#if QA
        using(var one=new System.Threading.Mutex(true,@"Local\RE2Studio_QA",out fresh)){
#else
        using(var one=new System.Threading.Mutex(true,@"Local\RE2_USA_SLUS00421",out fresh)){
#endif
            if(!fresh){MessageBox.Show("The launcher or game is already running.","RE2 USA");return 1;}
#if PORTABLE
            if(play && !showMenu && !DiscSetup.BothReady())return 3;
            if(!DiscSetup.Ensure())return 0;
#endif
            string dir=Find();if(dir==null)return 2;
            using(var app=new Studio(dir)){
#if QA
                app.StartPosition=FormStartPosition.Manual;app.Location=new Point(-32000,-32000);app.Opacity=0;
                app.Show();Application.DoEvents();app.pulse.Stop();
                for(int j=0;j<8;j++){app.CheckPad();System.Threading.Thread.Sleep(30);}
                Console.WriteLine("Attached: "+app.padName);
                for(int i=0;i<pages.Length;i++){
                    app.Page(i);app.oldSelection=i==0?30+app.settings[9]:i+10;app.flash=0;
                    using(var bmp=new Bitmap(TVW,TVH)){using(var gr=Graphics.FromImage(bmp))app.OnPaint(new PaintEventArgs(gr,new Rectangle(0,0,W,H)));bmp.Save("launcher-"+i+".png");}
                    if(app.hits.Select(h=>h.id).Distinct().Count()!=app.hits.Count)return 3;
                    if(i==1){
                        app.InvokeHit(104);app.InvokeHit(114);app.InvokeHit(142);app.InvokeHit(232);
                        if(app.Config(0).EnvironmentVariables["RE2_SCALE"]!="9"||app.Config(1).EnvironmentVariables["RE2_FPS"]!="144"||app.Config(0).EnvironmentVariables["RE2_FULL"]!="1")return 4;
                    }
                    if(i==2){
                        app.InvokeHit(160);app.InvokeHit(184);
                        if(app.Config(0).EnvironmentVariables["RE2_MOVE"]!="0"||app.Config(1).EnvironmentVariables["RE2_DEAD"]!="30")return 5;
                    }
                    if(i==5){
                        for(int k=0;k<10;k++){
                            app.InvokeHit(600+k);if(app.sheet!=k)return 11;
                            using(var b=new Bitmap(TVW,TVH)){using(var gr=Graphics.FromImage(b))app.OnPaint(new PaintEventArgs(gr,new Rectangle(0,0,W,H)));b.Save("trophies-"+k+".png");}
                        }
                        using(var b=new Bitmap(TVW,TVH)){using(var gr=Graphics.FromImage(b))app.OnPaint(new PaintEventArgs(gr,new Rectangle(0,0,W,H)));b.Save("platinum.png");}
                    }
                    if(i==7){
                        int a=int.Parse(app.Config(0).EnvironmentVariables["RE2_FX"]);app.InvokeHit(254);
                        if(int.Parse(app.Config(1).EnvironmentVariables["RE2_FX"])!=(a^8))return 12;
                        foreach(int mask in Enumerable.Range(0,16)){
                            int[] ix={20,22,23,24};
                            for(int j=0;j<4;j++)app.settings[ix[j]]=(mask>>j)&1;
                            foreach(int d in new[]{0,1})if(app.Config(d).EnvironmentVariables["RE2_FX"]!=mask.ToString())return 20;
                        }
                        foreach(int n in new[]{571,572,570}){
                            app.InvokeHit(n);
                            if(app.Config(0).EnvironmentVariables["RE2_FX"]!=(n==570?"7":n==572?"13":"0"))return 21;
                        }
                    }
                    if(i==6){
                        app.InvokeHit(241);app.InvokeHit(245);app.InvokeHit(246);app.InvokeHit(247);
                        var q=app.Config(0);
                        if(q.EnvironmentVariables["RE2_FPS"]!="60" || q.EnvironmentVariables["RE2_AUDIO"]!="1" || q.EnvironmentVariables["RE2_SKIP"]!="1")return 8;
                        app.InvokeHit(400);
                        using(var b=new Bitmap(TVW,TVH)){using(var gr=Graphics.FromImage(b))app.OnPaint(new PaintEventArgs(gr,new Rectangle(0,0,W,H)));b.Save("bindings.png");}
                        app.InvokeHit(500);app.SetKey(Keys.K);
                        if(!app.Map(new[]{"[player1]","up = Up"})[1].EndsWith("K"))return 9;
                        app.Page(0);if(app.settings[15]!=1)return 10;
                    }
                    if(i==3){
                        int prev=app.flags;app.InvokeHit(260);app.InvokeHit(261);app.InvokeHit(262);
                        if(app.flags!=(prev^7))return 6;
                    }
                }
                app.Close();
#else
                if(play && !showMenu){
                    app.Launch(app.settings[9],true);
                    if(app.game==null)return 4;
                    using(var process=app.game){
                        process.WaitForExit();
                        int result=process.ExitCode;
                        app.Note("Exit code "+result);
                        return result;
                    }
                }
                Application.Run(app);
#endif
            }
        }
        return 0;
    }
}
