using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Linq;

partial class Program {
 public static void Demo(bool test){
  demo=true;
  folder=Path.Combine(Path.GetTempPath(),"Gavvy-Demo-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  int index=0;
  var area=SystemParameters.WorkArea;
  foreach(string title in new[]{"Games RPG","Games Diversos","Meus atalhos"}){
   var b=new Box{Title=title,Concealed=true,Locked=true,X=area.Left+24,Y=area.Top+170+index*70,W=340,H=index==2?316:150};
   for(int i=1;i<=(index==2?11:4);i++){
    string f=Path.Combine(folder,title+" "+i+".txt");
    File.WriteAllText(f,"Arquivo de exemplo da demonstração do Gavvy.");
    b.Files.Add(f);
   }
   boxes.Add(b);Open(b);index++;
  }
  Save();
  ShowCenter();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
  timer.Tick+=delegate{foreach(var w in windows.ToArray())w.Tick();};timer.Start();
  if(test)center.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
   for(int i=0;i<Center.PageCount;i++){center.Go(i);center.UpdateLayout();}
   foreach(var w in windows){w.RestoreDesktop();w.Peek();}
   if(windows.Any(w=>w.IsVisible))throw new Exception("Gaveta de exemplo visível ao abrir");
   ShowAll();if(windows.Any(w=>!w.IsVisible))throw new Exception("Mostrar exemplos");
   LockAll(false);center.Close();
  }));
  app.Run();
 }
}
class DemoEntry {
 [STAThread] static void Main(string[] args){Program.Demo(args.Contains("--test-demo"));}
}
