using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace FolderTone {
internal static class ReleaseUiTests {
 [STAThread] static void Main(string[] args) {
   if(args.Length<1)throw new ArgumentException("Provide path to the built executable.");
   Application.EnableVisualStyles();
   var assembly=Assembly.LoadFrom(Path.GetFullPath(args[0]));
   if(assembly.GetName().Version.ToString()!="3.2.0.0")throw new Exception("Unexpected release version.");
   var locale=assembly.GetType("FolderTone.LocalText",true);
   var use=locale.GetMethod("Use",BindingFlags.NonPublic|BindingFlags.Static);
   var palette=assembly.GetType("FolderTone.Program+Palette",true);
   use.Invoke(null,new object[]{false,false});
   using(var form=(Form)Activator.CreateInstance(palette,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{false},null)) {
     ComboBox language=null; TextBox hex=null; CheckBox selection=null;
     foreach(Control c in form.Controls) {
       if(c is ComboBox)language=(ComboBox)c;
       if(c is TextBox)hex=(TextBox)c;
       if(c is CheckBox)selection=(CheckBox)c;
     }
     if(language==null||hex==null||selection==null)throw new Exception("Missing UI control in executable.");
     hex.Text="9F70CD";selection.Checked=false;
     if(!form.Text.Contains("Цвет системных папок")||!Has(form,"Применить цвет"))throw new Exception("Russian executable UI missing.");
     Capture(form,args.Length>1?Path.Combine(args[1],"interface.ru.png"):null);
     language.SelectedIndex=1;
     if(!form.Text.Contains("System folder colors")||!Has(form,"Apply color")||!Has(form,"Restore original theme")||!Has(form,"Refresh icon cache…"))throw new Exception("English executable UI missing.");
     if(hex.Text!="9F70CD"||selection.Checked)throw new Exception("Switch reset the form.");
     Capture(form,args.Length>1?Path.Combine(args[1],"interface.en.png"):null);
     language.SelectedIndex=0;
     if(!Has(form,"Применить цвет")||hex.Text!="9F70CD")throw new Exception("Failed to switch back.");
     Console.WriteLine("PASS built EXE version and Russian/English interface switching");
   }
 }
 static bool Has(Form form,string value){foreach(Control c in form.Controls)if(c.Text==value)return true;return false;}
 static void Capture(Form form,string path) {
   if(path==null)return;
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   form.StartPosition=FormStartPosition.Manual;
   form.Location=new Point(-10000,-10000);
   form.ShowInTaskbar=false; form.Show(); Application.DoEvents(); form.Update();
   // Draw the executable's actual form, not a screenshot of the user's desktop.
   using(var image=new Bitmap(form.Width,form.Height)) {
     form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
     image.Save(path,System.Drawing.Imaging.ImageFormat.Png);
   }
 }
}
}
