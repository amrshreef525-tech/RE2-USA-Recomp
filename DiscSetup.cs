using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using System.Reflection;
[assembly:AssemblyVersion("1.0.2.0")]
[assembly:AssemblyCompany("Amr Shreef")]
[assembly:AssemblyProduct("RE2 USA Recomp")]
[assembly:AssemblyTitle("RE2 USA Launcher")]

sealed class DiscSetup : Form {
 static readonly string[] who={"Leon","Claire"}, ids={"SLUS_004.21","SLUS_005.92"};
 static readonly string[] trHash={"5295ccfe5b328a89fc71d59d0f21507d8e3d23fe4e5eee1c1dab5cd329c09cd5","c4faccd2869b5528b6cc39f36ab81464cfe0e5c541ec9179b4003fa1ffad894e"};
 static readonly string[] exeHash={"1cd618bc4390db4bd60735b0db1e91534f6134ede56fae454eb580be2aa686ef","2800c21f6a468cf030af75703b952062d8dc98c20753c8f8735558764f2f6814"};
 static string Base=AppDomain.CurrentDomain.BaseDirectory;
 static string NameOf(int i){return "Resident Evil 2 (USA) (Disc "+(i+1)+")";}
 static string Disc(int i){return Path.Combine(Base,"Discs",who[i]);}
 static string Track(int i,int j){return NameOf(i)+" (Track "+j+").bin";}
 static string Game(int i){return Path.Combine(Base,who[i],"RE2-"+who[i]+".exe");}
 static bool Imported(int i){
  return File.Exists(Path.Combine(Disc(i),NameOf(i)+".cue")) && File.Exists(Path.Combine(Disc(i),Track(i,1))) && File.Exists(Path.Combine(Disc(i),Track(i,2)));
 }
 static long TrackBytes(int i,int j){return j==2?37396800L:i==0?619490928L:627927552L;}
 static bool Ready(int i){
  if(!Imported(i)||!File.Exists(Game(i))||!File.Exists(Path.Combine(Base,who[i],"built-v102rc3.ok")))return false;
  return new FileInfo(Game(i)).Length>0 && new FileInfo(Path.Combine(Disc(i),NameOf(i)+".cue")).Length>0 &&
   new FileInfo(Path.Combine(Disc(i),Track(i,1))).Length==TrackBytes(i,1) &&
   new FileInfo(Path.Combine(Disc(i),Track(i,2))).Length==TrackBytes(i,2);
 }
 Label[] paths=new Label[2];Button[] pick=new Button[2];
 string[] src=new string[2]; Label status;ProgressBar progress; Button go;
 bool busy;
 Label TextAt(string s,int x,int y,int w,int h,float size,Color color){
  var l=new Label{Text=s,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,Font=new Font("Segoe UI",size,FontStyle.Regular),AutoEllipsis=true};
  Controls.Add(l);return l;
 }
 Button Btn(string s,int x,int y,int w,bool primary){
  var b=new Button{UseMnemonic=false,Text=s,Location=new Point(x,y),Size=new Size(w,40),FlatStyle=FlatStyle.Flat,BackColor=primary?Color.FromArgb(128,255,195):Color.FromArgb(32,60,55),ForeColor=primary?Color.Black:Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
 }
 DiscSetup(){
  Text="RE2 USA   /   First launch";StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(692,455);BackColor=Color.FromArgb(7,18,16);
  Color mint=Color.FromArgb(128,255,195),dim=Color.FromArgb(188,210,199);
  TextAt("RE2    /    USA     +     WINDOWS x64                                     AMR SHREEF    /    v1.0.2 RC2",30,20,635,24,10,mint);
  TextAt("Set up your discs",28,46,625,46,23,Color.White);
  TextAt("Choose each original US disc ZIP or its first BIN track. Keep Track 2 beside Track 1.\nSetup runs offline. Allow 3 GB of free space and a few minutes for the first build.",31,100,645,52,10.5f,dim);
  for(int j=0;j<2;j++){
   int i=j;int top=158+j*70;
   TextAt("0"+(i+1)+"    /    "+who[i].ToUpperInvariant()+"     "+(i==0?"SLUS-00421":"SLUS-00592"),31,top,470,24,11,mint);
   paths[i]=TextAt("",31,top+25,478,25,10,Color.White);
   pick[i]=Btn("Browse...",520,top,140,false);
   pick[i].Click+=delegate{Choose(i);};
  }
  progress=new ProgressBar{Location=new Point(34,302),Size=new Size(624,8),Maximum=200};Controls.Add(progress);
  status=TextAt("Only the original US edition is supported. Dual Shock and PAL discs use different code.",31,322,630,50,10,dim);
  go=Btn("Build & play",470,384,190,true);go.Click+=delegate{StartBuild();};AcceptButton=go;
  TextAt("Your disc files stay on this computer.",31,395,412,26,10,dim);
  FormClosing+=delegate(object a,FormClosingEventArgs b){if(busy)b.Cancel=true;};
  Search(Path.Combine(Base,"Discs"));Search(Base);RefreshPaths();
  if(Imported(0)&&Imported(1)){
   Text="RE2 USA   /   Update to v1.0.2 RC2";
   status.Text="Updating both campaigns from your installed discs. Your saves and awards stay in place.";
   go.Text="Rebuild & play";
   Shown+=delegate{StartBuild();};
  }
 }
 void Search(string folder){
  for(int i=0;i<2;i++)if(src[i]==null){
   foreach(string file in new[]{NameOf(i)+".zip",Track(i,1)})if(File.Exists(Path.Combine(folder,file))){src[i]=Path.Combine(folder,file);break;}
  }
 }
 void RefreshPaths(){
  for(int i=0;i<2;i++){
   pick[i].Enabled=!busy&&!Ready(i);
   paths[i].Text=Ready(i)?"Ready":src[i]!=null?Path.GetFileName(src[i]):Imported(i)?"Installed tracks":"Choose a ZIP or Track 1.bin";
  }
  go.Enabled=!busy&&Enumerable.Range(0,2).All(i=>src[i]!=null||Imported(i));
 }
 void Choose(int i){
  using(var file=new OpenFileDialog{Title="Disc "+(i+1)+" / "+who[i],Filter="Disc ZIP or Track 1|*.zip;*.bin",RestoreDirectory=true}){
   if(file.ShowDialog(this)!=DialogResult.OK)return;
   src[i]=file.FileName;Search(Path.GetDirectoryName(file.FileName));RefreshPaths();
  }
 }
 void StartBuild(){
  busy=true;RefreshPaths();
  var report=new Progress<Tuple<int,string>>(p=>{progress.Value=p.Item1;status.Text=p.Item2;});
  Task.Run(delegate{
   try{Install(src,(n,s)=>((IProgress<Tuple<int,string>>)report).Report(Tuple.Create(n,s)));
    BeginInvoke(new Action(delegate{busy=false;DialogResult=DialogResult.OK;Close();}));
   }catch(Exception err){BeginInvoke(new Action(delegate{busy=false;RefreshPaths();status.Text="Setup stopped. Check the files or try another writable folder.";MessageBox.Show(this,err.GetBaseException().Message,"RE2 USA / Setup",MessageBoxButtons.OK,MessageBoxIcon.Warning);}));}
  });
 }
 public static bool BothReady(){return Ready(0)&&Ready(1);}
 public static int Prepare(string[] args){
  Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
  bool fresh;
  using(var gate=new System.Threading.Mutex(true,@"Local\RE2_USA_SLUS00421",out fresh)){
   if(!fresh){Console.WriteLine("Close the game and launcher before setup.");return 1;}
   try{
    string[] paths=new string[2];
    foreach(string arg in args){
     if(arg=="--prepare")continue;
     int i=arg.StartsWith("--disc1=",StringComparison.Ordinal)?0:arg.StartsWith("--disc2=",StringComparison.Ordinal)?1:-1;
     if(i<0||paths[i]!=null)throw new ArgumentException("Expected --disc1=PATH and --disc2=PATH.");
     paths[i]=arg.Substring(8);
    }
    Cleanup();
    if(BothReady()){Console.WriteLine("progress 1 Already built");return 0;}
    Install(paths,(n,msg)=>Console.WriteLine("progress "+(n/200.0).ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+" "+msg));
    Console.WriteLine("progress 1 Ready");return 0;
   }catch(Exception e){Console.WriteLine(e.GetBaseException().Message);return 1;}
  }
 }
 static void Cleanup(){
  string parent=Path.Combine(Base,"Discs");
  if(!Directory.Exists(parent))return;
  foreach(string d in Directory.GetDirectories(parent,"Stage-*")){
   Guid id;
   if(!Guid.TryParseExact(Path.GetFileName(d).Substring(6),"N",out id)||(File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)continue;
   // Only clean files our own importer creates. Keep any other contents.
   for(int i=0;i<2;i++)foreach(string f in new[]{Track(i,1),Track(i,2),NameOf(i)+".cue"})File.Delete(Path.Combine(d,f));
   if(!Directory.EnumerateFileSystemEntries(d).Any())Directory.Delete(d);
  }
 }
 public static bool Ensure(){
  Cleanup();
  if(Ready(0)&&Ready(1))return true;
  using(var f=new DiscSetup())return f.ShowDialog()==DialogResult.OK;
 }
 static string Hash(string path){
  using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
 }
 static void Verify(int i,string dir,int j){
  var file=Path.Combine(dir,Track(i,j));
  if(new FileInfo(file).Length!=TrackBytes(i,j)||Hash(file)!=(j==1?trHash[i]:"ce5509fad13f6210656c9d29fb536b47abe5f824467177652c91b5c500470c77"))
   throw new InvalidDataException("Disc "+(i+1)+", track "+j+" does not match the original USA release. Please check the disc and edition.");
 }
 static void CopyTrack(Stream input,string dest,long size){
  using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write)){
   byte[] data=new byte[262144];int n;
   while((n=input.Read(data,0,data.Length))!=0){size-=n;if(size<0)throw new InvalidDataException("Unexpected track size.");output.Write(data,0,n);}
   if(size!=0)throw new InvalidDataException("Incomplete disc track.");
  }
 }
 static void Import(int i,string source){
  string parent=Directory.CreateDirectory(Path.Combine(Base,"Discs")).FullName;
  if(Imported(i)){Verify(i,Disc(i),1);Verify(i,Disc(i),2);return;}
  string tmp=Path.Combine(parent,"Stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
  try{
   if(String.IsNullOrWhiteSpace(source)||!File.Exists(source))throw new FileNotFoundException("Missing disc "+(i+1));
   if(source.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
    using(var z=ZipFile.OpenRead(source)){
     for(int j=1;j<=2;j++){
      long size=TrackBytes(i,j);
      var files=z.Entries.Where(e=>e.Name.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)&&e.Length==size).ToArray();
      if(files.Length!=1)throw new InvalidDataException("Disc "+(i+1)+" must contain the two original USA BIN tracks.");
      using(var data=files[0].Open())CopyTrack(data,Path.Combine(tmp,Track(i,j)),size);
     }
    }
   }else{
    if(source.EndsWith(".cue",StringComparison.OrdinalIgnoreCase)){
     if(new FileInfo(source).Length>65536)throw new InvalidDataException("CUE file too large.");
     var bins=File.ReadAllLines(source).Select(line=>System.Text.RegularExpressions.Regex.Match(line,@"^\s*FILE\s+""([^""]+\.bin)""\s+BINARY\s*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).Where(m=>m.Success).Select(m=>m.Groups[1].Value).ToArray();
     if(bins.Length!=2||bins.Any(n=>Path.GetFileName(n)!=n))throw new InvalidDataException("Choose a two-track USA CUE with its BIN files beside it.");
     for(int j=0;j<2;j++)File.Copy(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source)),bins[j]),Path.Combine(tmp,Track(i,j+1)));
    }else{
    var second=System.Text.RegularExpressions.Regex.Replace(source,@"(?i)track 1\)\.bin$","Track 2).bin");
    if(second==source||!File.Exists(second))throw new InvalidDataException("Choose the (Track 1).bin file with its matching (Track 2).bin alongside.");
    File.Copy(source,Path.Combine(tmp,Track(i,1)));File.Copy(second,Path.Combine(tmp,Track(i,2)));
    }
   }
   Verify(i,tmp,1);Verify(i,tmp,2);
   File.WriteAllText(Path.Combine(tmp,NameOf(i)+".cue"),"FILE \""+Track(i,1)+"\" BINARY\r\n  TRACK 01 MODE2/2352\r\n    INDEX 01 00:00:00\r\nFILE \""+Track(i,2)+"\" BINARY\r\n  TRACK 02 AUDIO\r\n    INDEX 00 00:00:00\r\n    INDEX 01 00:02:00\r\n",Encoding.ASCII);
   if(Directory.Exists(Disc(i)))throw new IOException("Move the incomplete folder to a safe location first. "+Disc(i));
   Directory.Move(tmp,Disc(i));
  }finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
 }
 static void Run(string cwd,string app,string args){
  var psi=new ProcessStartInfo(Path.Combine(Base,"Tools",app),args){UseShellExecute=false,WorkingDirectory=cwd,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
  using(var p=Process.Start(psi)){
   var stdout=p.StandardOutput.ReadToEndAsync();string err=p.StandardError.ReadToEnd();p.WaitForExit();
   if(p.ExitCode!=0){string msg=err+"\n"+stdout.Result;throw new Exception(app+" failed ("+p.ExitCode+").\n"+msg.Substring(0,Math.Min(msg.Length,1100)));}
  }
 }
 public static void Install(string[] sources,Action<int,string> report){
  for(int i=0;i<2;i++){
   if(Ready(i))continue;
   string dir=Path.Combine(Base,who[i]),prefix="Disc "+(i+1)+"  /  "+who[i]+"     ";
   report(100*i+1,prefix+"Checking your disc and importing both tracks...");
   try{Import(i,sources[i]);}
   catch(Exception ex){
    if(ex is InvalidDataException || ex is FileNotFoundException)
     throw new InvalidDataException("wrong-input disc"+(i+1)+" "+ex.Message);
    throw;
   }
   report(100*i+12,prefix+"Preparing the original executable...");
   string input=Directory.CreateDirectory(Path.Combine(dir,"input")).FullName;
   string exe=Path.Combine(input,ids[i]);
   using(var b=File.OpenRead(Path.Combine(Disc(i),Track(i,1))))
   using(var outFile=File.Create(exe)){
    byte[] block=new byte[2048];b.Position=i==0?618004488L:626441112L;
    for(int n=0;n<482;n++){if(b.Read(block,0,2048)!=2048)throw new EndOfStreamException();outFile.Write(block,0,2048);b.Position+=304;}
   }
   if(Hash(exe)!=exeHash[i])throw new InvalidDataException("The PS1 executable failed verification.");
   Run(dir,"psxrecomp-game.exe","--config profile.toml");
   string[] units=File.ReadAllLines(Path.Combine(dir,"link.rsp")).Where(x=>x.StartsWith("generated/")&&x.EndsWith(".c.obj")).ToArray();
   int done=0;
   Parallel.ForEach(units,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Math.Min(7,Environment.ProcessorCount-1))},target=>{
    Run(dir,"clang-22.exe","@compile.rsp "+target.Substring(0,target.Length-4)+" -o "+target);
    lock(units){done++;report(100*i+15+80*done/units.Length,prefix+"Building locally   "+done+" / "+units.Length);}
   });
   report(100*i+96,prefix+"Linking the Windows build...");
   string tmp=Path.Combine(dir,"RE2-"+who[i]+"-v102rc3.tmp");
   Run(dir,"clang-22.exe","@compile.rsp ../Source/dialog.c -o dialog.obj");
   Run(dir,"ld.lld.exe","@link.rsp dialog.obj -o "+Path.GetFileName(tmp));
   if(File.Exists(Game(i)))File.Replace(tmp,Game(i),null);
   else File.Move(tmp,Game(i));
   File.WriteAllText(Path.Combine(dir,"built-v102rc3.ok"),"1.0.2-rc3");
   foreach(string u in units){File.Delete(Path.Combine(dir,u));File.Delete(Path.Combine(dir,u.Substring(0,u.Length-4)));}
   File.Delete(exe);report(100*i+100,prefix+"Ready");
  }
  Directory.CreateDirectory(Path.Combine(Base,"Saves"));
 }
}

