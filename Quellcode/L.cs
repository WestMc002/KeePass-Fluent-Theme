// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

using KeePass.Forms;

namespace FluentTheme
{
	/// <summary>Sprache des Plugins. Es folgt der Sprache von KeePass: Deutsch, wenn KeePass auf
	/// Deutsch eingestellt ist, eine weitere unterstützte Sprache, wenn KeePass in ihr läuft, sonst
	/// Englisch. Die Texte stehen im Code auf Deutsch; T() liefert die Übersetzung aus der Tabelle der
	/// Sprache. Fehlt dort ein Eintrag, gilt der englische Text, fehlt auch der, der deutsche.
	///
	/// Referenz für die Regel „Texte und weitere Sprachen“ (Globale Richtlinien › Sprachen): L.cs
	/// enthält nur die Technik, jede Sprache hat ihre Tabelle (deutscher Text → Übersetzung) in einer
	/// eigenen Datei L.&lt;Code&gt;.cs (L.en.cs, z. B. L.pt-BR.cs: partial class L mit einem Feld s_ptBR)
	/// und wird unten in s_languages eingetragen. Codes, Namen und Reihenfolge immer:
	/// de Deutsch, en English, fr Français, es Español, pt-BR Português (Brasil),
	/// pt-PT Português (Portugal), it Italiano, ru Русский, pl Polski, sk Slovenčina,
	/// nl Nederlands, zh-Hans 简体中文, ja 日本語, tr Türkçe – nur die, die es gibt; gespeichert wird
	/// der Code. Eine Sprache, die hier fehlt, ordnet vorher der Master-Chat ein.
	/// Gleicher deutscher Text, verschiedene Übersetzung: T("Text", "Kontext"), Eintrag in der Tabelle
	/// { K("Text", "Kontext"), "…" }; der Kontext wird nicht angezeigt.
	/// Portugiesisch: Meldet KeePass nur „pt“, gilt die erste vorhandene Fassung (Brasilien vor
	/// Portugal); mit beiden Fassungen den englischen Namen der KeePass-Sprachdatei auswerten.</summary>
	internal static partial class L
	{
		/// <summary>Eine Sprache: Code (wie KeePass ihn nennt, ISO 639-1, z. B. „pt“), Name in der
		/// Sprache selbst (für das Menü) und Tabelle (null für Deutsch, die Sprache des Codes).</summary>
		internal sealed class Language
		{
			public readonly string Code;
			public readonly string NativeName;
			public readonly Dictionary<string, string> Map;

			public Language(string code, string nativeName, Dictionary<string, string> map)
			{
				Code = code;
				NativeName = nativeName;
				Map = map;
			}
		}

		private static readonly Language[] s_languages;
		private static Language s_cur;
		private static Language s_auto;

		static L()
		{
			// Reihenfolge siehe oben. Neue Sprachen hier eintragen (die Tabellen in L.<Code>.cs sind
			// dann schon angelegt: alle Feldinitialisierer laufen vor dem statischen Konstruktor).
			s_languages = new Language[] {
				new Language("de", "Deutsch", null),
				new Language("en", "English", s_en)
			};
			s_cur = s_languages[0];
			s_auto = s_languages[0];
		}

		/// <summary>Alle Sprachen in der festen Reihenfolge (für das Menü).</summary>
		public static Language[] Languages
		{
			get { return (Language[])s_languages.Clone(); }
		}

		/// <summary>Sprache, die „Automatisch“ gerade ergibt (nach der Sprache von KeePass).</summary>
		public static Language AutoLanguage
		{
			get { return s_auto; }
		}

		/// <summary>Aktuelle Sprache ist nicht Deutsch (z. B. für das Datumsformat).</summary>
		public static bool English
		{
			get { return (s_cur.Map != null); }
		}

