using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;
using System.Security.Principal;
[assembly:AssemblyTitle("FolderTone Resource Edition")]
[assembly:AssemblyVersion("3.1.0.0")]
[assembly:AssemblyFileVersion("3.1.0.0")]
namespace FolderTone {
class Program {
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolderToneResource");
 static readonly string Mod=@"SOFTWARE\Windhawk\Engine\Mods\icon-resource-redirect";
 static readonly string Backup=@"SOFTWARE\FolderTone\ResourceRedirectBackup-v3";
 static bool ActiveMod(){using(var h=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))using(var k=h.OpenSubKey(Mod)){return k!=null;}}
 static RegistryKey Base(){return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64);}
 static bool Admin(){return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}
 static bool Hex(string s){return s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,@"^[0-9a-fA-F]{6}$");}
 static string Theme(string hex){return Path.Combine(Root,"Themes",hex.ToUpperInvariant());}
 static string ConfiguredHex() {
   using (var h = Base())
   using (var s = h.OpenSubKey(Mod + @"\Settings")) {
     if (s == null || !Object.Equals(s.GetValue("allResourceRedirect"), 1)
                   || !Object.Equals(s.GetValue("disableThumbnails"), 0)) return null;
     var ini = s.GetValue("themePaths[0]") as string;
     if (String.IsNullOrEmpty(ini)) return null;
     var hex = Path.GetFileName(Path.GetDirectoryName(ini));
     if (!Hex(hex) || !String.Equals(ini, Path.Combine(Theme(hex), "theme.ini"), StringComparison.OrdinalIgnoreCase)) return null;
     string folder = Theme(hex);
     foreach (var name in new[]{"theme.ini", "verified.json", "imageres.dll", "shell32.dll"})
       if (!File.Exists(Path.Combine(folder, name))) return null;
     return hex.ToUpperInvariant();
   }
 }
 static readonly string[] Names={"themePaths[0]","allResourceRedirect","disableThumbnails"};
 const string Sentinel="FOLDER_TONE_V3_VALUE_ABSENT";
 static void Mark(RegistryKey k){k.SetValue("SettingsChangeTime",(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds(),RegistryValueKind.DWord);}
 static void RetireLegacy(){
  // Version 1/2 used generic Shell Icons. Remove ONLY our own machine override, and only if the v1 exact rollback journal confirms both values were previously absent.
  using(var h=Base())using(var j=h.OpenSubKey(@"SOFTWARE\FolderTone\Rollback-v1")){
   if(j==null)return;var data=j.GetValue("Original") as byte[];if(data==null)return;
   var allowed=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
   using(var ms=new MemoryStream(data))using(var rd=new BinaryReader(ms)){if(rd.ReadString()!="FTBK1"||rd.ReadInt32()!=4)return;for(int i=0;i<4;i++){string addr=rd.ReadString();rd.ReadBoolean();if(rd.ReadBoolean()){rd.ReadInt32();rd.ReadString();return;}allowed.Add(addr);}if(ms.Position!=ms.Length)return;}
   const string path=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons";
   foreach(var v in new[]{RegistryView.Registry64,RegistryView.Registry32})using(var hr=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,v))using(var k=hr.OpenSubKey(path,true)){if(k==null)continue;foreach(string n in new[]{"3","4"}){if(!allowed.Contains(((int)v)+"|"+path+"|"+n))continue;string cur=k.GetValue(n) as string;if(cur==null||!cur.EndsWith(",0",StringComparison.Ordinal))continue;
       string f=cur.Substring(0,cur.Length-2).Trim('"');string asset=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"FolderTone","Icons");
       if(String.Equals(Path.GetDirectoryName(f),asset,StringComparison.OrdinalIgnoreCase)&&System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^(closed|open)-[0-9A-Fa-f]{6}-[0-9a-fA-F]{16}\.ico$"))k.DeleteValue(n,false);}}
  }
 }

 static bool Configure(string hex,bool restore){if(!Admin())throw new UnauthorizedAccessException("Нужны права для настроек Windhawk.");using(var h=Base())using(var m=h.OpenSubKey(Mod,true)){if(m==null)throw new InvalidOperationException("Сначала нужен установленный мод Resource Redirect.");using(var s=m.OpenSubKey("Settings",true)){
 if(s==null)throw new InvalidOperationException("Открой настройки Resource Redirect и сохрани их один раз.");if(restore){using(var b=h.OpenSubKey(Backup,true)){if(b==null||b.GetValue("Last")==null)return false;
  string applied=(string)b.GetValue("Last");if(!String.Equals(s.GetValue("themePaths[0]") as string,applied,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Настройка темы изменена в Windhawk другой программой. Не перезаписано.");
  foreach(string n in Names){object before=b.GetValue(n);if(before is string&&(string)before==Sentinel)s.DeleteValue(n,false);else if(before!=null)s.SetValue(n,before,b.GetValueKind(n));}
  b.DeleteValue("Last",false);Mark(m);return true;}}
 if(!Hex(hex))throw new ArgumentException("Некорректный цвет.");string folder=Theme(hex);if(!File.Exists(Path.Combine(folder,"verified.json"))||!File.Exists(Path.Combine(folder,"theme.ini"))||!File.Exists(Path.Combine(folder,"imageres.dll"))||!File.Exists(Path.Combine(folder,"shell32.dll")))throw new IOException("Тема ещё не готова.");
 string path=Path.Combine(folder,"theme.ini");for(var d=new DirectoryInfo(folder);d.Exists;d=d.Parent){if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Нельзя использовать тему по ссылке.");if(d.Parent==null)break;}
 using(var b=h.CreateSubKey(Backup)){if(b.GetValue("Last")==null){foreach(string n in Names){object v=s.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames);if(v==null)b.SetValue(n,Sentinel);else b.SetValue(n,v,s.GetValueKind(n));}}else{if(!String.Equals((string)b.GetValue("Last"),s.GetValue("themePaths[0]") as string,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("В Windhawk уже выбрана другая тема. Цвет не применён.");}
  s.SetValue("themePaths[0]",path,RegistryValueKind.String);s.SetValue("allResourceRedirect",1,RegistryValueKind.DWord);s.SetValue("disableThumbnails",0,RegistryValueKind.DWord);b.SetValue("Last",path);RetireLegacy();Mark(m);}
 return true;}}}
 [DllImport("shell32.dll")]static extern void SHChangeNotify(int e,uint flags,IntPtr a,IntPtr b);
 static void Notify(){SHChangeNotify(0x08000000,0x1000,IntPtr.Zero,IntPtr.Zero);}
 static int Elevate(string args){if(Admin()){if(args=="--restore")Configure("",true);else Configure(args.Substring(12),false);return 0;}var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,args){UseShellExecute=true,Verb="runas"});if(p==null)return 2; p.WaitForExit();return p.ExitCode;}
 static string RefreshCache(){
   var win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
   string explorerPath=Path.Combine(win,"explorer.exe"),local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   var session=Process.GetCurrentProcess().SessionId;
   string dir=Path.Combine(local,"FolderToneResource","CacheBackup",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
   Directory.CreateDirectory(dir);
   var paths=new System.Collections.Generic.List<string>();
   string old=Path.Combine(local,"IconCache.db");if(File.Exists(old))paths.Add(old);
   string cache=Path.Combine(local,"Microsoft","Windows","Explorer");
   if(Directory.Exists(cache))foreach(var pattern in new[]{"iconcache_*.db","thumbcache_*.db"})paths.AddRange(Directory.GetFiles(cache,pattern,SearchOption.TopDirectoryOnly));
   int moved=0,skipped=0;
   try{
    foreach(var p in Process.GetProcessesByName("explorer")){
      using(p){if(p.SessionId!=session)continue;string image;try{image=p.MainModule.FileName;}catch{continue;}if(!String.Equals(image,explorerPath,StringComparison.OrdinalIgnoreCase))continue;
       try{p.Kill();p.WaitForExit(3000);}catch{skipped++;}}
    }
    foreach(string f in paths){try{if(!File.Exists(f))continue;var fi=new FileInfo(f);if((fi.Attributes&FileAttributes.ReparsePoint)!=0){skipped++;continue;}
       File.Move(f,Path.Combine(dir,fi.Name));moved++;}catch{skipped++;}}
   }finally{Process.Start(new ProcessStartInfo(explorerPath){UseShellExecute=true});}
   Notify();return "Кэш обновлён: "+moved+" файлов сохранено, "+skipped+" пропущено. Исходные данные в папках не изменены.";
 }

 static void PreparePythonScripts(string scriptDir) {
   Directory.CreateDirectory(scriptDir);
   for (var d = new DirectoryInfo(scriptDir); d != null; d = d.Parent)
     if ((d.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Папка FolderTone не должна быть символической ссылкой.");
   foreach (var name in new[]{"theme_generator.py","inspect_resources.py"}) {
     byte[] bytes;
     using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FolderTone." + name))
     using (var ms = new MemoryStream()) {
       if (stream == null) throw new IOException("В сборке отсутствует генератор: " + name);
       stream.CopyTo(ms); bytes = ms.ToArray();
     }
     string path = Path.Combine(scriptDir, name);
     if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
       throw new IOException("Скрипт FolderTone не должен быть символической ссылкой.");
     File.WriteAllBytes(path, bytes);
   }
 }
 static string RunGenerator(string hex) {
   if (!Hex(hex)) throw new ArgumentException("Нужен HEX.");
   string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   string scripts = Path.Combine(Root, "Runtime-3.1"); PreparePythonScripts(scripts);
   var launchers = new System.Collections.Generic.List<Tuple<string,string>>();
   var standard = Path.Combine(local,"Programs","Python","Python313","python.exe");
   if (File.Exists(standard)) launchers.Add(Tuple.Create(standard,""));
   launchers.Add(Tuple.Create("py.exe","-3.13 ")); launchers.Add(Tuple.Create("python.exe",""));
   foreach (var entry in launchers) {
     try {
       var check = new ProcessStartInfo(entry.Item1,entry.Item2+"-c \"import sys, PIL, numpy; assert sys.version_info[:2] == (3, 13)\"") {
         CreateNoWindow=true, UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, WorkingDirectory=scripts };
       using(var probe=Process.Start(check)) {
         if(!probe.WaitForExit(10000)) { probe.Kill(); continue; }
         if(probe.ExitCode!=0) continue;
       }
     } catch(System.ComponentModel.Win32Exception) { continue; }
     var start=new ProcessStartInfo(entry.Item1,entry.Item2+"\""+Path.Combine(scripts,"theme_generator.py")+"\" "+hex) {
       CreateNoWindow=true, UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, WorkingDirectory=scripts };
     using(var p=Process.Start(start)) {
       var output=p.StandardOutput.ReadToEndAsync(); var err=p.StandardError.ReadToEndAsync();
       p.WaitForExit(); Task.WaitAll(output,err); if(p.ExitCode!=0) throw new Exception(err.Result);
       return output.Result.Trim();
     }
   }
   throw new FileNotFoundException("Нужен Python 3.13 x64 с Pillow и NumPy. Установи Python и выполни: py -3.13 -m pip install Pillow numpy");
 }

 [STAThread]static void Main(string[] args){
 if(args.Length>0){try{bool ok;if(args[0]=="--restore"){ok=Configure("",true);}else if(args.Length==2&&args[0]=="--configure"&&Hex(args[1]))ok=Configure(args[1],false);else return;Notify();Environment.Exit(ok?0:0);}catch(Exception e){MessageBox.Show(e.Message,"FolderTone");Environment.Exit(1);}return;}
 Application.EnableVisualStyles();Application.Run(new Palette());}
 class Palette:Form{
 Color col=Color.FromArgb(159,112,205);Label state;Panel swatch;TextBox hex;Button apply,restore;CheckBox selection;bool busy=false;
 Color bg=Color.FromArgb(28,31,36),fg=Color.FromArgb(235,238,242);
 Label T(string s,int x,int y,int w,int h,float size,bool bold=false){var l=new Label{Text=s,Left=x,Top=y,Width=w,Height=h,ForeColor=fg,BackColor=Color.Transparent,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};Controls.Add(l);return l;}
 Button B(string s,int x,int y,int w,int h,Action f){var b=new Button{Text=s,Left=x,Top=y,Width=w,Height=h,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(44,49,57),ForeColor=fg,Font=new Font("Segoe UI",10,FontStyle.Bold)};b.FlatAppearance.BorderColor=Color.FromArgb(80,88,97);Controls.Add(b);b.Click+=(a,e)=>f();return b;}
 internal Palette(){Text="FolderTone 3.1  |  Цвет системных папок";StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(560,554);BackColor=bg;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
 T("FOLDERTONE     /     RESOURCE ENGINE",26,20,500,26,9,true);T("Цвет папок Windows",26,50,500,49,24,true);
 T("Сохраняет форму исходной темы папок.",27,105,500,26,10);
 string current = ConfiguredHex(); if (current != null) col = ColorTranslator.FromHtml("#" + current); swatch=new Panel{Left=28,Top=146,Width=100,Height=75,BackColor=col};Controls.Add(swatch);
 hex=new TextBox{Left=144,Top=157,Width=140,Height=30,Font=new Font("Segoe UI",14),Text=current ?? "9F70CD",MaxLength=6,BackColor=Color.FromArgb(44,49,57),ForeColor=fg,BorderStyle=BorderStyle.FixedSingle};Controls.Add(hex);hex.TextChanged+=(a,e)=>{if(Hex(hex.Text)){col=ColorTranslator.FromHtml("#"+hex.Text);swatch.BackColor=col;apply.Enabled=!busy;}else apply.Enabled=false;};
 B("Палитра…",300,151,228,42,()=>{using(var d=new ColorDialog{FullOpen=true,Color=col})if(d.ShowDialog()==DialogResult.OK)hex.Text=d.Color.R.ToString("X2")+d.Color.G.ToString("X2")+d.Color.B.ToString("X2");});
 string[] colors={"57A8E6","56C5A3","B3C66F","D5A75F","DA827B","9F70CD","657283","D9DDE3"};for(int i=0;i<colors.Length;i++){string c=colors[i];var b=B("",28+i*63,238,53,29,()=>hex.Text=c);b.BackColor=ColorTranslator.FromHtml("#"+c);}
 selection = new CheckBox { Text = "Рамка и заливка выделения в цвет папок", Left = 28, Top = 280,
   Width = 500, Height = 25, ForeColor = fg, Font = new Font("Segoe UI", 10), Checked = SelectionTone.Enabled() };
 Controls.Add(selection);
 T("Может также менять выделение и ссылки в старых программах Windows.",28,308,500,24,9);
 apply=B("Применить цвет",28,345,246,45,()=>Work(false));restore=B("Вернуть исходную тему",284,345,244,45,()=>Work(true));
 B("Обновить кэш значков…",28,400,500,37,()=>RefreshClicked()); state=T(ActiveMod()?"Resource Redirect найден.":"Windhawk Resource Redirect пока не подключён.",28,451,500,88,10);

 FormClosing+=(a,e)=>{if(busy)e.Cancel=true;};}
 async void RefreshClicked(){if(busy)return;if(MessageBox.Show(this,"Проводник будет на несколько секунд закрыт и запущен заново. Сначала закончи операции копирования и перемещения файлов. Текущие окна Проводника могут закрыться; кэш значков сохраняется в резервную папку. Продолжить?","Обновление значков",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  busy=true;apply.Enabled=false;restore.Enabled=false;selection.Enabled=false;UseWaitCursor=true;state.Text="Обновляю только кэш значков и миниатюр…";try{state.Text=await Task.Run(()=>RefreshCache());}catch(Exception ex){state.Text=ex.Message;}finally{busy=false;apply.Enabled=Hex(hex.Text);restore.Enabled=true;selection.Enabled=true;UseWaitCursor=false;}}
 async void Work(bool reset) {
   if (busy) return;
   var h = hex.Text;
   if (!reset && !Hex(h)) return;
   bool includeSelection = selection.Checked;
   bool iconsChanged = false;
   busy = true; apply.Enabled = false; restore.Enabled = false; selection.Enabled = false;
   state.Text = reset ? "Возвращаю исходные настройки…" : "Проверяю выбранный цвет…";
   UseWaitCursor = true;
   try {
     if (reset) {
       string iconError = null;
       if (ActiveMod()) {
         try {
           int code = await Task.Run(() => Elevate("--restore"));
           if (code != 0) throw new InvalidOperationException("Не удалось вернуть цвет папок.");
           iconsChanged = true;
         } catch (Exception e) { iconError = e.Message; }
       }
       string result = await Task.Run(() => SelectionTone.ForUser("", false, true));
       if (iconsChanged) Notify();
       state.Text = (iconError ?? (iconsChanged ? "Исходная тема папок возвращена." : "Resource Redirect не подключён."))
                    + (result == "" ? "" : " " + result);
     } else {
       if (includeSelection && SystemInformation.HighContrast)
         throw new InvalidOperationException("Режим высокой контрастности включён. Чтобы поменять только папки, сними галочку выделения.");
       if (!String.Equals(ConfiguredHex(), h, StringComparison.OrdinalIgnoreCase)) {
         if (!ActiveMod())
           throw new InvalidOperationException("Windhawk Resource Redirect не установлен или не настроен. Сначала установи и включи мод.");
         state.Text = "Создаю набор системных значков…";
         await Task.Run(() => RunGenerator(h));
         state.Text = "Тема готова. Применяю через Windhawk…";
         int code = await Task.Run(() => Elevate("--configure " + h));
         if (code != 0) throw new InvalidOperationException("Настройки Windhawk не изменены.");
         iconsChanged = true;
       }
       string result = await Task.Run(() => SelectionTone.ForUser(h, includeSelection, false));
       if (iconsChanged) Notify();
       state.Text = iconsChanged ? "Цвет папок задан. Если видны прежние значки, обнови кэш." : "Цвет папок уже выбран.";
       if (result != "") state.Text += " " + result;
     }
   } catch (Exception e) {
     if (iconsChanged) Notify();
     state.Text = (iconsChanged ? (reset ? "Тема папок возвращена. " : "Цвет папок задан. ") : "") + e.Message;
   } finally {
     busy = false; apply.Enabled = Hex(hex.Text); restore.Enabled = true; selection.Enabled = true; UseWaitCursor = false;
   }
 }

 }
}
}
