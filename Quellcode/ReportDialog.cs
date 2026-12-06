// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

using KeePass.Forms;
using KeePass.UI;

namespace FluentTheme
{
	/// <summary>Fehlerbericht vor dem Kopieren anzeigen. Standardmäßig sind lokale Pfade,
	/// Benutzer-, PC- und Datenbanknamen gekürzt, damit sie nicht versehentlich in einem Issue landen.</summary>
	internal sealed class ReportDialog : Form
	{
		private readonly Palette m_p;
		private readonly float k;
		private readonly string m_full;
		private readonly string m_masked;
		private readonly TextBox m_box;
		private readonly CheckBox m_mask;
		private readonly AboutDialog.InfoButton m_copy;

		/// <summary>Zeigt den Bericht an. Rückgabe true, wenn er kopiert wurde.</summary>
		public static bool ShowFor(MainForm owner, Palette p, string report)
		{
			if(p == null) p = Palette.Create(Palette.SystemUsesDark(), Palette.SystemAccent());
			using(ReportDialog d = new ReportDialog(p, report, ReportMask.Apply(report, owner)))
			{
				return (d.ShowDialog(owner) == DialogResult.OK);
			}
		}

		private ReportDialog(Palette p, string full, string masked)
		{
			m_p = p;
			m_full = (full ?? string.Empty);
			m_masked = masked; // null: Kürzen nicht möglich
			this.Text = L.T("Fehlerbericht");
			this.Name = "FluentThemeReport";
			try
			{
				Icon ico = AppIcon.GetIcon(AppIcon.SmallSize);
				if(ico != null) this.Icon = ico;
			}
			catch(Exception) { }
			// Fensterrahmen wie bei allen Dialogen: normaler Rahmen, feste Größe (siehe WndProc)
			this.FormBorderStyle = FormBorderStyle.Sizable;
			this.SizeGripStyle = SizeGripStyle.Hide;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.ShowInTaskbar = false;
			this.StartPosition = FormStartPosition.CenterParent;
			this.AutoScaleMode = AutoScaleMode.None;
			this.BackColor = p.Bg;
			this.ForeColor = p.Text;
			this.Font = new Font("Segoe UI", 9.5f);
			using(Graphics g = CreateGraphics()) { k = g.DpiX / 96f; }

			int pad = S(24);
			int W = S(600);
			int innerW = W - 2 * pad;

			string intro = L.T("Diese Angaben helfen bei der Fehlersuche, z. B. in einem Issue auf GitHub. Bitte vor dem Teilen durchsehen.");
			const TextFormatFlags tf = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix |
				TextFormatFlags.TextBoxControl;
			int introH = TextRenderer.MeasureText(intro, this.Font, new Size(innerW, int.MaxValue), tf).Height;
			Label lbl = new Label();
			lbl.Text = intro;
			lbl.UseMnemonic = false;
			lbl.AutoSize = false;
			lbl.ForeColor = p.Text;
			lbl.BackColor = p.Bg;
			lbl.Font = this.Font;
			lbl.Bounds = new Rectangle(pad, pad, innerW + S(2), introH + S(2));
			this.Controls.Add(lbl);

			int y = pad + introH + S(12);
			m_box = new TextBox();
			m_box.Multiline = true;
			m_box.ReadOnly = true;
			m_box.WordWrap = true;
			m_box.ScrollBars = ScrollBars.Vertical;
			m_box.BorderStyle = BorderStyle.FixedSingle;
			m_box.Font = new Font("Consolas", 9f);
			m_box.BackColor = DialogStyler.FieldBg(p);
			m_box.ForeColor = p.Text;
			m_box.Bounds = new Rectangle(pad, y, innerW, S(260));
			this.Controls.Add(m_box);
			y += m_box.Height + S(12);

			m_mask = new CheckBox();
			m_mask.Text = L.T("Pfade, Benutzer- und Datenbanknamen kürzen");
			m_mask.UseMnemonic = false;
			m_mask.AutoSize = true;
			m_mask.Checked = true;
			m_mask.ForeColor = p.Text;
			m_mask.BackColor = p.Bg;
			m_mask.Location = new Point(pad, y);
			m_mask.CheckedChanged += delegate { ShowText(); };
			this.Controls.Add(m_mask);
			y += Math.Max(m_mask.PreferredSize.Height, S(20)) + S(20);

			m_copy = new AboutDialog.InfoButton(L.T("Kopieren"), null, true, p, k);
			m_copy.Width = Math.Max(m_copy.Width, S(110));
			m_copy.Click += delegate { CopyAndClose(); };
			AboutDialog.InfoButton close = new AboutDialog.InfoButton(L.T("Schließen"), null, false, p, k);
			close.Width = Math.Max(close.Width, S(110));
			close.DialogResult = DialogResult.Cancel;
			close.Location = new Point(W - pad - close.Width, y);
			m_copy.Location = new Point(close.Left - S(8) - m_copy.Width, y);
			this.Controls.Add(m_copy);
			this.Controls.Add(close);
			this.AcceptButton = m_copy;
			this.CancelButton = close;
			this.ClientSize = new Size(W, y + close.Height + pad);
			ShowText();
			this.Shown += delegate { m_copy.Focus(); };
		}

