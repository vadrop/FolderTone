using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FolderTone {
internal static class LocalText {
    internal const string PreferencePath = @"Software\FolderTone\Preferences";
    internal const string PreferenceName = "Language";
    internal static bool English { get; private set; }

    internal static bool ParseLanguage(string value, bool fallbackEnglish) {
        if (String.Equals(value, "en", StringComparison.OrdinalIgnoreCase)) return true;
        if (String.Equals(value, "ru", StringComparison.OrdinalIgnoreCase)) return false;
        return fallbackEnglish;
    }
    internal static bool ReadLanguage(string path, bool fallbackEnglish) {
        using (var prefs = Registry.CurrentUser.OpenSubKey(path)) {
            return ParseLanguage(prefs == null ? null : prefs.GetValue(PreferenceName) as string, fallbackEnglish);
        }
    }
    internal static void WriteLanguage(string path, bool english) {
        using (var prefs = Registry.CurrentUser.CreateSubKey(path)) {
            if (prefs == null) throw new InvalidOperationException(T("Не удалось сохранить язык.", "Could not save the language preference."));
            prefs.SetValue(PreferenceName, english ? "en" : "ru", RegistryValueKind.String);
        }
    }
    internal static void Load() {
        bool fallback = !CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase);
        try { English = ReadLanguage(PreferencePath, fallback); }
        catch (Exception) { English = fallback; }
    }
    internal static void Use(bool english, bool persist) {
        if (persist) WriteLanguage(PreferencePath, english);
        English = english;
    }
    internal static string T(string russian, string english) { return English ? english : russian; }
}

internal static class LocalDialogs {
    private static string T(string ru, string en) { return LocalText.T(ru,en); }
    private static readonly Color Bg = Color.FromArgb(28,31,36);
    private static readonly Color Fg = Color.FromArgb(235,238,242);
    private static readonly Color ButtonBg = Color.FromArgb(44,49,57);
    private static Button ButtonAt(string text, int x, int y, int width, DialogResult result) {
        var b = new Button { Text=text, Left=x, Top=y, Width=width, Height=36, DialogResult=result,
            FlatStyle=FlatStyle.Flat, BackColor=ButtonBg, ForeColor=Fg, Font=new Font("Segoe UI",10,FontStyle.Bold) };
        b.FlatAppearance.BorderColor=Color.FromArgb(80,88,97);
        return b;
    }
    private static Form Dialog(string title, Size size) {
        return new Form { Text=title, ClientSize=size, FormBorderStyle=FormBorderStyle.FixedDialog,
            StartPosition=FormStartPosition.CenterParent, MaximizeBox=false, MinimizeBox=false, ShowInTaskbar=false,
            BackColor=Bg, ForeColor=Fg, Font=new Font("Segoe UI",10), AutoScaleMode=AutoScaleMode.Dpi };
    }
    internal static bool Confirm(IWin32Window owner, string title, string message) {
        using (var d=Dialog(title,new Size(480,235))) {
            var l=new Label{Left=22,Top=20,Width=436,Height=154,Text=message,ForeColor=Fg};
            var yes=ButtonAt(T("Продолжить","Continue"),196,179,126,DialogResult.Yes);
            var no=ButtonAt(T("Отмена","Cancel"),332,179,126,DialogResult.No);
            d.Controls.AddRange(new Control[]{l,yes,no});
            d.AcceptButton=no; d.CancelButton=no; d.ActiveControl=no;
            return d.ShowDialog(owner)==DialogResult.Yes;
        }
    }
    internal static void Error(IWin32Window owner, string message) {
        using(var d=Dialog(T("Ошибка FolderTone","FolderTone error"),new Size(490,235))) {
            var text=new RichTextBox{Left=22,Top=20,Width=446,Height=148,ReadOnly=true,Text=message,
                BorderStyle=BorderStyle.None,BackColor=Bg,ForeColor=Fg,DetectUrls=false};
            var ok=ButtonAt(T("Закрыть","Close"),342,179,126,DialogResult.OK);
            d.Controls.AddRange(new Control[]{text,ok}); d.AcceptButton=ok;d.CancelButton=ok;
            if(owner==null) d.ShowDialog(); else d.ShowDialog(owner);
        }
    }
    internal static Color? PickColor(IWin32Window owner,Color color) {
        using(var d=Dialog(T("Выбор цвета папок","Choose folder color"),new Size(420,300))) {
            var preview=new Panel{Left=20,Top=20,Width=100,Height=100,BackColor=color};
            var hexLabel=new Label{Text=T("Цвет HEX","HEX color"),Left=145,Top=20,Width=245,Height=22};
            var hex=new TextBox{Left=145,Top=45,Width=245,Height=30,MaxLength=6,BackColor=ButtonBg,ForeColor=Fg,BorderStyle=BorderStyle.FixedSingle};
            var hint=new Label{Text=T("Шесть символов, без #","Six characters, without #"),Left=145,Top=82,Width=245,Height=26};
            var values=new NumericUpDown[3]; var sliders=new TrackBar[3];
            var labels=new[]{T("Красный","Red"),T("Зелёный","Green"),T("Синий","Blue")};
            var ok=ButtonAt(T("Выбрать","Choose"),156,252,116,DialogResult.OK);
            var cancel=ButtonAt(T("Отмена","Cancel"),282,252,116,DialogResult.Cancel);
            bool updating=false;
            Action<Color> sync=(c)=>{
                updating=true;
                preview.BackColor=c; hex.Text=c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");
                int[] rgb={c.R,c.G,c.B};
                for(int j=0;j<3;j++) { values[j].Value=rgb[j]; sliders[j].Value=rgb[j]; }
                ok.Enabled=true; updating=false;
            };
            d.Controls.AddRange(new Control[]{preview,hexLabel,hex,hint,ok,cancel});
            for(int i=0;i<3;i++) {
                int index=i, y=132+i*36;
                var label=new Label{Text=labels[i],Left=20,Top=y+3,Width=86,Height=24};
                values[i]=new NumericUpDown{Left=333,Top=y,Width=65,Height=26,Minimum=0,Maximum=255,BackColor=ButtonBg,ForeColor=Fg};
                sliders[i]=new TrackBar{Left=109,Top=y-4,Width=220,Height=30,AutoSize=false,Minimum=0,Maximum=255,TickStyle=TickStyle.None,SmallChange=1,LargeChange=16};
                d.Controls.AddRange(new Control[]{label,sliders[i],values[i]});
                values[i].ValueChanged+=(a,e)=>{if(!updating)sync(Color.FromArgb((int)values[0].Value,(int)values[1].Value,(int)values[2].Value));};
                sliders[i].ValueChanged+=(a,e)=>{if(!updating)values[index].Value=sliders[index].Value;};
            }
            hex.TextChanged+=(a,e)=>{
                if(updating)return;
                int n;
                if(!System.Text.RegularExpressions.Regex.IsMatch(hex.Text,@"^[0-9A-Fa-f]{6}$") || !Int32.TryParse(hex.Text,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out n)) {ok.Enabled=false;return;}
                int caret=hex.SelectionStart;
                sync(Color.FromArgb((n>>16)&255,(n>>8)&255,n&255));
                hex.SelectionStart=Math.Min(caret,hex.Text.Length);
            };
            sync(color); d.AcceptButton=ok;d.CancelButton=cancel;
            return d.ShowDialog(owner)==DialogResult.OK ? (Color?)preview.BackColor : null;
        }
    }
}
}
