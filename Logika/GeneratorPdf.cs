using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace SerwisNapraw
{
	public static class GeneratorPdf
	{
		private const double LewyMargines = 40;
		private const double WysokoscWiersza = 18;

		// Kolejność deklaracji pól statycznych ma znaczenie: resolver musi zostać
		// ustawiony zanim jakikolwiek XFont zostanie utworzony (PDFsharp 6 nie ma
		// domyślnego rozpoznawania czcionek systemowych na .NET/.NET Core).
		private static readonly bool czcionkiZainicjalizowane = ZainicjalizujCzcionki();

		private static readonly XFont FontTytul = new XFont("Arial", 18, XFontStyleEx.Bold);
		private static readonly XFont FontNaglowek = new XFont("Arial", 13, XFontStyleEx.Bold);
		private static readonly XFont FontTekst = new XFont("Arial", 11);
		private static readonly XFont FontMaly = new XFont("Arial", 8);

		public static string GenerujPotwierdzeniePrzyjecia(Naprawa naprawa)
		{
			var document = new PdfDocument();
			document.Info.Title = "Potwierdzenie przyjęcia zlecenia " + naprawa.Kod;

			var page = document.AddPage();
			var gfx = XGraphics.FromPdfPage(page);
			double szerokosc = page.Width.Point - 2 * LewyMargines;
			double y = 40;

			y = RysujTytul(gfx, page, "Potwierdzenie przyjęcia do naprawy", y);
			y = RysujDaneSerwisu(gfx, y, szerokosc);

			y = RysujWiersz(gfx, $"Numer zlecenia: {naprawa.Kod}", y, szerokosc, pogrubiony: true);
			y = RysujWiersz(gfx, $"Data przyjęcia: {naprawa.Data:dd.MM.yyyy HH:mm}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Dane klienta", y);
			y = RysujWiersz(gfx, $"Klient: {naprawa.Wlasciciel?.ToString() ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Telefon: {naprawa.Wlasciciel?.Telefon ?? "---"}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Dane urządzenia", y);
			y = RysujWiersz(gfx, $"Typ sprzętu: {naprawa.Urzadzenie?.NazwaTypu ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Model: {naprawa.Urzadzenie?.Model ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Numer seryjny: {naprawa.Urzadzenie?.NumerSeryjny ?? "---"}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Zgłoszona usterka / zakres prac", y);
			y = RysujAkapit(gfx, naprawa.OpisUsterki, y, szerokosc);
			y += 10;

			y = RysujWiersz(gfx, $"Serwisant: {naprawa.Wykonawca?.Imie ?? "Nieprzypisany"}", y, szerokosc);

			RysujStopke(gfx, page, "Dokument stanowi potwierdzenie przyjęcia sprzętu do naprawy i wygenerowany został automatycznie.");

			return Zapisz(document, naprawa.Kod, "przyjecie");
		}

		public static string GenerujPotwierdzenieZakonczenia(Naprawa naprawa)
		{
			var document = new PdfDocument();
			document.Info.Title = "Potwierdzenie zakończenia naprawy " + naprawa.Kod;

			var page = document.AddPage();
			var gfx = XGraphics.FromPdfPage(page);
			double szerokosc = page.Width.Point - 2 * LewyMargines;
			double y = 40;

			y = RysujTytul(gfx, page, "Potwierdzenie zakończenia naprawy", y);
			y = RysujDaneSerwisu(gfx, y, szerokosc);

			y = RysujWiersz(gfx, $"Numer zlecenia: {naprawa.Kod}", y, szerokosc, pogrubiony: true);
			y = RysujWiersz(gfx, $"Data przyjęcia: {naprawa.Data:dd.MM.yyyy HH:mm}", y, szerokosc);
			y = RysujWiersz(gfx, $"Data zakończenia: {naprawa.DataZakonczenia:dd.MM.yyyy HH:mm}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Dane klienta", y);
			y = RysujWiersz(gfx, $"Klient: {naprawa.Wlasciciel?.ToString() ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Telefon: {naprawa.Wlasciciel?.Telefon ?? "---"}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Dane urządzenia", y);
			y = RysujWiersz(gfx, $"Typ sprzętu: {naprawa.Urzadzenie?.NazwaTypu ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Model: {naprawa.Urzadzenie?.Model ?? "---"}", y, szerokosc);
			y = RysujWiersz(gfx, $"Numer seryjny: {naprawa.Urzadzenie?.NumerSeryjny ?? "---"}", y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Wykonane czynności", y);
			y = RysujAkapit(gfx, naprawa.OpisUsterki, y, szerokosc);
			y += 10;

			y = RysujNaglowek(gfx, "Rozliczenie", y);
			y = RysujWiersz(gfx, $"Robocizna: {naprawa.KosztRobocizny:N2} PLN", y, szerokosc);
			y = RysujWiersz(gfx, $"Części: {naprawa.KosztCzesci:N2} PLN", y, szerokosc);
			y = RysujWiersz(gfx, $"Użyte części: {naprawa.UzyteCzesciOpis}", y, szerokosc);
			y = RysujWiersz(gfx, $"Razem do zapłaty: {naprawa.DajCeneRazem():N2} PLN", y, szerokosc, pogrubiony: true);
			y += 10;

			y = RysujWiersz(gfx, $"Serwisant: {naprawa.Wykonawca?.Imie ?? "Nieprzypisany"}", y, szerokosc);

			RysujStopke(gfx, page, "Dokument stanowi potwierdzenie wykonania naprawy i wygenerowany został automatycznie.");

			return Zapisz(document, naprawa.Kod, "zakonczenie");
		}

		private static double RysujTytul(XGraphics gfx, PdfPage page, string tytul, double y)
		{
			gfx.DrawString(tytul, FontTytul, XBrushes.Black, new XRect(0, y, page.Width.Point, 30), XStringFormats.TopCenter);
			return y + 45;
		}

		private static double RysujDaneSerwisu(XGraphics gfx, double y, double szerokosc)
		{
			string nazwa = KonfiguracjaSystemu.NazwaSerwisu;
			string telefon = KonfiguracjaSystemu.TelefonSerwisu;

			if (string.IsNullOrWhiteSpace(nazwa) && string.IsNullOrWhiteSpace(telefon))
			{
				return y;
			}

			if (!string.IsNullOrWhiteSpace(nazwa))
			{
				gfx.DrawString(nazwa, FontNaglowek, XBrushes.Black, new XRect(0, y, szerokosc + 2 * LewyMargines, WysokoscWiersza), XStringFormats.TopCenter);
				y += WysokoscWiersza;
			}
			if (!string.IsNullOrWhiteSpace(telefon))
			{
				gfx.DrawString("Kontakt: " + telefon, FontTekst, XBrushes.Black, new XRect(0, y, szerokosc + 2 * LewyMargines, WysokoscWiersza), XStringFormats.TopCenter);
				y += WysokoscWiersza;
			}

			return y + 10;
		}

		private static double RysujNaglowek(XGraphics gfx, string tekst, double y)
		{
			gfx.DrawString(tekst, FontNaglowek, XBrushes.Black, new XRect(LewyMargines, y, 400, WysokoscWiersza), XStringFormats.TopLeft);
			return y + WysokoscWiersza + 4;
		}

		private static double RysujWiersz(XGraphics gfx, string tekst, double y, double szerokosc, bool pogrubiony = false)
		{
			gfx.DrawString(tekst, pogrubiony ? FontNaglowek : FontTekst, XBrushes.Black, new XRect(LewyMargines, y, szerokosc, WysokoscWiersza), XStringFormats.TopLeft);
			return y + WysokoscWiersza;
		}

		private static double RysujAkapit(XGraphics gfx, string tekst, double y, double szerokosc)
		{
			foreach (var linia in (tekst ?? "").Replace("\r\n", "\n").Split('\n'))
			{
				foreach (var zawinieta in ZawinTekst(gfx, linia, FontTekst, szerokosc))
				{
					gfx.DrawString(zawinieta, FontTekst, XBrushes.Black, new XRect(LewyMargines, y, szerokosc, WysokoscWiersza), XStringFormats.TopLeft);
					y += WysokoscWiersza;
				}
			}
			return y;
		}

		private static void RysujStopke(XGraphics gfx, PdfPage page, string tekst)
		{
			gfx.DrawString(tekst, FontMaly, XBrushes.Gray, new XRect(LewyMargines, page.Height.Point - 40, page.Width.Point - 2 * LewyMargines, 20), XStringFormats.TopLeft);
		}

		private static List<string> ZawinTekst(XGraphics gfx, string tekst, XFont font, double maxSzerokosc)
		{
			var wynik = new List<string>();
			if (string.IsNullOrEmpty(tekst))
			{
				wynik.Add("");
				return wynik;
			}

			var biezaca = "";
			foreach (var slowo in tekst.Split(' '))
			{
				var proba = biezaca.Length == 0 ? slowo : biezaca + " " + slowo;
				if (gfx.MeasureString(proba, font).Width > maxSzerokosc && biezaca.Length > 0)
				{
					wynik.Add(biezaca);
					biezaca = slowo;
				}
				else
				{
					biezaca = proba;
				}
			}

			if (biezaca.Length > 0) wynik.Add(biezaca);
			return wynik;
		}

		private static string Zapisz(PdfDocument document, string kod, string rodzaj)
		{
			string bezpiecznyKod = kod.Replace("/", "-");
			string nazwa = $"{rodzaj}_{bezpiecznyKod}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
			string sciezka = Path.Combine(SciezkiAplikacji.KatalogPdf, nazwa);
			document.Save(sciezka);
			return sciezka;
		}

		private static bool ZainicjalizujCzcionki()
		{
			if (GlobalFontSettings.FontResolver == null)
			{
				GlobalFontSettings.FontResolver = new RozpoznawaczCzcionekWindows();
			}
			return true;
		}

		private class RozpoznawaczCzcionekWindows : IFontResolver
		{
			private static readonly string KatalogCzcionek = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

			public string DefaultFontName => "Arial";

			public byte[]? GetFont(string faceName)
			{
				string sciezka = Path.Combine(KatalogCzcionek, faceName);
				return File.Exists(sciezka) ? File.ReadAllBytes(sciezka) : null;
			}

			public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
			{
				string plik = (isBold, isItalic) switch
				{
					(true, true) => "arialbi.ttf",
					(true, false) => "arialbd.ttf",
					(false, true) => "ariali.ttf",
					_ => "arial.ttf"
				};
				return new FontResolverInfo(plik);
			}
		}
	}
}
