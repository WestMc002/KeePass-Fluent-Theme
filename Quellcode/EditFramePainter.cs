// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FluentTheme
{
	/// <summary>Einheitlicher Rahmen für Eingabefelder in Dialogen (Textfelder, Kommentarfeld,
	/// Datumsfeld) wie beim Suchfeld: heller Rahmen mit runden Ecken, unten eine etwas dunklere
	/// Linie und bei Fokus eine Akzentlinie. Textfelder bekommen links und rechts etwas Innenabstand.
	/// Gezeichnet wird nur im schmalen Rand (Nicht-Client-Bereich), Scrollleisten bleiben unberührt.</summary>
	internal sealed class EditFramePainter : NativeWindow
	{
		private const int WM_PAINT = 0x000F;
		private const int WM_NCPAINT = 0x0085;
		private const int WM_SETFOCUS = 0x0007;
		private const int WM_KILLFOCUS = 0x0008;
		private const int WM_ENABLE = 0x000A;
		private const int SM_CXEDGE = 45;
		private const int SM_CYEDGE = 46;
		private const uint RDW_INVALIDATE = 0x0001;
		private const uint RDW_FRAME = 0x0400;

		[StructLayout(LayoutKind.Sequential)]
		private struct RECT
		{
			public int Left, Top, Right, Bottom;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct DATETIMEPICKERINFO
		{
			public int cbSize;
			public RECT rcCheck;
			public int stateCheck;
			public RECT rcButton;
			public int stateButton;
			public IntPtr hwndEdit;
			public IntPtr hwndUD;
			public IntPtr hwndDropDown;
		}

		private const int DTM_GETDATETIMEPICKERINFO = 0x100E;
		private const int SM_CXVSCROLL = 2;

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendDtpInfo(IntPtr hWnd, int msg, IntPtr wParam, ref DATETIMEPICKERINFO info);

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindowDC(IntPtr hWnd);

		[DllImport("user32.dll")]
		private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

		[DllImport("user32.dll")]
		private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

		[DllImport("user32.dll")]
		private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

		[DllImport("user32.dll")]
		private static extern int GetSystemMetrics(int nIndex);

		[DllImport("user32.dll")]
		private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

		private const int EM_SETMARGINS = 0x00D3;
		private const int EC_LEFTMARGIN = 0x0001, EC_RIGHTMARGIN = 0x0002;

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern bool ValidateRect(IntPtr hWnd, IntPtr lpRect);

		private const int WM_PRINTCLIENT = 0x0318, PRF_CLIENT = 0x0004, PRF_ERASEBKGND = 0x0008;

		private readonly Control m_c;
		private Palette m_p;
		private float m_s = 1f;

		/// <summary>Felder, die einen eigenen Rahmen brauchen.</summary>
		public static bool Wants(Control c)
		{
			RichTextBox rtb = (c as RichTextBox);
			if(rtb != null) return (rtb.BorderStyle != BorderStyle.None);
			TextBox tb = (c as TextBox);
			if(tb != null) return (tb.BorderStyle != BorderStyle.None);
			return (c is DateTimePicker);
		}

		public EditFramePainter(Control c)
		{
			m_c = c;
			c.HandleCreated += OnHandleCreated;
			c.HandleDestroyed += OnHandleDestroyed;
			if(c.IsHandleCreated && (this.Handle == IntPtr.Zero)) AssignHandle(c.Handle);
		}

		public void Update(Palette p, float scale)
		{
			m_p = p;
			m_s = scale;
			SetMargins();
			Redraw();
		}

		/// <summary>Text nicht direkt am Rahmen: links und rechts je 4 px (skaliert) Innenabstand.</summary>
		private void SetMargins()
		{
			if(!(m_c is TextBox) || !m_c.IsHandleCreated) return;
			int px = (int)Math.Round(4 * m_s);
			SendMessage(m_c.Handle, EM_SETMARGINS, new IntPtr(EC_LEFTMARGIN | EC_RIGHTMARGIN),
				new IntPtr((px & 0xFFFF) | ((px & 0xFFFF) << 16)));
		}

		public void Detach()
		{
			m_c.HandleCreated -= OnHandleCreated;
			m_c.HandleDestroyed -= OnHandleDestroyed;
			IntPtr h = this.Handle;
			if(h != IntPtr.Zero)
			{
				ReleaseHandle();
				RedrawWindow(h, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
			}
		}

		private void OnHandleCreated(object sender, EventArgs e)
		{
			if(this.Handle == IntPtr.Zero) AssignHandle(m_c.Handle);
			SetMargins();
			Redraw();
		}

		private void OnHandleDestroyed(object sender, EventArgs e)
		{
			if(this.Handle != IntPtr.Zero) ReleaseHandle();
		}

		private void Redraw()
		{
			if(this.Handle != IntPtr.Zero)
				RedrawWindow(this.Handle, IntPtr.Zero, IntPtr.Zero, RDW_FRAME | RDW_INVALIDATE);
		}

		private const int WM_MOUSEMOVE = 0x0200, WM_MOUSEHOVER = 0x02A1, WM_MOUSELEAVE = 0x02A3;
		private const int WM_NCMOUSEMOVE = 0x00A0, WM_NCMOUSELEAVE = 0x02A2;
		private const int GWL_STYLE = -16;
		private const int WS_HSCROLL = 0x00100000, WS_VSCROLL = 0x00200000;

		[DllImport("user32.dll")]
		private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

		/// <summary>Rahmen ohne Bildlaufleisten (einzeilige Felder): Der Nicht-Client-Bereich ist nur der
		/// Rahmen, den das Plugin ganz selbst zeichnen kann.</summary>
		private bool OnlyBorderInNc()
		{
			if(!(m_c is TextBox) || (m_p == null)) return false;
			int st = GetWindowLong(this.Handle, GWL_STYLE);
			return ((st & (WS_HSCROLL | WS_VSCROLL)) == 0) && HasNcBorder();
		}

		protected override void WndProc(ref Message m)
		{
			// Windows 11 hebt den Rahmen eines Eingabefelds beim Überfahren mit der Maus selbst hervor
			// und zeichnet ihn dafür neu; danach übermalte das Plugin ihn – das Feld flackerte
			// (Issue #14). Bei Feldern ohne Bildlaufleisten zeichnet das Plugin den Rahmen allein.
			if((m.Msg == WM_NCPAINT) && (this.Handle != IntPtr.Zero))
			{
				bool own = false;
				try { own = OnlyBorderInNc(); }
				catch(Exception ex) { FluentThemeExt.Report(ex); }
				if(own)
				{
					try { Paint(); }
					catch(Exception ex) { FluentThemeExt.Report(ex); }
					m.Result = IntPtr.Zero;
					return;
				}
				// Felder mit Bildlaufleisten (z. B. Kommentare): Windows nur noch die Bildlaufleisten
				// zeichnen lassen (Bereich ohne den Rand), den Rand malt danach allein das Plugin.
				// Sonst war kurz der Rahmen von Windows zu sehen.
				IntPtr rgn = IntPtr.Zero;
				try { rgn = InnerNcRegion(); }
				catch(Exception ex) { FluentThemeExt.Report(ex); }
				if(rgn != IntPtr.Zero)
				{
					IntPtr old = m.WParam;
					m.WParam = rgn;
					try { base.WndProc(ref m); }
					finally { m.WParam = old; FreeRegion(rgn); }
					try { Paint(); }
					catch(Exception ex) { FluentThemeExt.Report(ex); }
					return;
				}
			}
			// Datumsfeld: ganz in einem Bild zeichnen (Inhalt von Windows plus eigener Rand, Knopf,
			// Datum) und in einem Schritt übertragen. Sonst zeichnete Windows beim Überfahren erst
			// seinen Stand und das Plugin danach darüber – das Feld flackerte (Issue #14).
			if((m.Msg == WM_PAINT) && (m_c is DateTimePicker) && (m_p != null) && (m.WParam == IntPtr.Zero))
			{
				bool ok = false;
				try { ok = Paint(true); }
				catch(Exception ex) { FluentThemeExt.Report(ex); }
				if(ok) { m.Result = IntPtr.Zero; return; }
			}
			base.WndProc(ref m);
			try
			{
				// Das Datumsfeld zeichnet seinen Rahmen selbst im Inhalt (ohne Nicht-Client-Rand) –
				// dort nach jedem Neuzeichnen darüber malen
				if((m.Msg == WM_NCPAINT) || ((m.Msg == WM_PAINT) && !HasNcBorder())) Paint();
				// Windows zeichnet den Rahmen beim Überfahren mit der Maus direkt (ohne WM_NCPAINT) und
				// beim Verlassen wieder – danach sofort den eigenen Rahmen darüber, sonst fehlt er,
				// solange die Maus über dem Feld steht (Issue #14)
				else if((m.Msg == WM_MOUSEMOVE) || (m.Msg == WM_MOUSELEAVE) || (m.Msg == WM_NCMOUSEMOVE) ||
					(m.Msg == WM_NCMOUSELEAVE) || (m.Msg == WM_MOUSEHOVER)) Paint();
				else if((m.Msg == WM_SETFOCUS) || (m.Msg == WM_KILLFOCUS) || (m.Msg == WM_ENABLE)) Redraw();
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		/// <summary>Bereich des Aufklapp-Knopfs im Datumsfeld (Fenster- = Client-Koordinaten,
		/// weil das Datumsfeld keinen Nicht-Client-Rand hat).</summary>
		private Rectangle DtpButton(int w)
		{
			try
			{
				DATETIMEPICKERINFO info = new DATETIMEPICKERINFO();
				info.cbSize = Marshal.SizeOf(typeof(DATETIMEPICKERINFO));
				SendDtpInfo(this.Handle, DTM_GETDATETIMEPICKERINFO, IntPtr.Zero, ref info);
				RECT r = info.rcButton;
				if((r.Right > r.Left) && (r.Bottom > r.Top))
					return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			int bw = GetSystemMetrics(SM_CXVSCROLL);
			return new Rectangle(w - bw - 2, 0, bw, 1);
		}

		[DllImport("gdi32.dll")]
		private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

		[DllImport("gdi32.dll")]
		private static extern bool DeleteObject(IntPtr hObject);

		[DllImport("gdi32.dll")]
		private static extern int GetObjectType(IntPtr h);

		private const int OBJ_REGION = 8;

		[DllImport("gdi32.dll")]
		private static extern int SelectClipRgn(IntPtr hdc, IntPtr hrgn);

		[DllImport("gdi32.dll")]
		private static extern int GetPixel(IntPtr hdc, int x, int y);

		/// <summary>Region nach WM_NCPAINT freigeben. Windows kann sie beim Zeichnen übernommen und
		/// selbst gelöscht haben (GetDCEx mit DCX_INTERSECTRGN) – dann nicht noch einmal löschen.</summary>
		private static void FreeRegion(IntPtr rgn)
		{
			try { if(GetObjectType(rgn) == OBJ_REGION) DeleteObject(rgn); }
			catch(Exception) { }
		}

		/// <summary>Bereich innerhalb des Randes (Bildschirmkoordinaten) für Eingabefelder mit Rand,
		/// sonst IntPtr.Zero. Gleiche Randbreite wie in Paint.</summary>
		private IntPtr InnerNcRegion()
		{
			if((m_p == null) || (m_c is DateTimePicker) || !HasNcBorder()) return IntPtr.Zero;
			RECT wr, cr;
			if(!GetWindowRect(this.Handle, out wr) || !GetClientRect(this.Handle, out cr)) return IntPtr.Zero;
			int h = wr.Bottom - wr.Top, w = wr.Right - wr.Left;
			int nc = (h - (cr.Bottom - cr.Top)) / 2;
			int by = ((nc >= 1) ? Math.Min(nc, Math.Max(1, GetSystemMetrics(SM_CYEDGE))) :
				Math.Max(1, GetSystemMetrics(SM_CYEDGE)));
			int bx = by;
			if((w <= 2 * bx) || (h <= 2 * by)) return IntPtr.Zero;
			return CreateRectRgn(wr.Left + bx, wr.Top + by, wr.Right - bx, wr.Bottom - by);
		}

		private bool HasNcBorder()
		{
			RECT wr, cr;
			if(!GetWindowRect(this.Handle, out wr) || !GetClientRect(this.Handle, out cr)) return true;
			return ((wr.Bottom - wr.Top) - (cr.Bottom - cr.Top) >= 2);
		}

		/// <summary>Rand eines Eingabefelds (ohne Inhalt) auf eine Fläche der Größe w × h.</summary>
		private void PaintFrame(Graphics g, Palette p, int w, int h, int by)
		{
			Rectangle all = new Rectangle(0, 0, w, h);
			Color outside = ((m_c.Parent != null) ? m_c.Parent.BackColor : p.Bg);
			using(SolidBrush b = new SolidBrush(outside)) { g.FillRectangle(b, all); }
			int rad = Math.Min(4, by + 2);
			Gfx.Fill(g, all, rad, m_c.BackColor);
			Gfx.Stroke(g, all, rad, p.Border);
			bool focus = m_c.ContainsFocus;
			Color line = (focus ? p.Accent : Palette.Blend(p.Border, p.Sub, 0.55));
			int lh = (focus ? Math.Min(2, by) : 1);
			using(SolidBrush b = new SolidBrush(line))
				g.FillRectangle(b, rad, h - lh, w - 2 * rad, lh);
		}

		/// <param name="withClient">Nur Datumsfeld bei WM_PAINT: auch den Inhalt von Windows in das Bild
		/// holen (WM_PRINTCLIENT) und alles in einem Schritt übertragen. false, wenn das nicht ging.</param>
		private bool Paint(bool withClient = false)
		{
			Palette p = m_p;
			if((p == null) || (this.Handle == IntPtr.Zero)) return false;
			RECT wr, cr;
			if(!GetWindowRect(this.Handle, out wr) || !GetClientRect(this.Handle, out cr)) return false;
			int w = wr.Right - wr.Left, h = wr.Bottom - wr.Top;
			// Randbreite: tatsächlicher Nicht-Client-Rand (1 px bei FixedSingle, 2 px bei Fixed3D);
			// ohne Rand (Datumsfeld) wird über den Inhalt gemalt
			int nc = (h - (cr.Bottom - cr.Top)) / 2;
			int by = ((nc >= 1) ? Math.Min(nc, Math.Max(1, GetSystemMetrics(SM_CYEDGE))) :
				Math.Max(1, GetSystemMetrics(SM_CYEDGE)));
			int bx = by;
			if((w <= 2 * bx) || (h <= 2 * by)) return false;

			IntPtr hdc = GetWindowDC(this.Handle);
			if(hdc == IntPtr.Zero) return false;
			if(!(m_c is DateTimePicker))
			{
				// Eingabefelder: Rand erst in ein Bild zeichnen und dann in einem Schritt übertragen.
				// Direkt gezeichnet (Hintergrund, Fläche, Rahmen, Linie nacheinander) war beim
				// Überfahren mit der Maus kurz ein Zwischenstand zu sehen (Issue #14).
				try
				{
					using(Bitmap bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
					{
						using(Graphics gd = Graphics.FromHdc(hdc)) { bmp.SetResolution(gd.DpiX, gd.DpiY); }
						using(Graphics gb = Graphics.FromImage(bmp))
						{
							PaintFrame(gb, p, w, h, by);
						}
						using(Graphics g = Graphics.FromHdc(hdc))
						{
							g.SetClip(new Rectangle(bx, by, w - 2 * bx, h - 2 * by), CombineMode.Exclude);
							g.DrawImage(bmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
						}
					}
				}
				finally { ReleaseDC(this.Handle, hdc); }
				return true;
			}
			// Datumsfeld: ebenfalls erst in ein Bild zeichnen und in einem Schritt übertragen – nur
			// Rand, Knopf und (ohne Fokus) der Datumstext, der übrige Inhalt bleibt von Windows
			Region blit = new Region(new Rectangle(0, 0, w, h));
			blit.Exclude(new Rectangle(bx, by, w - 2 * bx, h - 2 * by));
			// Puffer mit echtem Gerätekontext, kein Bitmap: In ein Bitmap zeichnet TextRenderer über
			// eine Zwischenfläche ohne den Hintergrund, die Kanten des Datums waren dadurch nicht
			// geglättet und der Text sah doppelt gezeichnet aus (1.77 bis 1.82)
			BufferedGraphicsContext ctx = new BufferedGraphicsContext();
			BufferedGraphics buf = null;
			try
			{
				ctx.MaximumBuffer = new Size(w + 1, h + 1);
				buf = ctx.Allocate(hdc, new Rectangle(0, 0, w, h));
				Graphics g = buf.Graphics;
				if(withClient)
				{
					// Inhalt von Windows (Datum, Markierung bei Fokus) zuerst ins Bild. Erkennungsfarbe
					// vorher: Zeichnet das Feld nichts hinein, auf den bisherigen Weg zurückfallen.
					Color mark = Color.FromArgb(255, 1, 254, 3);
					g.Clear(mark);
					bool empty;
					IntPtr mdc = g.GetHdc();
					try
					{
						int before = GetPixel(mdc, w / 2, h / 2);
						SendMessage(this.Handle, WM_PRINTCLIENT, mdc, new IntPtr(PRF_CLIENT | PRF_ERASEBKGND));
						empty = (GetPixel(mdc, w / 2, h / 2) == before);
					}
					finally { g.ReleaseHdc(mdc); }
					if(empty) return false;
				}
				{
					// Nur den Rand bemalen, Inhalt und Scrollleisten bleiben unberührt
					g.SetClip(new Rectangle(bx, by, w - 2 * bx, h - 2 * by), CombineMode.Exclude);
					Rectangle all = new Rectangle(0, 0, w, h);
					Color outside = ((m_c.Parent != null) ? m_c.Parent.BackColor : p.Bg);
					using(SolidBrush b = new SolidBrush(outside)) { g.FillRectangle(b, all); }

					int rad = Math.Min(4, bx + 2);
					Color fill = ((m_c is DateTimePicker) ? DialogStyler.FieldBg(p) : m_c.BackColor);
					Gfx.Fill(g, all, rad, fill);
					Gfx.Stroke(g, all, rad, p.Border);

					// Untere Linie wie bei den einzeiligen Feldern, bei Fokus in Akzentfarbe
					bool focus = m_c.ContainsFocus;
					Color line = (focus ? p.Accent : Palette.Blend(p.Border, p.Sub, 0.55));
					int lh = (focus ? Math.Min(2, by) : 1);
					using(SolidBrush b = new SolidBrush(line))
						g.FillRectangle(b, rad, h - lh, w - 2 * rad, lh);

					// Datumsfeld: statt des alten Kalender-Knopfs ein feiner Pfeil wie im Suchfeld
					DateTimePicker dtp = (m_c as DateTimePicker);
					if((dtp != null) && !dtp.ShowUpDown)
					{
						g.ResetClip();
						Rectangle btn = DtpButton(w);
						if(!btn.IsEmpty)
						{
							float s = g.DpiX / 96f;
							Rectangle rb = Rectangle.FromLTRB(Math.Max(bx, btn.Left), by, w - bx, h - by - 1);
							using(SolidBrush b = new SolidBrush(fill)) { g.FillRectangle(b, rb); }
							blit.Union(rb);

							// Datum selbst zeichnen: Feldfarbe statt Weiß und Abstand zum Rand. Während
							// der Eingabe (Fokus) bleibt Windows' Darstellung mit markiertem Teil.
							if(!focus)
							{
								Rectangle rt = Rectangle.FromLTRB(bx, by, rb.Left, h - by - 1);
								using(SolidBrush b = new SolidBrush(fill)) { g.FillRectangle(b, rt); }
								blit.Union(rt);
								rt = Rectangle.FromLTRB(rt.Left + (int)Math.Round(4 * s), rt.Top, rt.Right, rt.Bottom);
								TextRenderer.DrawText(g, dtp.Text, dtp.Font, rt, dtp.Enabled ? p.Text : p.Sub,
									TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
									TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
							}
							Gfx.Chevron(g, rb.Left + rb.Width / 2f, by + (h - 2 * by) / 2f, 7f * s, false,
								m_c.Enabled ? p.Sub : Palette.Blend(p.Sub, fill, 0.5), Math.Max(1f, 1.1f * s));
						}
					}
				}
				// In einem Schritt übertragen; ohne Windows-Inhalt nur die selbst gezeichneten Teile
				if(withClient) buf.Render(hdc);
				else
				{
					IntPtr rgn = IntPtr.Zero;
					try
					{
						rgn = blit.GetHrgn(g);
						SelectClipRgn(hdc, rgn);
						buf.Render(hdc);
					}
					finally
					{
						SelectClipRgn(hdc, IntPtr.Zero);
						if(rgn != IntPtr.Zero) DeleteObject(rgn);
					}
				}
			}
			finally
			{
				if(buf != null) buf.Dispose();
				ctx.Dispose();
				blit.Dispose();
				ReleaseDC(this.Handle, hdc);
			}
			if(withClient) ValidateRect(this.Handle, IntPtr.Zero);
			return true;
		}
	}
}
