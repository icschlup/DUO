using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Duo
{
    internal static partial class Checks
    {
        static int assertions;
        static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception(name);
            assertions++;
        }
        static readonly Encoding Utf8 = new UTF8Encoding(false);
        static Bitmap SpriteFrame(Form pet)
        {
            var image = new Bitmap(pet.Width,pet.Height);
            pet.DrawToBitmap(image,new Rectangle(Point.Empty,pet.Size));
            image.MakeTransparent(Color.Magenta);
            return image;
        }
        static void CheckMotion(Desktop pet, string id, Rectangle area, string preview)
        {
            Point home = new Point(area.Left + area.Width/2,area.Top + area.Height/2);
            if (new Rectangle(home,pet.Size).Contains(System.Windows.Forms.Cursor.Position)) home.X -= pet.Width;
            pet.Location = home;
            Size normal = pet.Size;
            IntPtr handle = pet.Handle;
            var now = DateTime.UtcNow.AddMinutes(2);
            bool confined = true, gradual = false;
            Point exit = home, last = home;
            for (int i = 1; i <= 145; i++)
            {
                pet.AdvancePlay(now);
                confined &= area.Contains(pet.Bounds) && pet.Handle == handle &&
                    Application.OpenForms.OfType<Desktop>().Count(f => f.Visible) == 1;
                if (i == 15)
                {
                    exit = pet.Location;
                    using (var vanished = SpriteFrame(pet))
                        Check(vanished.GetPixel(pet.Width/2,42).A == 0,"desaparece: " + id);
                    Check(id == "byte" ? exit.X == home.X && exit.Y < home.Y && pet.Height > normal.Height :
                        exit != home && pet.Size == normal,"saída do mascote " + id);
                }
                if ((id == "hal" && i == 9) || (id == "duo" && i == 23) || (id == "byte" && i == 48))
                {
                    using (var image = SpriteFrame(pet))
                    {
                        if (id == "byte")
                        {
                            int pawX = (pet.Width-96)/2+15;
                            Check(image.GetPixel(pawX,59).A != 0 && image.GetPixel(pawX,73).A != 0,
                                "marcas da descida permanecem sob as garras");
                        }
                        if (preview != null) image.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(preview)),
                            Path.GetFileNameWithoutExtension(preview)+"-motion-"+id+".png"),ImageFormat.Png);
                    }
                }
                if (i > 22 && pet.Location != last && pet.Location != home) gradual = true;
                if (i > 22 && pet.Location == home && pet.Size == normal) break;
                last = pet.Location;
            }
            Check(confined && (id == "byte" || gradual) && pet.Location == home && pet.Size == normal,
                "uma janela e retorno completo em cada monitor: " + id);
        }
        static string Msg(string id, DateTime time, int n)
        {
            return "{\"type\":\"assistant\",\"timestamp\":\"" + time.ToString("o") +
                "\",\"message\":{\"stop_reason\":\"end_turn\",\"id\":\"" + id + "\",\"usage\":{\"input_tokens\":" + n +
                ",\"output_tokens\":2,\"cache_read_input_tokens\":3,\"cache_creation_input_tokens\":4}}}";
        }
        static string Token(DateTime time, int n, long end)
        {
            return "{\"type\":\"event_msg\",\"timestamp\":\"" + time.ToString("o") +
                "\",\"payload\":{\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"total_tokens\":" + n +
                "}},\"rate_limits\":{\"primary\":{\"used_percent\":0,\"window_minutes\":300,\"resets_at\":" + end +
                "},\"secondary\":{\"used_percent\":88.5,\"window_minutes\":10080,\"resets_at\":" + end + "}}}}";
        }
        static void Fixtures(string root)
        {
            ActivityFixtures(root);
            DailyFixtures(root);
            string config = Path.Combine(root,"prefs.json");
            var prefs = new Preferences { X = 80, Hud = false };
            Check(prefs.Save(config) && Preferences.Load(config).X == 80,"gravação de preferências");
            prefs.X = 90;
            Check(prefs.Save(config) && Preferences.Load(config).X == 90 && !Preferences.Load(config).Hud,"troca atômica de preferências");
            File.WriteAllText(config,"{broken");
            Check(!Preferences.Load(config).Hud,"recuperação de preferências no modo compacto");
            File.WriteAllText(config,"{\"Hud\":true,\"Animate\":false,\"Pin\":false,\"X\":10,\"Y\":30}");
            var migrated = Preferences.Load(config);
            Check(!migrated.Hud && migrated.Playful && !migrated.Pin && !migrated.Animate &&
                migrated.X == 104 && migrated.Y == 30,"migração do painel antigo preserva centro e escolhas");
            var now = DateTime.UtcNow;
            var hand = new Reading { Captured = now, Tokens = 850 };
            Check(Desktop.HandQuota(hand,now) == null,"tokens sem cota deixam a mão vazia");
            hand.Week = new Window { Used = 88.5, End = now.AddDays(1) };
            Check(Desktop.HandQuota(hand,now) == hand.Week,"mão usa a semana quando disponível sozinha");
            hand.Short = new Window { Used = 0, End = now.AddMinutes(1) };
            Check(Desktop.HandQuota(hand,now) == hand.Short,"zero na janela curta tem prioridade");
            Check(Desktop.HandQuota(hand,now.AddMinutes(2)) == hand.Week,"renovação da janela curta deixa a semanal");
            Check(Desktop.HandQuota(hand,now.AddMinutes(11)) == null,"captura antiga deixa a mão vazia");
            string cDir = Directory.CreateDirectory(Path.Combine(root,"projects")).FullName;
            string xDir = Directory.CreateDirectory(Path.Combine(root,"sessions")).FullName;
            string cPath = Path.Combine(cDir,"one.jsonl"), xPath = Path.Combine(xDir,"one.jsonl");
            string status = Path.Combine(root,"status.json");
            long unix = (long)(now - Fields.Epoch).TotalSeconds;
            var claude = new Feed(true,cDir,status); var codex = new Feed(false,xDir,null);
            Check(new Feed(true,Path.Combine(root,"absent"),null).Poll(now).Missing,"pasta ausente");
            File.WriteAllText(status,"{\"captured_at_epoch\":" + unix +
                ",\"rate_limits\":{\"five_hour\":{\"used_percentage\":12.5,\"resets_at\":" + (unix+100) + "}}}",Utf8);
            var c = Msg("a",now.AddSeconds(-10),10);
            File.WriteAllText(cPath,c+"\n"+Msg("old",now.AddHours(-6),700)+"\n{invalid usage}\n",Utf8);
            File.WriteAllText(Path.Combine(cDir,"copy.jsonl"),c+"\n",Utf8);
            string x = Token(now,42,unix+3600);
            File.WriteAllText(xPath,x.Substring(0,12),Utf8);
            Check(codex.Poll(now).Tokens == null,"linha parcial");
            File.AppendAllText(xPath,x.Substring(12)+"\r\n",Utf8);
            var r = codex.Poll(now);
            Check(r.Tokens == 42 && r.Short.Used == 0 && r.Week.Used == 88.5 && r.Alert,"tokens e duas cotas Codex");
            long bytes = codex.BytesRead;
            Check(codex.Poll(now).Tokens == 42 && codex.BytesRead == bytes,"cache sem releitura");
            File.AppendAllText(xPath,Token(now.AddSeconds(1),44,unix+3600).Replace("\"primary\":","\"limit_id\":\"spark\",\"primary\":")+"\n",Utf8);
            r = codex.Poll(now.AddSeconds(2));
            Check(r.Tokens == 44 && r.Captured == now,"balde independente");
            r = claude.Poll(now);
            Check(r.Tokens == 19 && r.Short.Used == 12.5 && r.Week == null,"Claude cache e deduplicação entre arquivos");
            File.AppendAllText(cPath,Msg("a",now,20)+"\n"+Msg("b",now,0)+"\n",Utf8);
            Check(claude.Poll(now).Tokens == 38,"atualização de mensagem e segunda mensagem");
            Check(claude.Poll(now.AddSeconds(101)).Short == null,"reset de cota");
            Check(codex.Poll(now.AddMinutes(11)).Week == null,"cota antiga");
            File.WriteAllText(status,"{bad}",Utf8);
            r = claude.Poll(now.AddMinutes(11));
            Check(r.Fault && r.Tokens == 38,"captura inválida mantém tokens");
            File.WriteAllText(xPath,Token(now,7,unix+3600)+"\n",Utf8);
            Check(codex.Poll(now).Tokens == 7,"truncamento");
            Check(claude.Poll(now.AddHours(5)).Tokens == null,"expiração sem escrita");
            var huge = Path.Combine(cDir,"large.jsonl");
            File.WriteAllText(huge,new string('x',2200000)+"\n"+Msg("final",now,5)+"\n",Utf8);
            var big = new Feed(true,cDir,null);
            Check(big.Poll(now).Partial,"limite de leitura por ciclo");
            big.Poll(now);
            Check(big.Poll(now).Tokens == 52,"recuperação após registro longo");
            File.Delete(huge);
            Check(big.Poll(now.AddSeconds(46)).Tokens == 38,"remoção de arquivo");
            File.WriteAllText(status,"{\"captured_at_epoch\":" + unix +
                ",\"rate_limits\":{\"five_hour\":{\"used_percentage\":9999,\"resets_at\":" + (unix+100) + "}}}",Utf8);
            Check(claude.Poll(now).Short == null,"percentual fora do intervalo");
        }
        static void ActivityFixtures(string root)
        {
            var now = DateTime.UtcNow.AddSeconds(-20);
            string dir = Directory.CreateDirectory(Path.Combine(root,"codex-activity")).FullName;
            string first = Path.Combine(dir,"one.jsonl"), second = Path.Combine(dir,"two.jsonl");
            File.WriteAllText(second,"",Utf8);
            Action<string,int,string> codexEvent = (path,sec,payload) => File.AppendAllText(path,
                "{\"timestamp\":\"" + now.AddSeconds(sec).ToString("o") + "\",\"type\":\"event_msg\",\"payload\":{" + payload + "}}\n",Utf8);
            var codex = new Feed(false,dir,null);
            codexEvent(first,0,"\"type\":\"task_started\",\"turn_id\":\"a\"");
            Check(codex.Poll(now).State(now) == PetActivity.Receiving,"recepção de turno Codex");
            Check(codex.Poll(now.AddSeconds(5)).State(now.AddSeconds(5)) == PetActivity.Working,"turno em processamento");
            codexEvent(first,6,"\"type\":\"task_complete\",\"turn_id\":\"anterior\"");
            Check(codex.Poll(now.AddSeconds(6)).Working(now.AddSeconds(6)),"fim de outro turno preserva o ativo");
            codexEvent(second,7,"\"type\":\"user_message\"");
            codexEvent(first,8,"\"type\":\"turn_aborted\",\"turn_id\":\"a\"");
            Check(codex.Poll(now.AddSeconds(13)).Working(now.AddSeconds(13)),"sessão simultânea segue ativa");
            codexEvent(second,14,"\"type\":\"task_complete\"");
            codexEvent(first,15,"\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"total_tokens\":12}}");
            var idle = codex.Poll(now.AddSeconds(16));
            Check(idle.Tokens == 12 && idle.State(now.AddSeconds(16)) == PetActivity.Idle,"token após encerramento não reabre turno");
            codexEvent(first,17,"\"type\":\"task_started\"");
            Check(codex.Poll(now.AddSeconds(17)).State(now.AddMinutes(11)) == PetActivity.Idle,"turno órfão expira");

            dir = Directory.CreateDirectory(Path.Combine(root,"claude-activity")).FullName;
            string pathC = Path.Combine(dir,"one.jsonl");
            Action<int,string> write = (sec,body) => File.AppendAllText(pathC,"{\"timestamp\":\"" +
                now.AddSeconds(sec).ToString("o") + "\"," + body + "}\n",Utf8);
            var claude = new Feed(true,dir,null);
            write(0,"\"type\":\"user\",\"isMeta\":true,\"message\":{\"content\":\"meta\"}");
            write(1,"\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\"}]}");
            Check(claude.Poll(now.AddSeconds(1)).State(now.AddSeconds(1)) == PetActivity.Idle,"metadados e ferramentas não são prompts");
            write(2,"\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"image\"},{\"type\":\"text\"}]}");
            Check(claude.Poll(now.AddSeconds(2)).State(now.AddSeconds(2)) == PetActivity.Receiving,"prompt multimodal Claude");
            write(5,"\"type\":\"assistant\",\"message\":{\"stop_reason\":\"tool_use\"}");
            write(7,"\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\"}]}");
            Check(claude.Poll(now.AddSeconds(7)).State(now.AddSeconds(7)) == PetActivity.Working,"ferramenta mantém processamento");
            write(9,"\"type\":\"assistant\",\"message\":{\"stop_reason\":\"end_turn\"}");
            Check(claude.Poll(now.AddSeconds(9)).State(now.AddSeconds(9)) == PetActivity.Idle,"fim de resposta Claude");
            write(10,"\"type\":\"user\",\"message\":{\"content\":\"synthetic\"}");
            write(11,"\"type\":\"system\",\"subtype\":\"turn_duration\"");
            var quick = claude.Poll(now.AddSeconds(11));
            Check(quick.State(now.AddSeconds(11)) == PetActivity.Receiving && !quick.Working(now.AddSeconds(14)),
                "prompt rápido tem reação breve e encerra");
            write(15,"\"type\":\"assistant\",\"message\":{\"stop_reason\":\"tool_use\",\"content\":[{\"type\":\"tool_use\",\"id\":\"q\",\"name\":\"AskUserQuestion\"},{\"type\":\"tool_use\",\"id\":\"plan\",\"name\":\"ExitPlanMode\"}]}");
            Check(claude.Poll(now.AddSeconds(15)).State(now.AddSeconds(15)) == PetActivity.Waiting,"pergunta e plano explícitos do Claude");
            Action<int,string> answer = (sec,id) => write(sec,"\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"" + id + "\"}]}");
            answer(16,"q");
            answer(17,"unrelated");
            Check(claude.Poll(now.AddSeconds(17)).State(now.AddSeconds(17)) == PetActivity.Waiting,"espera o resultado correspondente de cada pedido");
            answer(18,"plan");
            Check(claude.Poll(now.AddSeconds(18)).State(now.AddSeconds(18)) == PetActivity.Working,"resposta retoma processamento");
            codexEvent(first,18,"\"type\":\"exec_approval_request\",\"call_id\":\"cmd\"");
            var pending = codex.Poll(now.AddSeconds(18));
            Check(pending.State(now.AddSeconds(18)) == PetActivity.Waiting && pending.State(now.AddMinutes(11)) == PetActivity.Idle,
                "aprovação explícita tem prioridade e expira");
            codexEvent(first,19,"\"type\":\"exec_command_begin\",\"call_id\":\"cmd\"");
            Check(codex.Poll(now.AddSeconds(22)).State(now.AddSeconds(22)) == PetActivity.Working,"execução autorizada encerra a espera");
            codexEvent(first,23,"\"type\":\"apply_patch_approval_request\",\"call_id\":\"edit\"");
            codexEvent(first,24,"\"type\":\"turn_aborted\"");
            Check(codex.Poll(now.AddSeconds(24)).State(now.AddSeconds(24)) == PetActivity.Idle,"turno cancelado limpa aprovação");
            Action<int,string> response = (sec,payload) => File.AppendAllText(first,"{\"timestamp\":\"" + now.AddSeconds(sec).ToString("o") +
                "\",\"type\":\"response_item\",\"payload\":{" + payload + "}}\n",Utf8);
            response(25,"\"type\":\"function_call\",\"name\":\"request_user_input\",\"call_id\":\"question\"");
            Check(codex.Poll(now.AddSeconds(25)).State(now.AddSeconds(25)) == PetActivity.Waiting,"pergunta Codex no histórico");
            response(26,"\"type\":\"function_call_output\",\"call_id\":\"question\"");
            Check(codex.Poll(now.AddSeconds(26)).State(now.AddSeconds(26)) == PetActivity.Working,"resposta à pergunta Codex");
        }
        static void Live()
        {
            var now = DateTime.UtcNow;
            foreach (bool isClaude in new[]{true,false})
            {
                var f = Feed.Default(isClaude);
                var sw = Stopwatch.StartNew();
                Reading r;
                do { r = f.Poll(now); } while (r.Partial && sw.Elapsed.TotalSeconds < 90);
                long bytes = f.BytesRead;
                var warm = Stopwatch.StartNew(); f.Poll(now); warm.Stop();
                Console.WriteLine("{0}: tokens={1} 5h={2} 7d={3} pasta={4} parcial={5} erro={6} bytes={7} bytes_ciclo_seguinte={8} ms_ciclo_seguinte={9}",
                    isClaude ? "Claude" : "Codex", r.Tokens.HasValue, r.Short != null,r.Week != null,!r.Missing,r.Partial,r.Fault,
                    bytes,f.BytesRead-bytes,warm.ElapsedMilliseconds);
            }
        }
        static void CheckOneHand(Feed left, Feed right, bool expectLeft, string settingsPath)
        {
            using (var pet = new Desktop(new Preferences { Animate = false },left,right,settingsPath))
            {
                pet.Show();
                var timeout = Stopwatch.StartNew();
                while (pet.AccessibleName.Contains("Lendo registros") && timeout.ElapsedMilliseconds < 5000)
                { Application.DoEvents(); Thread.Sleep(15); }
                using (var bitmap = new Bitmap(pet.Width,pet.Height))
                {
                    pet.DrawToBitmap(bitmap,new Rectangle(Point.Empty,pet.Size));
                    // Both strips are outside the sprite. A dash or an empty badge also leaves ink here.
                    Func<int,bool> painted = start => Enumerable.Range(start,Desktop.HandMargin)
                        .Any(px => Enumerable.Range(64,18).Any(py => bitmap.GetPixel(px,py).ToArgb() != Color.Magenta.ToArgb()));
                    Check(painted(0) == expectLeft && painted(pet.Width - Desktop.HandMargin) == !expectLeft,
                        expectLeft ? "somente a mão esquerda é desenhada" : "somente a mão direita é desenhada");
                }
                pet.Close();
            }
        }
        static bool WaitForState(Desktop pet, string text, int milliseconds)
        {
            var elapsed = Stopwatch.StartNew();
            do
            {
                Application.DoEvents();
                if (pet.AccessibleName.Contains(text)) return true;
                Thread.Sleep(20);
            } while (elapsed.ElapsedMilliseconds < milliseconds);
            return false;
        }
        static void LiveReactionFixture(string root)
        {
            string dir = Directory.CreateDirectory(Path.Combine(root,"watch-reaction")).FullName;
            using (var pet = new Desktop(new Preferences(),new Feed(true,Path.Combine(root,"none"),null),
                new Feed(false,dir,null),Path.Combine(root,"watch-prefs.json")))
            {
                pet.Show();
                Check(WaitForState(pet,"Sem amostra recente",3000),"coleta inicial da janela");
                string path = Path.Combine(dir,"new.jsonl");
                Action<string> append = kind => File.AppendAllText(path,"{\"type\":\"event_msg\",\"timestamp\":\"" +
                    DateTime.UtcNow.ToString("o") + "\",\"payload\":{\"type\":\"" + kind + "\"}}\n",Utf8);
                append("task_started");
                Check(WaitForState(pet,"Codex · Recebendo",3700),"arquivo novo acorda o mascote ocioso");
                Check(WaitForState(pet,"Codex · Processando",6500),"recepção muda para processamento");
                Action<string> decision = kind => File.AppendAllText(path,"{\"type\":\"event_msg\",\"timestamp\":\"" +
                    DateTime.UtcNow.ToString("o") + "\",\"payload\":{\"type\":\"" + kind + "\",\"call_id\":\"approval\"}}\n",Utf8);
                decision("exec_approval_request");
                Check(WaitForState(pet,"Codex · Aguardando você",3500),"pedido de aprovação chega à janela");
                decision("exec_command_begin");
                Check(WaitForState(pet,"Codex · Processando",3500),"decisão devolve a janela ao processamento");
                append("task_complete");
                Check(WaitForState(pet,"Codex · Em repouso",3500),"fim de turno volta ao repouso");
                pet.Close();
            }
        }
        static void ReactionFrames(string target)
        {
            var now = DateTime.UtcNow;
            var names = new[] { "duo", "hal", "byte" };
            var phases = new[] { new Reading(), new Reading { PromptAt = now, BusyUntil = now.AddMinutes(1) },
                new Reading { BusyUntil = now.AddMinutes(1) }, new Reading { WaitingUntil = now.AddMinutes(1) } };
            using (var sheet = new Bitmap(124*8,90*names.Length*phases.Length))
            using (var atlas = Graphics.FromImage(sheet))
            {
              for (int row = 0; row < names.Length; row++)
              {
                var poses = new System.Collections.Generic.HashSet<string>();
                for (int col = 0; col < phases.Length; col++)
                {
                    var frames = new System.Collections.Generic.HashSet<string>();
                    for (int frame = 0; frame < 8; frame++)
                    using (var image = new Bitmap(124,90))
                    using (var g = Graphics.FromImage(image))
                    using (var stream = new MemoryStream())
                    {
                        var left = new Reading(); var right = phases[col];
                        g.Clear(Color.FromArgb(26,35,39));
                        Alien.Draw(g,14,2,3,frame,left,right,now,false,names[row]);
                        Alien.DrawReaction(g,14,2,3,frame,names[row],left,right,now);
                        image.Save(stream,ImageFormat.Png);
                        string signature = Convert.ToBase64String(stream.ToArray());
                        frames.Add(signature);
                        if (frame == 2) poses.Add(signature);
                        atlas.DrawImageUnscaled(image,frame*124,(row*phases.Length+col)*90);
                    }
                    Check(frames.Count > 1,"animação em cada estado: " + names[row]);
                }
                Check(poses.Count == phases.Length,"quatro poses distintas: " + names[row]);
              }
              sheet.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                  Path.GetFileNameWithoutExtension(target)+"-activity.png"),ImageFormat.Png);
            }
        }
        static void CheckHandsAndScreens(Desktop f,string settings)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var tooltip = (ToolTip)typeof(Desktop).GetField("help",flags).GetValue(f);
            var move = typeof(Control).GetMethod("OnMouseMove",flags);
            var xField = typeof(Desktop).GetField("x",flags);
            var originalX = (Reading)xField.GetValue(f);
            var now = DateTime.UtcNow;
            var weekly = new Reading { Captured = now, Week = new Window { Used = 0, End = now.AddDays(3) } };
            xField.SetValue(f,weekly);
            using (var shot = SpriteFrame(f)) { }
            int spriteX = (f.Width-96)/2;
            move.Invoke(f,new object[] { new MouseEventArgs(MouseButtons.None,0,spriteX+11,69,0) });
            Check(tooltip.GetToolTip(f).Contains("Claude · 36%") && tooltip.GetToolTip(f).Contains("5 horas"),"mão laranja mostra a janela curta");
            move.Invoke(f,new object[] { new MouseEventArgs(MouseButtons.None,0,spriteX+86,69,0) });
            Check(tooltip.GetToolTip(f).Contains("Codex · 0%") && tooltip.GetToolTip(f).Contains("7 dias") &&
                tooltip.GetToolTip(f).Contains(weekly.Week.End.ToLocalTime().ToString("g",CultureInfo.GetCultureInfo("pt-BR"))),
                "mão verde mostra zero, janela semanal e renovação no horário local");
            xField.SetValue(f,originalX);
            var original = f.Location;
            var screens = Screen.AllScreens;
            var toggle = f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Modo apresentação por monitor");
            var hide = f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Recolher à bandeja");
            foreach (var screen in screens)
            using (var slide = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
                Bounds = screen.Bounds, ShowInTaskbar = false, TopMost = true })
            {
                f.Location = new Point(screen.WorkingArea.Left+20,screen.WorkingArea.Top+20);
                // WinForms can constrain a new top-level window to the work area during first show.
                slide.Show(); slide.Bounds = screen.Bounds; Application.DoEvents();
                Check(Presentation.IsFullScreen(screen.Bounds,f.Handle),"janela de apresentação real em " + screen.DeviceName);
                foreach (var other in screens.Where(s => s.DeviceName != screen.DeviceName))
                {
                    f.Location = new Point(other.WorkingArea.Left+20,other.WorkingArea.Top+20);
                    f.CheckPresentation();
                    Check(f.Visible,"DUO continua visível no outro monitor");
                }
                f.Location = new Point(screen.WorkingArea.Left+20,screen.WorkingArea.Top+20);
                var before = f.Location;
                f.CheckPresentation(); Check(!f.Visible,"oculta apenas no monitor ocupado");
                f.StartSnooze(15,DateTime.UtcNow);
                f.TickDaily(DateTime.UtcNow.AddMinutes(16));
                Check(!f.Visible && Preferences.Load(settings).SnoozeUtcTicks == 0,"cochilo vencido aguarda a saída de tela cheia");
                toggle.PerformClick(); Check(f.Visible && !Preferences.Load(settings).PresentationMode,"desativar restaura e salva");
                toggle.PerformClick(); f.CheckPresentation();
                slide.Bounds = new Rectangle(screen.WorkingArea.Location,new Size(320,200));
                f.CheckPresentation(); Check(f.Visible && f.Location == before,"restaura na posição anterior ao sair de tela cheia");
                slide.FormBorderStyle = FormBorderStyle.Sizable;
                slide.WindowState = FormWindowState.Maximized;
                Application.DoEvents(); f.CheckPresentation();
                Check(f.Visible,"janela comum maximizada mantém o mascote");
                slide.WindowState = FormWindowState.Normal; slide.FormBorderStyle = FormBorderStyle.None;
                slide.Bounds = screen.Bounds; f.CheckPresentation(); hide.PerformClick();
                slide.Close(); f.CheckPresentation();
                Check(!f.Visible,"ocultação manual prevalece após apresentação");
                f.Reveal();
            }
            f.Location = original;
        }
        static void Preview(string root, string target)
        {
            OngoingPanel(root,target);
            LiveReactionFixture(root);
            ReactionFrames(target);
            NoticePreview(target);
            var now = DateTime.UtcNow;
            string dir = Directory.CreateDirectory(Path.Combine(root,"preview")).FullName;
            string codes = Directory.CreateDirectory(Path.Combine(root,"preview-x")).FullName;
            string status = Path.Combine(root,"preview.json");
            long unix = (long)(now-Fields.Epoch).TotalSeconds;
            File.WriteAllText(status,"{\"captured_at_epoch\":" + unix + ",\"rate_limits\":{\"five_hour\":{\"used_percentage\":36,\"resets_at\":" + (unix+7200) +
                "},\"seven_day\":{\"used_percentage\":64,\"resets_at\":" + (unix+86400) + "}}}",Utf8);
            File.WriteAllText(Path.Combine(dir,"example.jsonl"),Msg("demo",now,36473)+"\n",Utf8);
            File.WriteAllText(Path.Combine(codes,"example.jsonl"),Token(now,8140,unix+3600).Replace("\"used_percent\":0,","\"used_percent\":24,")+"\n",Utf8);
            var cf = new Feed(true,dir,status);
            var xf = new Feed(false,codes,null);
            string settingsPath = Path.Combine(root,"ui.json");
            var empty = new Feed(true,Path.Combine(root,"absent"),null);
            CheckOneHand(cf,empty,true,settingsPath);
            CheckOneHand(empty,xf,false,settingsPath);
            using (var f = new Desktop(new Preferences(),cf,xf,settingsPath))
            {
                f.Show(); var wait = Stopwatch.StartNew();
                while (wait.ElapsedMilliseconds < 1200) { Application.DoEvents(); Thread.Sleep(15); }
                CheckHandsAndScreens(f,settingsPath);
                CheckDailyMenu(f,settingsPath,root);
                int compactWidth = 108 + 2 * Desktop.HandMargin;
                Check(f.Width == compactWidth,"início somente com o mascote");
                var formType = typeof(Control);
                var pets = f.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "Mascote");
                var defaultPet = (ToolStripMenuItem)pets.DropDownItems[0];
                Check(defaultPet.Checked && defaultPet.Text == "DUO","robô original selecionado por padrão");
                var petIds = new[] { "duo", "hal", "byte" };
                var spriteHashes = new System.Collections.Generic.HashSet<string>();
                for (int i = 0; i < petIds.Length; i++)
                {
                    var item = (ToolStripMenuItem)pets.DropDownItems[i];
                    item.PerformClick();
                    Check(item.Checked && pets.DropDownItems.OfType<ToolStripMenuItem>().Count(p => p.Checked) == 1 &&
                        Preferences.Load(settingsPath).Mascot == petIds[i],"seleção salva do mascote " + petIds[i]);
                    using (var icon = Alien.IconBitmap(petIds[i]))
                    using (var stream = new MemoryStream())
                    {
                        icon.Save(stream,ImageFormat.Png);
                        spriteHashes.Add(Convert.ToBase64String(stream.ToArray()));
                    }
                    using (var petImage = new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(petImage,new Rectangle(Point.Empty,f.Size));
                        petImage.MakeTransparent(Color.Magenta);
                        petImage.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                            Path.GetFileNameWithoutExtension(target)+"-"+petIds[i]+".png"),ImageFormat.Png);
                    }
                }
                Check(spriteHashes.Count == petIds.Length,"artes e ícones distintos para os três mascotes");
                defaultPet.PerformClick();
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                Action<string,int,int> mouse = (name,px,py) => formType.GetMethod(name,flags).Invoke(f,
                    new object[] { new MouseEventArgs(MouseButtons.Left,1,px,py,0) });
                var before = f.Location;
                mouse("OnMouseDown",52,40); mouse("OnMouseMove",34,29); mouse("OnMouseUp",52,40);
                Check(f.Width == compactWidth && f.Left == before.X - 18 && f.Top == before.Y - 11 &&
                    Preferences.Load(settingsPath).X == f.Left + Desktop.HandMargin,"arraste move e salva sem abrir painel");
                using (var compact = new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(compact,new Rectangle(Point.Empty,f.Size));
                    compact.MakeTransparent(Color.Magenta);
                    compact.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                        Path.GetFileNameWithoutExtension(target)+"-compacto.png"),ImageFormat.Png);
                }
                var original = f.Location;
                foreach (var monitor in Screen.AllScreens)
                {
                    for (int j = 0; j < petIds.Length; j++)
                    {
                        pets.DropDownItems[j].PerformClick();
                        CheckMotion(f,petIds[j],monitor.WorkingArea,monitor.Primary ? target : null);
                    }
                }
                defaultPet.PerformClick();
                f.Location = original;
                // Put the fixture away from the live pointer without moving the user's mouse.
                if (f.Bounds.Contains(System.Windows.Forms.Cursor.Position))
                    f.Location = Screen.FromControl(f).WorkingArea.Location;
                var home = f.Location;
                var future = DateTime.UtcNow.AddMinutes(2);
                for (int i = 0; i < 8; i++) f.AdvancePlay(future);
                Check(f.Left != home.X && Screen.FromControl(f).WorkingArea.Contains(f.Bounds),"passeio dentro do monitor");
                var entrance = f.Location;
                var area = Screen.FromControl(f).WorkingArea;
                for (int i = 8; i < 15; i++) f.AdvancePlay(future);
                var exit = f.Location;
                Check(area.Contains(f.Bounds) && exit != entrance && exit != home,"saída distante dentro do mesmo monitor");
                for (int i = 15; i < 21; i++) f.AdvancePlay(future);
                Check(f.Location == exit,"reaparece na saída antes de correr");
                int runFrames = 0;
                long lastDistance = Int64.MaxValue;
                bool approaches = true;
                while (f.Location != home && runFrames++ < 120)
                {
                    f.AdvancePlay(future);
                    long dx = f.Left - home.X, dy = f.Top - home.Y;
                    long distance = dx*dx + dy*dy;
                    approaches &= distance < lastDistance && area.Contains(f.Bounds);
                    lastDistance = distance;
                }
                Check(approaches && runFrames >= 12 && f.Location == home,"corrida visível até o ponto exato de partida");
                mouse("OnMouseDown",52,40); mouse("OnMouseUp",52,40);
                Check(f.Width == 296 && f.Controls.Cast<Control>().Any(b => b.AccessibleName == "Configurações" && b.Visible),
                    "clique abre detalhes e configurações");
                using (var bitmap = new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.MakeTransparent(Color.Magenta); bitmap.Save(target,ImageFormat.Png);
                }
                var menu = f.ContextMenuStrip.Items;
                var languageMenu = menu.OfType<ToolStripMenuItem>().Single(i => i.Text == "Idioma");
                string[] settings = { "Configurações", "Settings", "设置", "Настройки" };
                string[] play = { "Brincar agora", "Play now", "马上玩", "Играть сейчас" };
                for (int i = 0; i < UiText.Codes.Length; i++)
                {
                    var option = (ToolStripMenuItem)languageMenu.DropDownItems[i];
                    option.PerformClick();
                    var saved = Preferences.Load(settingsPath);
                    var ui = new UiText(saved.Language);
                    var about = menu.OfType<ToolStripMenuItem>().Single(item => item.Text == ui[UiLabel.About]);
                    if (i == 1) f.Hide(); // The tray also exposes this menu while the mascot is hidden.
                    bool creditVisible = false, sourcesVisible = false;
                    f.BeginInvoke(new Action(delegate {
                        var dialog = Application.OpenForms.Cast<Form>().Single(form => form.Modal && form.Owner == f);
                        try
                        {
                            var layout = dialog.Controls.OfType<TableLayoutPanel>().Single();
                            var texts = layout.Controls.OfType<Label>().Where(label => label.Visible).Select(label => label.Text).ToArray();
                            creditVisible = texts.Contains("DUO") && texts.Contains(ui[UiLabel.Author] + " · Iago (bIGboSs) Schlup");
                            sourcesVisible = texts.Contains(ui[UiLabel.CodexHelp]) && texts.Contains(ui[UiLabel.ClaudeHelp]);
                            if (i == 0)
                                using (var capture = new Bitmap(dialog.Width,dialog.Height))
                                {
                                    dialog.DrawToBitmap(capture,new Rectangle(Point.Empty,dialog.Size));
                                    capture.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                                        Path.GetFileNameWithoutExtension(target)+"-sobre.png"),ImageFormat.Png);
                                }
                        }
                        finally { dialog.Close(); }
                    }));
                    about.PerformClick();
                    Check(creditVisible && sourcesVisible && f.Visible == (i != 1),"Sobre, autoria e fontes em " + saved.Language);
                    if (i == 1) f.Show();
                    Check(saved.Language == UiText.Codes[i] && option.Checked &&
                        languageMenu.DropDownItems.OfType<ToolStripMenuItem>().Count(item => item.Checked) == 1 &&
                        menu.OfType<ToolStripMenuItem>().Any(item => item.Text == play[i]) &&
                        f.Controls.OfType<Button>().Any(b => b.AccessibleName == settings[i] && b.Visible),
                        "idioma do menu, painel e preferência: " + saved.Language);
                    using (var restored = new Desktop(saved,cf,xf,settingsPath))
                    {
                        Check(restored.Text == f.Text && restored.ContextMenuStrip.Items.OfType<ToolStripMenuItem>()
                            .Any(item => item.Text == play[i]),"idioma após reabrir: " + saved.Language);
                        restored.Show(); restored.Close();
                    }
                    using (var localized = new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(localized,new Rectangle(Point.Empty,f.Size));
                        localized.MakeTransparent(Color.Magenta);
                        localized.Save(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(target)),
                            Path.GetFileNameWithoutExtension(target)+"-"+saved.Language+".png"),ImageFormat.Png);
                    }
                }
                languageMenu.DropDownItems[0].PerformClick();
                ((Button)f.Controls.Cast<Control>().Single(b => b.AccessibleName == "Recolher painel")).PerformClick();
                Check(f.Width == compactWidth && !Preferences.Load(settingsPath).Hud,"painel compacto via menu");
                // Exercise the actual menu handler with an open menu, then the hover event
                // Windows may send when it uncovers the mascot after the click.
                f.ContextMenuStrip.Show(f,new Point(f.Width/2,40));
                var start = f.Location;
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Brincar agora").PerformClick();
                int firstX = f.Left;
                Check(firstX != start.X,"Brincar agora começa no clique");
                formType.GetMethod("OnMouseEnter",flags).Invoke(f,new object[] { EventArgs.Empty });
                bool progressed = false;
                var elapsed = Stopwatch.StartNew();
                while (elapsed.ElapsedMilliseconds < 12000 && (!progressed || f.Location != start))
                {
                    Application.DoEvents();
                    if (Math.Abs(f.Left - start.X) > Math.Abs(firstX - start.X)) progressed = true;
                    Thread.Sleep(15);
                }
                Check(progressed && f.Location == start,"brincadeira manual continua sob o ponteiro e retorna");
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Brincar de esconde-esconde").PerformClick();
                var quiet = f.Location;
                f.AdvancePlay(future);
                Check(f.Location == quiet && !Preferences.Load(settingsPath).Playful,"brincadeira desativável");
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Animar mascote").PerformClick();
                Check(!Preferences.Load(settingsPath).Animate,"animação via menu");
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Sempre à frente").PerformClick();
                Check(!f.TopMost && !Preferences.Load(settingsPath).Pin,"fixação via menu");
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Recolher à bandeja").PerformClick();
                Check(!f.Visible,"recolher");
                menu.Cast<ToolStripItem>().Single(i => i.Text == "Mostrar mascote").PerformClick();
                Check(f.Visible,"restaurar");
                f.Close();
            }
        }
        [STAThread]
        public static int Main(string[] args)
        {
            string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"duo-check-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                Fixtures(root);
                if (args.Contains("--compare-history"))
                {
                    long timestamp = Int64.Parse(Console.ReadLine(),CultureInfo.InvariantCulture);
                    long expected = Int64.Parse(Console.ReadLine(),CultureInfo.InvariantCulture);
                    var clock = Fields.Epoch.AddMilliseconds(timestamp);
                    var feed = Feed.Default(true);
                    var sw = Stopwatch.StartNew(); Reading value;
                    do { value = feed.Poll(clock); } while (value.Partial && sw.Elapsed.TotalSeconds < 90);
                    Check(!value.Partial && !value.Fault && value.Tokens == expected,"comparação independente do histórico Claude");
                    Console.WriteLine("Histórico real do Claude conferido com relógio retroativo.");
                }
                if (args.Contains("--live")) Live();
                if (args.Contains("--desktop")) DesktopSmoke.Run(root);
                int preview = Array.IndexOf(args,"--preview");
                if (preview >= 0) PreviewDesktop.Run(delegate {
                    Application.EnableVisualStyles();
                    Preview(root,args[preview+1]);
                });
                Console.WriteLine("OK: {0} verificacoes.",assertions);
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine("Falha: "+e.GetType().Name+" ("+e.Message+")"); return 1; }
            finally { Directory.Delete(root,true); }
        }
    }
}
