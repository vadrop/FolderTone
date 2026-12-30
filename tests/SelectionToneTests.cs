using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FolderTone {
internal static class SelectionTests {
 [DllImport("user32.dll")] private static extern uint GetSysColor(int index);
 [STAThread]
 private static void Main() {
   NativeReadOnly();
   CheckUI();
   string path = @"Software\FolderTone\Verification-3.1-" + Guid.NewGuid().ToString("N");
   try {
     using (RegistryKey root = Registry.CurrentUser.CreateSubKey(path))
     using (RegistryKey colors = root.CreateSubKey("Colors"))
     using (RegistryKey journal = root.CreateSubKey("Journal")) {
       uint[] live = {0x00D47800, 0x00CC6600};
       bool failRuntime = false;
       int liveWrites = 0;
       var edit = new SelectionTone.Editor(colors, journal, i => live[i], (slots, values) => {
         liveWrites++;
         for (int i=0; i<slots.Length; i++) {
           live[slots[i]] = values[i];
           if (failRuntime) { failRuntime = false; throw new InvalidOperationException("simulated runtime failure"); }
         }
       });
       var h=SelectionTone.ColorNames[0]; var t=SelectionTone.ColorNames[1];
       colors.SetValue(h, "1  4  9", RegistryValueKind.ExpandString);
       var original = (uint[])live.Clone();
       var lime = SelectionTone.FromHex("779B62"); var plum = SelectionTone.FromHex("9f70cd");
       Expect(lime.Rgb == "119 155 98" && lime.ColorRef == 0x00629B77, "HEX/RGB/COLORREF channel order");
       try { SelectionTone.FromHex("779B62\n"); throw new Exception("bad hex accepted"); }
       catch(ArgumentException) { Console.WriteLine("PASS invalid HEX rejected"); }
       Expect(!edit.Restore(true), "undo before the first apply is a no-op");
       edit.Apply(lime);
       Expect((string)colors.GetValue(h) == lime.Rgb && (string)colors.GetValue(t) == lime.Rgb && live[0] == lime.ColorRef && live[1] == lime.ColorRef, "both colors synchronized");
       edit.Apply(plum);
       edit.Apply(plum);
       Expect(edit.Restore(true) && (string)colors.GetValue(h) == "1  4  9" && colors.GetValueKind(h) == RegistryValueKind.ExpandString && colors.GetValue(t) == null && live[0] == original[0] && live[1] == original[1], "exact original type/value and runtime restored after repeated changes");
       Expect(!edit.Restore(true), "undo is idempotent");
       edit.Apply(lime);
       colors.SetValue(h, "99 23 5", RegistryValueKind.String); live[0] = 0x00051763;
       Expect(edit.Restore(true) && (string)colors.GetValue(h) == "99 23 5" && live[0] == 0x00051763 && colors.GetValue(t) == null && live[1] == original[1], "external color change retained, owned color restored");
       edit.Apply(lime);
       failRuntime = true;
       try { edit.Apply(plum); throw new Exception("expected simulated failure"); }
       catch(InvalidOperationException e) { Expect(e.Message == "simulated runtime failure", "runtime failure is surfaced"); }
       Expect((string)colors.GetValue(h) == lime.Rgb && (string)colors.GetValue(t) == lime.Rgb && live[0] == lime.ColorRef && live[1] == lime.ColorRef, "partial runtime failure rolls back both persistent and live colors");
       Expect(edit.Restore(true) && (string)colors.GetValue(h) == "99 23 5" && live[0] == 0x00051763 && colors.GetValue(t) == null && live[1] == original[1], "original journal survives a failed second apply");
       edit.Apply(lime);
       int priorCalls = liveWrites;
       Expect(edit.Restore(false) && liveWrites == priorCalls && (string)colors.GetValue(h) == "99 23 5" && colors.GetValue(t) == null, "restore in contrast theme does not touch active accessibility colors");
       colors.SetValue(h, 42, RegistryValueKind.DWord);
       try { edit.Apply(plum); throw new Exception("unsafe persistent value accepted"); }
       catch(InvalidOperationException) { Expect(Object.Equals(colors.GetValue(h), 42) && colors.GetValue(t) == null, "wrong registry type protected"); }
     }
   } finally { Registry.CurrentUser.DeleteSubKeyTree(path, false); }
 }
 private static void NativeReadOnly() {
   using (var c = Registry.CurrentUser.OpenSubKey(SelectionTone.ColorsPath)) {
     for (int i = 0; i < 2; i++) {
       uint live = GetSysColor(i == 0 ? 13 : 26);
       string rgb = String.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", live & 255, (live >> 8) & 255, (live >> 16) & 255);
       Console.WriteLine("Read-only user session {0}: system {1}; persisted {2}", SelectionTone.ColorNames[i], rgb, c.GetValue(SelectionTone.ColorNames[i]));
     }
   }
 }
 private static void CheckUI() {
   Application.EnableVisualStyles();
   LocalText.Use(false,false);
   var program=Assembly.GetExecutingAssembly().GetType("FolderTone.Program",true);
   string active=(string)program.GetMethod("ConfiguredHex",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
   using(var ui=new Program.Palette(false)) {
     CheckBox box=null; TextBox hex=null; ComboBox lang=null; bool apply=false, reset=false, notice=false;
     foreach(Control c in ui.Controls){
       if(c is CheckBox)box=(CheckBox)c;
       if(c is TextBox)hex=(TextBox)c;
       if(c is ComboBox)lang=(ComboBox)c;
       if(c is Button&&c.Text=="Применить цвет")apply=true;
       if(c is Button&&c.Text=="Вернуть исходную тему")reset=true;
       if(c is Label&&c.Text.Contains("старых программах"))notice=true;
       ExpectBounds(c,ui);
     }
     Expect(box!=null && box.Checked==SelectionTone.Enabled() && notice,"Russian opt-in state and side effect disclosure are present");
     Expect(hex!=null&&apply&&reset&&lang!=null&&lang.SelectedIndex==0,"Russian controls and language selector retained");
     Expect(String.IsNullOrEmpty(active)?hex.Text=="9F70CD":hex.Text==active,"active folder HEX is loaded");
     hex.Text="52C6A3";
     box.Checked=!box.Checked;
     bool checkedBefore=box.Checked;
     lang.SelectedIndex=1;
     Expect(LocalText.English&&ui.Text.Contains("System folder colors")&&HasText(ui,"Windows folder colors"),"switch to English updates window title and heading");
     Expect(HasText(ui,"Apply color")&&HasText(ui,"Restore original theme")&&HasText(ui,"Refresh icon cache…")&&HasText(ui,"Palette…"),"all action buttons switch to English");
     Expect(HasText(ui,"Match selection border and fill to folder color")&&HasText(ui,"May also change selections and links in legacy Windows apps."),"English checkbox and disclosure");
     Expect(hex.Text=="52C6A3"&&box.Checked==checkedBefore,"language switch preserves unsaved color and selection values");
     foreach(Control c in ui.Controls)ExpectBounds(c,ui);
     lang.SelectedIndex=0;
     Expect(!LocalText.English&&ui.Text.Contains("Цвет системных папок")&&HasText(ui,"Применить цвет")&&HasText(ui,"Обновить кэш значков…"),"switch back to Russian works");
     Expect(hex.Text=="52C6A3"&&box.Checked==checkedBefore,"switch back preserves unsaved fields");
   }

   string preferences=@"Software\FolderTone\Verification-Language-" + Guid.NewGuid().ToString("N");
   try {
     Expect(LocalText.ReadLanguage(preferences,true),"missing preference follows English fallback");
     Expect(!LocalText.ReadLanguage(preferences,false),"missing preference follows Russian fallback");
     LocalText.WriteLanguage(preferences,true);
     Expect(LocalText.ReadLanguage(preferences,false),"English preference persists across independent registry reads");
     LocalText.WriteLanguage(preferences,false);
     Expect(!LocalText.ReadLanguage(preferences,true),"Russian preference persists across independent registry reads");
     using(var key=Registry.CurrentUser.OpenSubKey(preferences,true)) key.SetValue(LocalText.PreferenceName,"invalid");
     Expect(LocalText.ReadLanguage(preferences,true),"invalid preference safely falls back");
   } finally {Registry.CurrentUser.DeleteSubKeyTree(preferences,false);}
   LocalText.Use(true,false);
   try{SelectionTone.FromHex("bad");throw new Exception("bad HEX accepted");}
   catch(ArgumentException e){Expect(e.Message.Contains("Six HEX characters"),"English validation error");}
   LocalText.Use(false,false);
   try{SelectionTone.FromHex("bad");throw new Exception("bad HEX accepted");}
   catch(ArgumentException e){Expect(e.Message.Contains("шесть символов"),"Russian validation error");}
 }
 private static bool HasText(Control container,string text){
   foreach(Control c in container.Controls)if(c.Text==text)return true;
   return false;
 }
 private static void ExpectBounds(Control c, Form ui) {
   Rectangle outer=ui.ClientRectangle;
   if (c.Left<0 || c.Top<0 || c.Right>outer.Right || c.Bottom>outer.Bottom) throw new Exception("UI control overflow: "+c.Text);
 }
 private static void Expect(bool ok, string label) {
   if (!ok) throw new Exception("FAIL: "+label);
   Console.WriteLine("PASS " + label);
 }
}
}
