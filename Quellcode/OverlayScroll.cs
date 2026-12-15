// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FluentTheme
{
	/// <summary>Ersetzt die breiten grauen Windows-Scrollleisten von Gruppenbaum und Eintragsliste
	/// (senkrecht und waagerecht) durch schmale, dezente Leisten im Windows-11-Stil. Die echten
	/// Scrollleisten werden rechts bzw. unten aus dem sichtbaren Bereich geschoben (abgeschnitten) –
	/// sonst zeigt Windows sie im Dunkelmodus hell an.</summary>
	internal sealed class OverlayScroll : IDisposable
	{
		[StructLayout(LayoutKind.Sequential)]
		internal struct SCROLLINFO
		{
			public uint cbSize;
			public uint fMask;
			public int nMin;
			public int nMax;
			public uint nPage;
			public int nPos;
			public int nTrackPos;
		}

		[DllImport("user32.dll")]
		private static extern bool GetScrollInfo(IntPtr hwnd, int fnBar, ref SCROLLINFO lpsi);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		private const int SB_HORZ = 0;
		private const int SB_VERT = 1;
		private const uint SIF_ALL = 0x17;
		private const int WM_HSCROLL = 0x0114;
		private const int WM_VSCROLL = 0x0115;
		private const int SB_PAGEUP = 2;
		private const int SB_PAGEDOWN = 3;
		private const int SB_THUMBPOSITION = 4;
		private const int SB_THUMBTRACK = 5;
		private const int SB_ENDSCROLL = 8;
		private const int LVM_SCROLL = 0x1014;
		private const int GWL_STYLE = -16;
		private const int WS_VSCROLL = 0x00200000;
		private const int WS_HSCROLL = 0x00100000;

		[DllImport("user32.dll")]
		private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

		private const uint RDW_INVALIDATE = 0x0001;
		private const uint RDW_ERASE = 0x0004;
		private const uint RDW_ALLCHILDREN = 0x0080;
		private const uint RDW_FRAME = 0x0400;

		[DllImport("user32.dll")]
		private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

		private const int EM_GETSCROLLPOS = 0x0400 + 221;
		private const int EM_SETSCROLLPOS = 0x0400 + 222;

		[StructLayout(LayoutKind.Sequential)]
		private struct POINT
		{
			public int x;
			public int y;
		}

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

		private sealed class Hook : NativeWindow
		{
			private readonly OverlayScroll m_owner;

			public Hook(OverlayScroll owner)
			{
				m_owner = owner;
			}

			protected override void WndProc(ref Message m)
			{
				base.WndProc(ref m);
				switch(m.Msg)
				{
					case 0x0005: // WM_SIZE
					case 0x000F: // WM_PAINT
					case 0x0100: // WM_KEYDOWN
					case 0x0114: // WM_HSCROLL
					case 0x0115: // WM_VSCROLL
					case 0x020E: // WM_MOUSEHWHEEL
					case 0x020A: // WM_MOUSEWHEEL
						m_owner.RequestSync();
						break;
				}
			}
		}

		private readonly Control m_target;
		private readonly Control m_origParent;
		private readonly DockStyle m_origDock;
		private readonly Panel m_wrap;
		private readonly ThinScrollBar m_bar;
		private readonly ThinScrollBar m_hbar;
		private readonly Hook m_hook;
		private bool m_sbVisible;
		private bool m_hVisible;
		private bool m_syncPending;
		// Schutz gegen ein Hin und Her: Zeigt die Liste mit ausgeblendeten Leisten keine und ohne
		// Ausblenden beide Leisten an (Inhalt passt genau in den Zwischenbereich), wechselt der
		// Zustand sonst endlos – KeePass reagiert dann nicht mehr (Issue #7).
		private int m_flips;
		private int m_lastFlip;
		// Erkanntes Hin und Her: Zustand festhalten, bis sich Größe oder Inhalt wirklich ändern
		// (Issue #12: bis 1.66 ging es nach einer Sekunde weiter, die Liste flackerte ununterbrochen)
		private bool m_locked;
		private Size m_lockSize;
		private int m_lockMax;
		private int m_lockHMax;
		// Diagnose für den Fehlerbericht (alle Leisten zusammen)
		private static int s_flips;
		private static int s_locks;
		private static string s_lockName = string.Empty;
		private SCROLLINFO m_info;
		private SCROLLINFO m_hinfo;
		private float m_s = 1f;
		// Detailansicht: Hintergrund des Fensters statt der Kartenfarbe, und Platz für die Leiste
		// freihalten (sonst läge sie über dem rechten Rand der Karten)
		private readonly bool m_pageStyle;
		// Klassische Detailansicht: das Ziel sitzt in einer Karte mit runden Ecken und Abstand zum
		// Rand wie Gruppenbaum und Eintragsliste (Issue #11); die Leiste liegt innen am rechten Rand
		private readonly bool m_card;
		// nur im Kartenmodus: schneidet die echte Leiste des Ziels ab, ohne über die Karte zu ragen
		private readonly Panel m_clip;

		public OverlayScroll(Control target) : this(target, false)
		{
		}

		public OverlayScroll(Control target, bool pageStyle) : this(target, pageStyle, false)
		{
		}

		public OverlayScroll(Control target, bool pageStyle, bool card)
		{
			m_pageStyle = pageStyle;
			m_card = card;
			m_target = target;
			m_origParent = target.Parent;
			m_origDock = target.Dock;

			int idx = m_origParent.Controls.GetChildIndex(target);
			m_origParent.SuspendLayout();
			m_wrap = (card ? new CardPanel(this) : new Panel());
			m_wrap.Dock = DockStyle.Fill;
			m_wrap.Margin = Padding.Empty;
			m_wrap.Padding = Padding.Empty;
			m_wrap.Name = "FluentThemeScrollWrap";
			m_origParent.Controls.Add(m_wrap);
			m_origParent.Controls.SetChildIndex(m_wrap, idx);

			target.Dock = DockStyle.None;
			if(card)
			{
				m_clip = new Panel();
				m_clip.Margin = Padding.Empty;
				m_clip.Padding = Padding.Empty;
				m_wrap.Controls.Add(m_clip);
				target.Parent = m_clip;
			}
			else target.Parent = m_wrap;

			m_bar = new ThinScrollBar(this, false);
			m_wrap.Controls.Add(m_bar);
			m_bar.BringToFront();
			m_hbar = new ThinScrollBar(this, true);
			m_wrap.Controls.Add(m_hbar);
			m_hbar.BringToFront();
			m_origParent.ResumeLayout(true);

			m_wrap.Resize += OnWrapResize;
			m_hook = new Hook(this);
			if(target.IsHandleCreated) m_hook.AssignHandle(target.Handle);
			target.HandleCreated += OnTargetHandleCreated;
			target.HandleDestroyed += OnTargetHandleDestroyed;

			DoLayout();
		}

		public void Dispose()
		{
			try
			{
				m_target.HandleCreated -= OnTargetHandleCreated;
				m_target.HandleDestroyed -= OnTargetHandleDestroyed;
				if(m_hook.Handle != IntPtr.Zero) m_hook.ReleaseHandle();
				m_wrap.Resize -= OnWrapResize;

				m_origParent.SuspendLayout();
				int idx = m_origParent.Controls.GetChildIndex(m_wrap);
				m_target.Parent = m_origParent;
				m_target.Dock = m_origDock;
				m_origParent.Controls.SetChildIndex(m_target, idx);
				m_origParent.Controls.Remove(m_wrap);
				m_origParent.ResumeLayout(true);
				m_wrap.Dispose();
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		internal float Scale
		{
			get { return m_s; }
		}

		/// <summary>Das Feld, das an der Stelle des Ziels im Fenster liegt (für Sichtbarkeit und
		/// Reihenfolge).</summary>
		public Control Host
		{
			get { return m_wrap; }
		}

		internal SCROLLINFO InfoFor(bool horz)
		{
			return (horz ? m_hinfo : m_info);
		}

		public void Update(Palette p, float scale)
		{
			m_s = scale;
			Color back = ((m_pageStyle && !m_card) ? p.Bg : p.Card);
			m_p = p;
			m_wrap.BackColor = (m_card ? p.Bg : back);
			if(m_clip != null) m_clip.BackColor = p.Card;
			m_wrap.Invalidate();
			m_bar.SetPalette(p, scale, back);
			m_hbar.SetPalette(p, scale, back);
			DoLayout();
			Sync();
		}

		private void OnTargetHandleCreated(object sender, EventArgs e)
		{
			if(m_hook.Handle == IntPtr.Zero) m_hook.AssignHandle(m_target.Handle);
			RequestSync();
		}

		private void OnTargetHandleDestroyed(object sender, EventArgs e)
		{
			if(m_hook.Handle != IntPtr.Zero) m_hook.ReleaseHandle();
		}

		private void OnWrapResize(object sender, EventArgs e)
		{
			DoLayout();
		}

		private Palette m_p;

		private int D(int v)
		{
			return (int)Math.Round(v * m_s);
		}

		/// <summary>Karte im Kartenmodus: Abstand zum Rand wie CardFrame (6 × Skalierung).</summary>
		private Rectangle CardRect()
		{
			Size cs = m_wrap.ClientSize;
			int m = D(6);
			return new Rectangle(m, m, Math.Max(0, cs.Width - 2 * m), Math.Max(0, cs.Height - 2 * m));
		}

		/// <summary>Kartenmodus: Text mit Innenabstand in der Karte, schmale Leiste innen am rechten
		/// Rand; die echte Leiste des Ziels liegt rechts außerhalb von m_clip.</summary>
		private void DoCardLayout()
		{
			Rectangle card = CardRect();
			int bw = (int)Math.Round(10 * m_s);
			int padX = D(12), padY = D(8);
			int sbw = (m_sbVisible ? SystemInformation.VerticalScrollBarWidth : 0);
			Rectangle text = new Rectangle(card.Left + padX, card.Top + padY,
				Math.Max(0, card.Width - 2 * padX), Math.Max(0, card.Height - 2 * padY));
			Rectangle bar = new Rectangle(card.Right - D(2) - bw, card.Top + D(6), bw,
				Math.Max(0, card.Height - D(12)));
			if(m_sbVisible) text.Width = Math.Max(0, Math.Min(text.Right, bar.Left - D(4)) - text.Left);
			m_clip.SetBounds(text.Left, text.Top, text.Width, text.Height);
			m_target.SetBounds(0, 0, text.Width + sbw, text.Height);
			m_bar.SetBounds(bar.Left, bar.Top, bar.Width, bar.Height);
			m_bar.Visible = m_sbVisible;
			m_hbar.Visible = false; // Textfeld bricht um, waagerecht gibt es nichts zu blättern
			m_wrap.Invalidate();
		}

		private void PaintCard(Graphics g)
		{
			if(m_p == null) return;
			Rectangle card = CardRect();
			if((card.Width <= 0) || (card.Height <= 0)) return;
			Gfx.Fill(g, card, D(8), m_p.Card);
			Gfx.Stroke(g, card, D(8), m_p.Border);
		}

		private sealed class CardPanel : Panel
		{
			private readonly OverlayScroll m_owner;

			public CardPanel(OverlayScroll owner)
			{
				m_owner = owner;
				SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
					ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				base.OnPaint(e);
				try { m_owner.PaintCard(e.Graphics); }
				catch(Exception ex) { FluentThemeExt.Report(ex); }
			}
		}

		private void DoLayout()
		{
			if(m_card) { DoCardLayout(); return; }
			Size cs = m_wrap.ClientSize;
			int sbw = (m_sbVisible ? SystemInformation.VerticalScrollBarWidth : 0);
			int sbh = (m_hVisible ? SystemInformation.HorizontalScrollBarHeight : 0);
			int bw = (int)Math.Round(10 * m_s);
			int reserve = ((m_pageStyle && m_sbVisible) ? bw : 0);
			m_target.SetBounds(0, 0, Math.Max(0, cs.Width - reserve) + sbw, cs.Height + sbh);
			m_bar.SetBounds(Math.Max(0, cs.Width - bw), 0, bw, Math.Max(0, cs.Height - (m_hVisible ? bw : 0)));
			m_bar.Visible = m_sbVisible;
			m_hbar.SetBounds(0, Math.Max(0, cs.Height - bw), Math.Max(0, cs.Width - (m_sbVisible ? bw : 0)), bw);
			m_hbar.Visible = m_hVisible;
		}

		internal void RequestSync()
		{
			if(m_syncPending || !m_wrap.IsHandleCreated) return;
			m_syncPending = true;
			m_wrap.BeginInvoke(new MethodInvoker(delegate
			{
				m_syncPending = false;
				Sync();
			}));
		}

		private SCROLLINFO Read(int bar)
		{
			SCROLLINFO si = new SCROLLINFO();
			si.cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO));
			si.fMask = SIF_ALL;
			if(!GetScrollInfo(m_target.Handle, bar, ref si))
			{
				si.nMin = 0;
				si.nMax = 0;
				si.nPage = 0;
				si.nPos = 0;
			}
			return si;
		}

		private static bool Needed(SCROLLINFO si)
		{
			return ((si.nPage > 0) && ((si.nMax - si.nMin + 1) > (int)si.nPage));
		}

		private static bool Differs(SCROLLINFO a, SCROLLINFO b)
		{
			return ((a.nPos != b.nPos) || (a.nMax != b.nMax) || (a.nPage != b.nPage) || (a.nMin != b.nMin));
		}

		/// <summary>Kurzinfo für den Fehlerbericht, leer, solange nichts aufgefallen ist.</summary>
		internal static string DiagInfo
		{
			get
			{
				if(s_flips == 0) return string.Empty;
				return "Bildlaufleisten: " + s_flips.ToString() + " Wechsel" + ((s_locks > 0) ?
					(", " + s_locks.ToString() + "x festgehalten (zuletzt " + s_lockName + ")") : string.Empty);
			}
		}

		public void Sync()
		{
			if(!m_target.IsHandleCreated) return;
			SCROLLINFO si = Read(SB_VERT);
			SCROLLINFO hi = Read(SB_HORZ);

			// Zählt nur, wenn Windows die Leiste auch zeigt: Blendet ein Steuerelement seine Leiste
			// aus (z. B. die Detailansicht nach dem Sperren: „Kein Eintrag ausgewählt“), bleiben
			// Bereich und Seitengröße oft auf dem alten Stand stehen
			int style = GetWindowLong(m_target.Handle, GWL_STYLE);
			bool vis = (Needed(si) && ((style & WS_VSCROLL) != 0));
			bool hvis = (Needed(hi) && ((style & WS_HSCROLL) != 0));
			bool changed = Differs(si, m_info);
			bool hchanged = Differs(hi, m_hinfo);
			m_info = si;
			m_hinfo = hi;
			if((vis != m_sbVisible) || (hvis != m_hVisible))
			{
				if(m_locked)
				{
					if((m_wrap.ClientSize == m_lockSize) && (si.nMax == m_lockMax) && (hi.nMax == m_lockHMax))
					{
						// festgehalten: nur die Schieber neu zeichnen
						if(changed) m_bar.Invalidate();
						if(hchanged) m_hbar.Invalidate();
						return;
					}
					m_locked = false;
					m_flips = 0;
				}
				int now = Environment.TickCount;
				++s_flips;
				m_flips = ((unchecked(now - m_lastFlip) < 1000) ? (m_flips + 1) : 0);
				m_lastFlip = now;
				if(m_flips >= 3)
				{
					// Hin und Her erkannt: senkrechte Leiste behalten, waagerechte nur, wenn beide
					// Zustände sie brauchen – das ist in diesem Fall stabil. Der Zustand bleibt, bis
					// sich die Größe der Fläche oder der Inhalt (Bereich der Leisten) ändert.
					vis = (vis || m_sbVisible);
					hvis = (hvis && m_hVisible);
					m_locked = true;
					m_lockSize = m_wrap.ClientSize;
					m_lockMax = si.nMax;
					m_lockHMax = hi.nMax;
					m_flips = 0;
					++s_locks;
					s_lockName = (string.IsNullOrEmpty(m_target.Name) ? m_target.GetType().Name : m_target.Name);
				}
				bool barsChanged = ((vis != m_sbVisible) || (hvis != m_hVisible));
				m_sbVisible = vis;
				m_hVisible = hvis;
				if(barsChanged)
				{
					Rectangle before = m_target.Bounds;
					DoLayout();
					// Nur wenn sich die Größe des Ziels wirklich geändert hat, alles neu zeichnen
					// (sonst bleiben am Rand Reste des vorherigen Inhalts stehen, z. B. nach dem
					// Entsperren). Ohne Größenänderung genügt es, die Leisten zu zeichnen.
					if(m_target.Bounds != before)
					{
						RedrawWindow(m_target.Handle, IntPtr.Zero, IntPtr.Zero,
							RDW_INVALIDATE | RDW_ERASE | RDW_FRAME | RDW_ALLCHILDREN);
						m_wrap.Invalidate(true);
					}
					else m_wrap.Invalidate(false);
				}
			}
			if(changed) m_bar.Invalidate();
			if(hchanged) m_hbar.Invalidate();
		}

		internal void Page(bool horz, bool forward)
		{
			if(!m_target.IsHandleCreated) return;
			// SB_PAGELEFT/SB_PAGERIGHT haben dieselben Werte wie SB_PAGEUP/SB_PAGEDOWN
			SendMessage(m_target.Handle, horz ? WM_HSCROLL : WM_VSCROLL, new IntPtr(forward ? SB_PAGEDOWN : SB_PAGEUP),
				IntPtr.Zero);
			Sync();
		}

		internal void ScrollTo(bool horz, int pos)
		{
			if(!m_target.IsHandleCreated) return;
			SCROLLINFO cur = (horz ? m_hinfo : m_info);
			int maxPos = cur.nMax - (int)cur.nPage + 1;
			pos = Math.Max(cur.nMin, Math.Min(maxPos, pos));
			if(pos == cur.nPos) return;

			ListView lv = (m_target as ListView);
			if((lv != null) && horz)
			{
				// waagerecht zählt die Liste in Pixeln
				SendMessage(lv.Handle, LVM_SCROLL, new IntPtr(pos - cur.nPos), IntPtr.Zero);
			}
			else if(lv != null)
			{
				int rowH = ((lv.Items.Count > 0) ? lv.GetItemRect(0).Height : 16);
				int dy = (pos - cur.nPos) * rowH;
				SendMessage(lv.Handle, LVM_SCROLL, IntPtr.Zero, new IntPtr(dy));
			}
			else if((m_target is ScrollableControl) && ((ScrollableControl)m_target).AutoScroll)
			{
				// Panel mit AutoScroll (Detailansicht): zählt in Pixeln; die Position aus der
				// Scroll-Nachricht beachtet es nicht (es fragt die echte Leiste) – direkt setzen
				ScrollableControl sc = (ScrollableControl)m_target;
				Point curPos = sc.AutoScrollPosition; // negativ
				sc.AutoScrollPosition = (horz ? new Point(pos, -curPos.Y) : new Point(-curPos.X, pos));
			}
			else if(m_target is RichTextBox)
			{
				// Textfeld (klassische Detailansicht): zählt in Pixeln; EM_SETSCROLLPOS statt der
				// Scroll-Nachricht, die nur 16 Bit für die Position hat
				POINT pt = new POINT();
				SendMessage(m_target.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref pt);
				if(horz) pt.x = pos;
				else pt.y = pos;
				SendMessage(m_target.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref pt);
			}
			else if((m_target is TreeView) && !horz)
			{
				// Der Baum zählt senkrecht in Zeilen. Die Position aus der Scroll-Nachricht beachtet er
				// nicht (er fragt die echte Scrollleiste, die hier niemand zieht) – deshalb den Knoten
				// dieser Zeile direkt nach oben setzen.
				TreeView tv = (TreeView)m_target;
				TreeNode n = ((tv.Nodes.Count > 0) ? tv.Nodes[0] : null);
				for(int i = cur.nMin; (i < pos) && (n != null); ++i) n = n.NextVisibleNode;
				if(n != null) tv.TopNode = n;
			}
			else
			{
				int msg = (horz ? WM_HSCROLL : WM_VSCROLL);
				SendMessage(m_target.Handle, msg, new IntPtr((pos << 16) | SB_THUMBTRACK), IntPtr.Zero);
				SendMessage(m_target.Handle, msg, new IntPtr((pos << 16) | SB_THUMBPOSITION), IntPtr.Zero);
				SendMessage(m_target.Handle, msg, new IntPtr(SB_ENDSCROLL), IntPtr.Zero);
			}
			Sync();
		}
	}

	/// <summary>Schmaler Scroll-Daumen ohne Spur, wird beim Überfahren breiter (senkrecht oder waagerecht).</summary>
	internal sealed class ThinScrollBar : Control
	{
		private readonly OverlayScroll m_owner;
		private readonly bool m_horz;
		private Palette m_p;
		private Color m_back;
		private float m_s = 1f;
		private bool m_hot;
		private bool m_drag;
		private int m_dragStart;
		private int m_dragStartPos;

		public ThinScrollBar(OverlayScroll owner, bool horz)
		{
			m_owner = owner;
			m_horz = horz;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
				ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
			this.Visible = false;
		}

		private int D(int v)
		{
			return (int)Math.Round(v * m_s);
		}

		public void SetPalette(Palette p, float scale, Color back)
		{
			m_p = p;
			m_s = scale;
			m_back = back;
			this.BackColor = back;
			Invalidate();
		}

		private bool GetGeometry(out Rectangle track, out Rectangle thumb, out int range)
		{
			OverlayScroll.SCROLLINFO si = m_owner.InfoFor(m_horz);
			int total = si.nMax - si.nMin + 1;
			range = total - (int)si.nPage;
			int len = (m_horz ? this.Width : this.Height);
			int across = (m_horz ? this.Height : this.Width);
			track = (m_horz ? new Rectangle(D(4), 0, Math.Max(0, len - D(8)), across) :
				new Rectangle(0, D(4), across, Math.Max(0, len - D(8))));
			thumb = Rectangle.Empty;
			int tlen = (m_horz ? track.Width : track.Height);
			if((total <= 0) || (range <= 0) || (tlen <= 0)) return false;

			int th = Math.Max(D(28), (int)((long)tlen * si.nPage / total));
			th = Math.Min(th, tlen);
			int start = (m_horz ? track.Left : track.Top) + (int)((long)(tlen - th) * (si.nPos - si.nMin) / range);
			int w = ((m_hot || m_drag) ? D(6) : D(3));
			thumb = (m_horz ? new Rectangle(start, across - w - D(2), th, w) :
				new Rectangle(across - w - D(2), start, w, th));
			return true;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			if(m_p == null) return;
			Graphics g = e.Graphics;
			g.Clear(m_back);
			Rectangle track, thumb;
			int range;
			if(!GetGeometry(out track, out thumb, out range)) return;
			Color c = Palette.Blend(m_back, m_p.Text, (m_hot || m_drag) ? 0.42 : 0.22);
			Gfx.Fill(g, thumb, Math.Min(thumb.Width, thumb.Height) / 2, c);
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			base.OnMouseEnter(e);
			m_hot = true;
			Invalidate();
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			base.OnMouseLeave(e);
			m_hot = false;
			Invalidate();
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			base.OnMouseDown(e);
			if(e.Button != MouseButtons.Left) return;
			Rectangle track, thumb;
			int range;
			if(!GetGeometry(out track, out thumb, out range)) return;

			Rectangle hit = (m_horz ? new Rectangle(thumb.Left, 0, thumb.Width, this.Height) :
				new Rectangle(0, thumb.Top, this.Width, thumb.Height));
			if(hit.Contains(e.Location))
			{
				m_drag = true;
				m_dragStart = (m_horz ? e.X : e.Y);
				m_dragStartPos = m_owner.InfoFor(m_horz).nPos;
				this.Capture = true;
			}
			else m_owner.Page(m_horz, m_horz ? (e.X > thumb.Right) : (e.Y > thumb.Bottom));
			Invalidate();
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			if(!m_drag) return;
			Rectangle track, thumb;
			int range;
			if(!GetGeometry(out track, out thumb, out range)) return;
			int free = Math.Max(1, m_horz ? (track.Width - thumb.Width) : (track.Height - thumb.Height));
			int delta = (m_horz ? e.X : e.Y) - m_dragStart;
			int pos = m_dragStartPos + (int)Math.Round((double)delta * range / free);
			m_owner.ScrollTo(m_horz, pos);
			Invalidate();
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			base.OnMouseUp(e);
			m_drag = false;
			this.Capture = false;
			Invalidate();
		}
	}
}
