using System.Drawing.Drawing2D;

namespace SerwisNapraw
{
	public class SeriaDanych
	{
		public string Nazwa { get; set; } = "";
		public bool CzyAktywna { get; set; }
		public Color Kolor { get; set; }
		public string KluczKategorii { get; set; } = "";
	}

	/// <summary>Wykres słupkowy zleceń w miesiącach roku. Liczby bierze z ZarzadzanieSerwisem.DajDaneWykresu.</summary>
	public class Wykres
	{
		private static readonly Color[] Kolory =
		{
			Color.Blue, Color.Green, Color.Orange, Color.Red, Color.Purple, Color.Brown,
			Color.Teal, Color.Magenta, Color.Olive, Color.Navy, Color.Maroon, Color.DarkCyan
		};
		private static readonly string[] Miesiace = { "Sty", "Lut", "Mar", "Kwi", "Maj", "Cze", "Lip", "Sie", "Wrz", "Paź", "Lis", "Gru" };

		private readonly ZarzadzanieSerwisem serwis;

		public List<SeriaDanych> Serie { get; } = new();

		public Wykres(ZarzadzanieSerwisem serwis)
		{
			this.serwis = serwis;

			var kategorie = new List<(string Nazwa, string Klucz)> { ("Nowe zlecenia", "Nowe"), ("Zakończone (ogółem)", "Zakończone") };
			kategorie.AddRange(serwis.DajTypySprzetu().Select(t => (t, t)));
			kategorie.AddRange(serwis.DajSerwisantow().Select(s => ("Zakończone: " + s.Imie, "Serwisant:" + s.Imie)));

			for (int i = 0; i < kategorie.Count; i++)
			{
				Serie.Add(new SeriaDanych
				{
					Nazwa = kategorie[i].Nazwa,
					KluczKategorii = kategorie[i].Klucz,
					Kolor = Kolory[i % Kolory.Length],
					CzyAktywna = i == 0
				});
			}
		}

		public Bitmap GenerujObraz(int szerokosc, int wysokosc, int rok)
		{
			var bmp = new Bitmap(szerokosc, wysokosc);
			using (var g = Graphics.FromImage(bmp)) Rysuj(g, new Rectangle(0, 0, szerokosc, wysokosc), rok);
			return bmp;
		}

		public void Rysuj(Graphics g, Rectangle obszar, int rok)
		{
			var dane = Serie.Where(s => s.CzyAktywna).ToDictionary(s => s, s => serwis.DajDaneWykresu(rok, s.KluczKategorii));

			g.Clear(Color.White);
			g.SmoothingMode = SmoothingMode.AntiAlias;

			// Skala osi Y: zaokrąglenie maksimum w górę do kroku i jeden krok zapasu.
			int max = dane.Values.SelectMany(d => d.Values).DefaultIfEmpty(0).Max();
			int krok = max > 500 ? 100 : max > 200 ? 50 : max > 100 ? 20 : 10;
			int reszta = max % krok;
			if (reszta != 0 || max == 0) max += krok - reszta;
			max += krok;

			const int mL = 50, mR = 20, mT = 40, mB = 100;
			int plotW = obszar.Width - mL - mR;
			int plotH = obszar.Height - mT - mB;
			int osY = obszar.Height - mB;
			float szerMiesiaca = (float)plotW / 12;

			g.FillRectangle(Brushes.WhiteSmoke, mL, mT, plotW, plotH);
			g.DrawLine(Pens.Black, mL, mT, mL, osY);
			g.DrawLine(Pens.Black, mL, osY, mL + plotW, osY);

			using (var f = new Font("Segoe UI", 8))
			{
				int ileKrokow = max / krok;
				for (int i = 0; i <= ileKrokow; i++)
				{
					float posY = osY - i * ((float)plotH / ileKrokow);
					g.DrawLine(Pens.LightGray, mL, posY, mL + plotW, posY);
					string lbl = (i * krok).ToString();
					SizeF s = g.MeasureString(lbl, f);
					g.DrawString(lbl, f, Brushes.Black, mL - s.Width - 5, posY - s.Height / 2);
				}

				for (int i = 0; i < 12; i++)
				{
					SizeF s = g.MeasureString(Miesiace[i], f);
					g.DrawString(Miesiace[i], f, Brushes.Black, mL + i * szerMiesiaca + szerMiesiaca / 2 - s.Width / 2, osY + 5);
				}
			}

			if (dane.Count > 0)
			{
				float przerwa = szerMiesiaca * 0.2f;
				float szerSlupka = (szerMiesiaca - przerwa) / dane.Count;
				using var obrys = new Pen(Color.FromArgb(100, 0, 0, 0));

				int idx = 0;
				foreach (var (seria, wartosci) in dane)
				{
					using var pedzel = new SolidBrush(seria.Kolor);
					for (int m = 1; m <= 12; m++)
					{
						if (wartosci[m] <= 0) continue;
						float h = (float)wartosci[m] / max * plotH;
						float x = mL + (m - 1) * szerMiesiaca + przerwa / 2 + idx * szerSlupka;
						g.FillRectangle(pedzel, x, osY - h, szerSlupka, h);
						g.DrawRectangle(obrys, x, osY - h, szerSlupka, h);
					}
					idx++;
				}
			}

			RysujLegende(g, dane.Keys, mL, osY + 30, obszar.Width - mR);
		}

		private static void RysujLegende(Graphics g, IEnumerable<SeriaDanych> serie, int x, int y, int maxX)
		{
			using var f = new Font("Segoe UI", 9, FontStyle.Bold);
			int cx = x, cy = y;

			foreach (var s in serie)
			{
				int w = 12 + (int)g.MeasureString(s.Nazwa, f).Width + 15;
				if (cx + w > maxX) { cx = x; cy += 20; }

				using (var b = new SolidBrush(s.Kolor)) g.FillRectangle(b, cx, cy, 10, 10);
				g.DrawRectangle(Pens.Black, cx, cy, 10, 10);
				g.DrawString(s.Nazwa, f, Brushes.Black, cx + 12, cy - 2);
				cx += w;
			}
		}
	}
}
