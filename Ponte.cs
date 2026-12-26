using System;
using System.Net;
using System.IO;
using System.Text;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
class Ponte {
 HttpListener h;
 static object gate=new object();
 public void Open(){
  if(h!=null&&h.IsListening)return;
  var l=new HttpListener();l.Prefixes.Add("http://127.0.0.1:18090/");l.Start();h=l;
  ThreadPool.QueueUserWorkItem(delegate{try{while(l.IsListening){var ctx=l.GetContext();ThreadPool.QueueUserWorkItem(o=>Handle((HttpListenerContext)o),ctx);}}catch(HttpListenerException){}catch(ObjectDisposedException){}});
 }
 public void Close(){if(h!=null)h.Close();h=null;}
 static void Log(string line){try{lock(gate)File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"medidas.log"),DateTime.Now.ToString("s")+" "+line+Environment.NewLine);}catch{}}
 static string Name(object x){var d=(Dictionary<string,object>)x;return (string)((Dictionary<string,object>)d["function"])["name"];}
 static void Handle(HttpListenerContext c){
  var r=c.Request;var w=c.Response;var path=r.Url.AbsolutePath;
  bool fast=path.StartsWith("/rapido/");
  try{
   if(r.Headers["Origin"]!=null||r.HttpMethod!="POST"||path!=(fast?"/rapido/v1/chat/completions":"/completo/v1/chat/completions")){w.StatusCode=403;return;}
   var j=new JavaScriptSerializer{MaxJsonLength=16777216,RecursionLimit=160};
   string raw;using(var sr=new StreamReader(r.InputStream,Encoding.UTF8)){raw=sr.ReadToEnd();}
   var d=j.Deserialize<Dictionary<string,object>>(raw);
   var ts=d.ContainsKey("tools")?((System.Collections.IEnumerable)d["tools"]).Cast<object>().ToArray():null;
   if(ts==null)ts=new object[0];
   var kept=fast?ts.Where(x=>Name(x)=="read"||Name(x)=="edit").ToArray():ts;
   if(fast && ts.Length>0 && ts.Any(x=>Name(x)=="execute")){
    var first=((System.Collections.IEnumerable)d["messages"]).Cast<Dictionary<string,object>>().FirstOrDefault();
    if(first!=null && (string)first["role"]=="system"){
     var sys=first["content"] as string;
     if(sys!=null){
      int start=sys.IndexOf("# Code Mode\n\nThe tools and namespaces below",StringComparison.Ordinal);
      int tools=sys.IndexOf("\n## Tools\n",StringComparison.Ordinal);
      int end=sys.IndexOf("\n## Namespaces\n\nA namespace is not a tool.",StringComparison.Ordinal);
      if(start>0 && start<900 && tools>start && end>tools && end<9000 && sys[start-1]=='\n'){
       var section=sys.Substring(start,end-start);
       if(section.Contains("inside `execute`") && !section.Contains("<context") && !section.Contains("<env>") && !section.Contains("<available_skills>")){
        first["content"]=sys.Substring(0,start)+"Perfil rápido. Use somente as ferramentas declaradas na requisição atual. Não há execute, search, terminal ou acesso aos namespaces listados. Para essas funções, indique o perfil Completo. Preserve as permissões e instruções do projeto.\n"+sys.Substring(end);
       }
      }
     }
    }
   }

   if(fast&&ts.Length>0){
    if(kept.Length==0){d.Remove("tools");d.Remove("tool_choice");d.Remove("parallel_tool_calls");}else d["tools"]=kept;
    raw=j.Serialize(d);
   }
   var body=Encoding.UTF8.GetBytes(raw);
   Log((fast?"rapido":"completo")+" messages="+j.Serialize(d["messages"]).Length+" roles="+string.Join(",",((System.Collections.IEnumerable)d["messages"]).Cast<Dictionary<string,object>>().Select(m=>m["role"]+":"+j.Serialize(m["content"]).Length))+" tools="+j.Serialize(ts).Length+"->"+j.Serialize(kept).Length+" sent="+string.Join(",",kept.Select(Name)));
   var q=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:18089/v1/chat/completions");
   q.Proxy=null;q.Method="POST";q.ContentType="application/json";q.ContentLength=body.Length;q.Timeout=900000;q.ReadWriteTimeout=900000;q.ServicePoint.Expect100Continue=false;
   using(var s=q.GetRequestStream())s.Write(body,0,body.Length);
   HttpWebResponse a;try{a=(HttpWebResponse)q.GetResponse();}catch(WebException e){a=e.Response as HttpWebResponse;if(a==null)throw;}
   using(a)using(var s=a.GetResponseStream()){
    w.StatusCode=(int)a.StatusCode;w.ContentType=a.ContentType;w.SendChunked=true;
    byte[] buf=new byte[8192];int n;while((n=s.Read(buf,0,buf.Length))>0){w.OutputStream.Write(buf,0,n);w.OutputStream.Flush();}
   }
  }catch(Exception e){Log(e.GetType().Name);try{w.StatusCode=502;}catch{}}finally{try{w.Close();}catch{}}
 }
}
