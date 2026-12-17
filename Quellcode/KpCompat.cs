// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

using KeePass.Forms;
using KeePass.Plugins;

using KeePassLib;
using KeePassLib.Security;

namespace FluentTheme
{
	/// <summary>Ruft KeePass-Funktionen per Reflection auf, damit das Plugin mit
	/// möglichst vielen KeePass-2.x-Versionen funktioniert.</summary>
	/// <summary>Ergebnis eines Kopierens über KeePass.</summary>
	internal enum CopyResult
	{
		/// <summary>Kopiert, die Löschfrist von KeePass läuft.</summary>
		Ok,
		/// <summary>Nicht kopiert; der Wert liegt nachweislich nicht in der Zwischenablage.</summary>
		Failed,
		/// <summary>Fehlgeschlagen, und das Leeren ließ sich nicht bestätigen: Der Wert kann noch in
		/// der Zwischenablage liegen.</summary>
		FailedMayRemain
	}

	internal static class KpCompat
	{
		private static Assembly KpAsm
		{
			get { return typeof(MainForm).Assembly; }
		}

		private static bool CanSupply(Type t)
		{
			return ((t == typeof(ProtectedString)) || (t == typeof(string)) || (t == typeof(bool)) ||
				(t == typeof(PwEntry)) || (t == typeof(PwDatabase)) || (t == typeof(IntPtr)) ||
				typeof(Form).IsAssignableFrom(t) || (t == typeof(IWin32Window)));
		}

		private static MethodInfo FindStatic(Type t, string name, Type firstParam)
		{
			if(t == null) return null;
			MethodInfo best = null;
			int bestCount = -1;
			foreach(MethodInfo mi in t.GetMethods(BindingFlags.Public | BindingFlags.Static))
			{
				if(mi.Name != name) continue;
				ParameterInfo[] pars = mi.GetParameters();
				if((pars.Length == 0) || (pars[0].ParameterType != firstParam)) continue;

				bool ok = true;
				foreach(ParameterInfo pi in pars)
				{
					if(!CanSupply(pi.ParameterType) && !pi.IsOptional) { ok = false; break; }
				}
				if(ok && (pars.Length > bestCount))
				{
					best = mi;
					bestCount = pars.Length;
				}
			}
			return best;
		}

		private static MethodInfo FindExact(Type t, string name, Type[] sig)
		{
			if(t == null) return null;
			try
			{
				return t.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, sig, null);
			}
			catch(AmbiguousMatchException) { return null; }
		}

		private static object[] BuildArgs(MethodInfo mi, IPluginHost host, ProtectedString ps,
			string str, PwEntry pe)
		{
			ParameterInfo[] pars = mi.GetParameters();
			object[] args = new object[pars.Length];
			for(int i = 0; i < pars.Length; ++i)
			{
				Type t = pars[i].ParameterType;
				if(t == typeof(ProtectedString)) args[i] = ps;
				else if(t == typeof(string)) args[i] = str;
				else if(t == typeof(bool)) args[i] = true;
				else if(t == typeof(PwEntry)) args[i] = pe;
				else if(t == typeof(PwDatabase)) args[i] = host.Database;
				else if(t == typeof(IntPtr)) args[i] = host.MainWindow.Handle;
				else if(typeof(Form).IsAssignableFrom(t) || (t == typeof(IWin32Window))) args[i] = host.MainWindow;
				else if(pars[i].IsOptional) args[i] = pars[i].DefaultValue;
				else args[i] = null;
			}
			return args;
		}

