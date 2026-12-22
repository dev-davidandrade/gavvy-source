using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
using D=System.Drawing;

public class Box {
 public string Title="Meus atalhos", Color="#192538";
 public double X,Y,W=360,H=246,Radius=18,Idle=5,Active=90;
 public bool Hide=true, Locked=false, Labels=true, Motion=true, Outline=true;
 public bool ClickOnly=false, Concealed;
 public int Badge=-1;
 public Guid Id=Guid.NewGuid();
 public double IconSize=36, TitleSize=15, Delay=280;
 public double TitleIdle=100, TitleActive=100;
 public int Mode=0;
 public int TitlePosition=0;
 public bool Leftward=false, Upward=false;
 public double Bar=164;
 public int DurationMs;
 public void Move(int from,int to){
  string path=Files[from];Files.RemoveAt(from);Files.Insert(to,path);
 }
 public Box Clone(){return (Box)MemberwiseClone();}
 public Box StyledLike(Box source){
  var copy=source.Clone();
  copy.Id=Id;copy.Concealed=Concealed;copy.Badge=Badge;copy.Title=Title;copy.Files=Files;
  copy.X=X;copy.Y=Y;copy.W=W;copy.H=H;
  return copy;
 }
 public List<string> Files=new List<string>();
 public int Add(IEnumerable<string> paths){
  int count=0;
  foreach(string src in paths){
   if(!File.Exists(src)&&!Directory.Exists(src))continue;
   try{
    string path=Store.Import(src);
    if(!Files.Contains(path,StringComparer.OrdinalIgnoreCase)){Files.Add(path);count++;}
   }catch(Exception e){MessageBox.Show("Não foi possível guardar o atalho. Manter o original.\n"+e.Message,Program.Product);}
  }
  return count;
 }
}
partial class Program {
 public static List<Box> boxes=new List<Box>();
 static List<PanelWindow> windows=new List<PanelWindow>();
#if STORE
 public const string Product="Gavvy", kernelPrefix=@"Local\Gavvy";
 static string folder;
#else
 public const string Product="Gavvy", kernelPrefix=@"Local\Gavvy";
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Gavvy");
#endif
 public static string DataFolder {get{return folder;}}
 static string config {get{return Path.Combine(folder,"caixas.xml");}}
 static XmlSerializer xml=new XmlSerializer(typeof(List<Box>));
 static F.NotifyIcon tray;
 static Application app;
 static System.Threading.Mutex mutex;
 static System.Threading.EventWaitHandle wake;
 static System.Threading.EventWaitHandle newBox;
 static bool warned;
 static void Load(){
  using(var file=File.OpenRead(config)) boxes=(List<Box>)xml.Deserialize(file);
 }
 public static void Save(){
  try{
   Directory.CreateDirectory(folder);
   using(var file=File.Create(config+".tmp")) xml.Serialize(file,boxes);
   if(File.Exists(config)) File.Replace(config+".tmp",config,config+".bak");
   else File.Move(config+".tmp",config);
   warned=false;RefreshCenter();
  }catch(Exception e){if(!warned){warned=true;MessageBox.Show("Não foi possível salvar as caixas.\n"+e.Message,Program.Product);}}
 }
 public static void Remove(PanelWindow w,Box b){
  if(MessageBox.Show("Excluir a caixa “"+b.Title+"”? Os arquivos originais serão mantidos.",Program.Product,MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
  windows.Remove(w);boxes.Remove(b);w.Close();Save();
  if(windows.Count==0&&tray!=null) tray.ShowBalloonTip(3500,Program.Product,"Abrir a central para criar uma gaveta.",F.ToolTipIcon.Info);
 }
 static PanelWindow Open(Box b){
  if(b.Badge<0)b.Badge=windows.Count%6;
  var w=new PanelWindow(b);windows.Add(w);
  if(b.Concealed)w.Opacity=0;
  w.Show();w.Bottom();
  if(b.Concealed){w.Hide();w.Opacity=1;}
  return w;
 }
 public static void SaveStyle(Box original,Box style,bool all){
  int index=boxes.IndexOf(original);
  boxes[index]=style;
  if(all)for(int i=0;i<boxes.Count;i++){
   if(i==index)continue;
   boxes[i]=boxes[i].StyledLike(style);
   windows[i].ApplyStyle(boxes[i]);
  }
  Save();
 }
 public static void Create(){
  var a=SystemParameters.WorkArea;
  var b=new Box{X=a.Right-400,Y=a.Top+60};
  if(defaultStyle!=null)b=b.StyledLike(defaultStyle);
  for(int i=0;i<80 && boxes.Any(o=>Math.Abs(o.X-b.X)<340&&Math.Abs(o.Y-b.Y)<230);i++){
   b.Y+=266;if(b.Y+250>a.Bottom){b.Y=a.Top+60;b.X-=380;}
   if(b.X<a.Left){b.X=a.Right-440;b.Y=a.Top+100;break;}
  }
  boxes.Add(b);var w=Open(b);Save();w.Peek();
 }
 static void OnUI(Action a){app.Dispatcher.BeginInvoke(a);}
 [STAThread] static void Main(string[] args){
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  if(args.Contains("--test")||args.Contains("--preview")){
   try{RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;if(args.Contains("--preview"))PreviewCenter();else Test();}catch(Exception e){
    if(Directory.Exists(folder))File.WriteAllText(Path.Combine(folder,"test-error.txt"),e.ToString());
    Environment.Exit(1);
   }
   return;
  }
#if STORE
  if(!CheckPackage())return;
#endif
  bool createRequested=args.Contains("--new-box");
  AppDomain.CurrentDomain.UnhandledException+=(s,e)=>{try{File.AppendAllText(Path.Combine(folder,"erro.log"),DateTime.Now+" "+e.ExceptionObject+Environment.NewLine);}catch{}};

  bool first;
  try{
  mutex=new System.Threading.Mutex(true,kernelPrefix+"Desktop",out first);
  wake=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,kernelPrefix+"Reveal");
  newBox=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,kernelPrefix+"NewBox");
  if(!first){(createRequested?newBox:wake).Set();return;}
  }catch(UnauthorizedAccessException){MessageBox.Show("O "+Program.Product+" já está aberto em outro nível de permissão. Usar o ícone perto do relógio.",Program.Product);return;}
#if STORE
  try{PrepareProfile(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));}
  catch(Exception e){MessageBox.Show("Falha ao preparar as gavetas.\n"+e.Message,Product);return;}
#else
  try{ImportPrevious();}
  catch(Exception e){MessageBox.Show("Falha ao importar o perfil anterior.\n"+e.Message,Product);return;}
  if(!BeginUpdates(args))return;
#endif
  LoadCenterPreferences();
  bool existing=File.Exists(config);
  if(existing)try{Load();}catch(Exception e){MessageBox.Show("Não foi possível abrir "+config+"\n"+e.Message,Program.Product);return;}
  if(!MigrateShortcuts())return;
  RunDesktop(existing,createRequested);
 }
#if !STORE
 static void ImportPrevious(){
  string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  if(folder!=Path.Combine(local,Product)||File.Exists(config))return;
  string old=Path.Combine(local,"Nicho");
  if(!File.Exists(Path.Combine(old,"caixas.xml")))return;
  Directory.CreateDirectory(folder);
  // Commit the layout last. MigrateShortcuts copies each referenced .lnk and .url.
  foreach(string file in new[]{"central.xml",@"Atualizacoes\off",@"Atualizacoes\next","caixas.xml"}){
   string source=Path.Combine(old,file),dest=Path.Combine(folder,file);
   if(!File.Exists(source)||File.Exists(dest))continue;
   Directory.CreateDirectory(Path.GetDirectoryName(dest));
   string temp=dest+"."+Guid.NewGuid().ToString("N");
   File.Copy(source,temp);File.Move(temp,dest);
  }
 }
