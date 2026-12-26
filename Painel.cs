using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Management;
using System.Net;
using System.Threading;
using System.Text.RegularExpressions;
using System.Linq;
using System.Globalization;

class Painel : Form { Ponte ponte=new Ponte();
 static string root=AppDomain.CurrentDomain.BaseDirectory, exe=Path.Combine(root,"llama","llama-server.exe");
 static string url="http://127.0.0.1:18089/";
 static Mutex mutex;
 static EventWaitHandle start,show,stop,game;
 NotifyIcon icon=new NotifyIcon();
 Label status,usage,idle;
 Button on,off;
 Process server;
 DateTime last;
 string signature="";
 bool ready,busy,checking,quitting;
 int minutes=15;
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 static EventWaitHandle Signal(string name){return new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\Qwen9B_"+name);}
 [STAThread] static void Main(string[] args){
  bool first;
  mutex=new Mutex(true,"Local\\Qwen9B_Manager",out first);
  start=Signal("start");show=Signal("show");stop=Signal("stop");game=Signal("game");
  string cmd=args.Length==0?"show":args[0];
  if(!first){(cmd=="start"?start:cmd=="stop"?stop:cmd=="game"?game:show).Set();return;}
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  var p=new Painel();
  if(cmd=="stop"||cmd=="game"){p.Shutdown();p.icon.Dispose();return;}
  p.Shown+=delegate{if(cmd=="start")p.Launch();};
  Application.Run(p);
  GC.KeepAlive(mutex);
 }
 Label Line(string text,int y,int size,Color color){
  Label l=new Label{Text=text,Location=new Point(24,y),Size=new Size(466,34),ForeColor=color,Font=new Font("Segoe UI",size)};
  Controls.Add(l);return l;
 }
 Button ActionButton(string title,int x,int width,Color color,Action action){
  var b=new Button{Text=title,Location=new Point(x,192),Size=new Size(width,42),FlatStyle=FlatStyle.Flat,BackColor=color,ForeColor=Color.White,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};Controls.Add(b);return b;
 }
 Process Own(){return Process.GetProcessesByName("llama-server").FirstOrDefault(p=>{try{return string.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase);}catch{return false;}});}
 Painel(){
  Text="IA Local   /   Qwen";Font=new Font("Segoe UI",10);ClientSize=new Size(516,302);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;BackColor=Color.FromArgb(20,29,43);Icon=SystemIcons.Application;
  Line("Qwen3.5  9B    /    Q4_K_M",18,17,Color.White);
  status=Line("Desligada",64,13,Color.Turquoise);
  usage=Line("RAM e VRAM do servidor livres",108,10,Color.WhiteSmoke);
  idle=Line("Desligamento após 15 min sem solicitações",142,10,Color.LightSteelBlue);
  on=ActionButton("Ligar IA",24,136,Color.Teal,Launch);
  off=ActionButton("Desligar IA",171,144,Color.FromArgb(164,59,74),Shutdown);
  ActionButton("Modo Gamer",326,162,Color.FromArgb(65,79,151),ExitAll);
  Line("X minimiza para a bandeja. Modo Gamer fecha a IA e o painel.",253,9,Color.LightSteelBlue);
  icon.Text="IA Local • Qwen3.5 9B";icon.Icon=Icon;icon.Visible=true;icon.DoubleClick+=delegate{Reveal();};
  var menu=new ContextMenuStrip();
  menu.Items.Add("Abrir painel",null,delegate{Reveal();});
  menu.Items.Add("Ligar IA",null,delegate{Launch();});
  menu.Items.Add("Desligar IA",null,delegate{Shutdown();});
  menu.Items.Add("Modo Gamer / Sair",null,delegate{ExitAll();});
  icon.ContextMenuStrip=menu;
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!quitting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}else{Shutdown();icon.Dispose();}};
  Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
  server=Own();if(server!=null)ponte.Open();last=DateTime.UtcNow;off.Enabled=server!=null;
  timer.Interval=500;timer.Tick+=delegate{Tick();};timer.Start();
 }
 void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
 void ExitAll(){quitting=true;Close();}
 void Shutdown(){
  ponte.Close();var p=server??Own();
  if(p!=null&&!p.HasExited){p.Kill();p.WaitForExit(5000);}
  server=null;ready=false;busy=false;signature="";status.Text="Desligada";usage.Text="Servidor encerrado • RAM e VRAM liberadas";idle.Text="Desligamento após 15 min sem solicitações";on.Enabled=true;off.Enabled=false;
 }
 void Launch(){
  if(server!=null&&!server.HasExited){Reveal();return;}
  try{
   last=DateTime.UtcNow;ready=false;signature="";
   var info=new ProcessStartInfo(exe,"-m Qwen3.5-9B-Q4_K_M.gguf --alias qwen-local --host 127.0.0.1 --cors-origins localhost --port 18089 -ngl 99 -c 16384 -b 2048 -ub 512 -t 12 -fa on -np 1 --jinja --metrics --offline --reasoning-budget 0 --log-file servidor.log");
   info.WorkingDirectory=root;info.UseShellExecute=false;info.CreateNoWindow=true;
   ponte.Open();server=Process.Start(info);status.Text="Carregando na RX 580…";usage.Text="Aguardando o servidor";on.Enabled=false;off.Enabled=true;
  }catch(Exception e){ponte.Close();MessageBox.Show(e.Message);}
 }
 string Read(string path){
  var r=(HttpWebRequest)WebRequest.Create(url+path);r.Proxy=null;r.Timeout=2200;r.ReadWriteTimeout=2200;
  using(var response=r.GetResponse())using(var reader=new StreamReader(response.GetResponseStream()))return reader.ReadToEnd();
 }
 int ticks;
 void Tick(){
  if(game.WaitOne(0)){ExitAll();return;}
  if(stop.WaitOne(0))Shutdown();
  if(show.WaitOne(0))Reveal();
  if(start.WaitOne(0))Launch();
  if(server==null)return;
  if(server.HasExited){Shutdown();status.Text="Falha ao iniciar ou executar. Veja servidor.log";Reveal();return;}
  if(checking||ticks++%4!=0)return;
  checking=true;var p=server;
  ThreadPool.QueueUserWorkItem(delegate{
   bool ok=false,active=false;string sig="",mem="";
   try{
    string metrics=Read("metrics");
    foreach(string line in metrics.Split('\n')){
     if(line.StartsWith("#"))continue;
     if(line.Contains("_total"))sig+=line;
     if(Regex.IsMatch(line,@"requests_(processing|deferred)\s+[1-9]"))active=true;
    }
    ok=sig.Length>0;
    if(ok && Visible){
     p.Refresh();mem=String.Format("RAM do processo   {0:0.00} GB",p.WorkingSet64/1073741824.0);
     using(var query=new ManagementObjectSearcher("SELECT DedicatedUsage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory WHERE Name LIKE 'pid_"+p.Id+"[_]%'")){
      double gpu=0;foreach(ManagementObject obj in query.Get())gpu+=Convert.ToDouble(obj["DedicatedUsage"]);
      mem+=String.Format("       VRAM   {0:0.00} / 8 GB",gpu/1073741824.0);
     }
    }
   }catch{}
   try{BeginInvoke((Action)delegate{
    checking=false;if(server!=p)return;
    if(!ok){if(ready)status.Text="Aguardando telemetria do servidor…";return;}
    if(!ready||active||sig!=signature||busy)last=DateTime.UtcNow;
    ready=true;busy=active;signature=sig;usage.Text=mem;
    status.Text=busy?"Gerando resposta…":"Pronta   •   OpenCode / qwen-local";
    var left=TimeSpan.FromMinutes(minutes)-(DateTime.UtcNow-last);
    if(!busy&&left.TotalSeconds<=0){Shutdown();return;}
    idle.Text=busy?"Desligamento pausado durante a solicitação":"Desligamento automático em "+left.ToString(@"mm\:ss");
   });}catch{}
  });
 }
}
