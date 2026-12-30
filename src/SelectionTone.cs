using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FolderTone {
internal static class SelectionTone {
 internal const string ColorsPath = @"Control Panel\Colors";
 internal const string SettingsPath = @"Software\FolderTone\SelectionColors-v31";
 internal static readonly string[] ColorNames = {"Hilight", "HotTrackingColor"};
 private static readonly int[] ColorIndices = {13, 26}; // COLOR_HIGHLIGHT, COLOR_HOTLIGHT
 private const string JournalValue = "RecoveryState";
 private const string SyncValue = "SyncEnabled";
 [DllImport("user32.dll")] private static extern uint GetSysColor(int index);
 [DllImport("user32.dll", SetLastError = true)]
 [return: MarshalAs(UnmanagedType.Bool)]
 private static extern bool SetSysColors(int count, int[] indices, uint[] colors);

 internal struct ColorValue {
   internal object Persistent;
   internal RegistryValueKind Kind;
   internal uint Live;
 }
 internal struct Target {
   internal string Rgb;
   internal uint ColorRef;
 }
 private sealed class Journal {
   internal Target Applied;
   internal ColorValue[] Original;
 }

 internal static Target FromHex(string hex) {
   if (hex == null || hex.Length != 6 || !System.Text.RegularExpressions.Regex.IsMatch(hex, @"\A[0-9A-Fa-f]{6}\z"))
     throw new ArgumentException(LocalText.T("Нужны шесть символов HEX.", "Six HEX characters are required."));
   int n = Int32.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
   int r = (n >> 16) & 255, g = (n >> 8) & 255, b = n & 255;
   return new Target {
     Rgb = String.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", r, g, b),
     ColorRef = (uint)(r | (g << 8) | (b << 16))
   };
 }

 internal static bool Enabled() {
   using (var prefs = Registry.CurrentUser.OpenSubKey(SettingsPath))
     return prefs != null && Object.Equals(prefs.GetValue(SyncValue), 1);
 }
 internal static string ForUser(string hex, bool enabled, bool reset) {
   using (var guard = new Mutex(false, @"Local\FolderTone.SelectionColors.v31")) {
     bool held = false;
     try {
       try { held = guard.WaitOne(5000); } catch (AbandonedMutexException) { held = true; }
       if (!held) throw new InvalidOperationException(LocalText.T("Цвет выделения уже меняется в другом окне FolderTone.", "The selection color is already being changed in another FolderTone window."));
       bool contrast = SystemInformation.HighContrast;
       if (enabled && !reset && contrast)
         throw new InvalidOperationException(LocalText.T("Режим высокой контрастности включён. Цвет выделения не менялся.", "High contrast mode is enabled. The selection color was not changed."));
       using (var colors = Registry.CurrentUser.OpenSubKey(ColorsPath, true))
       using (var prefs = Registry.CurrentUser.CreateSubKey(SettingsPath)) {
         if (colors == null) throw new InvalidOperationException(LocalText.T("Настройки цветов Windows недоступны.", "Windows color settings are unavailable."));
         var edit = new Editor(colors, prefs, i => GetSysColor(ColorIndices[i]), (slots, values) => {
           int[] indices = Array.ConvertAll(slots, i => ColorIndices[i]);
           if (!SetSysColors(indices.Length, indices, values))
             throw new Win32Exception(Marshal.GetLastWin32Error(), LocalText.T("Windows не применила цвет выделения в текущем сеансе.", "Windows did not apply the selection color in the current session."));
         });
         string result;
         if (enabled && !reset) {
           edit.Apply(FromHex(hex));
           result = LocalText.T("Рамка и заливка выделения настроены.", "The selection border and fill are configured.");
         } else {
           result = edit.Restore(!contrast) ? LocalText.T("Прежний цвет выделения восстановлен.", "The previous selection color has been restored.") : "";
         }
         if (!reset) prefs.SetValue(SyncValue, enabled ? 1 : 0, RegistryValueKind.DWord);
         return result;
       }
     } finally { if (held) guard.ReleaseMutex(); }
   }
 }

 internal sealed class Editor {
   private readonly RegistryKey colors, prefs;
   private readonly Func<int, uint> readLive;
   private readonly Action<int[], uint[]> writeLive;
   internal Editor(RegistryKey colors, RegistryKey prefs, Func<int,uint> readLive, Action<int[],uint[]> writeLive) {
     this.colors = colors; this.prefs = prefs; this.readLive = readLive; this.writeLive = writeLive;
   }
   private ColorValue[] Snapshot() {
     var current = new ColorValue[ColorNames.Length];
     for (int i = 0; i < current.Length; i++) {
       string name = ColorNames[i];
       object value = colors.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
       current[i] = new ColorValue { Persistent = value, Kind = value == null ? RegistryValueKind.Unknown : colors.GetValueKind(name), Live = readLive(i) };
     }
     return current;
   }
   private static bool OwnedPersistent(ColorValue value, Target target) {
     return value.Kind == RegistryValueKind.String && Object.Equals(value.Persistent, target.Rgb);
   }
   private static bool Supported(ColorValue value) {
     return value.Persistent == null || (value.Persistent is string && (value.Kind == RegistryValueKind.String || value.Kind == RegistryValueKind.ExpandString));
   }
   private void WritePersistent(int slot, ColorValue value) {
     if (value.Persistent == null) colors.DeleteValue(ColorNames[slot], false);
     else colors.SetValue(ColorNames[slot], value.Persistent, value.Kind);
   }
   private void WriteRuntime(ColorValue[] before, ColorValue[] desired) {
     var index = new List<int>();
     var values = new List<uint>();
     for (int i = 0; i < before.Length; i++) {
       if (before[i].Live == desired[i].Live) continue;
       index.Add(i); values.Add(desired[i].Live);
     }
     if (index.Count == 0) return;
     writeLive(index.ToArray(), values.ToArray());
     foreach (int i in index) {
       if (readLive(i) != desired[i].Live)
         throw new InvalidOperationException(LocalText.T("Проверка текущего системного цвета не прошла.", "Validation of the current system color failed."));
     }
   }
   private static Journal Decode(byte[] bytes) {
     if (bytes == null) return null;
     using (var s = new MemoryStream(bytes))
     using (var r = new BinaryReader(s)) {
       if (r.ReadString() != "FTSEL1") throw new InvalidDataException(LocalText.T("Не читается резервная копия цвета выделения.", "The selection color backup could not be read."));
       var j = new Journal { Applied = FromHex(r.ReadString()), Original = new ColorValue[ColorNames.Length] };
       for (int i = 0; i < j.Original.Length; i++) {
         int type = r.ReadByte();
         if (type > 2) throw new InvalidDataException(LocalText.T("Неизвестный формат исходного цвета выделения.", "Unknown original selection color format."));
         j.Original[i] = new ColorValue {
           Kind = type == 2 ? RegistryValueKind.ExpandString : (type == 1 ? RegistryValueKind.String : RegistryValueKind.Unknown),
           Persistent = type == 0 ? null : r.ReadString(), Live = r.ReadUInt32()
         };
       }
       if (s.Position != s.Length) throw new InvalidDataException(LocalText.T("Повреждена резервная копия цвета выделения.", "The selection color backup is damaged."));
       return j;
     }
   }
   private static byte[] Encode(Target target, ColorValue[] original) {
     using (var s = new MemoryStream())
     using (var w = new BinaryWriter(s)) {
       w.Write("FTSEL1");
       uint c = target.ColorRef;
       w.Write(String.Format(CultureInfo.InvariantCulture, "{0:X2}{1:X2}{2:X2}", c & 255, (c >> 8) & 255, (c >> 16) & 255));
       foreach (var o in original) {
         byte t = o.Persistent == null ? (byte)0 : (o.Kind == RegistryValueKind.String ? (byte)1 : (byte)2);
         w.Write(t); if (t != 0) w.Write((string)o.Persistent); w.Write(o.Live);
       }
       w.Flush(); return s.ToArray();
     }
   }
   private byte[] ReadJournal() {
     object o = prefs.GetValue(JournalValue);
     if (o != null && !(o is byte[])) throw new InvalidDataException(LocalText.T("Не читается резервная копия цвета выделения.", "The selection color backup could not be read."));
     return o as byte[];
   }
   private void SaveJournal(byte[] data) {
     if (data == null) prefs.DeleteValue(JournalValue, false);
     else prefs.SetValue(JournalValue, data, RegistryValueKind.Binary);
     prefs.Flush();
   }
   private void Change(ColorValue[] before, ColorValue[] desired, byte[] oldJournal, byte[] newJournal) {
     try {
       if (newJournal != null) SaveJournal(newJournal); // Make the original recoverable before touching colors.
       for (int i = 0; i < desired.Length; i++) {
         if (!Object.Equals(before[i].Persistent, desired[i].Persistent) || before[i].Kind != desired[i].Kind)
           WritePersistent(i, desired[i]);
       }
       colors.Flush();
       WriteRuntime(before, desired);
       if (newJournal == null) SaveJournal(null);
     } catch (Exception error) {
       try {
         var current = Snapshot();
         for (int i = 0; i < before.Length; i++) {
           if (!Object.Equals(current[i].Persistent, before[i].Persistent) || current[i].Kind != before[i].Kind)
             WritePersistent(i, before[i]);
         }
         colors.Flush();
         WriteRuntime(current, before);
         SaveJournal(oldJournal);
       } catch (Exception rollback) {
         throw new InvalidOperationException(LocalText.T("Не удалось применить цвет выделения и полностью отменить попытку. Сохранена резервная запись. ", "Could not apply the selection color and fully roll back the attempt. The recovery record has been preserved. ") + rollback.Message, error);
       }
       throw;
     }
   }
   internal void Apply(Target target) {
     var before = Snapshot();
     byte[] prior = ReadJournal();
     Journal known = Decode(prior);
     var saved = (ColorValue[])before.Clone();
     var desired = new ColorValue[before.Length];
     for (int i = 0; i < before.Length; i++) {
       if (!Supported(before[i])) throw new InvalidOperationException(LocalText.T("Необычный формат настройки Windows: ", "Unexpected Windows setting format: ") + ColorNames[i] + LocalText.T(". Цвет не менялся.", ". The color was not changed."));
       if (known != null) {
         if (OwnedPersistent(before[i], known.Applied)) {
           saved[i].Persistent = known.Original[i].Persistent;
           saved[i].Kind = known.Original[i].Kind;
         }
         if (before[i].Live == known.Applied.ColorRef) saved[i].Live = known.Original[i].Live;
       }
       desired[i] = new ColorValue { Persistent = target.Rgb, Kind = RegistryValueKind.String, Live = target.ColorRef };
     }
     Change(before, desired, prior, Encode(target, saved));
   }
   internal bool Restore(bool touchLive) {
     byte[] prior = ReadJournal();
     Journal known = Decode(prior);
     if (known == null) return false;
     var before = Snapshot();
     var desired = (ColorValue[])before.Clone();
     for (int i = 0; i < before.Length; i++) {
       if (OwnedPersistent(before[i], known.Applied)) {
         desired[i].Persistent = known.Original[i].Persistent;
         desired[i].Kind = known.Original[i].Kind;
       }
       if (touchLive && before[i].Live == known.Applied.ColorRef) desired[i].Live = known.Original[i].Live;
     }
     Change(before, desired, prior, null);
     return true;
   }
 }
}
}
