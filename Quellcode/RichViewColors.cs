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
	/// <summary>Färbt die klassische Detailansicht von KeePass (m_richEntryView, Issue #11).
	/// KeePass schreibt den Text bei jedem Eintragswechsel als RTF ohne Farbe neu; Windows zeichnet
	/// ihn dann in der Standardfarbe (schwarz). Danach markiert KeePass die Links (CFE_LINK), ebenfalls
	/// ohne Farbe. Nach jeder Änderung (TextChanged, verzögert per BeginInvoke, damit die Links schon
	/// gesetzt sind) wird der ganze Text in der Textfarbe und jeder Link in der Linkfarbe gefärbt.
	/// Auswahl und Bildlaufposition bleiben erhalten, gezeichnet wird erst am Ende.</summary>
	internal sealed class RichViewColors : IDisposable
	{
		private readonly RichTextBox m_rtb;
		private Color m_text = SystemColors.WindowText;
		private Color m_link = SystemColors.HotTrack;
		private bool m_pending;
		private bool m_working;
		// nach Dispose (Plugin beendet bzw. abgeschaltet): ein schon eingeplanter Aufruf färbt nicht mehr
		private bool m_disposed;

		public RichViewColors(RichTextBox rtb)
		{
			m_rtb = rtb;
			m_rtb.TextChanged += OnChanged;
			m_rtb.HandleCreated += OnChanged;
			m_rtb.VisibleChanged += OnChanged;
		}

		public void Dispose()
		{
			m_disposed = true;
			m_rtb.TextChanged -= OnChanged;
			m_rtb.HandleCreated -= OnChanged;
			m_rtb.VisibleChanged -= OnChanged;
		}

		public void SetColors(Color text, Color link)
		{
			m_text = text;
			m_link = link;
			Schedule();
		}

		private void OnChanged(object sender, EventArgs e)
		{
			if(!m_working) Schedule();
		}

		private void Schedule()
		{
			if(m_disposed || m_pending || m_rtb.IsDisposed || !m_rtb.IsHandleCreated) return;
			m_pending = true;
			try { m_rtb.BeginInvoke(new MethodInvoker(Apply)); }
			catch(Exception) { m_pending = false; }
		}

		private void Apply()
		{
			m_pending = false;
			if(m_disposed || m_rtb.IsDisposed || !m_rtb.IsHandleCreated) return;
			IntPtr h = m_rtb.Handle;
			m_working = true;
			CHARRANGE oldSel = new CHARRANGE();
			POINT oldScroll = new POINT();
			SendMessage(h, EM_EXGETSEL, IntPtr.Zero, ref oldSel);
			SendMessage(h, EM_GETSCROLLPOS, IntPtr.Zero, ref oldScroll);
			SendMessage(h, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
			try
			{
				// ganzer Text: Textfarbe (löscht die automatische Farbe)
				CHARFORMAT2 cf = NewFormat();
				cf.dwMask = CFM_COLOR;
				cf.crTextColor = ColorTranslator.ToWin32(m_text);
				SendMessage(h, EM_SETCHARFORMAT, new IntPtr(SCF_ALL), ref cf);

				// Links: Abschnitte gleicher Link-Eigenschaft suchen und färben
				int len = TextLength(h);
				int pos = 0;
				while(pos < len)
				{
					bool link = IsUniform(h, pos, pos + 1, true);
					int end = RunEnd(h, pos, len, link);
					if(link) SetColor(h, pos, end, m_link);
					pos = Math.Max(end, pos + 1);
				}
			}
			catch(Exception ex) { FluentThemeExt.Report(ex); }
			finally
			{
				SendMessage(h, EM_EXSETSEL, IntPtr.Zero, ref oldSel);
				SendMessage(h, EM_SETSCROLLPOS, IntPtr.Zero, ref oldScroll);
				SendMessage(h, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
				m_rtb.Invalidate();
				m_working = false;
			}
		}

		/// <summary>Ende des Abschnitts ab pos, in dem alle Zeichen dieselbe Link-Eigenschaft haben
		/// (erst verdoppeln, dann halbieren: wenige Abfragen auch bei langen Notizen).</summary>
		private static int RunEnd(IntPtr h, int pos, int len, bool link)
		{
			int good = pos + 1, bad = -1, step = 2;
			while(bad < 0)
			{
				int e = Math.Min(pos + step, len);
				if(e <= good) return good;
				if(IsUniform(h, pos, e, link)) { good = e; if(e >= len) return len; step *= 2; }
				else bad = e;
			}
			while(bad - good > 1)
			{
				int m = good + (bad - good) / 2;
				if(IsUniform(h, pos, m, link)) good = m;
				else bad = m;
			}
			return good;
		}

		/// <summary>Haben alle Zeichen von a bis b dieselbe Link-Eigenschaft (link)? Bei b = a + 1
		/// und link = true: ist das Zeichen ein Link?</summary>
		private static bool IsUniform(IntPtr h, int a, int b, bool link)
		{
			CHARRANGE r = new CHARRANGE();
			r.cpMin = a;
			r.cpMax = b;
			SendMessage(h, EM_EXSETSEL, IntPtr.Zero, ref r);
			CHARFORMAT2 cf = NewFormat();
			SendMessage(h, EM_GETCHARFORMAT, new IntPtr(SCF_SELECTION), ref cf);
			if((cf.dwMask & CFM_LINK) == 0) return false; // gemischt
			return (((cf.dwEffects & CFE_LINK) != 0) == link);
		}

		private static void SetColor(IntPtr h, int a, int b, Color c)
		{
			CHARRANGE r = new CHARRANGE();
			r.cpMin = a;
			r.cpMax = b;
			SendMessage(h, EM_EXSETSEL, IntPtr.Zero, ref r);
			CHARFORMAT2 cf = NewFormat();
			cf.dwMask = CFM_COLOR;
			cf.crTextColor = ColorTranslator.ToWin32(c);
			SendMessage(h, EM_SETCHARFORMAT, new IntPtr(SCF_SELECTION), ref cf);
		}

		private static int TextLength(IntPtr h)
		{
			GETTEXTLENGTHEX g = new GETTEXTLENGTHEX();
			g.flags = GTL_PRECISE | GTL_NUMCHARS; // ohne GTL_USECRLF: Positionen wie bei EM_EXSETSEL
			g.codepage = 1200;
			return SendMessage(h, EM_GETTEXTLENGTHEX, ref g, IntPtr.Zero).ToInt32();
		}

		private static CHARFORMAT2 NewFormat()
		{
			CHARFORMAT2 cf = new CHARFORMAT2();
			cf.cbSize = (uint)Marshal.SizeOf(typeof(CHARFORMAT2));
			cf.szFaceName = string.Empty;
			return cf;
		}

		private const int WM_SETREDRAW = 0x000B;
		private const int WM_USER = 0x0400;
		private const int EM_EXGETSEL = WM_USER + 52;
		private const int EM_EXSETSEL = WM_USER + 55;
		private const int EM_GETCHARFORMAT = WM_USER + 58;
		private const int EM_SETCHARFORMAT = WM_USER + 68;
		private const int EM_GETTEXTLENGTHEX = WM_USER + 95;
		private const int EM_GETSCROLLPOS = WM_USER + 221;
		private const int EM_SETSCROLLPOS = WM_USER + 222;
		private const int SCF_SELECTION = 0x0001;
		private const int SCF_ALL = 0x0004;
		private const uint CFM_LINK = 0x00000020;
		private const uint CFE_LINK = 0x00000020;
		private const uint CFM_COLOR = 0x40000000;
		private const uint GTL_PRECISE = 2;
		private const uint GTL_NUMCHARS = 8;

		[StructLayout(LayoutKind.Sequential)]
		private struct CHARRANGE
		{
			public int cpMin;
			public int cpMax;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct POINT
		{
			public int x;
			public int y;
		}

		[StructLayout(LayoutKind.Sequential)]
		private struct GETTEXTLENGTHEX
		{
			public uint flags;
			public uint codepage;
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct CHARFORMAT2
		{
			public uint cbSize;
			public uint dwMask;
			public uint dwEffects;
			public int yHeight;
			public int yOffset;
			public int crTextColor;
			public byte bCharSet;
			public byte bPitchAndFamily;
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
			public string szFaceName;
			public ushort wWeight;
			public short sSpacing;
			public int crBackColor;
			public int lcid;
			public uint dwReserved;
			public short sStyle;
			public short wKerning;
			public byte bUnderlineType;
			public byte bAnimation;
			public byte bRevAuthor;
			public byte bReserved1;
		}

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref CHARRANGE lParam);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref CHARFORMAT2 lParam);

		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		private static extern IntPtr SendMessage(IntPtr hWnd, int msg, ref GETTEXTLENGTHEX wParam, IntPtr lParam);
	}
}
