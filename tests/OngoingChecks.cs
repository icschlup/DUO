using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Duo
{
    internal static partial class Checks
    {
        static void OngoingPanel(string root,string target)
        {
            var now = DateTime.UtcNow;
            string xd=Directory.CreateDirectory(Path.Combine(root,"list-x")).FullName;
            string cd=Directory.CreateDirectory(Path.Combine(root,"list-c")).FullName;
            string first=Guid.NewGuid().ToString("D"), second=Guid.NewGuid().ToString("D"), third=Guid.NewGuid().ToString("D");
            Action<string,string,DateTime> xevent=(id,kind,at)=>File.AppendAllText(Path.Combine(xd,id+".jsonl"),
                "{\"type\":\"event_msg\",\"timestamp\":\""+at.ToString("o")+"\",\"payload\":{\"type\":\""+kind+"\",\"call_id\":\"q\"}}\n",Utf8);
            xevent(first,"task_started",now.AddMinutes(-1));
            xevent(second,"exec_approval_request",now.AddMinutes(-3));
            var duplicate=Directory.CreateDirectory(Path.Combine(xd,"duplicate")).FullName;
            File.Copy(Path.Combine(xd,first+".jsonl"),Path.Combine(duplicate,first+".jsonl"));
            File.WriteAllText(Path.Combine(cd,third+".jsonl"),"{\"type\":\"user\",\"cwd\":\"/sample/Atlas\",\"sessionId\":\""+third+
                "\",\"timestamp\":\""+now.AddMinutes(-2).ToString("o")+"\",\"message\":{\"content\":\"sample\"}}\n",Utf8);
            var xf=new Feed(false,xd,null);
            Check(xf.Poll(now).Sessions.Count==2,"uma linha por conversa apesar da cópia de arquivo");
            var cf=new Feed(true,cd,null);
            Check(cf.Poll(now).Sessions.Single().LastActivity==now.AddMinutes(-2),"última atividade por conversa");
            using(var f=new Desktop(new Preferences{Hud=true,PresentationMode=false},cf,xf,Path.Combine(root,"list-settings.json")))
            {
                f.Show();
                var list=f.Controls.OfType<ListBox>().Single();
                Action<Func<bool>> pump=condition=>{
                    var watch=Stopwatch.StartNew();
                    while(!condition() && watch.ElapsedMilliseconds<7000) {Application.DoEvents();Thread.Sleep(20);}
                };
                pump(()=>list.Items.Count==3);
                Check(list.Visible && list.Items.Count==3,"duas conversas Codex e uma Claude no painel");
                Check(list.Items[0].ToString().Contains("Aguardando você") && list.Items[0].ToString().Contains("3 min"),
                    "pendência antes de atividade mais recente");
                Check(list.Items[1].ToString().Contains(first.Substring(28)) && list.Items[2].ToString().Contains("Atlas"),
                    "sessões identificadas e ordenadas pelo último sinal");
                string launched=null; f.LaunchSession=link=>launched=link;
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var mouse=new MouseEventArgs(MouseButtons.Left,1,10,list.ItemHeight+5,0);
                typeof(Control).GetMethod("OnMouseDown",flags).Invoke(list,new object[]{mouse});
                typeof(Control).GetMethod("OnMouseUp",flags).Invoke(list,new object[]{mouse});
                pump(()=>launched!=null);
                Check(launched=="codex://threads/"+first,"clique abre a conversa em processamento correta");
                launched=null; list.SelectedIndex=0;
                typeof(Control).GetMethod("OnKeyDown",flags).Invoke(list,new object[]{new KeyEventArgs(Keys.Enter)});
                pump(()=>launched!=null);
                Check(launched=="codex://threads/"+second,"Enter abre a conversa que aguarda decisão");
                using(var image=SpriteFrame(f)) image.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                    Path.GetFileNameWithoutExtension(target)+"-sessions.png"),ImageFormat.Png);
                var languages=f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text=="Idioma");
                languages.DropDownItems[1].PerformClick();
                Check(list.Items[0].ToString().Contains("Waiting for you") && list.AccessibleName=="Ongoing sessions","lista acompanha o idioma");
                using(var image=SpriteFrame(f)) image.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                    Path.GetFileNameWithoutExtension(target)+"-sessions-en.png"),ImageFormat.Png);
                languages.DropDownItems[0].PerformClick();
                var pause=f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i=>i.Text=="Pausar coleta");
                pause.PerformClick(); Check(!list.Enabled,"coleta pausada congela a lista"); pause.PerformClick();
                string fourth=Guid.NewGuid().ToString("D");
                xevent(fourth,"task_started",DateTime.UtcNow); pump(()=>list.Items.Count==4);
                Check(list.Items.Count==4 && list.Height==3*list.ItemHeight,"mais de três sessões cabem com rolagem");
                xevent(fourth,"task_complete",DateTime.UtcNow);
                xevent(first,"task_complete",DateTime.UtcNow); xevent(second,"turn_aborted",DateTime.UtcNow);
                pump(()=>list.Items.Count==1);
                Check(list.Items.Count==1 && list.Items[0].ToString().Contains("Claude"),"conclusão e cancelamento removem somente as conversas encerradas");
                Check(new Feed(true,cd,null).Poll(DateTime.UtcNow.AddMinutes(11)).Sessions.Count==0,"expiração remove a conversa sem sinal");
                File.AppendAllText(Path.Combine(cd,third+".jsonl"),"{\"type\":\"system\",\"subtype\":\"turn_duration\",\"timestamp\":\""+
                    DateTime.UtcNow.ToString("o")+"\"}\n",Utf8);
                pump(()=>list.Items.Count==0);
                Check(!list.Visible && f.Controls.OfType<Label>().Any(l=>l.Visible && l.Text=="Nenhuma sessão ativa"),"estado vazio no painel");
                f.Close();
            }
        }
    }
}