		/// <summary>Code einer unterstützten Sprache zu einer Einstellung oder einem Code von KeePass,
		/// sonst null. Vergleicht den ganzen Code, dann den Teil vor dem Bindestrich („en-US“ → „en“),
		/// dann für einen Code ohne Region die erste Sprache dieses Codes („pt“ → „pt-BR“).</summary>
		public static Language Find(string code)
		{
			if(string.IsNullOrEmpty(code)) return null;
			string c = code.Trim();
			foreach(Language l in s_languages)
				if(string.Equals(l.Code, c, StringComparison.OrdinalIgnoreCase)) return l;
			int dash = c.IndexOfAny(new char[] { '-', '_' });
			if(dash > 0)
			{
				string head = c.Substring(0, dash);
				foreach(Language l in s_languages)
					if(string.Equals(l.Code, head, StringComparison.OrdinalIgnoreCase)) return l;
			}
			else
			{
				string prefix = c + "-";
				foreach(Language l in s_languages)
					if(l.Code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return l;
			}
			return null;
		}

		/// <summary>Sprache festlegen. setting: Code einer unterstützten Sprache fest, sonst automatisch
		/// nach der Sprache von KeePass (KeePass.Program.Translation.Properties.Iso6391Code; ohne
		/// Sprachdatei ist KeePass englisch, „en“). Für Plugins sehen die Richtlinien das so vor: Das
		/// Plugin ist Gast in KeePass und erscheint in derselben Sprache wie KeePass. Ist diese Sprache
		/// nicht vorhanden oder nicht lesbar, gilt Englisch.</summary>
		public static void Init(string setting)
		{
			Init();
			Language l = Find(setting);
			if(l != null) s_cur = l;
		}

		public static void Init()
		{
			try
			{
				Type prog = typeof(MainForm).Assembly.GetType("KeePass.Program");
				object tr = Get(prog, null, "Translation");
				object props = ((tr != null) ? Get(tr.GetType(), tr, "Properties") : null);
				string code = ((props != null) ? (Get(props.GetType(), props, "Iso6391Code") as string) : null);
				s_auto = (Find(code) ?? Find("en"));
			}
			catch(Exception ex)
			{
				FluentThemeExt.Report(ex);
				s_auto = (Find("en") ?? s_languages[0]);
			}
			s_cur = s_auto;
		}

		private static object Get(Type t, object o, string name)
		{
			if(t == null) return null;
			BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic |
				((o == null) ? BindingFlags.Static : BindingFlags.Instance);
			PropertyInfo pi = t.GetProperty(name, bf);
			if(pi != null) return pi.GetValue(o, null);
			FieldInfo fi = t.GetField(name, bf);
			return ((fi != null) ? fi.GetValue(o) : null);
		}

		/// <summary>Text in der aktuellen Sprache (fehlt er, englisch, sonst deutsch).</summary>
		public static string T(string de)
		{
			if(de == null) return null;
			return Lookup(de, de);
		}

		/// <summary>Text mit Kontext, wenn derselbe deutsche Text je nach Stelle verschieden übersetzt
		/// werden muss (z. B. „Neu“ als Menüpunkt und als Zustand). Der Kontext wird nie angezeigt, er
		/// trennt nur die Einträge in der Tabelle; dort steht der Eintrag als { K("Text", "Kontext"),
		/// "Übersetzung" }. Rückfall wie bei T: Zielsprache, Englisch (beide mit Kontext), dann der
		/// deutsche Text.</summary>
		public static string T(string de, string context)
		{
			if(de == null) return null;
			if(string.IsNullOrEmpty(context)) return T(de);
			return Lookup(K(de, context), de);
		}

		/// <summary>Tabellenschlüssel für einen Text mit Kontext: Kontext, Trennzeichen U+0004
		/// (wie bei gettext), Text. Ohne Kontext ist der Schlüssel der deutsche Text selbst.</summary>
		internal static string K(string de, string context)
		{
			return (context + "\u0004" + de);
		}

		private static string Lookup(string key, string de)
		{
			if(s_cur.Map == null) return de;
			string s;
			if(s_cur.Map.TryGetValue(key, out s)) return s;
			if((s_cur.Map != s_en) && s_en.TryGetValue(key, out s)) return s;
			return de;
		}

		/// <summary>Text mit Platzhaltern {0}, {1} … in der aktuellen Sprache.</summary>
		public static string F(string de, params object[] args)
		{
			return string.Format(CultureInfo.CurrentCulture, T(de), args);
		}

		/// <summary>Datumsformat: deutsch TT.MM.JJJJ, sonst JJJJ-MM-TT (eindeutig).</summary>
		public static string DateFormat
		{
			get { return (English ? "yyyy-MM-dd" : "dd.MM.yyyy"); }
		}
	}
}
