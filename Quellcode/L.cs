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
	/// Weitere Sprachen: eine Tabelle wie s_en (deutscher Text → Übersetzung) in einer eigenen Datei
	/// anlegen (z. B. L.pt.cs: partial class L mit einer Methode, die das Wörterbuch liefert) und unten
	/// in s_languages eintragen. Reihenfolge immer: Deutsch, Englisch, dann Französisch, Spanisch,
	/// Portugiesisch (Brasilien), Portugiesisch (Portugal), Italienisch, Russisch, Polnisch,
	/// Niederländisch, Chinesisch (vereinfacht), Japanisch, Türkisch – nur die, die es gibt.
	/// Portugiesisch: Solange es nur eine Fassung gibt, nimmt „Automatisch“ sie für jedes „pt“; mit der
	/// zweiten Fassung „Automatisch“ zwischen Brasilien und Portugal unterscheiden (meldet KeePass nur
	/// „pt“, den englischen Namen der KeePass-Sprachdatei auswerten).</summary>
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
			// Reihenfolge siehe oben. Neue Sprachen hier eintragen (die Tabellen sind dann schon
			// angelegt: Felder werden vor dem statischen Konstruktor gesetzt).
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
		/// sonst null. Vergleicht den ganzen Code und den Teil vor dem Bindestrich („pt-BR“ → „pt“).</summary>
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
			return null;
		}

		/// <summary>Sprache festlegen. setting: Code einer unterstützten Sprache fest, sonst automatisch
		/// nach der Sprache von KeePass (KeePass.Program.Translation.Properties.Iso6391Code; ohne
		/// Sprachdatei ist KeePass englisch, „en“). Abweichung von der globalen Vorgabe
		/// (Windows-Anzeigesprache): Das Plugin ist Gast in KeePass und soll nicht in einer anderen
		/// Sprache erscheinen als KeePass selbst.</summary>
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
				s_auto = s_languages[0];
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
			if((de == null) || (s_cur.Map == null)) return de;
			string s;
			if(s_cur.Map.TryGetValue(de, out s)) return s;
			if((s_cur.Map != s_en) && s_en.TryGetValue(de, out s)) return s;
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

		/// <summary>Englisch. Auch Rückfall für Texte, die in einer anderen Sprache noch fehlen.</summary>
		private static readonly Dictionary<string, string> s_en = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			// Menü Fluent-Design
			{ "Fluent-Design", "Fluent Design" },
			{ "Wie Windows (automatisch)", "Like Windows (automatic)" },
			{ "Hell", "Light" },
			{ "Dunkel", "Dark" },
			{ "Akzentfarbe", "Accent color" },
			{ "Windows-Akzentfarbe (Standard)", "Windows accent color (default)" },
			{ "Blau (wie Fensterpositionen)", "Blue" },
			{ "Dunkelblau", "Dark blue" },
			{ "Türkis", "Teal" },
			{ "Grün", "Green" },
			{ "Lila", "Purple" },
			{ "Rot", "Red" },
			{ "Orange", "Orange" },
			{ "Eigene Farbe …", "Custom color …" },
			{ "Zeilenhöhe", "Row height" },
			{ "Sehr kompakt", "Very compact" },
			{ "Kompakt", "Compact" },
			{ "Normal", "Normal" },
			{ "Groß", "Large" },
			{ "Sehr groß", "Extra large" },
			{ "Symbolleiste", "Toolbar" },
			{ "Fehlersuche Eintragsliste", "Entry list troubleshooting" },
			{ "Zeilen gepuffert zeichnen", "Draw rows buffered" },
			{ "Hintergrund nur außerhalb der Zeilen löschen", "Erase background only outside rows" },
			{ "Doppelpufferung der Liste nachsetzen", "Reapply list double buffering" },
			{ "Nach Aktualisierung durch andere Plugins sofort neu zeichnen", "Redraw immediately after updates by other plugins" },
			{ "Moderne Detailansicht", "Modern entry details" },
			{ "Höhe der Detailansicht automatisch anpassen", "Adjust height of entry details automatically" },
			{ "Weitere Protokolle in Zusatzfeldern anklickbar (ftp, ssh …)", "More protocols clickable in additional fields (ftp, ssh …)" },
			{ "Weitere Eigenschaften anzeigen (UUID, Verwendung, Gruppe)", "Show more properties (UUID, usage, group)" },
			{ "Zuletzt verwendet", "Last used" },
			{ "Verwendungen", "Usage count" },
			{ "Versionen", "Versions" },
			{ "Ältere Versionen im Verlauf", "Older versions in the history" },
			{ "UUID kopieren", "Copy UUID" },
			{ "Notizen anzeigen", "Show notes" },
			{ "Notizen verbergen", "Hide notes" },
			{ "Notizen der Gruppe „{0}“", "Notes of group \u201C{0}\u201D" },
			{ "Angezeigtes Passwort wieder verbergen", "Hide revealed password again" },
			{ "Nie", "Never" },
			{ "Nach {0} Sekunden", "After {0} seconds" },
			{ " (Standard)", " (default)" },
			{ "Hover-Effekt in der Eintragsliste", "Hover effect in the entry list" },
			{ "Ablaufende Einträge hervorheben", "Highlight expiring entries" },
			{ "Abgelaufene Einträge durchstreichen", "Strike through expired entries" },
			{ "Fensterrahmen der Dialoge wie im Hauptfenster", "Dialog window frames like the main window" },
			{ "Nur abgelaufene", "Expired only" },
			{ "Bis {0} Tage vorher", "Up to {0} days before" },
			{ "Moderne Symbole in der Symbolleiste", "Modern toolbar icons" },
			{ "Version in der Statusleiste", "Version in the status bar" },
			{ "Fehlerbericht kopieren", "Copy error report" },
			{ "Fehlerbericht", "Error report" },
			{ "Diese Angaben helfen bei der Fehlersuche, z. B. in einem Issue auf GitHub. Bitte vor dem Teilen durchsehen.",
				"This information helps with troubleshooting, e.g. in a GitHub issue. Please review it before sharing." },
			{ "Pfade, Benutzer- und Datenbanknamen kürzen", "Shorten paths, user and database names" },
			{ "Der Bericht ließ sich nicht kürzen. Ohne Haken wird er vollständig angezeigt.",
				"The report could not be shortened. Clear the check box to show it in full." },
			{ "Kopieren", "Copy" },
			{ "Sprache", "Language" },
			{ "Automatisch ({0})", "Automatic ({0})" },
			{ "Die neue Sprache gilt nach einem Neustart von KeePass.",
				"The new language applies after restarting KeePass." },
			{ "Die Datei „{0}“ gibt es dort schon. Ersetzen?",
				"The file \"{0}\" already exists there. Replace it?" },
			{ "Der Fehlerbericht wurde in die Zwischenablage kopiert.", "The error report has been copied to the clipboard." },
			{ "Info über Fluent Theme …", "About Fluent Theme …" },
			{ "Fluent-Design einschalten", "Turn on Fluent design" },
			{ "Fluent-Design ausschalten (KeePass-Standard)", "Turn off Fluent design (KeePass default)" },
			{ "Das Fluent-Design ab dem nächsten Start von KeePass ausschalten?", "Turn off the Fluent design from the next start of KeePass?" },
			{ "Das Fluent-Design ab dem nächsten Start von KeePass wieder einschalten?", "Turn the Fluent design back on from the next start of KeePass?" },
			{ "Die Änderung wird nach einem Neustart von KeePass wirksam.", "The change takes effect after restarting KeePass." },
			{ "Info über Fluent Theme", "About Fluent Theme" },

			// Kopfzeilen von Gruppenbaum und Eintragsliste
			{ "Gruppen", "Groups" },
			{ "Einträge", "Entries" },
			{ "Tag „{0}“", "Tag “{0}”" },
			{ "{0} Eintrag", "{0} entry" },
			{ "{0} Einträge", "{0} entries" },
			{ "{0} ausgewählt", "{0} selected" },
			{ "Tag: {0}", "Tag: {0}" },

			// Ablauf-Badges
			{ "Abgelaufen", "Expired" },
			{ "heute", "today" },
			{ "morgen", "tomorrow" },
			{ "in {0} Tagen", "in {0} days" },

			// Detailansicht
			{ "Kopiert · Zwischenablage wird nach {0} s geleert", "Copied · clipboard will be cleared in {0} s" },
			{ "Kopiert · wird nach {0} s geleert", "Copied · cleared in {0} s" },
			{ "Kopiert", "Copied" },
			{ "Detailansicht konnte nicht gezeichnet werden (Extras › Fluent-Design › Fehlerbericht kopieren).",
				"Entry details could not be drawn (Tools › Fluent Design › Copy error report)." },
			{ "{0} Einträge ausgewählt", "{0} entries selected" },
			{ "Kein Eintrag ausgewählt", "No entry selected" },
			{ "Alle Einträge mit dem Tag „{0}“ anzeigen", "Show all entries with the tag “{0}”" },
			{ "(ohne Titel)", "(no title)" },
			{ "Anmeldedaten", "Credentials" },
			{ "Benutzername", "User name" },
			{ "Passwort", "Password" },
			{ "URL", "URL" },
			{ "Benutzername kopieren", "Copy user name" },
			{ "Passwort verbergen", "Hide password" },
			{ "Passwort anzeigen", "Show password" },
			{ "Passwort kopieren", "Copy password" },
			{ "URL öffnen", "Open URL" },
			{ "URL kopieren", "Copy URL" },
			{ "Schwach", "Weak" },
			{ "Mittel", "Medium" },
			{ "Stark", "Strong" },
			{ "Sehr stark", "Very strong" },
			{ "Stärke nicht verfügbar", "Strength not available" },
			{ "Kann nicht angezeigt werden", "Cannot be displayed" },
			{ "Das Kopieren ist fehlgeschlagen. Der Wert liegt nicht in der Zwischenablage.", "Copying failed. The value is not in the clipboard." },
			{ "Das Kopieren ist fehlgeschlagen, und die Zwischenablage ließ sich nicht leeren. Der Wert kann noch in der Zwischenablage liegen – bitte dort etwas anderes kopieren.", "Copying failed, and the clipboard could not be cleared. The value may still be in the clipboard – please copy something else there." },
			{ "Die Adresse konnte nicht geöffnet werden.", "The address could not be opened." },
			{ "Einmalcode", "One-time code" },
			{ "Einmalcode kopieren", "Copy one-time code" },
			{ "Klicken zum Kopieren", "Click to copy" },
			{ "Weitere Felder", "Other fields" },
			{ "Keine weiteren Felder", "No other fields" },
			{ "Verbergen", "Hide" },
			{ "Anzeigen", "Show" },
			{ "Öffnen", "Open" },
			{ "{0} kopieren", "Copy {0}" },
			{ "Notizen und Info", "Notes and info" },
			{ "Keine Notizen", "No notes" },
			{ "Notizen kopieren", "Copy notes" },
			{ "Weniger anzeigen", "Show less" },
			{ "Mehr anzeigen", "Show more" },
			{ "Erstellt", "Created" },
			{ "Geändert", "Modified" },
			{ "nie", "never" },
			{ " (abgelaufen)", " (expired)" },
			{ "Läuft ab", "Expires" },
			{ "Anhänge", "Attachments" },
			{ "Speichern unter …", "Save as …" },
			{ "Öffnen: {0}", "Open: {0}" },
			{ "Ziehen: Breite ändern · Doppelklick: gleich breit", "Drag: change width · Double-click: equal widths" },

			// Anhang speichern
			{ "Anhang speichern", "Save attachment" },
			{ "Alle Dateien (*.*)|*.*", "All files (*.*)|*.*" },
			{ "Der Anhang konnte nicht gespeichert werden. Bitte prüfen, ob der Ordner beschreibbar ist und die Datei nicht gerade geöffnet ist.",
				"The attachment could not be saved. Please check that the folder is writable and the file is not open." },

			// Meldungen
			{ "Ja", "Yes" },
			{ "Nein", "No" },
			{ "Abbrechen", "Cancel" },
			{ "Wiederholen", "Retry" },
			{ "Ignorieren", "Ignore" },

			// Info-Fenster
			{ "Info über {0}", "About {0}" },
			{ "Version {0}", "Version {0}" },
			{ "Entwickler", "Developer" },
			{ "Farbschema", "Color scheme" },
			{ "Plugin", "Plugin" },
			{ "Webseite", "Website" },
			{ "Plugin-Ordner", "Plugin folder" },
			{ "Schließen", "Close" },
			{ "hell", "light" },
			{ "dunkel", "dark" },
			{ " (folgt Windows)", " (follows Windows)" },
			{ " (fest eingestellt)", " (fixed)" }
		};
	}
}
