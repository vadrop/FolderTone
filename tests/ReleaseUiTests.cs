using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
namespace FolderTone {
internal static class ReleaseUiTests {
 [STAThread] static void Main(string[] args) {
   if(args.Length<2)throw new ArgumentException("Provide paths to the Russian and English executables.");
   Application.EnableVisualStyles();
   Verify(args[0],false,args.Length>2?Path.Combine(args[2],"interface.ru.png"):null);
   Verify(args[1],true,args.Length>2?Path.Combine(args[2],"interface.en.png"):null);
 }
 static void Verify(string path,bool english,string imagePath) {
   var assembly=Assembly.LoadFrom(Path.GetFullPath(path));
   if(assembly.GetName().Version.ToString()!="3.2.0.0")throw new Exception("Unexpected release version.");
   var locale=assembly.GetType("FolderTone.LocalText",true);
   var fixedValue=locale.GetField("English",BindingFlags.NonPublic|BindingFlags.Static);
   if(fixedValue==null||!fixedValue.IsLiteral||(bool)fixedValue.GetRawConstantValue()!=english)throw new Exception("Language is not fixed into the executable.");
   var palette=assembly.GetType("FolderTone.Program+Palette",true);
   using(var form=(Form)Activator.CreateInstance(palette,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[0],null)) {
     TextBox hex=null;CheckBox selection=null;
     foreach(Control c in form.Controls){
       if(c is ComboBox)throw new Exception("Unexpected language selector.");
       if(c is TextBox)hex=(TextBox)c;
       if(c is CheckBox)selection=(CheckBox)c;
     }
     if(hex==null||selection==null)throw new Exception("Missing UI control in executable.");
     hex.Text="9F70CD";selection.Checked=false;
     if(english){
       if(!form.Text.Contains("System folder colors")||!Has(form,"Apply color")||!Has(form,"Restore original theme")||!Has(form,"Refresh icon cache…")||!Has(form,"ENGLISH VERSION"))throw new Exception("English UI missing.");
     }else{
       if(!form.Text.Contains("Цвет системных папок")||!Has(form,"Применить цвет")||!Has(form,"Вернуть исходную тему")||!Has(form,"Обновить кэш значков…")||!Has(form,"РУССКАЯ ВЕРСИЯ"))throw new Exception("Russian UI missing.");
     }
     Capture(form,imagePath);
     Console.WriteLine("PASS "+Path.GetFileName(path)+" fixed "+(english?"English":"Russian")+" interface and version");
   }
 }
 static bool Has(Form form,string value){foreach(Control c in form.Controls)if(c.Text==value)return true;return false;}
 static void Capture(Form form,string path){
   if(path==null)return;
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-10000,-10000);
   form.ShowInTaskbar=false;form.Show();Application.DoEvents();form.Update();
   using(var image=new Bitmap(form.Width,form.Height)){
     form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
     image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
   }
 }
}
}