		private int S(float v)
		{
			return (int)Math.Round(v * k);
		}

		/// <summary>Angezeigter und kopierter Text sind immer derselbe.</summary>
		private string Current()
		{
			return (m_mask.Checked ? m_masked : m_full);
		}

		private void ShowText()
		{
			string t = Current();
			if(t == null)
			{
				m_box.Text = L.T("Der Bericht ließ sich nicht kürzen. Ohne Haken wird er vollständig angezeigt.");
				m_copy.Enabled = false;
			}
			else
			{
				m_box.Text = t.Replace("\r\n", "\n").Replace("\n", "\r\n");
				m_copy.Enabled = true;
			}
			m_box.Select(0, 0);
		}

		private void CopyAndClose()
		{
			string t = Current();
			if(string.IsNullOrEmpty(t)) return;
			try { Clipboard.SetText(t); }
			catch(Exception ex)
			{
				FluentThemeExt.Report(ex);
				return;
			}
			this.DialogResult = DialogResult.OK;
			Close();
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			NativeMethods.SetTitleBar(this.Handle, m_p.Dark, m_p.Bg, m_p.Text, m_p.Border);
			NativeMethods.ThemeControl(m_box, m_p.Dark, "DarkMode_Explorer", "Explorer");
			NativeMethods.ThemeControl(m_mask, m_p.Dark, "DarkMode_Explorer", "Explorer");
		}

		// Globale Vorgabe „Fensterrahmen“: feste Größe, keine Größenänderungs-Pfeile am Rand
		private const int WM_NCHITTEST = 0x0084, HTCLIENT = 1, HTLEFT = 10, HTBOTTOMRIGHT = 17;

		protected override void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			this.MinimumSize = this.Size;
			this.MaximumSize = this.Size;
		}

