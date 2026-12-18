using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using U=UpdatePaths;

sealed class Release {
 public Version Version;
 public string Notes,Hash;
 public byte[] Manifest;
 public const string App="Gavvy.exe", Meta="Gavvy.update";
 public static string Digest(byte[] b){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");
 }
 public static Release Parse(byte[] data){
  if(data.Length>16384)throw new InvalidDataException("Manifesto grande demais.");
  var text=new UTF8Encoding(false,true).GetString(data);
  var parts=text.Split(new[]{'\n'},4);
  if(parts.Length!=4)throw new InvalidDataException("Manifesto incompleto.");
  using(var rsa=new RSACryptoServiceProvider()){
   rsa.PersistKeyInCsp=false;
   rsa.FromXmlString(Trust.Public);
   if(!rsa.VerifyData(Encoding.UTF8.GetBytes(text.Substring(text.IndexOf('\n')+1)),
      CryptoConfig.MapNameToOID("SHA256"),Convert.FromBase64String(parts[0])))
    throw new InvalidDataException("Assinatura inválida. O pacote foi recusado.");
  }
  var version=new Version(parts[1]);
  if(version.ToString(3)!=parts[1]||!Regex.IsMatch(parts[2],"^[A-F0-9]{64}$"))
   throw new InvalidDataException("Versão ou resumo inválido.");
  return new Release{Version=version,Hash=parts[2],Notes=parts[3],Manifest=data};
 }
 public void Verify(byte[] bytes){
  if(Digest(bytes)!=Hash)throw new InvalidDataException("O executável não corresponde à assinatura.");
 }
 public static Release Load(string dir){
  Release r=Parse(File.ReadAllBytes(Path.Combine(dir,Meta)));
  r.Verify(File.ReadAllBytes(Path.Combine(dir,App)));return r;
 }
}

