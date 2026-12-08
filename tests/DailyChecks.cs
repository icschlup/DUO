using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Duo
{
    internal static partial class Checks
    {
        static void NoticePreview(string target)
        {
            string[] names = {"duo","hal","byte"};
            var now = DateTime.UtcNow; var empty = new Reading();
            using (var sheet = new Bitmap(8*124,3*90))
            using (var atlas = Graphics.FromImage(sheet))
            {
                for (int row=0;row<names.Length;row++)
                for (int frame=0;frame<8;frame++)
                using (var image = new Bitmap(124,90))
                using (var g = Graphics.FromImage(image))
                {
                    g.Clear(Color.FromArgb(26,35,39));
                    Alien.Draw(g,14,1,3,frame,empty,empty,now,false,names[row]);
                    Alien.Celebrate(g,14,frame,names[row]);
                    atlas.DrawImageUnscaled(image,124*frame,90*row);
                }
                sheet.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                    Path.GetFileNameWithoutExtension(target)+"-finished.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        static void DailyFixtures(string root)
        {
            var now = DateTime.UtcNow;
            var notices = new ActivityNotices();
            var r = new Reading { Captured = now, CompletedAt = now, Short = new Window { Used=99, End=now.AddSeconds(10) } };
            notices.Observe(r,now);
            Check(notices.CelebrateUntil == DateTime.MinValue && notices.RenewUntil == DateTime.MinValue,"sem alertas ao iniciar");
            r.CompletedAt = now.AddSeconds(2); notices.Observe(r,now.AddSeconds(3));
            DateTime celebration = notices.CelebrateUntil;
            notices.Observe(r,now.AddSeconds(4));
            Check(celebration == now.AddSeconds(7) && celebration == notices.CelebrateUntil,"conclusão breve sem repetição");
            r.Short = null; notices.Observe(r,now.AddSeconds(12));
            Check(notices.RenewUntil == DateTime.MinValue,"prazo sozinho não dispara renovação");
            r.Short = new Window { Used=0, End=now.AddHours(5) }; r.Captured = now.AddSeconds(15);
            notices.Observe(r,r.Captured); var renewed = notices.RenewUntil;
            r.Captured = now.AddSeconds(17); notices.Observe(r,r.Captured);
            Check(renewed == now.AddSeconds(21) && renewed == notices.RenewUntil,"nova janela confirma renovação uma vez");
            var dir=Directory.CreateDirectory(Path.Combine(root,"daily-events")).FullName;
            var uuid=Guid.NewGuid().ToString("D");
            var path = Path.Combine(dir,"rollout-2026-12-08-"+uuid+".jsonl");
            Action<string,int> write = (kind,seconds) => File.AppendAllText(path,"{\"timestamp\":\""+
                now.AddSeconds(seconds).ToString("o")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\""+kind+"\",\"call_id\":\"q\"}}\n");
            var feed = new Feed(false,dir,null);
            write("request_user_input",0);
            var pending = feed.Poll(now).Sessions.Single();
            Check(pending.Link(null) == "codex://threads/"+uuid && pending.Since == now,"link e horário exatos da pendência");
            write("turn_aborted",1); r=feed.Poll(now.AddSeconds(1));
            Check(r.Sessions.Count == 0 && r.CompletedAt == DateTime.MinValue,"cancelamento não comemora");
            write("task_complete",2); r=feed.Poll(now.AddSeconds(2));
            Check(r.CompletedAt == now.AddSeconds(2),"conclusão Codex explícita");
            var index = Path.Combine(root,"desktop-index");
            var account=Directory.CreateDirectory(Path.Combine(index,"org","account")).FullName;
            var native="local_"+Guid.NewGuid().ToString("D");
            var claude=new PendingSession(true,uuid+".jsonl",now,now.AddMinutes(10));
            Check(claude.Link(index) == null,"sem mapa não abre outra sessão");
            Action<string> mapping = name => File.WriteAllText(Path.Combine(account,name+".json"),
                "{\"sessionId\":\""+name+"\",\"cliSessionId\":\""+uuid+"\"}");
            mapping(native);
            Check(claude.Link(index) == "claude://claude.ai/epitaxy/"+native,"Claude usa o ID nativo correto");
            mapping("local_"+Guid.NewGuid().ToString("D"));
            Check(claude.Link(index) == null,"mapa ambíguo não dispara navegação");
            Check(new PendingSession(false,uuid+".jsonl",now,now.AddMinutes(10),Guid.NewGuid()).Link(null) == null,
                "ID de arquivo divergente não abre outra conversa");
            Check(!Updates.Valid("main") && !Updates.Valid(new string('a',40)+" injected") &&
                Updates.Valid(new string('a',40)),"somente revisão GitHub de 40 dígitos hexadecimais");
        }
        static void CheckDailyMenu(Desktop f,string path,string root)
        {
            var items=f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>();
            var sleep=items.Single(i=>i.Text=="Cochilar");
            var presentation=items.Single(i=>i.Text=="Modo apresentação por monitor");
            presentation.PerformClick(); // Test elapsed snooze time independently of other windows.
            foreach (int minutes in new[] {15,30,60})
            {
                DateTime before=DateTime.UtcNow;
                sleep.DropDownItems.OfType<ToolStripMenuItem>().Single(i=>(int)i.Tag==minutes).PerformClick();
                var deadline = new DateTime(Preferences.Load(path).SnoozeUtcTicks,DateTimeKind.Utc);
                Check(!f.Visible && deadline>=before.AddMinutes(minutes) && deadline<=DateTime.UtcNow.AddMinutes(minutes),
                    "cochilo salvo de "+minutes+" minutos");
                f.TickDaily(deadline.AddSeconds(-1)); Check(!f.Visible,"continua cochilando antes do prazo");
                f.TickDaily(deadline.AddSeconds(1));
                var loaded=Preferences.Load(path);
                Check(f.Visible && loaded.SnoozeUtcTicks==0,"acorda no prazo ("+minutes+", visível="+f.Visible+
                    ", persistido="+loaded.SnoozeUtcTicks+", habilitado="+f.Enabled+", menu="+f.ContextMenuStrip.Visible+
                    ", apresentação="+loaded.PresentationMode+")");
            }
            sleep.DropDownItems[0].PerformClick(); f.Reveal(); Check(f.Visible && Preferences.Load(path).SnoozeUtcTicks==0,"acordar antes do prazo");
            presentation.PerformClick();
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var field=typeof(Desktop).GetField("x",flags);
            var original=(Reading)field.GetValue(f);
            var now=DateTime.UtcNow;
            string uuid=Guid.NewGuid().ToString("D");
            var r=new Reading { WaitingUntil=now.AddMinutes(10) };
            r.Sessions.Add(new PendingSession(false,uuid+".jsonl",now,r.WaitingUntil));
            field.SetValue(f,r);
            string launched=null; var savedLaunch=f.LaunchSession;
            f.LaunchSession=s=>launched=s;
            using (var image=SpriteFrame(f)) { }
            var hit=(Rectangle)typeof(Desktop).GetField("bubbleHit",flags).GetValue(f);
            var mouse=new MouseEventArgs(MouseButtons.Left,1,hit.Left+2,hit.Top+2,0);
            typeof(Control).GetMethod("OnMouseDown",flags).Invoke(f,new object[]{mouse});
            typeof(Control).GetMethod("OnMouseUp",flags).Invoke(f,new object[]{mouse});
            for(int i=0;i<100 && launched==null;i++) {Application.DoEvents(); Thread.Sleep(10);}
            Check(!hit.IsEmpty && launched=="codex://threads/"+uuid,"clique no balão abre a sessão exata");
            f.LaunchSession=savedLaunch; field.SetValue(f,original);
            var savedFetch=f.FetchRevision;
            foreach(string sha in new[]{new string('a',40),new string('b',40)})
            {
                f.FetchRevision=()=>sha;
                var task=f.CheckUpdate(false);
                while(!task.IsCompleted){Application.DoEvents();Thread.Sleep(5);}
                task.GetAwaiter().GetResult();
            }
            Check(items.Any(i=>i.Text=="Atualizar agora…") && Preferences.Load(path).NotifiedRevision==new string('b',40),
                "nova revisão oferece atualização sem executar o instalador");
            f.FetchRevision=savedFetch;
        }
    }
}