#endif
 static bool MigrateShortcuts(){
  bool migrated=false;
  foreach(var box in boxes)for(int i=0;i<box.Files.Count;i++){
   string src=box.Files[i];
   try{string copy=Store.Import(src);if(copy!=src){box.Files[i]=copy;migrated=true;}}
   catch(Exception e){MessageBox.Show("Manter o original de "+src+"\n"+e.Message,Program.Product);}
  }
  if(migrated){
   try{
    string backups=Directory.CreateDirectory(Path.Combine(folder,"Backups")).FullName;
    File.Copy(config,Path.Combine(backups,"antes-migracao-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".xml"));
   }catch(Exception e){MessageBox.Show("Não foi possível criar o backup. Os dados originais foram mantidos.\n"+e.Message,Program.Product);return false;}
   Save();
   if(warned)return false;
  }
  return true;
 }
 static void RunDesktop(bool existing,bool createRequested){
  var menu=new F.ContextMenuStrip();
  menu.Items.Add("Abrir "+Program.Product,null,delegate{OnUI(delegate{ShowCenter();});});
  menu.Items.Add("Criar gaveta",null,delegate{OnUI(Create);});
  menu.Items.Add("Mostrar todas as gavetas",null,delegate{OnUI(ShowAll);});
  menu.Items.Add("Travar todas as gavetas",null,delegate{OnUI(delegate{LockAll(true);});});
  menu.Items.Add("Abrir configurações",null,delegate{OnUI(delegate{ShowCenter(2);});});
  menu.Items.Add("Trazer caixas ao monitor principal",null,delegate{OnUI(delegate{
   int i=0;foreach(var w in windows)w.Recover(i++);
   Save();
  });});
  Startup.Add(menu);
#if !STORE
  MaintenanceMenu(menu);
#endif
  menu.Items.Add("Sair",null,delegate{OnUI(delegate{Save();app.Shutdown();});});
  tray=new F.NotifyIcon{Icon=D.Icon.ExtractAssociatedIcon(F.Application.ExecutablePath),Text=Program.Product+" • Abrir central",ContextMenuStrip=menu,Visible=true};
  tray.MouseClick+=delegate(object sender,F.MouseEventArgs e){if(e.Button==F.MouseButtons.Left)OnUI(TrayAction);};
  foreach(var b in boxes)Open(b);
  if(!existing||createRequested)Create();
  if(!createRequested
#if !STORE
     &&trial==null
#endif
     &&!Environment.GetCommandLineArgs().Contains("--startup"))ShowCenter();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
  timer.Tick+=delegate{
#if !STORE
   HandleUpdateExit();
#endif
   if(wake.WaitOne(0)) ShowCenter();
   if(newBox.WaitOne(0)) Create();
   foreach(var w in windows.ToArray())w.Tick();
  };timer.Start();
  app.SessionEnding+=delegate{Save();};
  var hook=SetWinEventHook(3,3,IntPtr.Zero,OnForeground,0,0,2);
  try{app.Run();
#if !STORE
   FinishUpdates();
#endif
  }finally{if(hook!=IntPtr.Zero)UnhookWinEvent(hook);tray.Dispose();mutex.ReleaseMutex();}
 }
 static void Test(){
  folder=Path.Combine(Path.GetTempPath(),"Gavvy-"+Guid.NewGuid());
#if STORE
  CheckImport();
#endif
  PanelWindow.CheckScreens();
  var b=new Box{Title="Música & ação",X=60,Y=60};
  Store.Check(folder);
  string exe=F.Application.ExecutablePath;
  if(b.Add(new[]{exe,exe,Path.GetDirectoryName(exe),"inexistente"})!=2)throw new Exception("add");
  boxes.Add(b);Save();b.Move(0,1);b.Radius=28;Save();Load();if(boxes[0].Files[1]!=exe)throw new Exception("persist order");
  if(boxes[0].Files.Count!=2||boxes[0].Title!=b.Title||boxes[0].Radius!=28)throw new Exception("save");
  var other=new Box{Title="Outra",X=400,Y=70,W=142,H=436,Color="#334455"};
  other.Files.Add(exe);boxes.Add(other);
  var w=Open(boxes[0]);var second=Open(other);
  w.CheckDesktopOrder(second);
  TestCenter();
  w.Peek();w.UpdateLayout();w.Tick();w.Check();
  if(boxes[1]!=other||other.Color!="#334455")throw new Exception("single save");
  var style=boxes[0].Clone();style.Mode=2;style.TitlePosition=1;style.Locked=true;style.Delay=640;style.ClickOnly=true;
  SaveStyle(boxes[0],style,true);Load();
  var target=boxes[1];
  if(target.Color!=style.Color||target.Mode!=2||target.TitlePosition!=1||!target.Locked||target.Delay!=640||!target.ClickOnly||
     target.Title!=other.Title||target.X!=other.X||target.Y!=other.Y||target.W!=142||target.H!=436||
     target.Files.Count!=1||target.Files[0]!=exe)throw new Exception("apply all");
  // A save during a temporary fallback must not persist the on-screen offset.
  target.X=-50000;
  var absent=Open(target);
  absent.Peek();absent.UpdateLayout();Save();Load();
  if(absent.Left<=-49000||boxes[1].X!=-50000)throw new Exception("temporary monitor fallback");
  absent.Close();second.Close();w.Close();
  string original=Path.Combine(folder,"Atalho antigo.url");
  File.WriteAllText(original,"[InternetShortcut]\r\nURL=https://example.com/");
  boxes[0].Files.Add(original);Save();
  if(!MigrateShortcuts())throw new Exception("migration");
  Load();
  var moved=boxes[0].Files.Last();
  if(!File.Exists(original)||!moved.StartsWith(Path.Combine(folder,"Atalhos")+Path.DirectorySeparatorChar)||File.ReadAllText(moved)!=File.ReadAllText(original))throw new Exception("shortcut copy");
  File.Delete(original);
  if(!MigrateShortcuts()||Directory.GetFiles(Path.Combine(folder,"Backups")).Length!=1||!File.Exists(moved))throw new Exception("migration repeat");
  File.Delete(moved);Directory.Delete(Path.GetDirectoryName(moved));Directory.Delete(Path.Combine(folder,"Atalhos"));
  File.Delete(Directory.GetFiles(Path.Combine(folder,"Backups")).Single());Directory.Delete(Path.Combine(folder,"Backups"));
  foreach(string png in Directory.GetFiles(folder,"*.png"))File.Delete(png);
  File.Delete(config);File.Delete(config+".bak");Directory.Delete(folder);
  Environment.Exit(0);
 }
}
partial class PanelWindow:Window {
 Box b;
 Border surface=new Border();
 Grid content=new Grid();
 TextBlock caption=new TextBlock();
 WrapPanel tiles=new WrapPanel();
 TextBlock empty=new TextBlock{Text="Arrastar arquivos ou pastas para cá\nou clicar em + para escolher",TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=14,LineHeight=23,Opacity=.85};
 DockPanel header=new DockPanel{Background=Brushes.Transparent};
 ScrollViewer scroll;
 bool resizing,external;
 IntPtr hwnd;
 DateTime until;
 bool shown,editing,dragging,headerPressed;
 Point start;
 double ox,oy;
 ContextMenu popup;
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int mode);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string file,uint attr,out Info info,uint size,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
 static extern uint ExtractIconEx(string path,int index,out IntPtr large,IntPtr small,uint count);
 class IconRequest {
  public string File;
  public int Index;
  public Image Target;
  public bool Running;
 }
 readonly List<IconRequest> pendingIcons=new List<IconRequest>();
 readonly Dictionary<string,ImageSource> resolvedIcons=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
 DateTime nextIconRetry;
 static IconRequest ReadIconRequest(string path,Image target){
  if(!path.EndsWith(".url",StringComparison.OrdinalIgnoreCase))return null;
  try{
   if(new FileInfo(path).Length>65536)return null;
   string file=null;int index=0;bool section=false;
   foreach(string line in File.ReadLines(path,System.Text.Encoding.Default)){
    string entry=line.Trim();
    if(entry.StartsWith("[")){section=entry.Equals("[InternetShortcut]",StringComparison.OrdinalIgnoreCase);continue;}
    if(!section)continue;
    int split=entry.IndexOf('=');
    if(split<1)continue;
    string key=entry.Substring(0,split).Trim(),value=entry.Substring(split+1).Trim();
    if(key.Equals("IconFile",StringComparison.OrdinalIgnoreCase))file=Environment.ExpandEnvironmentVariables(value.Trim('"'));
    if(key.Equals("IconIndex",StringComparison.OrdinalIgnoreCase))int.TryParse(value,out index);
   }
   // Only read local resource files. Never follow a URL or a UNC icon path.
   if(string.IsNullOrEmpty(file)||file.Length<4||!char.IsLetter(file[0])||file[1]!=':'||file[2]!='\\')return null;
   if(!new[]{".exe",".ico",".dll",".icl"}.Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase))return null;
   return new IconRequest{File=file,Index=index,Target=target};
  }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(ArgumentException){return null;}
 }
 static ImageSource ExtractResource(IconRequest r){
  IntPtr handle=IntPtr.Zero;
  try{
   if(new DriveInfo(r.File.Substring(0,3)).DriveType==DriveType.Network||!File.Exists(r.File))return null;
   if(ExtractIconEx(r.File,r.Index,out handle,IntPtr.Zero,1)!=1||handle==IntPtr.Zero)return null;
   var result=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
   result.Freeze();return result;
  }catch(Exception){return null;}
  finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
 }
 static string IconKey(IconRequest r){return r.File+"|"+r.Index;}
 void RetryIcons(){
  if(pendingIcons.Count==0||DateTime.UtcNow<nextIconRetry)return;
  nextIconRetry=DateTime.UtcNow.AddSeconds(30);
  foreach(var request in pendingIcons){
   if(request.Running)continue;
   request.Running=true;
   System.Threading.ThreadPool.QueueUserWorkItem(delegate{
    var icon=ExtractResource(request);
    Dispatcher.BeginInvoke(new Action(delegate{
     request.Running=false;
     if(icon==null||!pendingIcons.Remove(request))return;
     resolvedIcons[IconKey(request)]=icon;
     request.Target.Source=icon;
    }));
   });
  }
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Info{
  public IntPtr icon;public int index;public uint attributes;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;
 }
 public void CheckDesktopOrder(PanelWindow other){
  var normal=new Window{ShowActivated=false,ShowInTaskbar=false,Width=80,Height=60,WindowStyle=WindowStyle.None};
  normal.Show();
  try{
   var appWindow=new WindowInteropHelper(normal).Handle;
   var focus=GetForegroundWindow();
   if(!SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,0x13)||!Above(hwnd,appWindow))throw new Exception("raise test drawer");
   RestoreDesktop();other.RestoreDesktop();
   if(!Above(appWindow,hwnd)||!Above(hwnd,Desktop())||!Above(appWindow,other.hwnd))throw new Exception("desktop order");
   var last=GetWindow(Desktop(),3);
   RestoreDesktop();other.RestoreDesktop();
   if(GetWindow(Desktop(),3)!=last||GetForegroundWindow()!=focus)throw new Exception("unstable desktop order or focus");
   // Drain earlier callbacks before simulating a raise during resize.
   Dispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));
   resizing=true;
   try{
    if(!SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,0x13))throw new Exception("raise during resize");
    Dispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));
    if(!Above(appWindow,hwnd)||!Above(hwnd,Desktop()))throw new Exception("resize order");
   }finally{resizing=false;}
  }finally{normal.Close();}
 }
 static bool Above(IntPtr first,IntPtr second){
  var h=first;
  for(int i=0;i<4096&&h!=IntPtr.Zero;i++){
   h=GetWindow(h,2);
   if(h==second)return true;
  }
  return false;
 }
 public void Check(){
  ShowWindow(hwnd,0);RestoreDesktop();if(!IsWindowVisible(hwnd))throw new Exception("restore");if(tiles.Children.Count!=2||caption.Text!=b.Title)throw new Exception("layout");
  Display(false,true);
  UpdateLayout();Capture((FrameworkElement)Content,"gaveta.png");if(Height!=46||caption.Opacity!=1)throw new Exception("drawer");
  Display(true,true);UpdateLayout();
  if(Height!=b.H)throw new Exception("height");
  var render=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
  render.Render(this);
  var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
  png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(render));
  using(var file=File.Create(Path.Combine(Program.DataFolder,"teste.png")))png.Save(file);
  Menu();popup.UpdateLayout();Capture(popup,"menu-caixa.png");CheckDismiss();
  ShortcutMenu(b.Files[0]);popup.UpdateLayout();Capture(popup,"menu-atalho.png");CheckDismiss();
  CheckSorting();CheckExpansion();CheckLateIcon();CheckClickMode();
  var original=b;b=b.Clone();b.TitleIdle=0;b.TitleActive=65;
  Display(false,true);
  if(caption.Opacity!=0||surface.Opacity!=b.Idle/100)throw new Exception("idle title");
  Display(true,true);
  if(caption.Opacity!=.65||surface.Opacity!=b.Active/100)throw new Exception("active title");
  b=original;StyleBox();
  for(testExit=0;testExit<3;testExit++){
   Settings();
   if(editing||until>DateTime.UtcNow||shown!=PointerOverDrawer())throw new Exception("settings hover");
  }
 }
 void CheckClickMode(){
  var saved=b;b=b.Clone();b.Motion=false;b.Hide=true;b.ClickOnly=true;
  foreach(bool locked in new[]{false,true})foreach(int mode in new[]{0,1,2}){
   b.Mode=mode;b.Locked=locked;b.Leftward=true;b.Upward=true;
   StyleBox();Display(false,true);
   EnterDrawer();Peek();if(shown)throw new Exception("click hover");
   BeginHeader(new Point());EndHeader(true);
   until=DateTime.MinValue;Tick();
   if(!shown||Height!=b.H||Width!=b.W)throw new Exception("click open");
   BeginHeader(new Point());EndHeader(true);EnterDrawer();
   if(shown)throw new Exception("click close");
   double x=b.X,y=b.Y,left=Left,top=Top;
   BeginHeader(new Point());MoveHeader(new Vector(24,12));EndHeader(true);
   double dx=locked?0:24,dy=locked?0:12;
   if(shown||b.X!=x+dx||b.Y!=y+dy||Left!=left+dx||Top!=top+dy)throw new Exception("click drag");
   BeginHeader(new Point());EndHeader(false);
   if(shown)throw new Exception("cancel capture");
  }
  b.ClickOnly=false;EnterDrawer();if(!shown)throw new Exception("hover");
  b.Hide=false;Display(false,true);if(Height!=b.H||Width!=b.W)throw new Exception("always open");
  b=saved;StyleBox();
 }
 void CheckLateIcon(){
  var saved=b;
  string exe=Path.Combine(Program.DataFolder,"late.exe"),url=Path.Combine(Program.DataFolder,"late.url");
  File.WriteAllText(url,"[InternetShortcut]\r\nURL=https://example.com/\r\nIconFile="+exe+"\r\nIconIndex=0",System.Text.Encoding.Unicode);
  b=b.Clone();b.Files=new List<string>{url};RefreshTiles();
  Action wait=delegate{
   var timeout=DateTime.UtcNow.AddSeconds(5);
   while(pendingIcons.Any(r=>r.Running)&&DateTime.UtcNow<timeout){
    Dispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));
    System.Threading.Thread.Sleep(5);
   }
  };
  wait();
  if(pendingIcons.Count!=1||pendingIcons[0].Running)throw new Exception("missing icon");
  File.Copy(F.Application.ExecutablePath,exe);
  bool handled=false;
  Hook(hwnd,0x219,new IntPtr(0x8000),IntPtr.Zero,ref handled);
  if(nextIconRetry>DateTime.UtcNow.AddSeconds(2))throw new Exception("arrival");
  nextIconRetry=DateTime.MinValue;RetryIcons();wait();
  if(pendingIcons.Count!=0||resolvedIcons.Count!=1)throw new Exception("retry");
  RefreshTiles();if(pendingIcons.Count!=0)throw new Exception("cache");
  b=saved;RefreshTiles();File.Delete(exe);File.Delete(url);
 }
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p,IntPtr c,string cls,string title);
 static IntPtr desktop;
 static readonly HashSet<IntPtr> drawers=new HashSet<IntPtr>();
 int ticks;
 static IntPtr Desktop(){
  if(desktop!=IntPtr.Zero&&IsWindowVisible(desktop)&&FindWindowEx(desktop,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return desktop;
  for(var h=GetWindow(GetShellWindow(),0);h!=IntPtr.Zero;h=GetWindow(h,2))
   if(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)return desktop=h;
  return desktop=GetShellWindow();
 }
 public void Bottom(){
  var d=Desktop();
  if(d==IntPtr.Zero||hwnd==IntPtr.Zero)return;
  // Keep the drawers together immediately above Explorer. Never rotate a
  // correctly placed group when the periodic check visits each drawer.
  var before=GetWindow(d,3); // GW_HWNDPREV
  var cursor=before;
  for(int i=0;i<drawers.Count&&drawers.Contains(cursor);i++){
   if(cursor==hwnd)return;
   cursor=GetWindow(cursor,3);
  }
  if(before!=IntPtr.Zero)SetWindowPos(hwnd,before,0,0,0,0,0x13);
 }
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(D.Point point);
 bool PointerOverDrawer(){return hwnd!=IntPtr.Zero&&WindowFromPoint(F.Cursor.Position)==hwnd;}
 public void Tick(){
  if(checkDisplayAt.HasValue&&DateTime.UtcNow>=checkDisplayAt.Value&&!editing&&!headerPressed&&!resizing&&!external&&moving==null){
   checkDisplayAt=null;Reposition();
  }
  if(pendingIcons.Count!=0)RetryIcons();
  if(++ticks%3==0)RestoreDesktop();
  if(moving!=null)return;
  if(external){
   var p=F.Cursor.Position;
   var local=PointFromScreen(new Point(p.X,p.Y));
   if((F.Control.MouseButtons&(F.MouseButtons.Left|F.MouseButtons.Right))!=0&&local.X>=-3&&local.Y>=-3&&local.X<=ActualWidth+3&&local.Y<=ActualHeight+3)return;
   external=false;until=DateTime.UtcNow.AddMilliseconds(b.Delay);
  }
  if(!b.ClickOnly&&shown&&!headerPressed&&!editing&&!resizing&&!(popup!=null&&popup.IsOpen)&&DateTime.UtcNow>until&&!PointerOverDrawer())Display(false);
 }
 void EnterDrawer(){if(!editing&&!b.ClickOnly)Display(true);}
 public void Peek(){if(b.Concealed)return;if(!IsWindowVisible(hwnd)||IsIconic(hwnd))ShowWindow(hwnd,4);if(b.ClickOnly)return;until=DateTime.UtcNow.AddSeconds(5);Display(true);}
 // Keep display adjustments out of the serialized expanded rectangle.
 Vector screenOffset;
 DateTime? checkDisplayAt;
 static Vector OffsetFor(Box box,Rect[] areas){
  var origin=new Point(box.X,box.Y);
  var best=new Vector();
  double distance=double.PositiveInfinity;
  foreach(var area in areas){
   // Prefer the closest usable screen, including monitors with negative origins.
   double x=Math.Max(area.Left,Math.Min(box.X,area.Right-box.W));
   double y=Math.Max(area.Top,Math.Min(box.Y,area.Bottom-box.H));
   if(box.Leftward&&box.W>area.Width)x=area.Right-box.W;
   if(box.Upward&&box.H>area.Height)y=area.Bottom-box.H;
   var delta=new Point(x,y)-origin;
   if(delta.LengthSquared<distance){best=delta;distance=delta.LengthSquared;}
  }
  return best;
 }
 void Reposition(){
  var source=PresentationSource.FromVisual(this);
  if(source==null)return;
  var m=source.CompositionTarget.TransformFromDevice;
  var areas=F.Screen.AllScreens.Select(s=>s.WorkingArea).Where(r=>r.Width>0&&r.Height>0)
   .Select(r=>Rect.Transform(new Rect(r.X,r.Y,r.Width,r.Height),m)).ToArray();
  screenOffset=OffsetFor(b,areas);
  Expand(shown||!b.Hide,true);
 }
 public static void CheckScreens(){
  var main=new Rect(0,0,2560,1392);
  var small=new Rect(0,0,1920,1032);
  var left=new Rect(-1920,0,1920,1032);
  var game=new Box{X=2209,Y=10,W=340,H=148,Leftward=true};
  var bottom=new Box{X=9,Y=1237,W=960,H=148};
  var extra=new Box{X=-600,Y=60};
  if(OffsetFor(game,new[]{small})!=new Vector(-629,0)||
     OffsetFor(bottom,new[]{small})!=new Vector(0,-353)||
     OffsetFor(extra,new[]{main})!=new Vector(600,0)||
     OffsetFor(extra,new[]{main,left})!=new Vector()||
     OffsetFor(game,new[]{main,left})!=new Vector()||
     OffsetFor(game,new[]{main})!=new Vector()||OffsetFor(bottom,new[]{main})!=new Vector())
   throw new Exception("monitor layout");
 }
 public void Recover(int i){
  var a=SystemParameters.WorkArea;
  int cols=Math.Max(1,(int)((a.Width-60)/380));
  b.X=a.Left+36+(i%cols)*380;
  b.Y=a.Top+48+((i/cols)*270)%Math.Max(60,(int)a.Height-100);
  screenOffset=new Vector();Expand(shown||!b.Hide,true);Peek();
 }
 void BeginHeader(Point screen){
  headerPressed=true;dragging=false;start=screen;ox=b.X+screenOffset.X;oy=b.Y+screenOffset.Y;
 }
 void MoveHeader(Vector delta){
  if(!headerPressed)return;
  if(!dragging&&Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
  dragging=true;
  if(b.Locked)return;
  // Move the expanded rectangle, even when the visible bar is anchored on the right or bottom.
  screenOffset=new Vector();b.X=ox+delta.X;b.Y=oy+delta.Y;
  Expand(shown||!b.Hide,true);
 }
 void EndHeader(bool released){
  if(!headerPressed)return;
  bool moved=dragging;
  headerPressed=dragging=false;
  if(moved&&!b.Locked){Program.Save();Bottom();}
  if(!moved&&released&&b.ClickOnly)Display(!shown);
 }
 public PanelWindow(Box box){
  b=box;WindowStyle=WindowStyle.None;AllowsTransparency=true;ShowInTaskbar=false;ShowActivated=false;ResizeMode=ResizeMode.NoResize;
  Background=new SolidColorBrush(Color.FromArgb(1,0,0,0));WindowStartupLocation=WindowStartupLocation.Manual;
  Width=b.W;Height=b.H;Left=b.X;Top=b.Y;MinWidth=46;MinHeight=46;
  SourceInitialized+=delegate{
   hwnd=new WindowInteropHelper(this).Handle;
   drawers.Add(hwnd);
   Closed+=delegate{drawers.Remove(hwnd);hwnd=IntPtr.Zero;};
   SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x08000080);
   HwndSource.FromHwnd(hwnd).AddHook(Hook);
   Reposition();
   checkDisplayAt=DateTime.UtcNow.AddSeconds(3);
  };
  FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./fonts/#Poppins, Segoe UI");var root=new Grid{ClipToBounds=true};Content=root;root.Children.Add(surface);root.Children.Add(content);
  content.Children.Add(header);
  var more=ButtonFor("⋯","Opções da caixa",Menu);
  var plus=ButtonFor("+","Adicionar arquivos",Pick);
  actions.Children.Add(plus);actions.Children.Add(more);header.Children.Add(actions);
  caption.FontSize=15;caption.FontWeight=FontWeights.SemiBold;caption.VerticalAlignment=VerticalAlignment.Center;caption.Margin=new Thickness(8,0,0,0);caption.TextTrimming=TextTrimming.CharacterEllipsis;
  header.Children.Add(caption);
  caption.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=5,ShadowDepth=1,Opacity=.72};
  header.MouseLeftButtonDown+=(s,e)=>{
   if(editing||(b.Locked&&!b.ClickOnly))return;
   if(header.CaptureMouse()){BeginHeader(PointToScreen(e.GetPosition(this)));e.Handled=true;}
  };
  header.MouseMove+=(s,e)=>{
   if(!headerPressed)return;
   var delta=PointToScreen(e.GetPosition(this))-start;
   var transform=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
   MoveHeader(transform.Transform(delta));
  };
  header.MouseLeftButtonUp+=(s,e)=>{
   if(!headerPressed)return;
   EndHeader(new Rect(header.RenderSize).Contains(e.GetPosition(header)));
   header.ReleaseMouseCapture();e.Handled=true;
  };
  header.LostMouseCapture+=delegate{EndHeader(false);};
  scroll=new ScrollViewer{Margin=new Thickness(0,4,0,10),Content=tiles,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  Grid.SetRow(scroll,1);Grid.SetRow(empty,1);content.Children.Add(scroll);content.Children.Add(empty);
  Edges(root);
  MouseEnter+=delegate{EnterDrawer();};
  MouseLeave+=delegate{if(!external)until=DateTime.UtcNow.AddMilliseconds(b.Delay);};
  MouseRightButtonUp+=delegate{Menu();};
  AllowDrop=true;
  PreviewDragEnter+=DragFiles;
  PreviewDragOver+=DragFiles;
  PreviewDrop+=(s,e)=>{external=false;until=DateTime.UtcNow.AddMilliseconds(800);e.Handled=true;if(e.Data.GetDataPresent(DataFormats.FileDrop)){
   e.Effects=(e.AllowedEffects&DragDropEffects.Link)!=0?DragDropEffects.Link:e.AllowedEffects&DragDropEffects.Copy;
   if(e.Effects!=DragDropEffects.None)Add((string[])e.Data.GetData(DataFormats.FileDrop));}};
  StyleBox();RefreshTiles();
 }
 void DragFiles(object sender,DragEventArgs e){
  if(e.Data.GetDataPresent(DataFormats.FileDrop)){external=true;EnterDrawer();until=DateTime.UtcNow.AddMilliseconds(500);}
  e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Link & e.AllowedEffects:DragDropEffects.None;
   if(e.Effects==DragDropEffects.None&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effects=e.AllowedEffects&DragDropEffects.Copy;e.Handled=true;
 }
 bool orderPending;
 IntPtr Hook(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  // WM_WINDOWPOSCHANGED: defer until Windows finishes changing the Z order.
  // WINDOWPOS.flags follows two handles and four 32-bit coordinates.
  if(msg==0x47&&!orderPending&&lp!=IntPtr.Zero&&(Marshal.ReadInt32(lp,2*IntPtr.Size+16)&4)==0){
   orderPending=true;
   Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
    try{if(hwnd!=IntPtr.Zero&&IsVisible)Bottom();}finally{orderPending=false;}
   }));
  }
  // Coalesce WM_DISPLAYCHANGE, WM_DPICHANGED and SPI_SETWORKAREA notifications.
  if(msg==0x7e||msg==0x2e0||(msg==0x1a&&wp.ToInt32()==47))
   checkDisplayAt=DateTime.UtcNow.AddMilliseconds(750);
  // WM_DEVICECHANGE / DBT_DEVICEARRIVAL. Allow time for the drive letter to settle.
  if(msg==0x219&&wp.ToInt32()==0x8000&&pendingIcons.Count>0)nextIconRetry=DateTime.UtcNow.AddSeconds(1);
  if(msg==5&&wp.ToInt32()==1)Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(RestoreDesktop));
  if(msg==0x21){handled=true;return new IntPtr(3);}return IntPtr.Zero;
 }
 TextBlock ButtonFor(string label,string tip,Action action){
  var t=new TextBlock{Text=label,FontSize=21,Width=32,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.Hand,ToolTip=tip,Background=Brushes.Transparent};
  t.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;t.CaptureMouse();};
  t.MouseLeftButtonUp+=(s,e)=>{
   if(!t.IsMouseCaptured)return;
   e.Handled=true;bool inside=t.IsMouseOver;t.ReleaseMouseCapture();
   if(inside)action();
  };return t;
 }
 void StyleBox(){
  var c=(Color)ColorConverter.ConvertFromString(b.Color);
  surface.BorderThickness=new Thickness(b.Outline?1:0);
  surface.BorderBrush=new SolidColorBrush(Color.FromArgb(52,216,231,255));
  caption.FontSize=b.TitleSize;surface.Background=new SolidColorBrush(c);surface.CornerRadius=new CornerRadius(b.Radius);
  Foreground=(c.R*299+c.G*587+c.B*114>158000)?Brushes.Black:Brushes.White;
  caption.Text=b.Title;header.Cursor=caption.Cursor=b.ClickOnly?Cursors.Hand:b.Locked?Cursors.Arrow:Cursors.SizeAll;
  LayoutBar();
  Display(shown,true);
 }
 void Display(bool show,bool force=false){
  if(shown==show&&!force)return;
  shown=show;
  Fade(surface,(show?b.Active:b.Idle)/100,force);
  Fade(caption,(show?b.TitleActive:b.TitleIdle)/100,force);
  bool open=show||!b.Hide;
  Expand(open,force);
  foreach(UIElement el in content.Children){
   if(el is DockPanel){
    foreach(UIElement action in ((DockPanel)el).Children)
     if(action!=caption)ShowAction(action,open,force||!b.Hide);
   }else Fade(el,open?1:0,force);
  }
  foreach(var edge in edges)edge.IsHitTestVisible=open&&!b.Locked;
 }
 void ShowAction(UIElement action,bool open,bool instant){
  // Cancel both clocks if the mouse leaves before the reveal finishes.
  action.BeginAnimation(VisibilityProperty,null);
  action.BeginAnimation(OpacityProperty,null);
  action.IsHitTestVisible=open;
  action.Visibility=open?Visibility.Visible:Visibility.Collapsed;
  action.Opacity=open?1:0;
  if(!open||instant||!b.Motion||!SystemParameters.ClientAreaAnimation)return;
  var duration=TimeSpan.FromMilliseconds(DurationMs);
  action.Visibility=!SideTitle&&b.W<205?Visibility.Hidden:Visibility.Collapsed;
  action.Opacity=0;
  var layout=new ObjectAnimationUsingKeyFrames();
  layout.KeyFrames.Add(new DiscreteObjectKeyFrame(Visibility.Visible,KeyTime.FromTimeSpan(duration)));
  action.BeginAnimation(VisibilityProperty,layout);
  var fade=new DoubleAnimation(0,1,duration){BeginTime=duration};
  action.BeginAnimation(OpacityProperty,fade);
 }
 void Fade(UIElement el,double opacity,bool instant){
  if(instant||!b.Motion||!SystemParameters.ClientAreaAnimation){el.BeginAnimation(OpacityProperty,null);el.Opacity=opacity;}else el.BeginAnimation(OpacityProperty,new DoubleAnimation(opacity,TimeSpan.FromMilliseconds(DurationMs*.75)));
 }
 void Add(string[] paths){if(b.Add(paths)>0){RefreshTiles();Program.Save();}Peek();}
 void Pick(){
  editing=true;
  var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,DereferenceLinks=false,Title="Adicionar atalhos ao "+Program.Product};
  if(d.ShowDialog(this)==true)Add(d.FileNames);
  editing=false;Bottom();
 }
 void RefreshTiles(){
  pendingIcons.Clear();
  var activeKeys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  tiles.Children.Clear();empty.Visibility=b.Files.Count==0?Visibility.Visible:Visibility.Collapsed;
  foreach(string path in b.Files){
   var stack=new StackPanel();
   var tile=new Border{Child=stack,Width=TileWidth,Height=b.IconSize+(b.Labels?53:17),Padding=new Thickness(3,6,3,0),CornerRadius=new CornerRadius(9),Background=Brushes.Transparent,ToolTip=path,Cursor=Cursors.Hand};
   var image=new Image{Width=b.IconSize,Height=b.IconSize};
   var request=ReadIconRequest(path,image);
   if(request!=null){
    string key=IconKey(request);activeKeys.Add(key);
    ImageSource cached;
    if(resolvedIcons.TryGetValue(key,out cached))image.Source=cached;
    else pendingIcons.Add(request);
   }
   if(image.Source==null){
    Info info;
    SHGetFileInfo(path,0,out info,(uint)Marshal.SizeOf(typeof(Info)),0x100);
    if(info.icon!=IntPtr.Zero){
     try{image.Source=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());}
     finally{DestroyIcon(info.icon);}
    }
   }
   if(image.Source!=null||request!=null)stack.Children.Add(image);
   else stack.Children.Add(new TextBlock{Text="?",FontSize=24,Height=36,TextAlignment=TextAlignment.Center});
   string name=Path.GetFileName(path);
   if(new[]{".lnk",".url",".exe"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase))name=Path.GetFileNameWithoutExtension(path);
   if(b.Labels)stack.Children.Add(new TextBlock{Text=string.IsNullOrEmpty(name)?path:name,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,Height=34,Margin=new Thickness(0,5,0,0),TextAlignment=TextAlignment.Center,FontSize=12});
   tile.MouseEnter+=delegate{tile.Background=new SolidColorBrush(Color.FromArgb(42,160,176,200));};
   tile.MouseLeave+=delegate{tile.Background=Brushes.Transparent;};
   tile.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){
    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)??path});}
    catch(Exception err){MessageBox.Show(err.Message,"Não foi possível abrir");}
   }};
   tile.MouseRightButtonUp+=(s,e)=>{e.Handled=true;ShortcutMenu(path);};
   EnableSorting(tile);tiles.Children.Add(tile);
  }
  foreach(string key in resolvedIcons.Keys.Where(k=>!activeKeys.Contains(k)).ToArray())resolvedIcons.Remove(key);
  nextIconRetry=DateTime.MinValue;RetryIcons();
 }
 void ShortcutMenu(string path){
  popup=NewMenu();
  Item("Remover da caixa",delegate{b.Files.Remove(path);RefreshTiles();Program.Save();});
  Item("Personalizar caixa…",Settings);Item("Criar gaveta",Program.Create);popup.IsOpen=true;
 }
 void Item(string name,Action action){
  var item=new MenuItem{Header=name,Padding=new Thickness(9,6,18,6)};item.Click+=delegate{Dispatcher.BeginInvoke(action);};popup.Items.Add(item);
 }
 void Menu(){
  popup=NewMenu();
  Item("Personalizar…",Settings);Item("Adicionar arquivos…",Pick);
  Item(b.Locked?"Destravar posição e tamanho":"Travar posição e tamanho",delegate{b.Locked=!b.Locked;StyleBox();Program.Save();});
  var line=new FrameworkElementFactory(typeof(Border));
  line.SetValue(Border.BackgroundProperty,Paint("#495267"));
  popup.Items.Add(new Separator{Height=1,Margin=new Thickness(12,4,12,4),Template=new ControlTemplate(typeof(Separator)){VisualTree=line}});
  Item("Criar gaveta",Program.Create);Item("Excluir caixa…",delegate{Program.Remove(this,b);});popup.IsOpen=true;
 }
 static Brush Paint(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
 void DismissOutside(ContextMenu menu,Point local){
  if(menu.IsOpen&&!new Rect(menu.RenderSize).Contains(local))menu.IsOpen=false;
 }
 void CheckDismiss(){
  DismissOutside(popup,new Point(20,20));
  if(!popup.IsOpen)throw new Exception("inside menu");
  DismissOutside(popup,new Point(-10,20));
  if(popup.IsOpen)throw new Exception("outside menu");
 }
 ContextMenu NewMenu(){
  if(popup!=null)popup.IsOpen=false;
  var menu=new ContextMenu{PlacementTarget=this,Placement=PlacementMode.MousePoint,StaysOpen=false,Background=Paint("#202634"),Foreground=Brushes.White,BorderBrush=Paint("#41495A"),Padding=new Thickness(5),FontSize=14};
  // The desktop can keep focus because drawer windows use WS_EX_NOACTIVATE.
  // Check the pointer only while this menu is open, in case WPF loses capture.
  var outside=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
  outside.Tick+=delegate{
   if(!menu.IsOpen||PresentationSource.FromVisual(menu)==null){outside.Stop();return;}
   if(F.Control.MouseButtons==F.MouseButtons.None)return;
   var p=F.Cursor.Position;
   DismissOutside(menu,menu.PointFromScreen(new Point(p.X,p.Y)));
  };
  menu.Opened+=delegate{outside.Start();};
  menu.Closed+=delegate{outside.Stop();until=DateTime.UtcNow.AddMilliseconds(b.Delay);};
  Mouse.AddPreviewMouseDownOutsideCapturedElementHandler(menu,(s,e)=>DismissOutside(menu,e.GetPosition(menu)));
  // Replace the system template, which draws a light strip for menu icons.
  menu.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
   <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='9' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>
    <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
   </Border></ControlTemplate>");
  menu.Resources[typeof(MenuItem)]=(Style)System.Windows.Markup.XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='MenuItem'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border Name='Row' Background='Transparent' CornerRadius='5' Padding='12,7'><ContentPresenter ContentSource='Header' TextElement.Foreground='#F4F7FF'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#394967'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
  return menu;
 }
 static Button Btn(string label,string bg){
  var btn=new Button{Content=label,Background=Paint(bg),Foreground=Brushes.White,Height=34,Padding=new Thickness(12,0,12,0),Cursor=Cursors.Hand,FontWeight=FontWeights.SemiBold};
  btn.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
   <Border Name='Surface' BorderThickness='1.5' BorderBrush='{TemplateBinding BorderBrush}' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}'>
   <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
   <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='White'/></Trigger>
   <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Surface' Property='BorderBrush' Value='#90CFFF'/></Trigger>
   <Trigger Property='IsPressed' Value='True'><Setter TargetName='Surface' Property='Opacity' Value='.7'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
  btn.BorderBrush=Brushes.Transparent;return btn;
 }
 static TextBlock Label(string text,double size){
  return new TextBlock{Text=text,FontSize=size,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center};
 }
 static readonly Lazy<Style> sliderStyle=new Lazy<Style>(()=>(Style)System.Windows.Markup.XamlReader.Parse(@"
  <Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
   <Setter Property='VerticalAlignment' Value='Center'/>
   <Setter Property='IsMoveToPointEnabled' Value='True'/>
   <Setter Property='Cursor' Value='Hand'/>
   <Setter Property='Template'><Setter.Value>
    <ControlTemplate TargetType='Slider'>
     <Grid Height='26' Background='Transparent'>
      <Grid.Resources>
       <ControlTemplate x:Key='Rail' TargetType='RepeatButton'>
        <Grid Background='Transparent'><Border Margin='0,0,-9,0' Height='6' CornerRadius='3' Background='{TemplateBinding Background}'/></Grid>
       </ControlTemplate>
      </Grid.Resources>
      <Border Height='6' Background='#333D56' CornerRadius='3'/>
      <Track x:Name='PART_Track'>
       <Track.DecreaseRepeatButton>
        <RepeatButton Focusable='False' Command='Slider.DecreaseLarge' Template='{StaticResource Rail}'>
         <RepeatButton.Background>
          <LinearGradientBrush StartPoint='0,0' EndPoint='1,0'>
           <GradientStop Offset='0' Color='#83DEFA'/>
           <GradientStop Offset='.52' Color='#87ABFF'/>
           <GradientStop Offset='1' Color='#A18AFF'/>
          </LinearGradientBrush>
         </RepeatButton.Background>
        </RepeatButton>
       </Track.DecreaseRepeatButton>
       <Track.IncreaseRepeatButton>
        <RepeatButton Focusable='False' Command='Slider.IncreaseLarge' Background='Transparent' Template='{StaticResource Rail}'/>
       </Track.IncreaseRepeatButton>
       <Track.Thumb>
        <Thumb Width='22'>
         <Thumb.Template><ControlTemplate TargetType='Thumb'>
          <Grid Background='Transparent'>
           <Ellipse Name='Halo' Width='22' Height='22' Fill='#6399DFFF' Opacity='0'/>
           <Ellipse Name='Knob' Width='16' Height='16' Fill='#222944' Stroke='#C3CFFF' StrokeThickness='2'/>
           <Ellipse Name='Core' Width='7' Height='7' Fill='#A18AFF'/>
          </Grid>
          <ControlTemplate.Triggers>
           <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Halo' Property='Opacity' Value='.65'/><Setter TargetName='Knob' Property='Stroke' Value='#A0ECFF'/></Trigger>
           <Trigger Property='IsDragging' Value='True'><Setter TargetName='Halo' Property='Opacity' Value='1'/><Setter TargetName='Core' Property='Fill' Value='#98EDFF'/></Trigger>
          </ControlTemplate.Triggers>
         </ControlTemplate></Thumb.Template>
        </Thumb>
       </Track.Thumb>
      </Track>
     </Grid>
     <ControlTemplate.Triggers>
      <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.42'/></Trigger>
     </ControlTemplate.Triggers>
    </ControlTemplate>
   </Setter.Value></Setter>
  </Style>
"));
 void SliderFor(StackPanel panel,string name,double min,double max,double value,string unit,Action<double> change){
  var row=new DockPanel{Margin=new Thickness(0,10,0,0),Height=26};
  var desc=Label(name,13);desc.Width=149;row.Children.Add(desc);
  var number=Label(value+unit,13);number.Foreground=Paint("#B6D6FF");number.Width=64;number.TextAlignment=TextAlignment.Right;
  DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);
  var slider=new Slider{Style=sliderStyle.Value,Minimum=min,Maximum=max,Value=value,TickFrequency=max>200?20:1,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center,IsMoveToPointEnabled=true};
  System.Windows.Automation.AutomationProperties.SetName(slider,name);
  slider.ValueChanged+=delegate{number.Text=slider.Value+unit;change(slider.Value);};
  row.Children.Add(slider);panel.Children.Add(row);
 }
 void Toggle(Panel p,string text,bool value,Action<bool> change){
  var c=new CheckBox{Content=text,IsChecked=value,Foreground=Brushes.White,FontSize=13,Margin=new Thickness(0,11,0,3),VerticalContentAlignment=VerticalAlignment.Center};
  c.Click+=delegate{change(c.IsChecked==true);};p.Children.Add(c);
 }
 int testExit;
 public void ApplyStyle(Box updated){
  if(updated.ClickOnly&&!b.ClickOnly)shown=false;
  b=updated;StyleBox();RefreshTiles();
 }
 public void Settings(){
  if(editing)return;
  bool wasOpen=b.ClickOnly&&shown;
  editing=true;Display(true,true);
  var saved=b;b=b.Clone();
  var panel=new StackPanel{Margin=new Thickness(24,18,24,20)};
  var dialog=new Window{Title=Program.Product+"   /   Personalização",Width=470,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height-24,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=new ScrollViewer{Background=Paint("#171D29"),Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Background=Paint("#171D29"),Foreground=Paint("#F3F6FD"),FontFamily=FontFamily,FontSize=14};
  var heading=new DockPanel();
  var preview=Btn("Recolher","#303D55");DockPanel.SetDock(preview,Dock.Right);heading.Children.Add(preview);
  preview.Click+=delegate{Display(!shown);preview.Content=shown?"Recolher":"Expandir";};
  heading.Children.Add(Label("Personalizar gaveta",22));panel.Children.Add(heading);
  var title=new TextBox{Text=b.Title,Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,16,0,14),MaxLength=80,Background=Paint("#262E40"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderBrush=Paint("#45526A"),FontSize=16};
  System.Windows.Automation.AutomationProperties.SetName(title,"Título");
  panel.Children.Add(title);
  title.TextChanged+=delegate{b.Title=title.Text;caption.Text=b.Title;};
  panel.Children.Add(Label("Cor de fundo",14));
  var colors=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,9,0,5)};
  panel.Children.Add(colors);
  var custom=Btn(b.Color,"#313C51");custom.Width=102;custom.ToolTip="Escolher outra cor";
  Action<string> setColor=hex=>{
   b.Color=hex;custom.Content=hex;StyleBox();
   foreach(Button c in colors.Children)c.BorderBrush=object.Equals(c.Tag,hex)?Brushes.White:Paint("#475166");
  };
  foreach(var hex in new[]{"#000000","#192538","#253E59","#16463F","#493460","#672F47","#783C29"}){
   var swatch=Btn("",hex);swatch.Tag=hex;swatch.ToolTip=hex;swatch.Width=34;swatch.Padding=new Thickness(0);swatch.Margin=new Thickness(0,0,8,0);
   swatch.Click+=delegate{setColor(hex);};colors.Children.Add(swatch);
  }
  colors.Children.Add(custom);setColor(b.Color);
  custom.Click+=delegate{
   using(var picker=new F.ColorDialog{FullOpen=true,Color=D.ColorTranslator.FromHtml(b.Color)}){
    if(picker.ShowDialog(new OwnerHandle{Handle=new WindowInteropHelper(dialog).Handle})==F.DialogResult.OK){
     var c=picker.Color;setColor(string.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B));
    }
   }
  };
  ExpansionOptions(panel,preview);
  SliderFor(panel,"Cantos",0,60,b.Radius," px",v=>{b.Radius=v;StyleBox();});
  SliderFor(panel,"Tamanho do título",12,24,b.TitleSize," px",v=>{b.TitleSize=v;StyleBox();});
  SliderFor(panel,"Título em repouso",0,100,b.TitleIdle,"%",v=>{b.TitleIdle=v;Display(false,true);preview.Content="Expandir";});
  SliderFor(panel,"Título com mouse",0,100,b.TitleActive,"%",v=>{b.TitleActive=v;Display(true,true);preview.Content="Recolher";});
  SliderFor(panel,"Tamanho dos ícones",24,64,b.IconSize," px",v=>{b.IconSize=v;LayoutBar();Display(true,true);preview.Content="Recolher";RefreshTiles();});
  SliderFor(panel,"Fundo em repouso",0,100,b.Idle,"%",v=>{b.Idle=v;Display(false,true);preview.Content="Expandir";});
  SliderFor(panel,"Fundo com mouse",5,100,b.Active,"%",v=>{b.Active=v;Display(true,true);preview.Content="Recolher";});
  var interactionRow=new DockPanel{Margin=new Thickness(0,12,0,0)};
  var interactionLabel=Label("Interação",13);interactionLabel.Width=149;interactionRow.Children.Add(interactionLabel);
  var interaction=new ComboBox{ItemsSource=new[]{"Ao passar o mouse","Ao clicar no título","Manter aberta"},SelectedIndex=b.ClickOnly?1:b.Hide?0:2,Padding=new Thickness(6),FontSize=13};
  System.Windows.Automation.AutomationProperties.SetName(interaction,"Interação");
  interactionRow.Children.Add(interaction);panel.Children.Add(interactionRow);
  var delayPanel=new StackPanel();panel.Children.Add(delayPanel);
  SliderFor(delayPanel,"Tempo para fechar",0,1500,b.Delay," ms",v=>b.Delay=v);
  delayPanel.Visibility=interaction.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;
  interaction.SelectionChanged+=delegate{
   b.ClickOnly=interaction.SelectedIndex==1;b.Hide=interaction.SelectedIndex!=2;
   delayPanel.Visibility=interaction.SelectedIndex==0?Visibility.Visible:Visibility.Collapsed;
   Display(!b.Hide,true);preview.Content=shown?"Recolher":"Expandir";
  };
  var opts=new UniformGrid{Columns=2,Margin=new Thickness(0,8,0,17)};
  Toggle(opts,"Animar abertura e fechamento",b.Motion,v=>b.Motion=v);
  Toggle(opts,"Mostrar nomes dos atalhos",b.Labels,v=>{b.Labels=v;RefreshTiles();});
  Toggle(opts,"Usar contorno suave",b.Outline,v=>{b.Outline=v;StyleBox();});
  Toggle(opts,"Travar posição e tamanho",b.Locked,v=>{b.Locked=v;StyleBox();});panel.Children.Add(opts);
  Timing(panel);
  bool applyAll=false;
  var all=Btn("Aplicar a todas as caixas…","#354762");
  all.Margin=new Thickness(0,0,0,12);
  all.IsEnabled=Program.boxes.Count>1;
  if(!all.IsEnabled)all.Opacity=.5;
  all.Click+=delegate{
   int count=Program.boxes.Count-1;
   string name=string.IsNullOrWhiteSpace(b.Title)?"Meus atalhos":b.Title;
   string targets=count==1?"a outra caixa":"as outras "+count+" caixas";
   string question="Salvar “"+name+"” e copiar sua personalização para "+targets+"?\n\n"+
    "Isso inclui aparência, abertura, animação e trava de posição e tamanho.\n\n"+
    "Cada caixa mantém seu nome, atalhos e ordem. A posição e o tamanho só mudam se for preciso alargar a caixa para caber um ícone.";
   if(MessageBox.Show(dialog,question,Program.Product+" · Aplicar a todas",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   applyAll=true;dialog.DialogResult=true;
  };
  panel.Children.Add(all);
  var footer=new DockPanel();
  var ok=Btn("Salvar alterações","#A9CEFF");ok.Foreground=Paint("#11243E");ok.IsDefault=true;
  ok.Click+=delegate{dialog.DialogResult=true;};DockPanel.SetDock(ok,Dock.Right);footer.Children.Add(ok);
  var cancel=Btn("Cancelar","#313C51");cancel.IsCancel=true;cancel.HorizontalAlignment=HorizontalAlignment.Left;footer.Children.Add(cancel);panel.Children.Add(footer);
  if(Environment.GetCommandLineArgs().Contains("--test"))dialog.ContentRendered+=delegate{
   interaction.SelectedIndex=1;
   if(!b.ClickOnly||!b.Hide||delayPanel.Visibility!=Visibility.Collapsed)throw new Exception("click selection");
   interaction.SelectedIndex=2;
   if(b.ClickOnly||b.Hide)throw new Exception("always selection");
   interaction.SelectedIndex=0;
   if(b.ClickOnly||!b.Hide||delayPanel.Visibility!=Visibility.Visible)throw new Exception("hover selection");
   if(testExit==0){Capture((FrameworkElement)dialog.Content,"opcoes.png");dialog.DialogResult=true;}
   else if(testExit==1)dialog.DialogResult=false;
   else dialog.Close();
  };
  if(dialog.ShowDialog()==true){
   if(string.IsNullOrWhiteSpace(b.Title))b.Title="Meus atalhos";
   Program.SaveStyle(saved,b,applyAll);
  }else b=saved;
  editing=false;StyleBox();RefreshTiles();Bottom();
  // Closing the editor should never trigger the five-second tray preview.
  until=DateTime.MinValue;
  Display(b.ClickOnly?wasOpen:PointerOverDrawer());
 }
 class OwnerHandle:F.IWin32Window{public IntPtr Handle{get;set;}}
 public static void Capture(FrameworkElement el,string name){
  el.UpdateLayout();
  var render=new System.Windows.Media.Imaging.RenderTargetBitmap((int)el.ActualWidth,(int)el.ActualHeight,96,96,PixelFormats.Pbgra32);
  render.Render(el);
  var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
  png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(render));
  using(var file=File.Create(Path.Combine(Program.DataFolder,name)))png.Save(file);
 }
}