		// Kopieren, Löschfrist und Öffnen von Adressen rufen KeePass mit festen Signaturen auf (Stand
		// KeePass 2.62, gegen das gebaut wird) – genau so, wie es das Hauptfenster von KeePass selbst
		// tut. Jeder Aufruf steht in einer eigenen, nicht eingebetteten Methode: Fehlt die Methode in
		// einer künftigen KeePass-Version, scheitert nur dieser Aufruf und wird hier abgefangen.

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static bool KpCopy(IPluginHost host, ProtectedString ps, PwEntry pe)
		{
			return KeePass.Util.ClipboardUtil.CopyAndMinimize(ps, true, host.MainWindow, pe, host.Database);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void KpStartCountdown(IPluginHost host)
		{
			host.MainWindow.StartClipboardCountdown();
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void KpClearClipboard()
		{
			KeePass.Util.ClipboardUtil.Clear();
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void KpOpenEntryUrl(PwEntry pe)
		{
			KeePass.Util.WinUtil.OpenEntryUrl(pe);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void KpOpenUrl(string url, PwEntry pe)
		{
			KeePass.Util.WinUtil.OpenUrl(url, pe);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static int KpEstimateBits(char[] pw)
		{
			return (int)KeePassLib.Cryptography.QualityEstimation.EstimatePasswordBits(pw);
		}

		/// <summary>Zwischenablage leeren und nachprüfen. true nur, wenn danach nachweislich kein Text
		/// mehr darin liegt.</summary>
		private static bool ClearClipboardVerified()
		{
			try { KpClearClipboard(); }
			catch(Exception ex)
			{
				FluentThemeExt.Report(ex);
				try { Clipboard.Clear(); }
				catch(Exception ex2) { FluentThemeExt.Report(ex2); }
			}
			try { return !Clipboard.ContainsText(); }
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return false;
		}

		/// <summary>Kopiert wie KeePass selbst (Platzhalter, Auto-Löschen der Zwischenablage).
		/// Das Plugin schreibt nie selbst in die Zwischenablage – ein Geheimnis läge dort sonst ohne
		/// Löschfrist. Das Ergebnis sagt auch, ob der Wert nach einem Fehler noch dort liegen kann.</summary>
		public static CopyResult Copy(IPluginHost host, ProtectedString ps, PwEntry pe)
		{
			if(ps == null) return CopyResult.Failed;
			try
			{
				// false: KeePass hat nichts in die Zwischenablage geschrieben
				if(!KpCopy(host, ps, pe)) return CopyResult.Failed;
			}
			catch(Exception ex)
			{
				// Unklar, wie weit KeePass gekommen ist – vorsichtshalber leeren
				FluentThemeExt.Report(ex);
				return (ClearClipboardVerified() ? CopyResult.Failed : CopyResult.FailedMayRemain);
			}

			try
			{
				KpStartCountdown(host);
				return CopyResult.Ok;
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }

			// Die Löschfrist von KeePass ließ sich nicht starten: lieber sofort leeren als liegen lassen
			return (ClearClipboardVerified() ? CopyResult.Failed : CopyResult.FailedMayRemain);
		}

		/// <summary>Öffnet die URL des Eintrags über KeePass. Rückgabe false: nicht möglich.</summary>
		public static bool OpenEntryUrl(IPluginHost host, PwEntry pe)
		{
			if(pe == null) return false;
			try
			{
				KpOpenEntryUrl(pe);
				return true;
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return false;
		}

		/// <summary>Öffnet eine Adresse ausschließlich über KeePass (URL-Überschreibungen, Platzhalter).
		/// Es gibt bewusst keinen eigenen Start über Windows: Der Inhalt eines Eintrags soll nie
		/// ungeprüft als Programm oder Protokoll-Aufruf ausgeführt werden. Rückgabe false: nicht möglich.</summary>
		public static bool OpenUrl(IPluginHost host, string url, PwEntry pe)
		{
			if(string.IsNullOrEmpty(url)) return false;
			try
			{
				KpOpenUrl(url, pe);
				return true;
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return false;
		}

		/// <summary>Nach wie vielen Sekunden KeePass die Zwischenablage leert
		/// (Optionen › Sicherheit). 0 oder weniger = nie / unbekannt.</summary>
		public static int ClipboardClearSeconds()
		{
			try
			{
				Type tp = KpAsm.GetType("KeePass.Program");
				object cfg = GetMember(tp, null, "Config");
				object sec = GetMember((cfg != null) ? cfg.GetType() : null, cfg, "Security");
				object v = GetMember((sec != null) ? sec.GetType() : null, sec, "ClipboardClearAfterSeconds");
				if(v != null) return Convert.ToInt32(v);
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return 0;
		}

		private static object GetMember(Type t, object obj, string name)
		{
			if(t == null) return null;
			BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic |
				((obj == null) ? BindingFlags.Static : BindingFlags.Instance);
			PropertyInfo pi = t.GetProperty(name, bf);
			if(pi != null) return pi.GetValue(obj, null);
			FieldInfo fi = t.GetField(name, bf);
			if(fi != null) return fi.GetValue(obj);
			return null;
		}

		/// <summary>Anhang so öffnen, wie KeePass es selbst tut (interner Betrachter bzw.
		/// zugeordnetes Programm). Gibt false zurück, wenn das nicht möglich war.</summary>
		public static bool OpenBinary(IPluginHost host, string name, ProtectedBinary pb)
		{
			if(pb == null) return false;
			try
			{
				Type t = KpAsm.GetType("KeePass.Util.BinaryDataUtil");
				if(t != null)
				{
					foreach(MethodInfo mi in t.GetMethods(BindingFlags.Public | BindingFlags.Static))
					{
						if(mi.Name != "Open") continue;
						ParameterInfo[] pars = mi.GetParameters();
						if((pars.Length < 2) || (pars[0].ParameterType != typeof(string)) ||
							(pars[1].ParameterType != typeof(ProtectedBinary))) continue;
						object[] args = new object[pars.Length];
						args[0] = name;
						args[1] = pb;
						for(int i = 2; i < pars.Length; ++i)
							args[i] = (pars[i].IsOptional ? pars[i].DefaultValue : null);
						mi.Invoke(null, args);
						return true;
					}
				}
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return false;
		}

		/// <summary>Anhang über „Speichern unter“ als Datei ablegen.</summary>
		public static void SaveBinary(IWin32Window owner, string name, ProtectedBinary pb)
		{
			if(pb == null) return;
			using(SaveFileDialog dlg = new SaveFileDialog())
			{
				dlg.Title = L.T("Anhang speichern");
				dlg.FileName = name;
				dlg.Filter = L.T("Alle Dateien (*.*)|*.*");
				// Keine Rückfrage im Dialog: Ob ersetzt wird, entscheidet erst die Rückfrage beim
				// tatsächlichen Konflikt (WriteAtomic), sonst könnte eine Datei ersetzt werden, die
				// zwischen Dialog und Speichern entstanden ist
				dlg.OverwritePrompt = false;
				if(dlg.ShowDialog(owner) != DialogResult.OK) return;
				try { WriteAtomic(owner, dlg.FileName, pb); }
				catch(Exception ex)
				{
					// Technische Details nur in den Fehlerbericht, nicht in die Meldung
					FluentThemeExt.Report(ex);
					MessageBox.Show(owner, L.T("Der Anhang konnte nicht gespeichert werden. Bitte prüfen, ob der Ordner beschreibbar ist und die Datei nicht gerade geöffnet ist."),
						"Fluent Theme", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				}
			}
		}

		/// <summary>Anhang erst vollständig in eine Hilfsdatei im Zielordner schreiben und das Ziel
		/// danach in einem Schritt ersetzen: Bei einem Fehler bleibt eine vorhandene Datei unverändert.
		/// Zuerst wird ohne Überschreiben verschoben; gibt es das Ziel schon, wird genau dann gefragt
		/// (Vorauswahl „Nein“). Eine bloße Existenzprüfung gibt nie das Ersetzen frei.
		/// Der entschlüsselte Inhalt wird danach im Speicher überschrieben.</summary>
		private static void WriteAtomic(IWin32Window owner, string dst, ProtectedBinary pb)
		{
			string full = Path.GetFullPath(dst);
			string dir = Path.GetDirectoryName(full);
			// neutraler Name, damit der Dateiname nicht doppelt im Ordner auftaucht
			string tmp = Path.Combine(dir, TmpPrefix + Guid.NewGuid().ToString("N") + TmpSuffix);
			byte[] data = null;
			bool done = false;
			bool created = false;
			bool replaced = false;
			// Export bis zum Ende (auch während der Rückfrage) als aktiv kennzeichnen: Die
			// Startbereinigung einer anderen KeePass-Instanz überspringt ihn dann unabhängig vom Alter
			// der Hilfsdatei. Vor dem Vormerken anlegen, damit es keinen Moment ohne Kennzeichen gibt.
			// Scheitert das, bricht der Export hier ab (Meldung beim Aufrufer), bevor eine
			// Klartextdatei entsteht.
			System.Threading.Mutex active = CreateActiveMark(tmp);
			try
			{
				data = pb.ReadData();
				// vormerken und anlegen unter derselben Sperre (siehe CreatePending); geschrieben
				// wird danach über das offene, exklusive Handle
				using(FileStream fs = CreatePending(tmp))
				{
					created = true;
					fs.Write(data, 0, data.Length);
					fs.Flush(true);
				}
				if(new FileInfo(tmp).Length != data.Length)
					throw new IOException("Hilfsdatei unvollständig geschrieben.");

				try { File.Move(tmp, full); }
				catch(IOException)
				{
					// Ziel gibt es schon: nur nach ausdrücklicher Zustimmung ersetzen
					if(!File.Exists(full) || !File.Exists(tmp)) throw;
					if(MessageBox.Show(owner, L.F("Die Datei „{0}“ gibt es dort schon. Ersetzen?", Path.GetFileName(full)),
						"Fluent Theme", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
						MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
					try
					{
						File.Replace(tmp, full, null, true);
						replaced = true;
					}
					catch(FileNotFoundException)
					{
						// inzwischen wieder entfernt: dann einfach anlegen (wirft, falls erneut belegt)
						if(File.Exists(full) || !File.Exists(tmp)) throw;
						File.Move(tmp, full);
					}
				}
				// neue Datei: die eingeschränkten Rechte der Hilfsdatei durch die des Ordners ersetzen
				// (beim Ersetzen behält Windows die Rechte der bisherigen Datei)
				if(!replaced) InheritAcl(full);
				done = true;
			}
			finally
			{
				if(data != null) Array.Clear(data, 0, data.Length);
				bool gone = done;
				if(!done)
				{
					// Hilfsdatei aufräumen. Die Vormerkung nur streichen, wenn sie nachweislich weg ist:
					// File.Exists liefert auch bei einem gerade nicht erreichbaren Laufwerk false, dann
					// bliebe die Klartextdatei unbemerkt liegen. Bei „unbekannt“ bleibt die Vormerkung
					// für die Bereinigung beim nächsten Start.
					try
					{
						FilePresence fp = ProbeFile(tmp);
						if(fp == FilePresence.Present)
						{
							File.Delete(tmp);
							fp = ProbeFile(tmp);
						}
						gone = (fp == FilePresence.Missing);
					}
					catch(Exception ex) { FluentThemeExt.Report(ex); }
				}
				if(gone || !created) RemovePending(tmp);
				if(active != null)
				{
					try { active.ReleaseMutex(); }
					catch(Exception) { }
					active.Close();
				}
			}
		}

		/// <summary>Name des Kennzeichens für einen laufenden Export (je Hilfsdatei, über alle
		/// Sitzungen); enthält nur den zufälligen Dateinamen, keinen Pfad.</summary>
		private static string ActiveMarkName(string tmp)
		{
			return @"Global\KeePass-Fluent-Theme-Export-" + Path.GetFileNameWithoutExtension(tmp);
		}

		/// <summary>Kennzeichen anlegen und halten. Wirft, wenn das nicht gelingt oder der Name schon
		/// vergeben ist: Ohne Kennzeichen könnte eine andere Instanz die Hilfsdatei während der
		/// Rückfrage löschen, deshalb wird dann nicht exportiert.</summary>
		private static System.Threading.Mutex CreateActiveMark(string tmp)
		{
			bool createdNew;
			System.Threading.Mutex m = new System.Threading.Mutex(true, ActiveMarkName(tmp), out createdNew);
			if(!createdNew)
			{
				m.Close();
				throw new IOException("Kennzeichen für den Export ist schon vergeben.");
			}
			return m;
		}

		/// <summary>Läuft der Export dieser Hilfsdatei gerade (in irgendeiner KeePass-Instanz)?
		/// Im Zweifel ja: dann bleibt die Datei für den nächsten Start.</summary>
		private static bool IsExportActive(string tmp)
		{
			try
			{
				using(System.Threading.Mutex m = System.Threading.Mutex.OpenExisting(ActiveMarkName(tmp)))
				{
					return true;
				}
			}
			catch(System.Threading.WaitHandleCannotBeOpenedException) { return false; }
			catch(UnauthorizedAccessException) { return true; } // vorhanden, gehört jemand anderem
			catch(Exception) { return true; }
		}

		private const string TmpPrefix = "~FluentTheme-";
		private const string TmpSuffix = ".tmp";
		private static readonly object s_pendingLock = new object();

		/// <summary>Hilfsdatei nur für das eigene Konto lesbar anlegen (nicht vom Ordner geerbt),
		/// damit der Klartext in freigegebenen Ordnern nicht für andere sichtbar ist. Geht das
		/// nicht (z. B. FAT-Laufwerk), normal anlegen.</summary>
		private static FileStream CreatePrivate(string path)
		{
			FileSecurity sec = null;
			try
			{
				using(WindowsIdentity id = WindowsIdentity.GetCurrent())
				{
					sec = new FileSecurity();
					sec.SetAccessRuleProtection(true, false);
					sec.AddAccessRule(new FileSystemAccessRule(id.User, FileSystemRights.FullControl,
						AccessControlType.Allow));
				}
				return new FileStream(path, FileMode.CreateNew, FileSystemRights.Write |
					FileSystemRights.ReadAttributes | FileSystemRights.Synchronize, FileShare.None, 4096,
					FileOptions.WriteThrough, sec);
			}
			catch(Exception ex)
			{
				if(File.Exists(path)) throw; // angelegt, aber Fehler danach: nicht erneut anlegen
				if((ex is UnauthorizedAccessException) && (sec != null)) throw;
				FluentThemeExt.Report(ex);
			}
			return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096,
				FileOptions.WriteThrough);
		}

		/// <summary>Rechte wieder vom Ordner erben lassen (nur für neu angelegte Ziele).</summary>
		private static void InheritAcl(string path)
		{
			try
			{
				FileSecurity sec = new FileSecurity();
				sec.SetAccessRuleProtection(false, false);
				File.SetAccessControl(path, sec);
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		private static string PendingFile()
		{
			string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if(string.IsNullOrEmpty(la)) return null;
			return Path.Combine(Path.Combine(la, "KeePass Fluent Theme"), "Offene-Exporte.txt");
		}

		/// <summary>Liste offener Hilfsdateien lesen: einmal öffnen, höchstens 64 KB.</summary>
		/// <summary>Obergrenze für die Liste, gilt beim Lesen und beim Schreiben.</summary>
		private const int MaxPendingBytes = 64 * 1024;

		/// <summary>Liste lesen. Ist sie zu groß, ist das ein Fehler (Ausnahme): Die Datei bleibt
		/// unverändert erhalten, statt als leer zu gelten und dabei überschrieben oder gelöscht zu
		/// werden; vorgemerkte Hilfsdateien gehen so nicht verloren.</summary>
		private static List<string> ReadPending(string file)
		{
			List<string> l = new List<string>();
			if((file == null) || !File.Exists(file)) return l;
			byte[] buf = new byte[MaxPendingBytes + 1];
			int n = 0;
			using(FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				int r;
				while((n < buf.Length) && ((r = fs.Read(buf, n, buf.Length - n)) > 0)) n += r;
			}
			if(n > MaxPendingBytes)
				throw new InvalidDataException("Liste offener Exporte ist größer als " +
					MaxPendingBytes.ToString() + " Byte; sie bleibt unverändert: " + file);
			foreach(string line in Encoding.UTF8.GetString(buf, 0, n).Split('\n'))
			{
				string t = line.Trim();
				if(IsOurTmp(t) && !l.Contains(t)) l.Add(t);
			}
			return l;
		}

		/// <summary>Liste atomar ersetzen: erst vollständig in eine Hilfsdatei, dann in einem Schritt
		/// tauschen.</summary>
		private static void WritePending(string file, List<string> l)
		{
			if(l.Count == 0)
			{
				if(File.Exists(file)) File.Delete(file);
				return;
			}
			// dieselbe Grenze wie beim Lesen: nie eine Liste schreiben, die danach als ungültig gilt
			byte[] b = new UTF8Encoding(false).GetBytes(string.Join("\n", l.ToArray()) + "\n");
			if(b.Length > MaxPendingBytes)
				throw new InvalidDataException("Liste offener Exporte würde größer als " +
					MaxPendingBytes.ToString() + " Byte; nicht geschrieben.");
			Directory.CreateDirectory(Path.GetDirectoryName(file));
			string tmp = file + ".neu-" + Guid.NewGuid().ToString("N");
			try
			{
				using(FileStream fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
					4096, FileOptions.WriteThrough))
				{
					fs.Write(b, 0, b.Length);
					fs.Flush(true);
				}
				if(File.Exists(file)) File.Replace(tmp, file, null, true);
				else File.Move(tmp, file);
				tmp = null;
			}
			finally
			{
				if(tmp != null)
				{
					try { if(File.Exists(tmp)) File.Delete(tmp); }
					catch(Exception) { }
				}
			}
		}

		/// <summary>Liste unter Sperre bearbeiten: im Prozess per Monitor, prozessübergreifend (weitere
		/// KeePass-Instanzen, auch in anderen Sitzungen desselben Kontos) über eine exklusiv geöffnete
		/// Sperrdatei neben der Liste. Wartet je Sperre höchstens 5 s, sonst Ausnahme. Unter der
		/// Sperre nur kurze Arbeit an der Liste (keine Zugriffe auf vorgemerkte Dateien).</summary>
		private static void WithPendingLock(Action<string> work)
		{
			if(!System.Threading.Monitor.TryEnter(s_pendingLock, 5000))
				throw new IOException("Liste offener Exporte ist gerade belegt.");
			try
			{
				string f = PendingFile();
				if(f == null) throw new IOException("Ordner für die Liste offener Exporte unbekannt.");
				Directory.CreateDirectory(Path.GetDirectoryName(f));
				string lockFile = f + ".sperre";
				FileStream lk = null;
				for(int i = 0; (lk == null) && (i < 50); ++i)
				{
					try
					{
						lk = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
					}
					catch(IOException)
					{
						if(i == 49) throw;
						System.Threading.Thread.Sleep(100);
					}
				}
				using(lk) { work(f); }
			}
			finally { System.Threading.Monitor.Exit(s_pendingLock); }
		}

		/// <summary>Nur vollständige Pfade mit genau unserem Namensmuster.</summary>
		private static bool IsOurTmp(string path)
		{
			if(string.IsNullOrEmpty(path)) return false;
			string n;
			try
			{
				if(!Path.IsPathRooted(path)) return false;
				n = Path.GetFileName(path);
			}
			catch(ArgumentException) { return false; }
			if((n.Length != TmpPrefix.Length + 32 + TmpSuffix.Length) || !n.StartsWith(TmpPrefix, StringComparison.Ordinal) ||
				!n.EndsWith(TmpSuffix, StringComparison.Ordinal)) return false;
			for(int i = TmpPrefix.Length; i < TmpPrefix.Length + 32; ++i)
			{
				char c = n[i];
				if(!(((c >= '0') && (c <= '9')) || ((c >= 'a') && (c <= 'f')))) return false;
			}
			return true;
		}

		/// <summary>Hilfsdatei vormerken und exklusiv anlegen, beides unter derselben
		/// prozessübergreifenden Sperre. So kann die Bereinigung einer anderen KeePass-Instanz die
		/// Vormerkung nicht streichen, weil sie die Datei noch nicht sieht; danach hält das offene
		/// Handle (FileShare.None) sie vom Löschen ab. Scheitert das Vormerken, wird keine
		/// Klartextdatei angelegt; scheitert das Anlegen, wird die Vormerkung zurückgenommen.
		/// Fehler gehen an den Aufrufer.</summary>
		private static FileStream CreatePending(string tmp)
		{
			FileStream fs = null;
			WithPendingLock(delegate(string f)
			{
				List<string> l = ReadPending(f);
				if(!l.Contains(tmp)) l.Add(tmp);
				WritePending(f, l);
				try { fs = CreatePrivate(tmp); }
				catch(Exception)
				{
					try
					{
						l.Remove(tmp);
						WritePending(f, l);
					}
					catch(Exception ex) { FluentThemeExt.Report(ex); }
					throw;
				}
			});
			return fs;
		}

		private static void RemovePending(string tmp)
		{
			try
			{
				WithPendingLock(delegate(string f)
				{
					List<string> l = ReadPending(f);
					if(l.Remove(tmp)) WritePending(f, l);
				});
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		/// <summary>Beim Start: Hilfsdateien entfernen, die nach einem Absturz liegen geblieben sind.
		/// Nur vorgemerkte Pfade mit unserem Namensmuster, keine Verknüpfungen, und nur, wenn sie
		/// älter als zwei Minuten sind (eine zweite KeePass-Instanz könnte gerade speichern).</summary>
		/// <summary>Beim Start: vorgemerkte Hilfsdateien prüfen und alte entfernen. Unter der Sperre
		/// wird nur die Liste gelesen bzw. am Ende geändert; Dateiprüfung und Löschen laufen ohne
		/// Sperre, damit ein langsames Netzlaufwerk keinen neuen Export aufhält. Gestrichen werden
		/// danach nur die hier erledigten Einträge aus der dann aktuellen Liste.</summary>
		public static void CleanupExportTemps()
		{
			try
			{
				string pf = PendingFile();
				if((pf == null) || !File.Exists(pf)) return; // nichts vorgemerkt

				List<string> snapshot = null;
				WithPendingLock(delegate(string f)
				{
					List<string> l = ReadPending(f);
					if(l.Count == 0)
					{
						if(File.Exists(f)) WritePending(f, l);
						return;
					}
					snapshot = new List<string>(l);
				});
				if(snapshot == null) return;

				// ohne Sperre: jede Datei prüfen; erledigt = sicher fehlend, Verknüpfung oder gelöscht
				List<string> done = new List<string>();
				foreach(string p in snapshot)
				{
					try
					{
						// nur bei eindeutig bestätigtem Fehlen streichen; ist das Laufwerk gerade nicht
						// erreichbar oder der Zugriff verweigert, bleibt der Eintrag für den nächsten Start
						FilePresence fp = ProbeFile(p);
						if(fp == FilePresence.Missing) { done.Add(p); continue; }
						// Export läuft noch (z. B. wartet er auf die Rückfrage zum Ersetzen): nie löschen,
						// egal wie alt die Hilfsdatei ist
						if(IsExportActive(p)) continue;
						if(fp == FilePresence.Unknown) continue;
						FileInfo fi = new FileInfo(p);
						if((fi.Attributes & FileAttributes.ReparsePoint) != 0) { done.Add(p); continue; }
						// jünger als 2 Minuten: womöglich ein laufender Export (eine offene Datei lässt
						// sich ohnehin nicht löschen, siehe CreatePending)
						if((DateTime.UtcNow - fi.LastWriteTimeUtc) < TimeSpan.FromMinutes(2)) continue;
						fi.Delete();
						done.Add(p);
					}
					catch(Exception ex)
					{
						// z. B. Netzlaufwerk gerade nicht erreichbar: beim nächsten Start erneut
						FluentThemeExt.Report(ex);
					}
				}
				if(done.Count == 0) return;

				// kurz unter Sperre: nur die erledigten Einträge aus der aktuellen Liste streichen
				// (inzwischen neu vorgemerkte Exporte bleiben unberührt)
				WithPendingLock(delegate(string f)
				{
					List<string> l = ReadPending(f);
					int n = l.RemoveAll(delegate(string x) { return done.Contains(x); });
					if(n > 0) WritePending(f, l);
				});
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		private enum FilePresence { Present, Missing, Unknown }

		/// <summary>Fragt die Dateiattribute direkt ab, statt File.Exists zu vertrauen (das liefert
		/// auch bei Zugriffs- oder Verbindungsfehlern false). „Fehlt“ gilt nur, wenn Windows „Datei
		/// bzw. Pfad nicht gefunden“ meldet und das Laufwerk bzw. die Freigabe selbst erreichbar
		/// ist – zweimal geprüft, falls die Verbindung genau dazwischen zurückkam. Alles andere ist
		/// „unbekannt“.</summary>
		private static FilePresence ProbeFile(string path)
		{
			if(string.IsNullOrEmpty(path)) return FilePresence.Unknown;
			if(GetFileAttributes(path) != INVALID_FILE_ATTRIBUTES) return FilePresence.Present;
			if(!IsNotFound(Marshal.GetLastWin32Error())) return FilePresence.Unknown;

			string root = Path.GetPathRoot(path);
			if(string.IsNullOrEmpty(root)) return FilePresence.Unknown;
			if(!root.EndsWith("\\") && !root.EndsWith("/")) root += "\\"; // Freigabe: \\Server\Name\
			uint ra = GetFileAttributes(root);
			if((ra == INVALID_FILE_ATTRIBUTES) || ((ra & FILE_ATTRIBUTE_DIRECTORY) == 0))
				return FilePresence.Unknown;

			if(GetFileAttributes(path) != INVALID_FILE_ATTRIBUTES) return FilePresence.Present;
			return (IsNotFound(Marshal.GetLastWin32Error()) ? FilePresence.Missing : FilePresence.Unknown);
		}

		private static bool IsNotFound(int err)
		{
			return ((err == ERROR_FILE_NOT_FOUND) || (err == ERROR_PATH_NOT_FOUND));
		}

		private const uint INVALID_FILE_ATTRIBUTES = 0xFFFFFFFF;
		private const uint FILE_ATTRIBUTE_DIRECTORY = 0x10;
		private const int ERROR_FILE_NOT_FOUND = 2;
		private const int ERROR_PATH_NOT_FOUND = 3;

		[DllImport("kernel32.dll", EntryPoint = "GetFileAttributesW", CharSet = CharSet.Unicode,
			SetLastError = true)]
		private static extern uint GetFileAttributes(string lpFileName);

		public static bool HasTag(PwEntry pe, string tag)
		{
			if((pe == null) || string.IsNullOrEmpty(tag)) return false;
			foreach(string t in pe.Tags)
			{
				if(string.Equals(t, tag, StringComparison.CurrentCultureIgnoreCase)) return true;
			}
			return false;
		}

		/// <summary>Zeigt alle Einträge mit diesem Tag in der Liste – wie KeePass über
		/// Bearbeiten › Einträge mit Tag anzeigen. Fällt sonst auf eine eigene Ergebnisgruppe zurück.</summary>
		public static bool ShowEntriesByTag(IPluginHost host, string tag)
		{
			MainForm mf = host.MainWindow;
			if((mf == null) || (host.Database == null) || !host.Database.IsOpen) return false;

			// 1. KeePass-eigene Funktion (je nach Version privat)
			try
			{
				foreach(MethodInfo mi in typeof(MainForm).GetMethods(BindingFlags.Instance | BindingFlags.Public |
					BindingFlags.NonPublic))
				{
					if(mi.Name != "ShowEntriesByTag") continue;
					ParameterInfo[] pars = mi.GetParameters();
					if((pars.Length == 1) && (pars[0].ParameterType == typeof(string)))
					{
						mi.Invoke(mf, new object[] { tag });
						return true;
					}
				}
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }

			// 2. Eigene virtuelle Gruppe mit den Treffern
			try
			{
				PwGroup pg = new PwGroup(true, true, L.F("Tag: {0}", tag), PwIcon.Key);
				pg.IsVirtual = true;
				foreach(PwEntry pe in host.Database.RootGroup.GetEntries(true))
				{
					if(HasTag(pe, tag)) pg.AddEntry(pe, false);
				}
				MethodInfo up = typeof(MainForm).GetMethod("UpdateEntryList", BindingFlags.Instance |
					BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(PwGroup), typeof(bool) }, null);
				if(up != null)
				{
					up.Invoke(mf, new object[] { pg, false });
					return true;
				}
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return false;
		}

		/// <summary>Passwortstärke in Bit nach der Bewertung von KeePass. −1: Bewertung nicht verfügbar
		/// (es gibt bewusst keine eigene Ersatzrechnung – sie würde schwache Passwörter stark nennen).</summary>
		public static int EstimateBits(char[] pw)
		{
			if((pw == null) || (pw.Length == 0)) return 0;
			try { return KpEstimateBits(pw); }
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			return -1;
		}
	}
}
