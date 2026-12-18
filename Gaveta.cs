using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

static class Store {
 static string root {get{return Path.Combine(Program.DataFolder,"Atalhos");}}
 public static string Import(string src){
  string ext=Path.GetExtension(src).ToLowerInvariant();
  if((ext!=".url"&&ext!=".lnk")||!File.Exists(src)||src.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))return src;
  byte[] data=File.ReadAllBytes(src);
  string key;
  using(var hash=System.Security.Cryptography.SHA256.Create())key=BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").Substring(0,24);
  var dir=Directory.CreateDirectory(Path.Combine(root,key));
  var dest=Path.Combine(dir.FullName,Path.GetFileName(src));
  if(!File.Exists(dest)){
   string temp=dest+".tmp";
   try{File.Copy(src,temp,true);File.Move(temp,dest);}
   finally{if(File.Exists(temp))File.Delete(temp);}
  }
  if(!File.ReadAllBytes(dest).SequenceEqual(data))throw new IOException("Cópia inconsistente.");
  return dest;
 }
 public static void Check(string temp){
  Directory.CreateDirectory(root);
  var file=Path.Combine(temp,"Exemplo.url");
  File.WriteAllText(file,"[InternetShortcut]\r\nURL=https://example.com/");
  var box=new Box();if(box.Add(new[]{file,file})!=1)throw new Exception("duplicate");
  File.Delete(file);
  string dest=box.Files[0];
  if(!File.ReadAllText(dest).Contains("example.com"))throw new Exception("shortcut");
  File.Delete(dest);Directory.Delete(Path.GetDirectoryName(dest));Directory.Delete(root);
 }
}
partial class PanelWindow {
 readonly List<Thumb> edges=new List<Thumb>();
 void Edges(Grid root){
  for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(x!=0||y!=0)Edge(root,x,y);
 }
 void Edge(Grid root,int dx,int dy){
  var template=new FrameworkElementFactory(typeof(Border));
  template.SetValue(Border.BackgroundProperty,Brushes.Transparent);
  var edge=new Thumb{
   Template=new ControlTemplate(typeof(Thumb)){VisualTree=template},
   Cursor=dx==0?Cursors.SizeNS:dy==0?Cursors.SizeWE:dx==dy?Cursors.SizeNWSE:Cursors.SizeNESW,
   HorizontalAlignment=dx==0?HorizontalAlignment.Stretch:dx<0?HorizontalAlignment.Left:HorizontalAlignment.Right,
   VerticalAlignment=dy==0?VerticalAlignment.Stretch:dy<0?VerticalAlignment.Top:VerticalAlignment.Bottom,
   Width=dx==0?double.NaN:dy==0?6:13,Height=dy==0?double.NaN:dx==0?6:13,
   Margin=new Thickness(dx==0?13:0,dy==0?13:0,dx==0?13:0,dy==0?13:0)
  };
  edge.DragStarted+=delegate{resizing=true;Display(true,true);};
  edge.DragDelta+=(s,e)=>{
   double w=Math.Max(MinDrawerWidth,Width+dx*e.HorizontalChange),h=Math.Max(148,Height+dy*e.VerticalChange);
   if(dx<0)Left+=Width-w;if(dy<0)Top+=Height-h;
   Width=b.W=w;Height=b.H=h;b.X=Left-screenOffset.X;b.Y=Top-screenOffset.Y;
   FitHeader(true);
  };
  edge.DragCompleted+=delegate{resizing=false;Program.Save();Bottom();};
  edges.Add(edge);root.Children.Add(edge);
 }
 readonly StackPanel actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
 bool SideTitle {get{return b.TitlePosition==2||(b.TitlePosition==0&&b.Mode==2);}}
 double TileWidth {get{return Math.Max(80,b.IconSize+20);}}
 double MinDrawerWidth {get{return TileWidth+(SideTitle?46:20);}}
 void FitHeader(bool open){
  bool compact=!SideTitle&&b.W<205;
  DockPanel.SetDock(actions,compact?Dock.Bottom:Dock.Right);
  actions.Height=compact?26:40;
  caption.Margin=new Thickness(compact?0:8,0,0,0);
  caption.TextAlignment=compact?TextAlignment.Center:TextAlignment.Left;
  caption.TextWrapping=compact?TextWrapping.Wrap:TextWrapping.NoWrap;
  caption.MaxHeight=40;
  caption.ToolTip=b.Title;
  if(!SideTitle)content.RowDefinitions[0].Height=new GridLength(compact&&open?66:40);
  double area=b.W-(SideTitle?46:20);
  double inset=Math.Max(0,(area-Math.Floor(area/TileWidth)*TileWidth)/2);
  scroll.Margin=new Thickness(inset,4,inset,10);
 }
 void LayoutBar(){
  bool side=SideTitle;
  if(b.W<MinDrawerWidth){
   if(b.Leftward)b.X-=MinDrawerWidth-b.W;
   b.W=MinDrawerWidth;
  }
  content.Margin=side?new Thickness(3,9,3,9):new Thickness(10,3,10,0);
  content.RowDefinitions.Clear();content.ColumnDefinitions.Clear();
  int head=side&&b.Leftward?1:0;
  if(side){
   for(int i=0;i<2;i++)content.ColumnDefinitions.Add(new ColumnDefinition{Width=i==head?new GridLength(40):new GridLength(1,GridUnitType.Star)});
  }else{
   content.RowDefinitions.Add(new RowDefinition{Height=new GridLength(40)});content.RowDefinitions.Add(new RowDefinition());
  }
  header.LayoutTransform=side?new RotateTransform(b.Leftward?90:-90):Transform.Identity;
  Grid.SetColumn(header,head);
  foreach(UIElement child in new UIElement[]{scroll,empty}){
   Grid.SetColumn(child,side?1-head:0);Grid.SetRow(child,side?0:1);
  }
 }
 // X,Y,W,H always describe the expanded rectangle. Reverse both phases on close.
 int motionSequence;
 void Expand(bool open,bool instant){
  motionSequence++;
  FitHeader(open);
  bool side=SideTitle;
  double w=open?b.W:side?46:b.Mode==0?b.W:Math.Min(b.Bar,b.W);
  double h=open?b.H:side?(b.Mode==0?b.H:Math.Min(b.Bar,b.H)):46;
  bool two=b.Mode!=0&&b.Bar<(side?b.H:b.W);
  bool xFirst=(b.Mode==2)==open;
  bool snap=instant||!b.Motion||!SystemParameters.ClientAreaAnimation;
  MoveAxis(WidthProperty,w,snap,two,xFirst);
  MoveAxis(LeftProperty,b.X+screenOffset.X+(b.Leftward?b.W-w:0),snap,two,xFirst);
  MoveAxis(HeightProperty,h,snap,two,!xFirst);
  MoveAxis(TopProperty,b.Y+screenOffset.Y+(b.Upward?b.H-h:0),snap,two,!xFirst);
 }
 void MoveAxis(DependencyProperty prop,double target,bool snap,bool two,bool first){
  double from=(double)GetValue(prop);
  BeginAnimation(prop,null);SetValue(prop,target);
  if(snap||Math.Abs(from-target)<.1)return;
  var frames=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
  frames.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)));
  if(two&&!first)frames.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(DurationMs*.5))));
  frames.KeyFrames.Add(new EasingDoubleKeyFrame(target,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(two&&first?DurationMs*.5:DurationMs)),new CubicEase{EasingMode=EasingMode.EaseOut}));
  // A WPF window can retain a rounded native size from the penultimate frame.
  int sequence=motionSequence;
  frames.Completed+=delegate{
   if(sequence!=motionSequence)return;
   BeginAnimation(prop,null);
   SetValue(prop,target);
  };
  BeginAnimation(prop,frames);
 }
 int DurationMs {get{return b.DurationMs>0?b.DurationMs:b.Mode==0?180:320;}}
 void Timing(StackPanel panel){
  b.DurationMs=DurationMs;
  var row=new DockPanel();
  var slider=new Slider{Orientation=Orientation.Horizontal,Minimum=50,Maximum=2000,Value=DurationMs,Margin=new Thickness(0,9,0,16),TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,SmallChange=10,LargeChange=100};
  var input=new TextBox{Text=DurationMs.ToString(),Width=72,MaxLength=4,FontSize=16,Padding=new Thickness(5),TextAlignment=TextAlignment.Center,Background=Paint("#262E40"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderBrush=Paint("#536681")};
  System.Windows.Automation.AutomationProperties.SetName(input,"Duração em milissegundos");
  System.Windows.Automation.AutomationProperties.SetName(slider,"Duração em milissegundos");
  bool syncing=false;
  slider.ValueChanged+=delegate{
   if(syncing)return;
   b.DurationMs=(int)slider.Value;input.Text=b.DurationMs.ToString();
  };
  input.TextChanged+=delegate{
   int n;
   if(int.TryParse(input.Text,out n)&&n>=50&&n<=2000){
    syncing=true;slider.Value=b.DurationMs=n;syncing=false;
   }
  };
  Action commit=delegate{
   int n;
   if(int.TryParse(input.Text,out n))slider.Value=Math.Max(50,Math.Min(2000,n));
   input.Text=b.DurationMs.ToString();
  };
  input.LostKeyboardFocus+=delegate{commit();};
  input.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;commit();input.SelectAll();}};
  input.PreviewTextInput+=(s,e)=>{e.Handled=e.Text.Any(c=>!char.IsDigit(c));};
  var unit=Label("ms",14);unit.Margin=new Thickness(7,0,0,0);DockPanel.SetDock(unit,Dock.Right);row.Children.Add(unit);
  input.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(input,Dock.Right);row.Children.Add(input);
  var desc=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  desc.Children.Add(Label("Duração da animação",15));
  desc.Children.Add(new TextBlock{Text="50 a 2000 ms por abertura ou fechamento.\nMenos tempo, mais rápido.",FontSize=12,Foreground=Paint("#B6C6DE"),Margin=new Thickness(0,5,0,0)});
  row.Children.Add(desc);panel.Children.Add(row);panel.Children.Add(slider);
  if(Environment.GetCommandLineArgs().Contains("--test")){
   slider.Value=475;if(input.Text!="475")throw new Exception("slider");
   input.Text="360";if(slider.Value!=360||DurationMs!=360)throw new Exception("input");
  }
 }
 void ExpansionOptions(StackPanel panel,Button preview){
  var row=new DockPanel{Margin=new Thickness(0,12,0,2)};
  var label=Label("Abertura",13);label.Width=105;row.Children.Add(label);
  var mode=new ComboBox{ItemsSource=new[]{"Clássica · uma etapa","Altura → largura","Largura → altura"},SelectedIndex=b.Mode,Padding=new Thickness(6),FontSize=13};
  row.Children.Add(mode);panel.Children.Add(row);
  var titleRow=new DockPanel{Margin=new Thickness(0,7,0,2)};
  var titleLabel=Label("Título",13);titleLabel.Width=105;titleRow.Children.Add(titleLabel);
  var position=new ComboBox{ItemsSource=new[]{"Automático","No topo · horizontal","Na lateral · vertical"},SelectedIndex=b.TitlePosition,Padding=new Thickness(6),FontSize=13};
  titleRow.Children.Add(position);panel.Children.Add(titleRow);
  position.SelectionChanged+=delegate{
   b.TitlePosition=position.SelectedIndex;LayoutBar();Display(true,true);preview.Content="Recolher";
  };
  var opts=new UniformGrid{Columns=2};
  Toggle(opts,"Abrir à esquerda",b.Leftward,v=>{b.Leftward=v;StyleBox();});
  Toggle(opts,"Abrir para cima",b.Upward,v=>{b.Upward=v;StyleBox();});
  panel.Children.Add(opts);
  var length=new StackPanel();panel.Children.Add(length);
  SliderFor(length,"Barra recolhida",80,500,b.Bar," px",v=>{b.Bar=v;Display(false,true);preview.Content="Expandir";});
  length.Visibility=b.Mode==0?Visibility.Collapsed:Visibility.Visible;
  mode.SelectionChanged+=delegate{
   b.Mode=mode.SelectedIndex;length.Visibility=b.Mode==0?Visibility.Collapsed:Visibility.Visible;
   LayoutBar();Display(false,true);preview.Content="Expandir";
  };
 }
 void CheckExpansion(){
  var saved=b;b=b.Clone();b.Locked=false;
  for(int i=0;i<3;i++)foreach(bool left in new[]{true,false})foreach(bool up in new[]{true,false}){
   b.Mode=i;b.Leftward=left;b.Upward=up;LayoutBar();Display(false,true);UpdateLayout();
   if(Width!=(i==0?b.W:i==1?b.Bar:46)||Height!=(i==2?b.Bar:46)||Left!=(left?b.X+b.W-Width:b.X)||Top!=(up?b.Y+b.H-Height:b.Y))throw new Exception("collapsed");
   if(left&&!up)Capture((FrameworkElement)Content,"barra"+i+".png");
   Display(true,true);UpdateLayout();
   if(Width!=b.W||Height!=b.H||Left!=b.X||Top!=b.Y)throw new Exception("expanded");
   if(left&&!up)Capture((FrameworkElement)Content,"aberta"+i+".png");
  }
  b.Mode=1;b.Leftward=true;b.Upward=false;b.DurationMs=400;LayoutBar();Display(false,true);
  if(scroll.VerticalScrollBarVisibility!=ScrollBarVisibility.Hidden)throw new Exception("scroll");
  Action<int> wait=ms=>{
   var frame=new System.Windows.Threading.DispatcherFrame();
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
   timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();
   System.Windows.Threading.Dispatcher.PushFrame(frame);
  };
  wait(300);Display(true);UpdateLayout();
  if(SystemParameters.ClientAreaAnimation){
   foreach(var button in header.Children.Cast<UIElement>().Where(el=>el!=caption))
    if(button.Visibility!=Visibility.Collapsed)throw new Exception("early controls");
   wait(590);
   foreach(var button in header.Children.Cast<UIElement>().Where(el=>el!=caption))
    if(button.Visibility!=Visibility.Visible||button.Opacity<=0||button.Opacity>=1)throw new Exception("controls fade "+button.Visibility+" "+button.Opacity+" "+Width+" "+Height);
   wait(550);
  }
  foreach(var button in header.Children.Cast<UIElement>().Where(el=>el!=caption))
   if(button.Visibility!=Visibility.Visible||button.Opacity!=1)throw new Exception("controls");
  if(Width!=b.W||Height!=b.H||Left!=b.X)throw new Exception("animation "+Width+"x"+Height+" @"+Left+" expected "+b.W+"x"+b.H+" @"+b.X);
  var overflow=new Border{Height=800,Width=80};
  tiles.Children.Add(overflow);UpdateLayout();scroll.LineDown();UpdateLayout();
  if(scroll.VerticalOffset<=0||scroll.ComputedVerticalScrollBarVisibility==Visibility.Visible)throw new Exception("overflow");
  tiles.Children.Remove(overflow);scroll.ScrollToTop();UpdateLayout();
  foreach(var edge in edges){
   double w=Width,h=Height;
   edge.RaiseEvent(new DragDeltaEventArgs(4,4){RoutedEvent=Thumb.DragDeltaEvent});
   if(w==Width&&h==Height)throw new Exception("resize");
   edge.RaiseEvent(new DragDeltaEventArgs(-4,-4){RoutedEvent=Thumb.DragDeltaEvent});
  }
  b.Mode=2;b.Title="Games Diversos";b.H=361;b.Leftward=false;
  foreach(int pos in new[]{2,1}){
   b.TitlePosition=pos;b.W=205;StyleBox();Display(true,true);
   edges[6].RaiseEvent(new DragDeltaEventArgs(-300,0){RoutedEvent=Thumb.DragDeltaEvent});
   UpdateLayout();
   if(Width!=MinDrawerWidth||scroll.ViewportWidth<TileWidth||SideTitle!=(pos==2))throw new Exception("narrow layout");
   Capture((FrameworkElement)Content,"coluna"+pos+".png");
   Display(false,true);UpdateLayout();
   if(pos==1?Height!=46:Width!=46)throw new Exception("narrow bar");
  }
  b=saved;StyleBox();
 }
}


