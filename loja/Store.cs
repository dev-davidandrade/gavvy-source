using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using F=System.Windows.Forms;

[assembly:System.Reflection.AssemblyVersion("1.2.3.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.2.3.0")]
[assembly:System.Reflection.AssemblyProduct("Gavvy")]
[assembly:System.Reflection.AssemblyCompany("David Daniel")]

static class Startup {
 public static void Toggle(){Process.Start("ms-settings:startupapps");}
 public static void Add(F.ContextMenuStrip menu){
  menu.Items.Add(new F.ToolStripSeparator());
  menu.Items.Add("Configurar inicialização no Windows",null,delegate{
   try{Toggle();}catch(Exception e){MessageBox.Show(e.Message,Program.Product);}
  });
  menu.Items.Add(new F.ToolStripSeparator());
 }
}

partial class Program {
 const string Family="DavidDaniel.Gavvy_p26x5af2x8xqc";
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int GetCurrentPackageFamilyName(ref int size,StringBuilder family);
 static bool CheckPackage(){
  int size=128;
  var name=new StringBuilder(size);
  if(GetCurrentPackageFamilyName(ref size,name)==0&&name.ToString()==Family)return true;
  MessageBox.Show("Abrir o Gavvy pelo pacote instalado da Microsoft Store.",Product);
  return false;
 }
 static void OpenStore(){Process.Start("ms-windows-store://pdp/?ProductId=9PJM83SXFQMD");}
 static void PrepareProfile(string local){
  folder=Path.Combine(local,"Packages",Family,"LocalState","Perfil");
  if(Directory.Exists(folder))return;
  string old=Path.Combine(local,"Gavvy");
  if(!File.Exists(Path.Combine(old,"caixas.xml")))old=Path.Combine(local,"Nicho");
  string staging=folder+"-"+Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(staging);
  // Commit once. MigrateShortcuts then imports referenced shortcuts into this profile.
  foreach(string file in new[]{"caixas.xml","central.xml"}){
   string source=Path.Combine(old,file);
   if(File.Exists(source))File.Copy(source,Path.Combine(staging,file));
  }
  Directory.Move(staging,folder);
 }
 static void CheckImport(){
  string temp=folder;
  folder=Path.Combine(temp,"Nicho");
  Directory.CreateDirectory(folder);
  string source=Path.Combine(folder,"exemplo.url");
  File.WriteAllText(source,"[InternetShortcut]\r\nURL=https://example.org/");
  var box=new Box{Title="Teste",X=55};
  box.Files.Add(source);boxes.Add(box);Save();SavePreferences();
  var original=File.ReadAllText(config);
  PrepareProfile(temp);
  Load();
  if(!File.Exists(Preferences)||!MigrateShortcuts())throw new Exception("Perfil");
  string copy=boxes[0].Files[0];
  if(!copy.StartsWith(folder+"\\")||File.ReadAllText(copy)!=File.ReadAllText(source)||
    original!=File.ReadAllText(Path.Combine(temp,"Nicho","caixas.xml")))throw new Exception("Importação");
  boxes[0].X=99;Save();PrepareProfile(temp);Load();
  if(boxes[0].X!=99)throw new Exception("Reimportação");
  boxes.Clear();
  folder=Path.Combine(temp,"Teste");
 }
}
