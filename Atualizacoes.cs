using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
#if !HELPER
using System.Windows;
using System.Windows.Threading;
using F=System.Windows.Forms;
using System.Linq;
#endif

[assembly:System.Reflection.AssemblyVersion("1.2.2.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.2.2.0")]

[assembly:System.Reflection.AssemblyProduct("Gavvy")]
[assembly:System.Reflection.AssemblyCompany("David Daniel")]
static class UpdatePaths {
 public static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Gavvy");
 public static readonly string Root=Path.Combine(Data,"Atualizacoes");
 public static readonly string Tool=Path.Combine(Home,"Gavvy.Updater.exe");
 public const string Gate=@"Local\GavvyMaintenance", Stop=@"Local\GavvyUpdateStop", Desktop=@"Local\GavvyDesktop";
 public static string Slot(string name){return Path.Combine(Root,name);}
 public static string Read(string name){
  try{return File.ReadAllText(Slot(name)).Trim();}catch(IOException){return "";}
 }
 public static void Write(string name,string value){
  Directory.CreateDirectory(Root);
  string dest=Slot(name),tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    byte[] data=System.Text.Encoding.UTF8.GetBytes(value);
    f.Write(data,0,data.Length);f.Flush(true);
   }
   if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static bool Due(){
  long ticks;
  return !File.Exists(Slot("off"))&&(!long.TryParse(Read("next"),out ticks)||ticks<=DateTime.UtcNow.Ticks);
 }
 public static void Later(int days){Write("next",DateTime.UtcNow.AddDays(days).Ticks.ToString());}
}

#if !HELPER
partial class PanelWindow {
 public bool BusyForUpdate {get{return editing||headerPressed||resizing||external||moving!=null;}}
}
partial class Program {
 static EventWaitHandle exitRequest;
 static string trial;
 static bool installed,marked;
 static void RunTool(string mode){
  try{Process.Start(new ProcessStartInfo(UpdatePaths.Tool,mode){UseShellExecute=false,WorkingDirectory=UpdatePaths.Home});}
  catch(Exception e){MessageBox.Show(e.Message,"Gavvy · Atualizações");}
 }
 static bool BeginUpdates(string[] args){
  installed=File.Exists(UpdatePaths.Tool);
  if(!installed)return true;
  try{
   string pending=UpdatePaths.Read("pending");
   Guid id;
   if(args.Length==2&&args[0]=="--trial"&&Guid.TryParseExact(args[1],"N",out id)&&pending.StartsWith(args[1]+"|"))
    trial=args[1];
   if(pending!=""&&trial==null){RunTool("--recover");return false;}
   exitRequest=new EventWaitHandle(false,EventResetMode.AutoReset,UpdatePaths.Stop);
   string version=typeof(Program).Assembly.GetName().Version.ToString(3);
   string[] prior=UpdatePaths.Read("session").Split('|');
   int failures=0;long last;
   if(prior.Length==3&&prior[0]==version&&long.TryParse(prior[1],out last)&&
      last>DateTime.UtcNow.AddHours(-24).Ticks&&int.TryParse(prior[2],out failures))failures++;
   else failures=0;
   if(failures>=2&&trial==null){
    failures=0;
    if(MessageBox.Show("O Gavvy fechou de forma inesperada várias vezes. Abrir a recuperação local?","Gavvy",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
     UpdatePaths.Write("session","");RunTool("--history");return false;
    }
   }
   UpdatePaths.Write("session",version+"|"+DateTime.UtcNow.Ticks+"|"+failures);marked=true;
  }catch(Exception e){if(trial!=null)return false;MessageBox.Show(e.Message,"Gavvy · Manutenção indisponível");}
  return true;
 }
 static void FinishUpdates(){
  if(marked)try{File.Delete(UpdatePaths.Slot("session"));}catch(IOException){}
 }
 static void MaintenanceMenu(F.ContextMenuStrip menu){
  if(!installed)return;
  var group=new F.ToolStripMenuItem("Atualizações · "+typeof(Program).Assembly.GetName().Version.ToString(3));
  group.DropDownItems.Add("Verificar agora…",null,delegate{RunTool("--check");});
  var auto=new F.ToolStripMenuItem("Verificar a cada 30 dias"){Checked=!File.Exists(UpdatePaths.Slot("off"))};
  auto.Click+=delegate{
   try{
    if(auto.Checked)UpdatePaths.Write("off","1");
    else{UpdatePaths.Later(30);File.Delete(UpdatePaths.Slot("off"));}
    auto.Checked=!auto.Checked;
   }catch(Exception e){MessageBox.Show(e.Message,"Gavvy");}
  };
  menu.Opening+=delegate{auto.Checked=!File.Exists(UpdatePaths.Slot("off"));};
  group.DropDownItems.Add(auto);
  group.DropDownItems.Add("Ver histórico e restaurar…",null,delegate{RunTool("--history");});
  menu.Items.Add(group);
  var clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
  clock.Tick+=delegate{
   try{
    if(trial!=null){
     if(warned){app.Shutdown();return;}
     using(var ready=EventWaitHandle.OpenExisting(@"Local\GavvyReady"+trial))ready.Set();
     trial=null;
    }
    clock.Interval=TimeSpan.FromHours(1);
    if(!File.Exists(UpdatePaths.Slot("next")))UpdatePaths.Later(30);
    else if(UpdatePaths.Due())RunTool("--auto");
   }catch(Exception){clock.Stop();}
  };
  clock.Start();
 }
 static void HandleUpdateExit(){
  if(exitRequest==null||!exitRequest.WaitOne(0))return;
  if(windows.Any(w=>w.BusyForUpdate)){MessageBox.Show("Concluir a edição das gavetas e tentar novamente.","Gavvy");return;}
  Save();if(!warned)app.Shutdown();
 }
}
#endif
