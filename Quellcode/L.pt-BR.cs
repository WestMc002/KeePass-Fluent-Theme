// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;

namespace FluentTheme
{
	// Brasilianisch-portugiesische Texte (Technik in L.cs). Schlüssel ist der deutsche Text aus dem Code; Texte mit
	// Kontext (L.T("Text", "Kontext")) stehen mit K("Text", "Kontext") als Schlüssel. Jeder Eintrag in
	// einer Zeile und mit Komma (so liest ihn Globale Vorgaben\Werkzeuge\Uebersetzung.py).
	internal static partial class L
	{
		/// <summary>Portugiesisch (Brasilien), beigesteuert von Wanderlei Hüttel (Issue #14). Fehlende Einträge fallen auf Englisch, dann Deutsch zurück.</summary>
		private static Dictionary<string, string> PtBR()
		{
			return new Dictionary<string, string>(StringComparer.Ordinal)
			{
				// Menü Fluent-Design
				{ "Fluent-Design", "Fluent Design" },
				{ "Wie Windows (automatisch)", "Sistema (automático)" },
				{ "Hell", "Claro" },
				{ "Dunkel", "Escuro" },
				{ "Akzentfarbe", "Cor em destaque" },
				{ "Windows-Akzentfarbe (Standard)", "Cor de destaque do Windows (padrão)" },
				{ "Blau (wie Fensterpositionen)", "Azul" },
				{ "Dunkelblau", "Azul escuro" },
				{ "Türkis", "Verde azulado" },
				{ "Grün", "Verde" },
				{ "Lila", "Roxo" },
				{ "Rot", "Vermelho" },
				{ "Orange", "Laranja" },
				{ "Eigene Farbe …", "Cor personalizada…" },
				{ "Zeilenhöhe", "Altura da linha" },
				{ "Sehr kompakt", "Muito compacta" },
				{ "Kompakt", "Compacta" },
				{ "Normal", "Normal" },
				{ "Groß", "Grande" },
				{ "Sehr groß", "Extra grande" },
				{ "Symbolleiste", "Barra de ferramentas" },
				{ "Entwickleroptionen", "Opções do desenvolvedor" },
				{ "Zeilen gepuffert zeichnen", "Desenhar linhas com buffer" },
				{ "Hintergrund nur außerhalb der Zeilen löschen", "Apagar o fundo apenas fora das linhas" },
				{ "Doppelpufferung der Liste nachsetzen", "Reaplicar o buffer duplo da lista" },
				{ "Nach Aktualisierung durch andere Plugins sofort neu zeichnen", "Redesenhar imediatamente após atualizações feitas por outros plugins" },
				{ "Moderne Detailansicht", "Detalhes de entrada modernos" },
				{ "Höhe der Detailansicht automatisch anpassen", "Ajustar automaticamente a altura dos detalhes de entrada" },
				{ "Weitere Protokolle in Zusatzfeldern anklickbar (ftp, ssh …)", "Mais protocolos clicáveis em campos adicionais (ftp, ssh …)" },
				{ "Weitere Eigenschaften anzeigen (UUID, Verwendung, Gruppe)", "Mostrar mais propriedades (UUID, uso, grupo)" },
				{ "Zuletzt verwendet", "Último uso" },
				{ "Verwendungen", "Contagem de uso" },
				{ "Versionen", "Versões" },
				{ "Ältere Versionen im Verlauf", "Versões anteriores no histórico" },
				{ "UUID kopieren", "Copiar UUID" },
				{ "Notizen anzeigen", "Mostrar anotações" },
				{ "Notizen verbergen", "Ocultar anotações" },
				{ "Notizen der Gruppe „{0}“", "Anotações do grupo \u201C{0}\u201D" },
				{ "Angezeigtes Passwort wieder verbergen", "Ocultar novamente a senha revelada" },
				{ "Nie", "Nunca" },
				{ "Nach {0} Sekunden", "Depois de {0} segundos" },
				{ " (Standard)", " (padrão)" },
				{ "Hover-Effekt in der Eintragsliste", "Efeito ao passar o cursor na lista de entradas" },
				{ "Ablaufende Einträge hervorheben", "Destacar registros a expirar" },
				{ "Abgelaufene Einträge durchstreichen", "Riscar entradas expiradas" },
				{ "Fensterrahmen der Dialoge wie im Hauptfenster", "Molduras de janelas de diálogo, assim como a da janela principal" },
				{ "Nur abgelaufene", "Apenas expirados" },
				{ "Bis {0} Tage vorher", "Até {0} dias antes" },
				{ "Moderne Symbole in der Symbolleiste", "Ícones modernos na barra de ferramentas" },
				{ "Version in der Statusleiste", "Versão na barra de status" },
				{ "Fehlerbericht kopieren", "Copiar relatório de erro" },
				{ "Fehlerbericht", "Relatório de erro" },
				{ "Diese Angaben helfen bei der Fehlersuche, z. B. in einem Issue auf GitHub. Bitte vor dem Teilen durchsehen.", "Estas informações auxiliam na resolução de problemas, por exemplo, em uma issue no GitHub. Por favor, revise-as antes de compartilhar." },
				{ "Pfade, Benutzer- und Datenbanknamen kürzen", "Encurte caminhos, nomes de usuários e nomes de bancos de dados" },
				{ "Der Bericht ließ sich nicht kürzen. Ohne Haken wird er vollständig angezeigt.", "Não foi possível reduzir o relatório. Desmarque a caixa de seleção para exibi-lo na íntegra." },
				{ "Kopieren", "Copiar" },
				{ "Sprache", "Idioma" },
				{ "Automatisch ({0})", "Automático ({0})" },
				{ "Die neue Sprache gilt nach einem Neustart von KeePass.", "O novo idioma entra em vigor após reiniciar o KeePass." },
				{ "Die Datei „{0}“ gibt es dort schon. Ersetzen?", "O arquivo \"{0}\" já existe no local. Substituí-lo?" },
				{ "Der Fehlerbericht wurde in die Zwischenablage kopiert.", "O relatório de erro foi copiado para a área de transferência." },
				{ "Info über Fluent Theme …", "Sobre o Fluent Theme …" },
				{ "Fluent-Design einschalten", "Ativar o Fluent Design" },
				{ "Fluent-Design ausschalten (KeePass-Standard)", "Desativar o Fluent Design (padrão do KeePass)" },
				{ "Das Fluent-Design ab dem nächsten Start von KeePass ausschalten?", "Desativar o Fluent Design a partir da próxima inicialização do KeePass?" },
				{ "Das Fluent-Design ab dem nächsten Start von KeePass wieder einschalten?", "Reativar o Fluent Design a partir da próxima inicialização do KeePass?" },
				{ "Die Änderung wird nach einem Neustart von KeePass wirksam.", "A alteração entra em vigor após reiniciar o KeePass." },
				{ "Info über Fluent Theme", "Sobre o Fluent Theme" },

				// Kopfzeilen von Gruppenbaum und Eintragsliste
				{ "Gruppen", "Grupos" },
				{ "Einträge", "Entradas" },
				{ "Tag „{0}“", "Tag “{0}”" },
				{ "{0} Eintrag", "{0} entrada" },
				{ "{0} Einträge", "{0} entradas" },
				{ "{0} ausgewählt", "{0} selecionado" },
				{ "Tag: {0}", "Tag: {0}" },

				// Ablauf-Badges
				{ "Abgelaufen", "Expirado" },
				{ "heute", "hoje" },
				{ "morgen", "amanhã" },
				{ "in {0} Tagen", "em {0} dias" },

				// Detailansicht
				{ "Kopiert · Zwischenablage wird nach {0} s geleert", "Copiado · a área de transferência será limpa em {0} s" },
				{ "Kopiert · wird nach {0} s geleert", "Copiado · limpo em {0} s" },
				{ "Kopiert", "Copiado" },
				{ "Detailansicht konnte nicht gezeichnet werden (Extras › Fluent-Design › Fehlerbericht kopieren).", "Não foi possível exibir os detalhes da entrada (Ferramentas › Fluent Design › Copiar relatório de erro)." },
				{ "{0} Einträge ausgewählt", "{0} entradas selecionadas" },
				{ "Kein Eintrag ausgewählt", "Nenhuma entrada selecionada" },
				{ "Alle Einträge mit dem Tag „{0}“ anzeigen", "Exibir todos os itens com a tag \"{0}\"" },
				{ "(ohne Titel)", "(sem título)" },
				{ "Anmeldedaten", "Credenciais" },
				{ "Benutzername", "Nome do usuário" },
				{ "Passwort", "Senha" },
				{ "URL", "URL" },
				{ "Benutzername kopieren", "Copiar nome do usuário" },
				{ "Passwort verbergen", "Ocultar senha" },
				{ "Passwort anzeigen", "Mostrar senha" },
				{ "Passwort kopieren", "Copiar senha" },
				{ "URL öffnen", "Abrir URL" },
				{ "URL kopieren", "Copiar URL" },
				{ "Schwach", "Fraco" },
				{ "Mittel", "Médio" },
				{ "Stark", "Forte" },
				{ "Sehr stark", "Muito forte" },
				{ "Stärke nicht verfügbar", "Força indisponível" },
				{ "Kann nicht angezeigt werden", "Não pode ser exibido" },
				{ "Das Kopieren ist fehlgeschlagen. Der Wert liegt nicht in der Zwischenablage.", "A cópia falhou. O valor não está na área de transferência." },
				{ "Das Kopieren ist fehlgeschlagen, und die Zwischenablage ließ sich nicht leeren. Der Wert kann noch in der Zwischenablage liegen – bitte dort etwas anderes kopieren.", "A cópia falhou e não foi possível limpar a área de transferência. O valor talvez ainda esteja na área de transferência — por favor, copie outra coisa para lá." },
				{ "Die Adresse konnte nicht geöffnet werden.", "Não foi possível abrir o endereço." },
				{ "Einmalcode", "Código de uso único" },
				{ "Einmalcode kopieren", "Copiar código de uso único" },
				{ "Klicken zum Kopieren", "Clique para copiar" },
				{ "Weitere Felder", "Outros campos" },
				{ "Keine weiteren Felder", "Sem outros campos" },
				{ "Verbergen", "Ocultar" },
				{ "Anzeigen", "Mostrar" },
				{ "Öffnen", "Abrir" },
				{ "{0} kopieren", "Copiar {0}" },
				{ "Notizen und Info", "Anotações e informações" },
				{ "Keine Notizen", "Sem anotações" },
				{ "Notizen kopieren", "Copiar anotações" },
				{ "Weniger anzeigen", "Mostrar menos" },
				{ "Mehr anzeigen", "Mostrar mais" },
				{ "Erstellt", "Criado" },
				{ "Geändert", "Modificado" },
				{ "nie", "nunca" },
				{ " (abgelaufen)", " (expirado)" },
				{ "Läuft ab", "Expira em" },
				{ "Anhänge", "Anexos" },
				{ "Speichern unter …", "Salvar como …" },
				{ "Öffnen: {0}", "Abrir: {0}" },
				{ "Ziehen: Breite ändern · Doppelklick: gleich breit", "Arrastar: alterar largura · Duplo clique: larguras iguais" },

				// Anhang speichern
				{ "Anhang speichern", "Salvar anexo" },
				{ "Alle Dateien (*.*)|*.*", "Todos os arquivos (*.*)|*.*" },
				{ "Der Anhang konnte nicht gespeichert werden. Bitte prüfen, ob der Ordner beschreibbar ist und die Datei nicht gerade geöffnet ist.", "Não foi possível salvar o anexo. Verifique se a pasta permite gravação e se o arquivo não está aberto." },

				// Meldungen
				{ "Ja", "Sim" },
				{ "Nein", "Não" },
				{ "Abbrechen", "Cancelar" },
				{ "Wiederholen", "Tentar novamente" },
				{ "Ignorieren", "Ignorar" },

				// Info-Fenster
				{ "Info über {0}", "Sobre {0}" },
				{ "Version {0}", "Versão {0}" },
				{ "Entwickler", "Desenvolvedor" },
				{ "Übersetzung", "Tradução" },
				{ "Farbschema", "Esquema de cores" },
				{ "Plugin", "Plugin" },
				{ "Webseite", "Website" },
				{ "Plugin-Ordner", "Pasta do Plugin" },
				{ "Schließen", "Fechar" },
				{ "hell", "Claro" },
				{ "dunkel", "Escuro" },
				{ " (folgt Windows)", " (segue o Windows)" },
				{ " (fest eingestellt)", " (selecionado)" },
			};
		}
	}
}