		protected override void WndProc(ref Message m)
		{
			base.WndProc(ref m);
			if(m.Msg == WM_NCHITTEST)
			{
				int hit = m.Result.ToInt32();
				if((hit >= HTLEFT) && (hit <= HTBOTTOMRIGHT)) m.Result = (IntPtr)HTCLIENT;
			}
		}
	}

	/// <summary>Kürzt einen Fehlerbericht: Ordner in lokalen Pfaden und Netzwerkpfaden fallen weg
	/// (vom Dateinamen bleibt nur die Endung), Pfade und Namen geöffneter Datenbanken sowie
	/// Benutzer-, Domänen- und PC-Name werden ersetzt.</summary>
	internal static class ReportMask
	{
		private static readonly TimeSpan RxTimeout = TimeSpan.FromMilliseconds(250);

		// Laufwerk (C:\ bzw. C:/) oder UNC (\\Server\…), danach Ordner; jede Alternative beginnt mit
		// einem anderen Zeichen, die Ordnerteile sind atomar (lineare Laufzeit). Der Rest bis zum
		// nächsten Trennzeichen wird in ShortenPath ausgewertet.
		private const string PathPattern =
			@"(?:\b[A-Za-z]:[\\/]|\\\\)(?>[^\\/:*?""<>|\r\n]+[\\/])*" +
			@"(?<name>[^\\/:*?""<>|\r\n]*)";

		// Endung im erfassten Rest; maßgeblich ist die letzte (Name.Teil.2024.kdbx → *.kdbx)
		private const string ExtPattern = @"\.([A-Za-z0-9]{1,8})(?![\p{L}\p{N}])";

		/// <summary>Gekürzter Bericht; null, wenn das Kürzen nicht sicher möglich war.</summary>
		public static string Apply(string text, MainForm mf)
		{
			if(string.IsNullOrEmpty(text)) return (text ?? string.Empty);
			try
			{
				List<string> dbPaths = new List<string>();
				List<string> dbNames = new List<string>();
				CollectDatabases(mf, dbPaths, dbNames);

				string s = text;
				foreach(string dp in Longest(dbPaths)) s = ReplaceLiteral(s, dp, "<Datenbank>");

				s = Regex.Replace(s, PathPattern, ShortenPath, RegexOptions.CultureInvariant, RxTimeout);

				foreach(string dn in Longest(dbNames)) s = ReplaceWord(s, dn, "<Datenbank>");
				s = ReplaceWord(s, SafeEnv(delegate { return Environment.UserName; }), "<Benutzer>");
				s = ReplaceWord(s, SafeEnv(delegate { return Environment.UserDomainName; }), "<Domäne>");
				s = ReplaceWord(s, SafeEnv(delegate { return Environment.MachineName; }), "<PC>");
				return s;
			}
			catch(RegexMatchTimeoutException) { return null; }
			catch(Exception ex)
			{
				FluentThemeExt.Report(ex);
				return null;
			}
		}

		/// <summary>Der Rest nach dem letzten Ordner kann Dateiname und folgender Text sein (Namen
		/// dürfen Leerzeichen und Punkte enthalten). Bis einschließlich der letzten Endung gilt alles
		/// als Name; im Zweifel wird eher zu viel gekürzt als ein Namensteil stehen gelassen.</summary>
		private static string ShortenPath(Match m)
		{
			string rest = m.Groups["name"].Value;
			if(rest.Length == 0) return "…\\";
			Match last = null;
			foreach(Match e in Regex.Matches(rest, ExtPattern, RegexOptions.CultureInvariant, RxTimeout))
				last = e;
			if(last == null) return "…\\…";
			// Endung nur behalten, wenn der Name dort eindeutig endet: am Textende, Zeilenende oder
			// vor einem Zeichen, das in Dateinamen nicht erlaubt ist (der erfasste Rest hört genau
			// dort auf). Leerzeichen, Punkt, Klammer, Komma oder ' können zum Namen gehören
			// („Kunden.db interne Sicherung“), dann den ganzen Rest durch den Platzhalter ersetzen.
			if(last.Index + last.Length < rest.Length) return "…\\…";
			return ("…\\*." + last.Groups[1].Value);
		}

		private static void CollectDatabases(MainForm mf, List<string> paths, List<string> names)
		{
			if((mf == null) || (mf.DocumentManager == null)) return;
			foreach(PwDocument doc in mf.DocumentManager.Documents)
			{
				if(doc == null) continue;
				if(doc.LockedIoc != null) AddPath(doc.LockedIoc.Path, paths, names);
				if(doc.Database != null)
				{
					if(doc.Database.IOConnectionInfo != null) AddPath(doc.Database.IOConnectionInfo.Path, paths, names);
					AddName(doc.Database.Name, names);
				}
			}
		}

		private static void AddPath(string p, List<string> paths, List<string> names)
		{
			if(string.IsNullOrEmpty(p)) return;
			if(!paths.Contains(p)) paths.Add(p);
			int i = Math.Max(p.LastIndexOf('\\'), p.LastIndexOf('/'));
			string file = ((i >= 0) ? p.Substring(i + 1) : p);
			AddName(file, names);
			int dot = file.LastIndexOf('.');
			if(dot > 0) AddName(file.Substring(0, dot), names);
		}

		private static void AddName(string n, List<string> names)
		{
			if(n == null) return;
			n = n.Trim();
			// sehr kurze Namen (z. B. „a“) würden den ganzen Bericht zerstückeln
			if((n.Length >= 3) && !names.Contains(n)) names.Add(n);
		}

		private static List<string> Longest(List<string> l)
		{
			List<string> r = new List<string>(l);
			r.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
			return r;
		}

		private static string SafeEnv(Func<string> f)
		{
			try { return f(); }
			catch(Exception) { return null; }
		}

		private static string ReplaceLiteral(string s, string find, string with)
		{
			if(string.IsNullOrEmpty(find)) return s;
			StringBuilder sb = new StringBuilder(s.Length);
			int pos = 0;
			while(true)
			{
				int i = s.IndexOf(find, pos, StringComparison.OrdinalIgnoreCase);
				if(i < 0) break;
				sb.Append(s, pos, i - pos).Append(with);
				pos = i + find.Length;
			}
			sb.Append(s, pos, s.Length - pos);
			return sb.ToString();
		}

		/// <summary>Als ganzes Wort ersetzen (nicht mitten in einem anderen Wort).</summary>
		private static string ReplaceWord(string s, string find, string with)
		{
			if(string.IsNullOrEmpty(find) || (find.Trim().Length < 2)) return s;
			string pat = @"(?<![\p{L}\p{N}_])" + Regex.Escape(find) + @"(?![\p{L}\p{N}_])";
			return Regex.Replace(s, pat, with.Replace("$", "$$"),
				RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RxTimeout);
		}
	}
}
