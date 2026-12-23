// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace FluentTheme
{
	// Chinesische Texte (Technik in L.cs). Schlüssel ist der deutsche Text aus dem Code; Texte mit
	// Kontext (L.T("Text", "Kontext")) stehen mit K("Text", "Kontext") als Schlüssel. Jeder Eintrag in
	// einer Zeile und mit Komma (so liest ihn Globale Vorgaben\Werkzeuge\Uebersetzung.py).
	internal static partial class L
	{
		/// <summary>Vereinfachtes Chinesisch. Fehlende Einträge fallen auf Englisch, dann Deutsch zurück.</summary>
		private static Dictionary<string, string> ZhHans()
		{
			return new Dictionary<string, string>(StringComparer.Ordinal)
			{
				// Menü Fluent-Design
				{ "Fluent-Design", "Fluent Design" },
				{ "Wie Windows (automatisch)", "跟随 Windows（自动）" },
				{ "Hell", "浅色" },
				{ "Dunkel", "深色" },
				{ "Akzentfarbe", "强调色" },
				{ "Windows-Akzentfarbe (Standard)", "Windows 强调色（默认）" },
				{ "Blau (wie Fensterpositionen)", "蓝色（同窗口位置）" },
				{ "Dunkelblau", "深蓝色" },
				{ "Türkis", "青绿色" },
				{ "Grün", "绿色" },
				{ "Lila", "紫色" },
				{ "Rot", "红色" },
				{ "Orange", "橙色" },
				{ "Eigene Farbe …", "自定义颜色…" },
				{ "Zeilenhöhe", "行高" },
				{ "Sehr kompakt", "非常紧凑" },
				{ "Kompakt", "紧凑" },
				{ "Normal", "标准" },
				{ "Groß", "大" },
				{ "Sehr groß", "超大" },
				{ "Symbolleiste", "工具栏" },
				{ "Entwickleroptionen", "开发者选项" },
				{ "Zeilen gepuffert zeichnen", "缓冲绘制行" },
				{ "Hintergrund nur außerhalb der Zeilen löschen", "仅在行外擦除背景" },
				{ "Doppelpufferung der Liste nachsetzen", "重新启用列表双缓冲" },
				{ "Nach Aktualisierung durch andere Plugins sofort neu zeichnen", "其他插件更新后立即重绘" },
				{ "Moderne Detailansicht", "现代详情视图" },
				{ "Höhe der Detailansicht automatisch anpassen", "自动调整详情视图高度" },
				{ "Weitere Protokolle in Zusatzfeldern anklickbar (ftp, ssh …)", "其他字段中的更多协议可点击（ftp、ssh……）" },
				{ "Weitere Eigenschaften anzeigen (UUID, Verwendung, Gruppe)", "显示更多属性（UUID、使用情况、分组）" },
				{ "Zuletzt verwendet", "最近使用" },
				{ "Verwendungen", "使用次数" },
				{ "Versionen", "历史版本" },
				{ "Ältere Versionen im Verlauf", "历史记录中的旧版本" },
				{ "UUID kopieren", "复制 UUID" },
				{ "Notizen anzeigen", "显示备注" },
				{ "Notizen verbergen", "隐藏备注" },
				{ "Notizen der Gruppe „{0}“", "分组“{0}”的备注" },
				{ "Angezeigtes Passwort wieder verbergen", "重新隐藏已显示的密码" },
				{ "Nie", "从不" },
				{ "Nach {0} Sekunden", "{0} 秒后" },
				{ " (Standard)", "（默认）" },
				{ "Hover-Effekt in der Eintragsliste", "条目列表悬停效果" },
				{ "Ablaufende Einträge hervorheben", "突出显示即将到期的条目" },
				{ "Abgelaufene Einträge durchstreichen", "为已过期条目添加删除线" },
				{ "Fensterrahmen der Dialoge wie im Hauptfenster", "对话框窗口边框与主窗口一致" },
				{ "Nur abgelaufene", "仅已过期" },
				{ "Bis {0} Tage vorher", "最多提前 {0} 天" },
				{ "Moderne Symbole in der Symbolleiste", "工具栏现代图标" },
				{ "Version in der Statusleiste", "状态栏显示版本" },
				{ "Fehlerbericht kopieren", "复制错误报告" },
				{ "Fehlerbericht", "错误报告" },
				{ "Diese Angaben helfen bei der Fehlersuche, z. B. in einem Issue auf GitHub. Bitte vor dem Teilen durchsehen.", "这些信息有助于排查问题，例如在 GitHub 上提交 Issue 时。分享前请先检查。" },
				{ "Pfade, Benutzer- und Datenbanknamen kürzen", "缩短路径、用户名和数据库名称" },
				{ "Der Bericht ließ sich nicht kürzen. Ohne Haken wird er vollständig angezeigt.", "报告无法缩短。取消勾选后将显示完整内容。" },
				{ "Kopieren", "复制" },
				{ "Sprache", "语言" },
				{ "Automatisch ({0})", "自动（{0}）" },
				{ "Die neue Sprache gilt nach einem Neustart von KeePass.", "新语言将在重启 KeePass 后生效。" },
				{ "Die Datei „{0}“ gibt es dort schon. Ersetzen?", "文件“{0}”已存在。是否替换？" },
				{ "Der Fehlerbericht wurde in die Zwischenablage kopiert.", "错误报告已复制到剪贴板。" },
				{ "Info über Fluent Theme …", "关于 Fluent Theme…" },
				{ "Fluent-Design einschalten", "开启 Fluent Design" },
				{ "Fluent-Design ausschalten (KeePass-Standard)", "关闭 Fluent Design（KeePass 默认外观）" },
				{ "Das Fluent-Design ab dem nächsten Start von KeePass ausschalten?", "从下次启动 KeePass 起关闭 Fluent Design？" },
				{ "Das Fluent-Design ab dem nächsten Start von KeePass wieder einschalten?", "从下次启动 KeePass 起重新开启 Fluent Design？" },
				{ "Die Änderung wird nach einem Neustart von KeePass wirksam.", "更改将在重启 KeePass 后生效。" },
				{ "Info über Fluent Theme", "关于 Fluent Theme" },

				// Kopfzeilen von Gruppenbaum und Eintragsliste
				{ "Gruppen", "分组" },
				{ "Einträge", "条目" },
				{ "Tag „{0}“", "标签“{0}”" },
				{ "{0} Eintrag", "{0} 个条目" },
				{ "{0} Einträge", "{0} 个条目" },
				{ "{0} ausgewählt", "已选择 {0} 个" },
				{ "Tag: {0}", "标签：{0}" },

				// Ablauf-Badges
				{ "Abgelaufen", "已过期" },
				{ "heute", "今天" },
				{ "morgen", "明天" },
				{ "in {0} Tagen", "{0} 天后" },

				// Detailansicht
				{ "Kopiert · Zwischenablage wird nach {0} s geleert", "已复制 · 剪贴板将在 {0} 秒后清空" },
				{ "Kopiert · wird nach {0} s geleert", "已复制 · 将在 {0} 秒后清空" },
				{ "Kopiert", "已复制" },
				{ "Detailansicht konnte nicht gezeichnet werden (Extras › Fluent-Design › Fehlerbericht kopieren).", "无法绘制详情视图（工具 › Fluent Design › 复制错误报告）。" },
				{ "{0} Einträge ausgewählt", "已选择 {0} 个条目" },
				{ "Kein Eintrag ausgewählt", "未选择条目" },
				{ "Alle Einträge mit dem Tag „{0}“ anzeigen", "显示所有带标签“{0}”的条目" },
				{ "(ohne Titel)", "（无标题）" },
				{ "Anmeldedaten", "登录信息" },
				{ "Benutzername", "用户名" },
				{ "Passwort", "密码" },
				{ "URL", "URL" },
				{ "Benutzername kopieren", "复制用户名" },
				{ "Passwort verbergen", "隐藏密码" },
				{ "Passwort anzeigen", "显示密码" },
				{ "Passwort kopieren", "复制密码" },
				{ "URL öffnen", "打开 URL" },
				{ "URL kopieren", "复制 URL" },
				{ "Schwach", "弱" },
				{ "Mittel", "中" },
				{ "Stark", "强" },
				{ "Sehr stark", "很强" },
				{ "Stärke nicht verfügbar", "无法评估强度" },
				{ "Kann nicht angezeigt werden", "无法显示" },
				{ "Das Kopieren ist fehlgeschlagen. Der Wert liegt nicht in der Zwischenablage.", "复制失败。该值未写入剪贴板。" },
				{ "Das Kopieren ist fehlgeschlagen, und die Zwischenablage ließ sich nicht leeren. Der Wert kann noch in der Zwischenablage liegen – bitte dort etwas anderes kopieren.", "复制失败，且无法清空剪贴板。该值可能仍留在剪贴板中——请在那里复制其他内容。" },
				{ "Die Adresse konnte nicht geöffnet werden.", "无法打开该地址。" },
				{ "Einmalcode", "一次性验证码" },
				{ "Einmalcode kopieren", "复制一次性验证码" },
				{ "Klicken zum Kopieren", "点击复制" },
				{ "Weitere Felder", "其他字段" },
				{ "Keine weiteren Felder", "没有其他字段" },
				{ "Verbergen", "隐藏" },
				{ "Anzeigen", "显示" },
				{ "Öffnen", "打开" },
				{ "{0} kopieren", "复制{0}" },
				{ "Notizen und Info", "备注与信息" },
				{ "Keine Notizen", "没有备注" },
				{ "Notizen kopieren", "复制备注" },
				{ "Weniger anzeigen", "收起" },
				{ "Mehr anzeigen", "展开" },
				{ "Erstellt", "创建时间" },
				{ "Geändert", "修改时间" },
				{ "nie", "从未" },
				{ " (abgelaufen)", "（已过期）" },
				{ "Läuft ab", "到期时间" },
				{ "Anhänge", "附件" },
				{ "Speichern unter …", "另存为…" },
				{ "Öffnen: {0}", "打开：{0}" },
				{ "Ziehen: Breite ändern · Doppelklick: gleich breit", "拖动：调整宽度 · 双击：等宽" },

				// Anhang speichern
				{ "Anhang speichern", "保存附件" },
				{ "Alle Dateien (*.*)|*.*", "所有文件 (*.*)|*.*" },
				{ "Der Anhang konnte nicht gespeichert werden. Bitte prüfen, ob der Ordner beschreibbar ist und die Datei nicht gerade geöffnet ist.", "无法保存附件。请检查文件夹是否可写，以及文件是否正被打开。" },

				// Meldungen
				{ "Ja", "是" },
				{ "Nein", "否" },
				{ "Abbrechen", "取消" },
				{ "Wiederholen", "重试" },
				{ "Ignorieren", "忽略" },

				// Info-Fenster
				{ "Info über {0}", "关于 {0}" },
				{ "Version {0}", "版本 {0}" },
				{ "Entwickler", "开发者" },
				{ "Farbschema", "配色方案" },
				{ "Plugin", "插件" },
				{ "Webseite", "网站" },
				{ "Plugin-Ordner", "插件目录" },
				{ "Schließen", "关闭" },
				{ "hell", "浅色" },
				{ "dunkel", "深色" },
				{ " (folgt Windows)", "（跟随 Windows）" },
				{ " (fest eingestellt)", "（已固定）" },
			};
		}
	}
}
