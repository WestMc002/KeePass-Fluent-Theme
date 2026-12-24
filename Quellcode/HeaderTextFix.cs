// KeePass Fluent Theme – Windows-11-Design für KeePass 2.x
// Copyright (C) 2026 Günther Schoder · https://www.westmc002.de
// Lizenz: GNU General Public License v3.0 oder später (siehe LICENSE)
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FluentTheme
{
	/// <summary>Listen in Dialogen im dunklen Design: Windows schreibt Spaltenköpfe schwarz und
	/// Gruppenüberschriften dunkelblau; ob der Spaltenkopf dabei dunkel oder weiß hinterlegt ist, hängt
	/// von der Windows-Version ab. Deshalb werden Spaltenköpfe (Grund, Schrift, Trennstrich,
	/// Sortierpfeil) und Gruppenüberschriften hier vollständig selbst gezeichnet. Im hellen Design
	/// bleibt alles bei Windows. Listen mit OwnerDraw überlassen das Zeichnen oft doch Windows
	/// (DrawDefault, z. B. die Update-Prüfung mit EarlyUpdateCheck): Dort wird nur übernommen, was die
	/// Liste nicht selbst zeichnet.</summary>
	internal sealed class HeaderTextFix : NativeWindow
	{
		private const int WM_NOTIFY = 0x004E;
		private const int WM_REFLECT_NOTIFY = 0x204E; // von WinForms an die Liste zurückgereichtes WM_NOTIFY
		private const int NM_CUSTOMDRAW = -12;
		private const int CDDS_PREPAINT = 0x00000001;
		private const int CDDS_POSTPAINT = 0x00000002;
		private const int CDDS_ITEMPREPAINT = 0x00010001;
		private const int CDRF_DODEFAULT = 0x00000000;
		private const int CDDS_SUBITEM = 0x00020000;
		private const int CDRF_NEWFONT = 0x00000002;
		private const int CDRF_SKIPDEFAULT = 0x00000004;
		private const int CDRF_NOTIFYPOSTPAINT = 0x00000010;
		private const int CDRF_NOTIFYITEMDRAW = 0x00000020;
		private const int HDM_GETITEMRECT = 0x1207;
		private const int LVCDI_GROUP = 0x0001;
		private const int LVM_GETGROUPRECT = 0x1062;
		private const int LVGGR_HEADER = 1;

		[StructLayout(LayoutKind.Sequential)]
		private struct RECT
		{
			public int Left, Top, Right, Bottom;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct NMHDR
		{
			public IntPtr hwndFrom;
			public UIntPtr idFrom;
			public int code;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct NMCUSTOMDRAW
		{
			public NMHDR hdr;
			public int dwDrawStage;
			public IntPtr hdc;
			public RECT rc;
			public UIntPtr dwItemSpec;
			public uint uItemState;
			public IntPtr lItemlParam;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct NMLVCUSTOMDRAW
		{
			public NMCUSTOMDRAW nmcd;
			public int clrText;
			public int clrTextBk;
			public int iSubItem;
			public int dwItemType;
		}

		[DllImport("user32.dll")]
		private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

		[DllImport("user32.dll")]
		private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendRect(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

		private static PropertyInfo s_groupId;

		private readonly ListView m_lv;
		private bool m_on;
		private bool m_ownHeader;
		private Color m_text = Color.White;
		private Color m_sub = Color.Silver;
		private Color m_back = Color.Black;
		private Color m_line = Color.Gray;

		public HeaderTextFix(ListView lv)
		{
			m_lv = lv;
			m_lv.HandleCreated += OnHandleCreated;
			if(m_lv.IsHandleCreated) AssignHandle(m_lv.Handle);
		}

		/// <summary>Farben setzen; aktiv nur im dunklen Design.</summary>
		public void Update(Color text, Color sub, Color back, Color line, bool dark)
		{
			m_text = text;
			m_sub = sub;
			m_back = back;
			m_line = line;
			m_on = dark;
			try
			{
				IntPtr hdr = NativeMethods.GetListHeader(m_lv);
				if(hdr != IntPtr.Zero) InvalidateRect(hdr, IntPtr.Zero, true);
				if(m_lv.IsHandleCreated) m_lv.Invalidate();
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		public void Detach()
		{
			m_on = false;
			m_lv.HandleCreated -= OnHandleCreated;
			try { if(this.Handle != IntPtr.Zero) ReleaseHandle(); }
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		private void OnHandleCreated(object sender, EventArgs e)
		{
			try
			{
				if(this.Handle == m_lv.Handle) return;
				if(this.Handle != IntPtr.Zero) ReleaseHandle();
				AssignHandle(m_lv.Handle);
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
		}

		protected override void WndProc(ref Message m)
		{
			if(m_on && (m.LParam != IntPtr.Zero) && ((m.Msg == WM_NOTIFY) || (m.Msg == WM_REFLECT_NOTIFY)))
			{
				try
				{
					if((m.Msg == WM_REFLECT_NOTIFY) && GroupHeader(ref m)) return;
					if(m_lv.OwnerDraw)
					{
						if(OwnerDrawn(ref m)) return;
					}
					else if((m.Msg == WM_NOTIFY) && HeaderText(ref m)) return;
				}
				catch(Exception ex) { FluentThemeExt.Report(ex); }
			}
			base.WndProc(ref m);
		}

		/// <summary>Liste mit OwnerDraw: zuerst die Liste selbst fragen; überlässt sie das Zeichnen
		/// Windows, Spaltenkopf bzw. Schriftfarbe wie bei den anderen Listen.</summary>
		private bool OwnerDrawn(ref Message m)
		{
			NMHDR nh = (NMHDR)Marshal.PtrToStructure(m.LParam, typeof(NMHDR));
			if(nh.code != NM_CUSTOMDRAW) return false;

			if(m.Msg == WM_NOTIFY)
			{
				if((nh.hwndFrom == IntPtr.Zero) || (nh.hwndFrom != NativeMethods.GetListHeader(m_lv))) return false;
				NMCUSTOMDRAW cd = (NMCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMCUSTOMDRAW));
				base.WndProc(ref m);
				if(cd.dwDrawStage == CDDS_PREPAINT)
				{
					m_ownHeader = false;
					m.Result = new IntPtr(m.Result.ToInt64() | CDRF_NOTIFYITEMDRAW | CDRF_NOTIFYPOSTPAINT);
				}
				else if(cd.dwDrawStage == CDDS_ITEMPREPAINT)
				{
					if((m.Result.ToInt64() & CDRF_SKIPDEFAULT) != 0) m_ownHeader = true;
					else HeaderText(ref m);
				}
				else if((cd.dwDrawStage == CDDS_POSTPAINT) && !m_ownHeader) HeaderText(ref m);
				return true;
			}

			// Einträge: Beim Überfahren zeichnet Windows die erste Spalte neu, ohne dass Windows Forms die
			// Schriftfarbe setzt – sie wäre schwarz auf dunklem Grund
			base.WndProc(ref m);
			NMLVCUSTOMDRAW lc = (NMLVCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMLVCUSTOMDRAW));
			int stage = lc.nmcd.dwDrawStage;
			if(((stage == CDDS_ITEMPREPAINT) || (stage == (CDDS_ITEMPREPAINT | CDDS_SUBITEM))) &&
				(lc.dwItemType != LVCDI_GROUP) && ((m.Result.ToInt64() & CDRF_SKIPDEFAULT) == 0))
			{
				// Farben, die die Liste selbst gesetzt hat, bleiben, solange sie lesbar sind
				bool unset = ((lc.clrText & unchecked((int)0xFF000000)) != 0); // CLR_DEFAULT, CLR_NONE
				if(unset || (Palette.Contrast(m_back, ColorTranslator.FromWin32(lc.clrText & 0xFFFFFF)) < 2.5))
				{
					lc.clrText = ColorTranslator.ToWin32(m_text);
					Marshal.StructureToPtr(lc, m.LParam, false);
					m.Result = new IntPtr(m.Result.ToInt64() | CDRF_NEWFONT);
				}
			}
			return true;
		}

		/// <summary>Spaltenkopf vollständig selbst zeichnen: Grund, Schrift, Trennstrich und Sortierpfeil.
		/// Die Fläche rechts neben der letzten Spalte wird nach dem Zeichnen von Windows übermalt.</summary>
		private bool HeaderText(ref Message m)
		{
			NMHDR nh = (NMHDR)Marshal.PtrToStructure(m.LParam, typeof(NMHDR));
			if((nh.code != NM_CUSTOMDRAW) || (nh.hwndFrom == IntPtr.Zero)) return false;
			IntPtr hdr = NativeMethods.GetListHeader(m_lv);
			if(nh.hwndFrom != hdr) return false;

			NMCUSTOMDRAW cd = (NMCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMCUSTOMDRAW));
			if(cd.hdc == IntPtr.Zero) return false;
			if(cd.dwDrawStage == CDDS_PREPAINT)
			{
				m.Result = new IntPtr(CDRF_NOTIFYITEMDRAW | CDRF_NOTIFYPOSTPAINT);
				return true;
			}
			if(cd.dwDrawStage == CDDS_ITEMPREPAINT)
			{
				int index = (int)cd.dwItemSpec.ToUInt32();
				Rectangle rc = Rectangle.FromLTRB(cd.rc.Left, cd.rc.Top, cd.rc.Right, cd.rc.Bottom);
				if((rc.Width <= 0) || (rc.Height <= 0)) return false;
				ColumnHeader ch = (((index >= 0) && (index < m_lv.Columns.Count)) ? m_lv.Columns[index] : null);
				string text = ((ch != null) ? ch.Text : string.Empty);
				HorizontalAlignment al = ((ch != null) ? ch.TextAlign : HorizontalAlignment.Left);

				using(Graphics g = Graphics.FromHdc(cd.hdc))
				{
					float k = g.DpiX / 96f;
					int pad = (int)Math.Round(6 * k);
					using(SolidBrush b = new SolidBrush(m_back)) { g.FillRectangle(b, rc); }
					using(Pen pen = new Pen(m_line))
					{
						int inset = (int)Math.Round(4 * k);
						g.DrawLine(pen, rc.Right - 1, rc.Top + inset, rc.Right - 1, rc.Bottom - 1 - inset);
						g.DrawLine(pen, rc.Left, rc.Bottom - 1, rc.Right, rc.Bottom - 1);
					}

					int sort = NativeMethods.GetHeaderSort(hdr, index);
					int arrow = ((sort != 0) ? (int)Math.Round(14 * k) : 0);
					// Text an derselben Stelle wie bei Windows (bündig mit dem Text der Einträge darunter)
					int tpad = (int)Math.Round(4 * k);
					Rectangle tr = Rectangle.FromLTRB(rc.Left + tpad, rc.Top, Math.Max(rc.Left + tpad, rc.Right - tpad - arrow), rc.Bottom - 1);
					TextFormatFlags tf = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
						TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
					if(al == HorizontalAlignment.Right) tf |= TextFormatFlags.Right;
					else if(al == HorizontalAlignment.Center) tf |= TextFormatFlags.HorizontalCenter;
					TextRenderer.DrawText(g, text, m_lv.Font, tr, m_text, tf);
					if(sort != 0)
						Gfx.Chevron(g, rc.Right - pad - arrow / 2f, rc.Top + rc.Height / 2f, 7f * k, sort > 0, m_sub,
							Math.Max(1f, 1.2f * k));
				}
				m.Result = new IntPtr(CDRF_SKIPDEFAULT);
				return true;
			}
			if(cd.dwDrawStage == CDDS_POSTPAINT)
			{
				// Rest rechts neben der letzten Spalte
				RECT all;
				if(!GetClientRect(hdr, out all)) return false;
				int right = 0;
				for(int i = 0; i < m_lv.Columns.Count; ++i)
				{
					RECT ir = new RECT();
					if(SendRect(hdr, HDM_GETITEMRECT, new IntPtr(i), ref ir) != IntPtr.Zero) right = Math.Max(right, ir.Right);
				}
				if(right < all.Right)
				{
					using(Graphics g = Graphics.FromHdc(cd.hdc))
					{
						using(SolidBrush b = new SolidBrush(m_back)) { g.FillRectangle(b, right, all.Top, all.Right - right, all.Bottom - all.Top); }
						using(Pen pen = new Pen(m_line)) { g.DrawLine(pen, right, all.Bottom - 1, all.Right, all.Bottom - 1); }
					}
				}
				m.Result = new IntPtr(CDRF_DODEFAULT);
				return true;
			}
			return false;
		}

		/// <summary>Gruppenüberschrift (z. B. in den Optionen) selbst zeichnen statt im Windows-Blau.</summary>
		private bool GroupHeader(ref Message m)
		{
			NMHDR nh = (NMHDR)Marshal.PtrToStructure(m.LParam, typeof(NMHDR));
			if(nh.code != NM_CUSTOMDRAW) return false;
			NMLVCUSTOMDRAW cd = (NMLVCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMLVCUSTOMDRAW));
			if((cd.nmcd.dwDrawStage != CDDS_PREPAINT) || (cd.dwItemType != LVCDI_GROUP)) return false;

			int id = (int)cd.nmcd.dwItemSpec.ToUInt32();
			RECT r = new RECT();
			r.Top = LVGGR_HEADER;
			if(SendRect(m_lv.Handle, LVM_GETGROUPRECT, new IntPtr(id), ref r) == IntPtr.Zero) return false;
			Rectangle rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
			if((rc.Width <= 0) || (rc.Height <= 0) || (cd.nmcd.hdc == IntPtr.Zero)) return false;

			string text = GroupText(id);
			using(Graphics g = Graphics.FromHdc(cd.nmcd.hdc))
			{
				using(SolidBrush b = new SolidBrush(m_back)) { g.FillRectangle(b, rc); }
				Font f;
				try { f = new Font("Segoe UI Semibold", m_lv.Font.SizeInPoints); }
				catch(ArgumentException) { f = new Font(m_lv.Font, FontStyle.Bold); }
				using(f)
				{
					int pad = (int)Math.Round(6 * g.DpiX / 96f);
					Rectangle tr = Rectangle.FromLTRB(rc.Left + pad, rc.Top, rc.Right - pad, rc.Bottom);
					TextRenderer.DrawText(g, text, f, tr, m_sub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
						TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
				}
			}
			m.Result = new IntPtr(CDRF_SKIPDEFAULT);
			return true;
		}

		/// <summary>Text der Gruppe mit der Windows-ID (WinForms führt die ID intern).</summary>
		private string GroupText(int id)
		{
			if(s_groupId == null)
				s_groupId = typeof(ListViewGroup).GetProperty("ID", BindingFlags.Instance | BindingFlags.NonPublic);
			foreach(ListViewGroup grp in m_lv.Groups)
			{
				if((s_groupId != null) && (Convert.ToInt32(s_groupId.GetValue(grp, null)) == id)) return grp.Header;
			}
			return string.Empty;
		}
	}
}
