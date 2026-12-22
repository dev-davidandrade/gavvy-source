using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Runtime.InteropServices;

using Microsoft.Win32;
using F=System.Windows.Forms;

#if !STORE
static class Startup {
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string Command {get{return "\""+F.Application.ExecutablePath+"\" --startup";}}
 public static bool Enabled {get{return (string)Registry.GetValue(@"HKEY_CURRENT_USER\"+run,"Gavvy",null)==Command;}}
 public static void Toggle(){
  using(var key=Registry.CurrentUser.CreateSubKey(run)){
   if(Enabled)key.DeleteValue("Gavvy",false);else key.SetValue("Gavvy",Command);
  }
 }
 public static void Add(F.ContextMenuStrip menu){
  menu.Items.Add(new F.ToolStripSeparator());
  var login=new F.ToolStripMenuItem("Inicializar com o Windows"){Checked=Enabled};

  login.Click+=delegate{
   try{
    Toggle();
    login.Checked=Enabled;
   }catch(Exception e){MessageBox.Show(e.Message,Program.Product);}
  };
  menu.Opening+=delegate{login.Checked=Enabled;};
  menu.Items.Add(login);menu.Items.Add(new F.ToolStripSeparator());
 }
}

#endif
partial class Program {
 delegate void WinEvent(IntPtr hook,uint evt,IntPtr h,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr dll,WinEvent proc,uint pid,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
 static readonly WinEvent OnForeground=delegate(IntPtr hook,uint evt,IntPtr h,int obj,int child,uint thread,uint time){
  if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
   foreach(var w in windows.ToArray())w.RestoreDesktop();
  }));
 };
}
partial class PanelWindow {
 public void RestoreDesktop(){
  if(b.Concealed||hwnd==IntPtr.Zero||!IsLoaded)return;
  if(!IsWindowVisible(hwnd)||IsIconic(hwnd)){
   if(editing||dragging||resizing)return;
   ShowWindow(hwnd,4);
  }
  Bottom();
 }
 Border moving,marker;
 Point press;
 int sourceIndex,targetIndex;
 bool sorting;
 void Mark(int index){
  if(marker!=null){marker.BorderThickness=new Thickness(0);marker.Padding=new Thickness(3,6,3,0);marker=null;}
  targetIndex=index;
  if(index<0||index==sourceIndex)return;
  marker=(Border)tiles.Children[index];
  bool before=index<sourceIndex;
  marker.BorderBrush=Paint("#82CCFF");
  // Follow the actual wrap layout, independently of title and animation settings.
  if(tiles.Children.Count>1&&tiles.Children[1].TranslatePoint(new Point(),tiles).Y>
     tiles.Children[0].TranslatePoint(new Point(),tiles).Y){
   marker.BorderThickness=new Thickness(0,before?3:0,0,before?0:3);
   marker.Padding=new Thickness(3,before?3:6,3,0);
   return;
  }
  marker.BorderThickness=new Thickness(before?3:0,0,before?0:3,0);
  marker.Padding=new Thickness(before?0:3,6,before?3:0,0);
 }
 int Target(Point p){
  for(int i=0;i<tiles.Children.Count;i++){
   var tile=(Border)tiles.Children[i];var pos=tile.TranslatePoint(new Point(),tiles);
   if(p.Y<pos.Y+tile.ActualHeight&&p.X<pos.X+tile.ActualWidth)return i;
   if(p.Y<pos.Y+tile.ActualHeight&&i+1<tiles.Children.Count&&tiles.Children[i+1].TranslatePoint(new Point(),tiles).Y>pos.Y)return i;
  }
  return tiles.Children.Count-1;
 }
 void FinishSort(bool commit){
  if(moving==null)return;
  var tile=moving;int to=targetIndex;
  bool change=commit&&sorting&&to>=0&&to!=sourceIndex;
  moving=null;sorting=false;Mark(-1);tile.Opacity=1;tile.Cursor=Cursors.Hand;tile.ReleaseMouseCapture();
  until=DateTime.UtcNow.AddMilliseconds(b.Delay);
  if(change){
   b.Move(sourceIndex,to);
   tiles.Children.RemoveAt(sourceIndex);tiles.Children.Insert(to,tile);
   Program.Save();
  }
 }
 void EnableSorting(Border tile){
  tile.MouseLeftButtonDown+=(s,e)=>{
   if(e.ClickCount!=1||editing)return;
   press=e.GetPosition(tiles);sourceIndex=targetIndex=tiles.Children.IndexOf(tile);
   if(tile.CaptureMouse())moving=tile;
  };
  tile.MouseMove+=(s,e)=>{
   if(moving!=tile)return;
   if(e.LeftButton!=MouseButtonState.Pressed){FinishSort(false);return;}
   Point p=e.GetPosition(tiles);
   if(!sorting&&Math.Abs(p.X-press.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(p.Y-press.Y)<SystemParameters.MinimumVerticalDragDistance)return;
   sorting=true;tile.Opacity=.45;tile.Cursor=Cursors.SizeAll;
   Point v=e.GetPosition(scroll);
   if(v.Y<0||v.Y>scroll.ActualHeight||v.X<0||v.X>scroll.ActualWidth){Mark(-1);return;}
   if(v.Y<10)scroll.LineUp();else if(v.Y>scroll.ActualHeight-10)scroll.LineDown();
   Mark(Target(p));
  };
  tile.MouseLeftButtonUp+=delegate{if(moving==tile)FinishSort(true);};
  tile.LostMouseCapture+=delegate{if(moving==tile)FinishSort(false);};
 }
 void CheckSorting(){
  var saved=b;b=b.Clone();b.Files=new System.Collections.Generic.List<string>{saved.Files[0],saved.Files[1],saved.Files[0],saved.Files[1]};
  b.Locked=true;RefreshTiles();UpdateLayout();
  var first=(Border)tiles.Children[0];moving=first;sourceIndex=0;sorting=true;
  Mark(Target(new Point(280,35)));
  if(marker.BorderThickness!=new Thickness(0,0,3,0))throw new Exception("right marker");
  FinishSort(true);
  if(tiles.Children[3]!=first||b.Files[3]!=saved.Files[0])throw new Exception("order");
  moving=first;sorting=true;sourceIndex=3;Mark(0);
  if(marker.BorderThickness!=new Thickness(3,0,0,0))throw new Exception("left marker");
  FinishSort(true);
  if(tiles.Children[0]!=first||b.Files[0]!=saved.Files[0])throw new Exception("reverse");
  tiles.Width=first.Width;UpdateLayout();
  var second=(Border)tiles.Children[1];
  var point=second.TranslatePoint(new Point(10,10),tiles);
  var icon=second.Child.TranslatePoint(new Point(),tiles);
  moving=first;sorting=true;sourceIndex=0;Mark(Target(point));UpdateLayout();
  if(marker!=second||marker.BorderThickness!=new Thickness(0,0,0,3)||second.Child.TranslatePoint(new Point(),tiles)!=icon)throw new Exception("bottom marker");
  FinishSort(true);UpdateLayout();
  if(tiles.Children[1]!=first||second.BorderThickness!=new Thickness(0))throw new Exception("vertical drop");
  moving=first;sorting=true;sourceIndex=1;Mark(Target(new Point(10,10)));UpdateLayout();
  if(marker!=second||marker.BorderThickness!=new Thickness(0,3,0,0)||second.Child.TranslatePoint(new Point(),tiles).Y!=6)throw new Exception("top marker");
  FinishSort(false);
  if(tiles.Children[1]!=first||second.BorderThickness!=new Thickness(0)||second.Padding!=new Thickness(3,6,3,0))throw new Exception("cancel vertical drop");
  tiles.Width=double.NaN;
  b=saved;RefreshTiles();UpdateLayout();
 }
}

