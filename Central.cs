using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Automation;
using System.Xml.Serialization;
using Microsoft.Win32;

partial class PanelWindow {
 public void SetVisible(bool value){
  b.Concealed=!value;
  if(value){if(!IsVisible)Show();Bottom();Peek();}else Hide();
 }
 public void LockBox(bool value){b.Locked=value;StyleBox();}
}

partial class Program {
 static Center center;
 static bool demo=false;
 static int theme,click;
 static Box defaultStyle;
 static string Preferences {get{return Path.Combine(folder,"central.xml");}}
 static void LoadCenterPreferences(){
  if(!File.Exists(Preferences))return;
  try{
   using(var file=File.OpenRead(Preferences)){
    var p=(CenterOptions)new XmlSerializer(typeof(CenterOptions)).Deserialize(file);
    theme=p.Theme;click=p.Click;defaultStyle=p.Style;
   }
  }catch(Exception){theme=click=0;defaultStyle=null;}
 }
 static void SavePreferences(){
  Directory.CreateDirectory(folder);
  using(var file=File.Create(Preferences+".tmp"))
   new XmlSerializer(typeof(CenterOptions)).Serialize(file,new CenterOptions{Theme=theme,Click=click,Style=defaultStyle});
  if(File.Exists(Preferences))File.Replace(Preferences+".tmp",Preferences,null);else File.Move(Preferences+".tmp",Preferences);
 }
 static void ShowAll(){foreach(var w in windows)w.SetVisible(true);Save();}
 static void LockAll(bool locked){foreach(var w in windows)w.LockBox(locked);Save();}
 static void TrayAction(){if(click==1)ShowAll();else if(click==2)Create();else ShowCenter();}
 static void ShowCenter(int page=-1){
  if(center==null){
   center=new Center();
   center.Closed+=delegate{center=null;if(demo)app.Shutdown();};
   center.Show();
  }
  if(page>=0)center.Go(page);
  if(center.WindowState==WindowState.Minimized)center.WindowState=WindowState.Normal;
  center.Activate();
 }
 static void RefreshCenter(){
  var current=center;
  if(current!=null&&!current.Queued){
   current.Queued=true;
   OnUI(delegate{current.Queued=false;if(center==current)current.Draw();});
  }
 }
 static void TestCenter(){
  TrayAction();var first=center;TrayAction();
  if(first==null||first!=center||boxes.Count!=2)throw new Exception("tray routing");
  for(int i=0;i<Center.PageCount;i++){center.Go(i);center.UpdateLayout();}
  windows[0].SetVisible(false);windows[0].RestoreDesktop();windows[0].Peek();
  if(windows[0].IsVisible||!boxes[0].Concealed)throw new Exception("hidden drawer");
  boxes[0].Badge=4;LockAll(true);ShowAll();
  if(windows.Any(w=>!w.IsVisible)||boxes.Any(b=>!b.Locked||b.Concealed))throw new Exception("center actions");
  LockAll(false);
  theme=1;center.SelectStyle(2);SavePreferences();
  defaultStyle=null;theme=0;LoadCenterPreferences();
  if(theme!=1||defaultStyle==null||defaultStyle.Files.Count!=0||center.SelectedStyle()!=2||defaultStyle.Id!=boxes[1].Id)throw new Exception("preferences");
  var savedTitle=boxes[1].Title;boxes[1].Title=boxes[0].Title;
  if(center.SelectedStyle()!=2||boxes[1].StyledLike(boxes[0]).Id!=boxes[1].Id)throw new Exception("style identity");
  boxes[1].Title=savedTitle;
  center.SelectStyle(0);if(center.SelectedStyle()!=0)throw new Exception("style reset");
  theme=0;defaultStyle=null;File.Delete(Preferences);
  center.Close();if(center!=null)throw new Exception("center lifetime");
 }
 static void PreviewCenter(){
  folder=Path.Combine(Path.GetTempPath(),"GavvyPreview-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  try{
   int n=0;
   foreach(string title in new[]{"Games RPG","Games Diversos","Meus atalhos"}){
    var b=new Box{Title=title,Locked=true};
    b.Files.AddRange(Enumerable.Repeat("Exemplo",n++<2?4:11));
    boxes.Add(b);
   }
#if !STORE
   installed=true;
#endif
   var c=new Center();
   c.Show();c.UpdateLayout();
   for(int i=0;i<Center.PageCount+2;i++){
    if(i==Center.PageCount)theme=1;
    if(i==Center.PageCount+1){theme=0;c.Height=480;}
    c.Go(i<Center.PageCount?i:0);c.UpdateLayout();
    PanelWindow.Capture((FrameworkElement)c.Content,"central-"+i+".png");
   }
   c.CheckLayout();
   for(theme=0;theme<=1;theme++){
    c.Go(1);c.UpdateLayout();c.CaptureBadgeMenu();
   }
   theme=0;c.Height=624;c.Go(0);c.UpdateLayout();
   c.CheckStyleSelection();
   c.Close();
   File.WriteAllText(Path.Combine(folder,"ok.txt"),"ok");
  }catch(Exception e){File.WriteAllText(Path.Combine(folder,"erro.txt"),e.ToString());Environment.Exit(1);}
  Environment.Exit(0);
 }
 sealed class Center:Window {
  public bool Queued;
  int page;
  bool light,demoAuto=true;
  Brush ink,muted,accent,line,card,hover,active;
  StackPanel body;
  ScrollViewer scroll;
  public const int PageCount=6;
  readonly string[] titles={"Início","Gavetas","Geral","Atualizações","Recuperação","Sobre"};
  readonly string[] nav={"\uE80F","\uE7B8","\uE713","\uE895","\uE777","\uE946"};
  readonly string[] symbols={
   "M9,6 L15,6 C19,4 21,9 22,17 Q22,22 18,19 L15,16 H9 L6,19 Q2,22 2,17 C3,9 5,4 9,6 M6,11 H10 M8,9 V13 M16,12 h.1 M18,10 h.1",
   "M12,2 A4,4 0 1 0 12,10 A4,4 0 1 0 12,2 M12,10 V15 M5,13 H19 L22,18 V21 H2 V18 Z M2,18 H22 M6,10 V13",
   "M2,7 Q2,4 4,4 H9 L12,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 Z",
   "M12,2 L15,9 22,10 17,15 18,22 12,18 6,22 7,15 2,10 9,9 Z",
   "M3,7 H21 Q22,7 22,9 V19 H2 V9 Q2,7 3,7 M8,7 V4 H16 V7 M2,12 H22 M12,11 V14",
   "M9,17 V5 L21,3 V15 M9,17 A3.5,3 0 1 1 2,17 A3.5,3 0 1 1 9,17 M21,15 A3.5,3 0 1 1 14,15 A3.5,3 0 1 1 21,15"};
  readonly string[] colors={"#BEA2FF","#71E5ED","#FFCA79","#FF91AF","#93B8FF","#76E0B0"};
  readonly string[] names={"Controle","Joystick","Pasta","Estrela","Trabalho","Música"};
  static Brush Paint(string value){return (Brush)new BrushConverter().ConvertFromString(value);}
  public Center(){
   using(var logo=System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath)){
    if(logo!=null)Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(logo.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
   }
   Title=Program.Product;FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./fonts/#Poppins, Segoe UI");FontSize=15;
   TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
   UseLayoutRounding=true;SnapsToDevicePixels=true;
   Width=Math.Min(1030,SystemParameters.WorkArea.Width);Height=Math.Min(725,SystemParameters.WorkArea.Height);
   MinWidth=740;MinHeight=470;WindowStartupLocation=WindowStartupLocation.CenterScreen;
   WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=38,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(15),UseAeroCaptionButtons=false});
   StateChanged+=delegate{if(WindowState!=WindowState.Minimized)Draw();};
   Activated+=delegate{if(page==2||page==0)Draw();};
   Draw();
  }
  public void CheckStyleSelection(){
   var options=body.Children.OfType<WrapPanel>().Last();
   ((Button)options.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Go(2);Go(0);UpdateLayout();
   var selected=(Button)body.Children.OfType<WrapPanel>().Last().Children[1];
   if(selected.Background!=accent||SelectedStyle()!=1)throw new Exception("style highlight");
   PanelWindow.Capture((FrameworkElement)Content,"estilo.png");
  }
  public void CheckLayout(){
   if(scroll.ScrollableHeight<=0)throw new Exception("Rolagem ausente");
   scroll.ScrollToBottom();UpdateLayout();
   if(scroll.VerticalOffset<=0)throw new Exception("Rolagem bloqueada");
   Height=624;Go(1);UpdateLayout();
   var panel=(DockPanel)body.Children.OfType<Border>().First().Child;
   var edit=panel.Children.OfType<Button>().Last();
   var copy=(StackPanel)edit.Content;
   if(copy.TranslatePoint(new Point(),edit).X<10)throw new Exception("Margem do título");
   edit.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseEnterEvent});
   PanelWindow.Capture((FrameworkElement)Content,"gavetas-hover.png");
  }
  public void Go(int dest){page=dest;scroll=null;Draw();}
  TextBlock Text(string s,double size,Brush color,bool bold=false){
   return new TextBlock{Text=s,FontSize=size,Foreground=color,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
    VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
  }
  TextBlock Glyph(string s,double size,Brush color){
   var t=Text(s,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return t;
  }
  static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
  static void Docked(DockPanel panel,UIElement el,Dock side){DockPanel.SetDock(el,side);panel.Children.Add(el);}
  Button ButtonFor(UIElement content,string hint,Action run,Brush bg=null,Brush stroke=null,double height=43){
   var b=new Button{Content=content,Height=height,Padding=new Thickness(12,0,12,0),Cursor=Cursors.Hand,
    Background=bg??Brushes.Transparent,BorderBrush=stroke??Brushes.Transparent,BorderThickness=new Thickness(1)};
   AutomationProperties.SetName(b,hint);
   var block=new FrameworkElementFactory(typeof(Border));
   block.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));
   block.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
   block.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Button.BorderBrushProperty));
   block.SetValue(Border.BorderThicknessProperty,new Thickness(1));
   block.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Button.PaddingProperty));
   var child=new FrameworkElementFactory(typeof(ContentPresenter));
   child.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   child.SetValue(FrameworkElement.HorizontalAlignmentProperty,new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
   block.AppendChild(child);b.Template=new ControlTemplate(typeof(Button)){VisualTree=block};
   b.MouseEnter+=delegate{b.Background=bg==accent?Paint("#A8BFFF"):hover;};
   b.MouseLeave+=delegate{b.Background=bg??Brushes.Transparent;};
   b.Click+=delegate{try{run();}catch(Exception e){MessageBox.Show(this,e.Message,Program.Product);}};
   return b;
  }
  Button ActionButton(string label,string icon,Action run,bool primary=false){
   var fg=primary?Paint("#091226"):ink;
   var row=Row();
   if(icon!=""){var glyph=Glyph(icon,17,fg);glyph.Margin=new Thickness(0,0,10,0);row.Children.Add(glyph);}
   row.Children.Add(Text(label,16,fg,primary));
   var b=ButtonFor(row,label,run,primary?accent:card,primary?accent:line,46);
   b.Padding=new Thickness(24,0,24,0);b.HorizontalAlignment=HorizontalAlignment.Left;
   return b;
  }
  Button IconButton(string icon,string hint,Action run){
   var b=ButtonFor(Glyph(icon,icon=="\uE921"||icon=="\uE923"||icon=="\uE922"||icon=="\uE8BB"?12:18,ink),hint,run);b.Width=46;b.ToolTip=hint;b.Padding=new Thickness(0);return b;
  }
  void Navigation(DockPanel side,int i){
   var row=Row();
   row.Children.Add(new Border{Width=3,Height=27,Background=page==i?(Brush)new LinearGradientBrush(Color.FromRgb(122,219,255),Color.FromRgb(149,126,255),90):Brushes.Transparent,CornerRadius=new CornerRadius(2)});
   var glyph=Glyph(nav[i],19,page==i&&!light?Paint("#ABC8FF"):ink);glyph.Margin=new Thickness(14,0,16,0);row.Children.Add(glyph);
   row.Children.Add(Text(titles[i],16,ink,page==i));
   var btn=ButtonFor(row,titles[i],delegate{Go(i);},page==i?active:null,null,46);
   btn.HorizontalContentAlignment=HorizontalAlignment.Left;btn.Padding=new Thickness(0);btn.Margin=new Thickness(0,0,0,3);
   Docked(side,btn,i==PageCount-1?Dock.Bottom:Dock.Top);
  }
  public void Draw(){
   light=theme==1||(theme==2&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0))!=0);
   ink=Paint(light?"#172035":"#F5F6FC");muted=Paint(light?"#4B5770":"#B5BDD2");
   line=Paint(light?"#CCD3E1":"#464E62");card=Paint(light?"#FFFFFF":"#1D2332");
   accent=Paint("#8BA9FF");active=Paint(light?"#D8E4FF":"#383E5D");hover=Paint(light?"#E4EAFA":"#333D56");
   Background=Paint(light?"#F2F5FC":"#101421");
   var root=new DockPanel{Background=Background,LastChildFill=true,Margin=new Thickness(WindowState==WindowState.Maximized?8:0)};
   var bar=new DockPanel{Height=40,Background=Paint(light?"#F9FAFE":"#171926")};
   Docked(root,bar,Dock.Top);
   var controls=Row();WindowChrome.SetIsHitTestVisibleInChrome(controls,true);
   controls.Children.Add(IconButton("\uE921","Minimizar",delegate{WindowState=WindowState.Minimized;}));
   controls.Children.Add(IconButton(WindowState==WindowState.Maximized?"\uE923":"\uE922","Maximizar ou restaurar",delegate{WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}));
   controls.Children.Add(IconButton("\uE8BB","Fechar",Close));Docked(bar,controls,Dock.Right);
   var mark=new Image{Source=Icon,Width=22,Height=22,VerticalAlignment=VerticalAlignment.Center};mark.Margin=new Thickness(16,0,10,0);Docked(bar,mark,Dock.Left);
   bar.Children.Add(Text(demo?Program.Product+"   ·   Demonstração":Program.Product,16,ink,true));
   var side=new DockPanel{LastChildFill=false,Margin=new Thickness(10,25,10,20)};
   var sidebar=new Border{Width=214,Child=side,Background=new LinearGradientBrush(
    ((SolidColorBrush)Paint(light?"#E7EBFA":"#191D2E")).Color,((SolidColorBrush)Paint(light?"#F3EAF5":"#2B1F30")).Color,120)};
   Docked(root,sidebar,Dock.Left);
   var version=Text("Versão "+typeof(Program).Assembly.GetName().Version.ToString(3),13,muted);
   version.Margin=new Thickness(53,0,0,0);Docked(side,version,Dock.Bottom);
   for(int i=0;i<PageCount;i++){
    if(i==3)Docked(side,new Border{Background=line,Height=1,Margin=new Thickness(12,16,12,18)},Dock.Top);
    Navigation(side,i);
   }
   double offset=scroll==null?0:scroll.VerticalOffset;
   body=new StackPanel{Margin=new Thickness(32,26,32,28)};
   scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   scroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),ScrollStyle());
   root.Children.Add(scroll);Content=root;
   var heading=new DockPanel();
   if(page==1)Docked(heading,ActionButton("Criar gaveta","\uE710",delegate{Create();windows.Last().Settings();},true),Dock.Right);
   var title=new StackPanel();title.Children.Add(Text(titles[page],34,ink,true));
   if(page==1)title.Children.Add(Text(Count(boxes.Count,"gaveta","gavetas")+"   •   "+Count(boxes.Sum(x=>x.Files.Count),"atalho","atalhos"),16,muted));
   heading.Children.Add(title);body.Children.Add(heading);
   if(page==1)DrawBoxes();
   else DrawSettings();
   scroll.ScrollToVerticalOffset(offset);
  }
  static string Count(int n,string one,string many){return n+" "+(n==1?one:many);}
  Style ScrollStyle(){
   var style=(Style)System.Windows.Markup.XamlReader.Parse(@"
    <Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
     <Setter Property='Width' Value='14'/>
     <Setter Property='Margin' Value='0,10,3,10'/>
     <Setter Property='Template'><Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
       <Grid Background='Transparent'>
        <Grid.Resources>
         <ControlTemplate TargetType='RepeatButton' x:Key='Page' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
          <Border Background='Transparent'/>
         </ControlTemplate>
        </Grid.Resources>
        <Border Background='{TemplateBinding Background}' Width='6' CornerRadius='3'/>
        <Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
         <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Template='{StaticResource Page}'/></Track.DecreaseRepeatButton>
         <Track.Thumb><Thumb Cursor='Hand' Background='{TemplateBinding Foreground}'>
          <Thumb.Template><ControlTemplate TargetType='Thumb'>
           <Border Background='Transparent'><Border Name='Grip' Width='6' CornerRadius='4'>
            <Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='0,1'>
             <GradientStop Color='#79D3F5' Offset='0'/><GradientStop Color='#819FFE' Offset='.48'/><GradientStop Color='#9580F6' Offset='1'/>
            </LinearGradientBrush></Border.Background>
           </Border></Border>
           <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'>
            <Setter TargetName='Grip' Property='Width' Value='8'/>
            <Setter TargetName='Grip' Property='Background' Value='#819FFF'/>
           </Trigger></ControlTemplate.Triggers>
          </ControlTemplate></Thumb.Template>
         </Thumb></Track.Thumb>
         <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Template='{StaticResource Page}'/></Track.IncreaseRepeatButton>
        </Track>
       </Grid>
      </ControlTemplate>
     </Setter.Value></Setter>
    </Style>");
   style.Setters.Add(new Setter(Control.BackgroundProperty,card));
   style.Setters.Add(new Setter(Control.ForegroundProperty,Paint(light?"#9AAAC6":"#657394")));
   return style;
  }
  void Section(string label){
   if(page==0){
    var group=new DockPanel{Margin=new Thickness(0,20,0,13)};
    var name=Text(label,18,ink,true);name.Margin=new Thickness(0,0,14,0);
    Docked(group,name,Dock.Left);
    group.Children.Add(new Border{Height=1,Background=line,VerticalAlignment=VerticalAlignment.Center});
    body.Children.Add(group);return;
   }
   var txt=Text(label,21,ink,true);txt.Margin=new Thickness(0,22,0,14);body.Children.Add(txt);
  }
  Border Card(UIElement inner){
   return new Border{Background=card,BorderBrush=line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),
    Margin=new Thickness(0,0,0,12),Padding=new Thickness(16,14,14,14),Child=inner};
  }
  Border Badge(int icon){
   var color=(SolidColorBrush)Paint(colors[icon]);
   var stroke=light?Paint(new[]{"#643AB8","#007782","#995500","#A72553","#3259AC","#067049"}[icon]):color;
   var path=new System.Windows.Shapes.Path{Data=Geometry.Parse(symbols[icon]),Stroke=stroke,StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round,
    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=24,Height=24};
   var tile=new Viewbox{Width=35,Height=35,Child=path};
   return new Border{Child=tile,Width=60,Height=54,Background=new SolidColorBrush(Color.FromArgb(light?(byte)65:(byte)44,color.Color.R,color.Color.G,color.Color.B)),CornerRadius=new CornerRadius(10)};
  }
  ContextMenu PopupMenu(){
   var menu=new ContextMenu{Background=card,Foreground=ink,BorderBrush=line,Padding=new Thickness(5),FontSize=14,MinWidth=166};
   // The system ContextMenu paints a light icon gutter even with a dark Background.
   menu.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
    <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='10' Padding='{TemplateBinding Padding}' SnapsToDevicePixels='True'>
     <ItemsPresenter KeyboardNavigation.DirectionalNavigation='Cycle'/>
    </Border></ControlTemplate>");
   var style=new Style(typeof(MenuItem));
   style.Setters.Add(new Setter(Control.ForegroundProperty,ink));
   style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.Transparent));
   style.Setters.Add(new Setter(Control.TemplateProperty,System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='MenuItem'>
    <Border Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>
     <DockPanel>
      <ContentPresenter Name='Symbol' ContentSource='Icon' VerticalAlignment='Center' Margin='0,0,10,0'/>
      <ContentPresenter ContentSource='Header' VerticalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property='Icon' Value='{x:Null}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
      <Setter TargetName='Symbol' Property='Visibility' Value='Collapsed'/>
     </Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>")));
   var over=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};
   over.Setters.Add(new Setter(Control.BackgroundProperty,hover));style.Triggers.Add(over);
   menu.Resources[typeof(MenuItem)]=style;
   return menu;
  }
  ContextMenu BadgeMenu(Box b){
   var menu=PopupMenu();
   for(int i=0;i<names.Length;i++){
    int index=i;
    var item=new MenuItem{Header=names[i],Padding=new Thickness(9,5,14,5),Icon=new Viewbox{Child=Badge(i),Width=25,Height=23}};
    item.Click+=delegate{b.Badge=index;Save();};menu.Items.Add(item);
   }
   return menu;
  }
  public void CaptureBadgeMenu(){
   var menu=BadgeMenu(boxes[0]);
   menu.PlacementTarget=this;
   menu.IsOpen=true;
   try{
    menu.UpdateLayout();
    PanelWindow.Capture(menu,light?"icones-claro.png":"icones-escuro.png");
   }finally{menu.IsOpen=false;}
  }
  void ChooseBadge(Box b,Button anchor){
   var menu=BadgeMenu(b);
   menu.PlacementTarget=anchor;menu.IsOpen=true;
  }
  void DrawBoxes(){
   Section("Suas gavetas");
   if(demo)Description("Usar o botão de visibilidade para exibir uma gaveta de exemplo na área de trabalho.");
   if(boxes.Count==0)Description("Criar uma gaveta para começar a organizar seus atalhos.");
   foreach(var b in boxes){
    int index=boxes.IndexOf(b);
    var dock=new DockPanel();
    var badge=ButtonFor(Badge(b.Badge<0||b.Badge>=names.Length?index%names.Length:b.Badge),"Escolher ícone",delegate{},null,null,56);
    badge.Click+=delegate{ChooseBadge(b,badge);};badge.ToolTip="Escolher ícone";badge.Padding=new Thickness(0);badge.Margin=new Thickness(0,0,10,0);
    Docked(dock,badge,Dock.Left);
    var actions=Row();
    actions.Children.Add(IconButton(b.Concealed?"\uED1A":"\uE7B3",b.Concealed?"Mostrar":"Ocultar",delegate{windows[boxes.IndexOf(b)].SetVisible(b.Concealed);Save();}));
    actions.Children.Add(IconButton(b.Locked?"\uE72E":"\uE785",b.Locked?"Destravar":"Travar",delegate{windows[boxes.IndexOf(b)].LockBox(!b.Locked);Save();}));
    var more=IconButton("\uE712","Ver mais opções",delegate{});
    more.Click+=delegate{DrawerMenu(b,more);};actions.Children.Add(more);
    Docked(dock,actions,Dock.Right);
    var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
    copy.Children.Add(Text(b.Title,19,ink,true));
    copy.Children.Add(Text(Count(b.Files.Count,"atalho","atalhos")+(b.Concealed?"  ·  Oculta":"")+
      "  ·  "+(b.ClickOnly?"Ao clicar no título":b.Hide?"Ao passar o mouse":"Manter aberta"),15,muted));
    var edit=ButtonFor(copy,"Personalizar "+b.Title,delegate{windows[boxes.IndexOf(b)].Settings();},null,null,56);
    edit.HorizontalContentAlignment=HorizontalAlignment.Stretch;edit.Padding=new Thickness(11,0,11,0);edit.ToolTip="Personalizar gaveta";
    dock.Children.Add(edit);body.Children.Add(Card(dock));
   }
   if(boxes.Count>0){
    Section("Ações rápidas");var row=Row();
    var show=ActionButton("Mostrar todas","\uE7B3",ShowAll);show.Margin=new Thickness(0,0,12,0);row.Children.Add(show);
    row.Children.Add(ActionButton("Travar todas","\uE72E",delegate{LockAll(true);}));body.Children.Add(row);
   }
  }
  void DrawerMenu(Box b,Button anchor){
   var menu=PopupMenu();
   Action<string,Action> item=(label,run)=>{
    var option=new MenuItem{Header=label,Padding=new Thickness(9,6,14,6)};
    option.Click+=delegate{if(boxes.Contains(b))run();};menu.Items.Add(option);
   };
   var w=windows[boxes.IndexOf(b)];
   item("Personalizar e renomear…",w.Settings);
   item("Localizar na área de trabalho",delegate{w.SetVisible(true);Save();WindowState=WindowState.Minimized;});
   item("Escolher ícone…",delegate{ChooseBadge(b,anchor);});
   menu.Items.Add(new Separator{Background=line,Margin=new Thickness(8,4,8,4),Height=1,
    Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Separator'><Border Background='{TemplateBinding Background}'/></ControlTemplate>")});
   item("Excluir gaveta…",delegate{Remove(w,b);});menu.PlacementTarget=anchor;menu.IsOpen=true;
  }
  void Description(string s){
   var t=Text(s,15,muted);t.TextWrapping=TextWrapping.Wrap;t.Margin=new Thickness(0,0,0,15);body.Children.Add(t);
  }
  void Setting(string label,string value,Action run){
   var panel=new DockPanel();
   Docked(panel,ActionButton(value,"",run),Dock.Right);
   var txt=Text(label,16,ink,true);txt.Margin=new Thickness(0,0,8,0);panel.Children.Add(txt);
   body.Children.Add(Card(panel));
  }
  Border ThemeSample(int mode){
   var panel=new Grid{ClipToBounds=true};
   bool dark=mode!=1;
   panel.Background=Paint(dark?"#111421":"#F2F5FF");
   if(mode==2)panel.Children.Add(new Border{Background=Paint("#F2F5FF"),Width=29,HorizontalAlignment=HorizontalAlignment.Right});
   panel.Children.Add(new Border{Background=Paint(dark?"#303854":"#CDD8F6"),Width=16,HorizontalAlignment=HorizontalAlignment.Left});
   panel.Children.Add(new Border{Background=Paint("#8CA9FF"),Margin=new Thickness(3,6,0,0),Width=10,Height=4,CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left});
   for(int i=0;i<3;i++)panel.Children.Add(new Border{Background=Paint(i==0?"#859FF8":dark?"#525D83":"#BDCBE8"),Margin=new Thickness(21,6+i*8,i==0?16:6,0),Height=4,CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Top});
   return new Border{Width=62,Height=34,Child=panel,Margin=new Thickness(0,0,12,0),BorderBrush=line,BorderThickness=new Thickness(1)};
  }
  void Choices(string[] labels,int selected,Action<int> apply,bool samples=false){
   var row=new WrapPanel();
   for(int i=0;i<labels.Length;i++){
    int k=i;var btn=ActionButton(labels[i],selected==i?"\uE73E":"",delegate{apply(k);SavePreferences();Draw();},selected==i);
    if(samples){
     ((StackPanel)btn.Content).Children.Insert(0,ThemeSample(i));
     btn.Height=62;btn.Padding=new Thickness(14,0,14,0);
    }
    btn.Margin=new Thickness(0,0,8,8);row.Children.Add(btn);
   }
   body.Children.Add(row);
  }
  public int SelectedStyle(){
   if(defaultStyle==null)return 0;
   int index=boxes.FindIndex(b=>b.Id==defaultStyle.Id);
   return index<0?boxes.Count+1:index+1;
  }
  public void SelectStyle(int index){
   if(index==0){defaultStyle=null;return;}
   if(index>boxes.Count)return;
   var source=boxes[index-1];
   // Keep a snapshot even if the original drawer is later edited or deleted.
   defaultStyle=new Box{Id=source.Id}.StyledLike(source);
   Save();
  }
  void DrawSettings(){
   if(page==2){
    Section("Inicializar");
#if STORE
    Setting("Inicializar com o Windows","Abrir configurações",Startup.Toggle);
#else
    if(demo)Description("Inicializar com o Windows somente na versão instalada.");
    else Setting("Inicializar com o Windows",Startup.Enabled?"Desativar":"Ativar",delegate{Startup.Toggle();Draw();});
#endif
    Section("Ao clicar no item da bandeja");
    Choices(new[]{"Abrir central","Mostrar todas","Criar gaveta"},click,i=>click=i);
    Section("Área de trabalho");
    Description("Clicar com o botão direito no item da bandeja para acessar a central e as ações rápidas.");
    Setting("Posição e tamanho das gavetas","Destravar todas",delegate{LockAll(false);});
   }else if(page==0){
    Section("Tema da central");
    Choices(new[]{"Escuro","Claro","Sistema"},theme,i=>theme=i,true);
    Section("Estilo das novas gavetas");
    Description("Copiar o visual e o comportamento de uma gaveta sem alterar o nome, os atalhos, o tamanho ou a posição.");
    var labels=boxes.Select(b=>b.Title).ToList();labels.Insert(0,"Padrão do "+Program.Product);
    int selected=SelectedStyle();
    if(selected==labels.Count)labels.Add("Estilo salvo");
    Choices(labels.ToArray(),selected,SelectStyle);
    if(defaultStyle!=null)Description("Estilo personalizado salvo para novas gavetas.");
#if STORE
    Section("Atualizações");
    Description("Gerenciar as atualizações do Gavvy pela Microsoft Store.");
#else
    Section("Atualizações automáticas");
    if(demo)Description("Simular a verificação sem consultar o GitHub durante a demonstração.");
    else if(installed)Description("Receber um aviso sobre novas versões e escolher quando instalar.");
    else{Description("Disponível na instalação completa do "+Program.Product+".");return;}
    bool enabled=demo?demoAuto:!File.Exists(UpdatePaths.Slot("off"));
    Setting("Verificar a cada 30 dias",enabled?"Desativar":"Ativar",delegate{
     if(demo)demoAuto=!enabled;
     else if(enabled)UpdatePaths.Write("off","1");
     else{UpdatePaths.Later(30);File.Delete(UpdatePaths.Slot("off"));}
     Draw();
    });
#endif
   }else if(page==3){
    Section(Program.Product+" "+typeof(Program).Assembly.GetName().Version.ToString(3));
#if STORE
    Setting("Microsoft Store","Abrir na loja",OpenStore);
   }else if(page==4){
#else
    if(!installed){Description("O atualizador está disponível na instalação completa do "+Program.Product+".");return;}
    Description("Procurar uma nova versão no GitHub ou ajustar a verificação automática em Início.");
    body.Children.Add(ActionButton("Verificar agora","\uE895",delegate{RunTool("--check");},true));
   }else if(page==4){
    Section("Versões anteriores");
    Description("Restaurar uma cópia local do aplicativo, das gavetas e dos atalhos internos ou manter o layout atual ao voltar.");
    if(installed)body.Children.Add(ActionButton("Ver histórico e restaurar","\uE777",delegate{RunTool("--history");},true));
#endif
    Section("Configurações locais");
    Description("Para fazer uma cópia manual, fechar o "+Program.Product+" e copiar a pasta inteira. Os arquivos de destino dos atalhos não estão incluídos.");
    body.Children.Add(ActionButton("Abrir pasta de dados","\uE8B7",delegate{System.Diagnostics.Process.Start(folder);}));
   }else{
    Section(Program.Product+" "+typeof(Program).Assembly.GetName().Version.ToString(3));
    Description("Organizar os atalhos da área de trabalho do Windows em gavetas.");
    Setting("Ajuda","Abrir manual",delegate{System.Diagnostics.Process.Start("https://github.com/dev-davidandrade/gavvy/blob/main/MANUAL.md");});
    Setting("Versões e suporte","Abrir GitHub",delegate{System.Diagnostics.Process.Start("https://github.com/dev-davidandrade/gavvy");});
#if STORE
    Setting("Licença","Ler termos de uso",delegate{System.Diagnostics.Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Termos.txt"));});
#else
    Setting("Licença","Ler termos de uso",delegate{System.Diagnostics.Process.Start("https://github.com/dev-davidandrade/gavvy/blob/main/LICENSE.txt");});
#endif
   }
  }
 }
}

public class CenterOptions {
 public int Theme,Click;
 public Box Style;
}