static partial class Updater {
 static bool accepted;
 const string Origin="https://github.com/dev-davidandrade/gavvy/releases/";
 static string History {get{return U.Slot("Versoes");}}
 static string Profile {get{return Path.Combine(U.Data,"caixas.xml");}}
 static string Snapshot(string id){
  Guid guid;
  if(!Guid.TryParseExact(id,"N",out guid))throw new InvalidDataException("Identificador de backup inválido.");
  return Path.Combine(History,id);
 }
 static bool Transient(WebException e){
  var response=e.Response as HttpWebResponse;
  if(response!=null){
   int code=(int)response.StatusCode;
   return code==408||code==500||code==502||code==503||code==504;
  }
  switch(e.Status){
   case WebExceptionStatus.ConnectionClosed:
   case WebExceptionStatus.KeepAliveFailure:
   case WebExceptionStatus.ReceiveFailure:
   case WebExceptionStatus.SendFailure:
   case WebExceptionStatus.ConnectFailure:
   case WebExceptionStatus.Timeout:
   case WebExceptionStatus.PipelineFailure:
   case WebExceptionStatus.NameResolutionFailure:
    return true;
   default:return false;
  }
 }
 static byte[] RetryRead(Func<byte[]> read){
  for(int attempt=0;;attempt++){
   try{return read();}
   catch(WebException e){
    if(attempt>=2||!Transient(e))throw;
    if(e.Response!=null)e.Response.Close();
   }
   catch(IOException e){
    if(attempt>=2)throw new WebException("Conexão interrompida.",e,WebExceptionStatus.ReceiveFailure,null);
   }
   Thread.Sleep(450*(attempt+1));
  }
 }
 static byte[] Download(string suffix,int max){
  return RetryRead(delegate{return ReadOnce(suffix,max);});
 }
 static byte[] ReadOnce(string suffix,int max){
  var req=(HttpWebRequest)WebRequest.Create(Origin+suffix);
  req.UserAgent="Gavvy/1.2";req.Timeout=15000;req.ReadWriteTimeout=15000;
  req.MaximumAutomaticRedirections=5;
  req.KeepAlive=false;
  req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  using(var res=(HttpWebResponse)req.GetResponse())
  using(var input=res.GetResponseStream())
  using(var output=new MemoryStream()){
   if(res.ResponseUri.Scheme!="https"||res.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException("Resposta inválida do GitHub.");
   int count;var buffer=new byte[16384];
   while((count=input.Read(buffer,0,buffer.Length))>0){
    if(output.Length+count>max)throw new InvalidDataException("Arquivo acima do limite permitido.");
    output.Write(buffer,0,count);
   }
   if(res.ContentLength>=0&&output.Length!=res.ContentLength)throw new EndOfStreamException();
   return output.ToArray();
  }
 }
 static void ReplaceFile(string path,byte[] bytes){
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    f.Write(bytes,0,bytes.Length);f.Flush(true);
   }
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static void Install(Release r,byte[] bytes){
  r.Verify(bytes);
  ReplaceFile(Path.Combine(U.Home,Release.App),bytes);
  ReplaceFile(Path.Combine(U.Home,Release.Meta),r.Manifest);
  Release.Load(U.Home);
 }
 // Only restore missing private shortcut copies. Never overwrite the user's external files.
 static void CopyLinks(string from,string to){
  string source=Path.Combine(from,"Atalhos");
  if(!Directory.Exists(source))return;
  if((File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)throw new IOException("Pasta de atalhos redirecionada.");
  foreach(string dir in Directory.GetDirectories(source)){
   var name=Path.GetFileName(dir);
   if(!Regex.IsMatch(name,"^[a-fA-F0-9]{24}$")||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
   foreach(string file in Directory.GetFiles(dir)){
    if(!Regex.IsMatch(file,@"\.(lnk|url)$",RegexOptions.IgnoreCase)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)continue;
    string dest=Path.Combine(to,"Atalhos",name,Path.GetFileName(file));
    if(File.Exists(dest))continue;
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    File.Copy(file,dest);
   }
  }
 }
 static string Backup(){
  var old=Release.Load(U.Home);
  var id=Guid.NewGuid().ToString("N");
  string dir=Snapshot(id);
  Directory.CreateDirectory(dir);
  File.Copy(Path.Combine(U.Home,Release.App),Path.Combine(dir,Release.App));
  File.WriteAllBytes(Path.Combine(dir,Release.Meta),old.Manifest);
  if(File.Exists(Profile))File.Copy(Profile,Path.Combine(dir,"caixas.xml"));
  if(File.Exists(Path.Combine(U.Data,"central.xml")))File.Copy(Path.Combine(U.Data,"central.xml"),Path.Combine(dir,"central.xml"));
  CopyLinks(U.Data,dir);
  Release.Load(dir);
  File.WriteAllText(Path.Combine(dir,"complete"),old.Version.ToString());
  return id;
 }
 static void RestoreProfile(string dir){
  string xml=Path.Combine(dir,"caixas.xml");
  if(!File.Exists(xml))return;
  CopyLinks(dir,U.Data);
  if(File.Exists(Path.Combine(dir,"central.xml")))ReplaceFile(Path.Combine(U.Data,"central.xml"),File.ReadAllBytes(Path.Combine(dir,"central.xml")));
  ReplaceFile(Profile,File.ReadAllBytes(xml));
 }
 static List<string> Copies(){
  if(!Directory.Exists(History))return new List<string>();
  return Directory.GetDirectories(History).Where(d=>Regex.IsMatch(Path.GetFileName(d),"^[a-f0-9]{32}$")&&
   File.Exists(Path.Combine(d,"complete"))).OrderByDescending(d=>File.GetLastWriteTimeUtc(Path.Combine(d,"complete"))).ToList();
 }
 static void Prune(){
  var seen=new HashSet<Version>();
  foreach(var dir in Copies()){
   try{
    var v=Release.Load(dir).Version;
    if(seen.Add(v)&&seen.Count<=3)continue;
    if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0)Directory.Delete(dir,true);
   }catch(Exception){/* A locked or unreadable copy must not block startup. */}
  }
 }
 static Process Launch(string args){
  return Process.Start(new ProcessStartInfo(Path.Combine(U.Home,Release.App),args){UseShellExecute=false,WorkingDirectory=U.Home});
 }
 static void StopApp(){
  EventWaitHandle stop;
  if(EventWaitHandle.TryOpenExisting(U.Stop,out stop)){using(stop)stop.Set();}
  using(var m=new Mutex(false,U.Desktop)){
   try{if(!m.WaitOne(12000))throw new IOException("Fechar o Gavvy pelo ícone perto do relógio e tentar de novo.");}
   catch(AbandonedMutexException){}
   m.ReleaseMutex();
  }
  // The desktop mutex is released slightly before the process unmaps its image.
  Thread.Sleep(450);
 }
 static bool Boot(string id){
  using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\GavvyReady"+id))
  using(var app=Launch("--trial "+id)){
   for(int i=0;i<360;i++){
    if(app.HasExited)return false;
    if(ready.WaitOne(250))return !app.HasExited;
   }
   if(!app.HasExited){app.Kill();app.WaitForExit(5000);}
   return false;
  }
 }
 static void Skip(Version version){
  Version old;
  if(!Version.TryParse(U.Read("skip"),out old)||version>old)U.Write("skip",version.ToString());
 }
 static bool Ignored(Version v){
  Version old;return Version.TryParse(U.Read("skip"),out old)&&v<=old;
 }
 static void Revert(){
  string[] p=U.Read("pending").Split('|');
  if(p.Length!=3)throw new InvalidDataException("Registro de recuperação inválido.");
  var dir=Snapshot(p[1]);var old=Release.Load(dir);
  Install(old,File.ReadAllBytes(Path.Combine(dir,Release.App)));
  RestoreProfile(dir);
  var failed=new Version(p[2]);
  if(failed>old.Version)Skip(failed);
  U.Write("session","");
  File.Delete(U.Slot("pending"));
 }
 static void Change(Release next,byte[] bytes,string restore){
  next.Verify(bytes);
  StopApp();
  try{
   var old=Release.Load(U.Home);
   string previous=Backup(),id=Guid.NewGuid().ToString("N");
   U.Write("pending",id+"|"+previous+"|"+next.Version);
   Install(next,bytes);
   if(restore!=null)RestoreProfile(restore);
   if(!Boot(id))throw new IOException("A versão escolhida não concluiu a inicialização em 90 segundos.");
   if(old.Version>next.Version)Skip(old.Version);
   File.Delete(U.Slot("pending"));
  }catch(Exception e){
   if(File.Exists(U.Slot("pending"))){StopApp();Revert();}
   Launch("--startup");
   throw new IOException(e.Message+"\nO Gavvy voltou à versão anterior.");
  }
  Prune();
 }
 static void Info(string s){MessageBox.Show(s,"Gavvy · Atualizações",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 static int Choose(string heading,string text,params string[] labels){
  int result=-1;
  using(var form=new Form{Text="Gavvy · "+heading,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(520,268),
    FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,TopMost=true,
    BackColor=Color.FromArgb(24,31,46),ForeColor=Color.White,Font=new Font("Segoe UI",10)}){
   form.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Text=text.Replace("\r","").Replace("\n","\r\n"),
    BackColor=form.BackColor,ForeColor=form.ForeColor,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,
    Location=new Point(22,20),Size=new Size(482,173),TabStop=false});
   for(int i=0;i<labels.Length;i++){
    int index=i;
    var b=new Button{Text=labels[i],Location=new Point(18+i*163,207),Size=new Size(155,44),
     BackColor=i==0?Color.FromArgb(43,99,197):Color.FromArgb(50,61,83),FlatStyle=FlatStyle.Flat};
    b.FlatAppearance.BorderSize=0;
    b.Click+=delegate{result=index;form.Close();};form.Controls.Add(b);
   }
   form.Shown+=delegate{form.Controls[labels.Length].Focus();};
   form.ShowDialog();
  }
  return result;
 }
 static void HistoryDialog(){
  var options=new List<string>();var folders=new List<string>();
  foreach(var dir in Copies()){
   try{
    var r=Release.Load(dir);
    options.Add(r.Version+" · "+File.GetLastWriteTime(Path.Combine(dir,"complete")).ToString("dd/MM"));
    folders.Add(dir);
   }catch(Exception){continue;}
   if(options.Count==3)break;
  }
  if(options.Count==0){Info("Ainda não há backups válidos. A primeira atualização pelo Gavvy criará um.");return;}
  string current;
  bool damaged=false;
  try{current=Release.Load(U.Home).Version.ToString();}
  catch(Exception){damaged=true;current="arquivos ausentes ou inválidos";}
  int choice=Choose("Histórico e restauração","Versão instalada · "+current+
    "\n\nEscolher uma cópia local para restaurar.\nA próxima tela permite escolher quais configurações manter.\n\nFechar esta janela para cancelar.",options.ToArray());
  if(choice<0)return;
  var folder=folders[choice];var next=Release.Load(folder);
  int action=Choose("Restaurar "+next.Version,"O Gavvy vai fechar e reiniciar. Uma cópia do estado atual será guardada.\n\nManter gavetas conserva o layout atual. Usar backup recupera o layout e os atalhos guardados na data escolhida.",
   "Manter gavetas","Usar backup","Cancelar");
  if(action!=0&&action!=1)return;
  var bytes=File.ReadAllBytes(Path.Combine(folder,Release.App));
  if(damaged){
   StopApp();
   if(File.Exists(Profile))File.Copy(Profile,U.Slot("antes-reparo-"+Guid.NewGuid().ToString("N")+".xml"));
   Install(next,bytes);
   if(action==1)RestoreProfile(folder);
   U.Write("session","");Launch("--startup");return;
  }
  Change(next,bytes,action==1?folder:null);
 }
 static void Check(bool silent){
  if(silent&&!U.Due())return;
  var current=Release.Load(U.Home);
  if(silent)U.Later(1);
  Release next;
  try{next=Release.Parse(Download("latest/download/Gavvy.update",16384));}
  catch(WebException e){
   var response=e.Response as HttpWebResponse;
   if(response==null||response.StatusCode!=HttpStatusCode.NotFound)throw;
   var tag=Regex.Match(response.ResponseUri.AbsolutePath,@"/download/v(\d+\.\d+\.\d+)/Gavvy\.update$");
   response.Close();
   Version published;
   if(!silent){
    if(tag.Success&&Version.TryParse(tag.Groups[1].Value,out published)&&published<current.Version)
     Info("Você já usa o Gavvy "+current.Version+". A versão pública mais recente no GitHub é a "+published+".");
    else Info("O GitHub ainda não oferece o pacote de atualização. Versão instalada · "+current.Version+".\n\nTentar novamente mais tarde.");
   }
   return;
  }
  U.Later(30);
  if(next.Version<=current.Version||(silent&&Ignored(next.Version))){
   if(!silent)Info("Você já está com a versão mais recente disponível. Versão instalada · "+current.Version);return;
  }
  int choice=Choose("Nova versão disponível","Gavvy "+current.Version+" → "+next.Version+"\n\n"+next.Notes+
    "\n\nO Gavvy fará um backup e reiniciará após a atualização.","Atualizar agora","Lembrar depois","Ignorar versão");
  if(choice==2){Skip(next.Version);return;}
  if(choice!=0){U.Later(7);return;}
  accepted=true;
  byte[] bytes=Download("download/v"+next.Version+"/Gavvy.exe",16*1024*1024);
  Change(next,bytes,null);
 }
 [STAThread] static int Main(string[] args){
  Application.EnableVisualStyles();
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  string mode=args.Length==0?"--history":args[0];
  bool first;
  using(var gate=new Mutex(true,U.Gate,out first)){
   if(!first)return 1;
   try{
    if(File.Exists(U.Slot("pending"))){
     StopApp();Revert();Launch("--startup");Info("O Gavvy recuperou a versão anterior após uma atualização interrompida.");
    }else if(mode=="--history")HistoryDialog();
    else if(mode=="--check"||mode=="--auto")Check(mode=="--auto");
    else if(mode=="--recover")Launch("--startup");
    return 0;
   }catch(WebException e){
    var response=e.Response as HttpWebResponse;
    string detail=response!=null?"HTTP "+(int)response.StatusCode:e.Status.ToString();
    if(response!=null)response.Close();
    if(mode!="--auto"||accepted){
     string reason=e.Status==WebExceptionStatus.TrustFailure||e.Status==WebExceptionStatus.SecureChannelFailure
      ?"Não foi possível validar a conexão segura com o GitHub."
      :"Não foi possível concluir a conexão com o GitHub.";
     Info(reason+"\n\nO Gavvy continua instalado. Verificar a conexão e tentar novamente mais tarde.\n\nDetalhe · "+detail);
    }
    return 1;
   }catch(Exception e){
    bool pending=File.Exists(U.Slot("pending"));
    if(mode!="--auto"||accepted||pending)Info(e.Message+(pending?"\nAbrir Recuperar Gavvy no menu Iniciar.":""));
    return 1;
   }
  }
 }
}
