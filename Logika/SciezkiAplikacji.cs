using System;
using System.IO;

namespace SerwisNapraw
{
	public static class SciezkiAplikacji
	{
		private static string? katalogNadpisany;

		public static string KatalogDanych
		{
			get
			{
				string katalog = katalogNadpisany
					?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SerwisNapraw");
				Directory.CreateDirectory(katalog);
				return katalog;
			}
			set => katalogNadpisany = value;
		}

		public static string BazaNapraw => Path.Combine(KatalogDanych, "baza.json");

		public static string Konfiguracja => Path.Combine(KatalogDanych, "konfiguracja.json");

		public static string PlikLogu => Path.Combine(KatalogDanych, "log.txt");

		public static string KatalogPdf
		{
			get
			{
				string katalog = Path.Combine(KatalogDanych, "Pdf");
				Directory.CreateDirectory(katalog);
				return katalog;
			}
		}
	}
}
