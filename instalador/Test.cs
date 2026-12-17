using System;
using System.IO;
using System.Threading;
using U=UpdatePaths;
static partial class Updater {
 static void Expect(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK "+msg);}
 static void ApplyTest(string version,string profile){
  string folder=Path.Combine(U.Home,version);
  Change(Release.Load(folder),File.ReadAllBytes(Path.Combine(folder,Release.App)),profile);
 }
 public static void TestNetwork(){
  int calls=0;
  var bytes=RetryRead(delegate{
   if(++calls==1)throw new System.Net.WebException("offline",System.Net.WebExceptionStatus.ConnectionClosed);
   if(calls==2)throw new EndOfStreamException();
   return new byte[]{42};
  });
  Expect(calls==3&&bytes[0]==42,"reconexão após interrupção e leitura incompleta");
  calls=0;
  try{RetryRead(delegate{calls++;throw new System.Net.WebException("offline",System.Net.WebExceptionStatus.Timeout);});}
  catch(System.Net.WebException){Expect(calls==3,"limite de tentativas");}
  calls=0;
  try{RetryRead(delegate{calls++;throw new System.Net.WebException("TLS",System.Net.WebExceptionStatus.TrustFailure);});}
  catch(System.Net.WebException){Expect(calls==1,"recusar falha de confiança sem repetir");}
 }
 public static void Test(){
  TestNetwork();
  Directory.CreateDirectory(U.Data);
  File.WriteAllText(Profile,"<ArrayOfBox/>");
  U.Later(30);Expect(!U.Due(),"intervalo mensal");
  U.Later(-1);Expect(U.Due(),"verificação vencida");
  U.Write("off","1");Expect(!U.Due(),"desativação");
  var r=Release.Load(U.Home);
  var bad=(byte[])r.Manifest.Clone();bad[bad.Length-1]^=1;
  bool refused=false;try{Release.Parse(bad);}catch(InvalidDataException){refused=true;}
  Expect(refused,"manifesto adulterado rejeitado");
  refused=false;try{r.Verify(new byte[]{1});}catch(InvalidDataException){refused=true;}
  Expect(refused,"executável adulterado rejeitado");
  string shortcut=Path.Combine(U.Data,"Atalhos","0123456789ABCDEF12345678","exemplo.url");
  Directory.CreateDirectory(Path.GetDirectoryName(shortcut));
  File.WriteAllText(shortcut,"[InternetShortcut]\r\nURL=https://example.org/");
  Launch("--startup");
  for(int i=0;i<120&&!File.Exists(U.Slot("session"));i++)Thread.Sleep(500);
  Thread.Sleep(1200);
  ApplyTest("1.1.1",null);
  Expect(Release.Load(U.Home).Version.ToString()=="1.1.1"&&!File.Exists(U.Slot("pending")),"atualização com reinício");
  var saved=Copies()[0];
  Expect(File.Exists(Path.Combine(saved,"caixas.xml")),"backup do perfil");
  File.Delete(shortcut);
  bool failed=false;
  try{ApplyTest("1.1.2",null);}catch(IOException){failed=true;}
  Expect(failed&&Release.Load(U.Home).Version.ToString()=="1.1.1"&&!File.Exists(shortcut)&&Ignored(new Version("1.1.2")),"falha de inicialização, recuperação e bloqueio");
  for(int i=0;i<120&&!File.Exists(U.Slot("session"));i++)Thread.Sleep(500);
  Thread.Sleep(1200);
  ApplyTest("1.1.0",saved);
  Expect(Release.Load(U.Home).Version.ToString()=="1.1.0"&&File.Exists(shortcut),"restauração manual com atalho perdido");
  StopApp();
  string before=Backup();
  U.Write("pending",Guid.NewGuid().ToString("N")+"|"+before+"|1.1.1");
  ReplaceFile(Path.Combine(U.Home,Release.App),File.ReadAllBytes(Path.Combine(U.Home,"1.1.1",Release.App)));
  Revert();
  Expect(!File.Exists(U.Slot("pending"))&&Release.Load(U.Home).Version.ToString()=="1.1.0","interrupção entre os arquivos");
  Prune();Expect(Copies().Count==2,"histórico sem duplicatas");
 }
}
class TestEntry {static void Main(){try{Updater.Test();}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}}
