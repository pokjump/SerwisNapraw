using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace SerwisNapraw
{
	// Lekki serwer HTTP/1.1 pisany ręcznie na TcpListener (bez HttpListener/http.sys),
	// żeby uniknąć konieczności uruchamiania aplikacji jako administrator (rezerwacja URL ACL).
	public class SerwerWww
	{
		private readonly ZarzadzanieSerwisem serwis;
		private readonly SynchronizationContext kontekstUi;
		private readonly int port;

		private TcpListener? listener;
		private Thread? watekNasluchu;
		private volatile bool dziala;

		public bool Uruchomiony { get; private set; }
		public int Port => port;
		public List<string> AdresyIp { get; private set; } = new List<string>();

		public SerwerWww(ZarzadzanieSerwisem serwis, SynchronizationContext kontekstUi, int port = 8080)
		{
			this.serwis = serwis;
			this.kontekstUi = kontekstUi;
			this.port = port;
		}

		public void Uruchom()
		{
			try
			{
				listener = new TcpListener(IPAddress.Any, port);
				listener.Start();
				AdresyIp = PobierzAdresyLokalne();
				dziala = true;
				Uruchomiony = true;

				watekNasluchu = new Thread(PetlaNasluchu) { IsBackground = true, Name = "SerwerWww" };
				watekNasluchu.Start();
			}
			catch (Exception wyjatek)
			{
				Uruchomiony = false;
				Logger.Blad("Nie udało się uruchomić lokalnego serwera WWW na porcie " + port + ".", wyjatek);
			}
		}

		public void Zatrzymaj()
		{
			dziala = false;
			try { listener?.Stop(); } catch { /* nasłuch mógł już zostać zamknięty */ }
		}

		private void PetlaNasluchu()
		{
			while (dziala)
			{
				TcpClient klient;
				try
				{
					klient = listener!.AcceptTcpClient();
				}
				catch
				{
					break;
				}

				ThreadPool.QueueUserWorkItem(_ => ObslugaPolaczenia(klient));
			}
		}

		private void ObslugaPolaczenia(TcpClient klient)
		{
			try
			{
				using (klient)
				using (var strumien = klient.GetStream())
				{
					var (metoda, sciezka, query, formularz) = OdczytajZadanie(strumien);
					Odpowiedz(strumien, metoda, sciezka, query, formularz);
				}
			}
			catch
			{
				// Błąd pojedynczego połączenia nie może wywrócić serwera.
			}
		}

		private void Odpowiedz(NetworkStream strumien, string metoda, string sciezka, Dictionary<string, string> query, Dictionary<string, string> formularz)
		{
			if (metoda == "POST" && sciezka == "/notatka")
			{
				Guid.TryParse(formularz.GetValueOrDefault("id", ""), out Guid id);
				string tekst = formularz.GetValueOrDefault("tekst", "");
				Wykonaj(() => serwis.DodajNotatkeWWW(id, tekst));
				WyslijPrzekierowanie(strumien, "/zlecenie?id=" + id);
				return;
			}

			if (metoda == "GET" && sciezka == "/zlecenie")
			{
				Guid.TryParse(query.GetValueOrDefault("id", ""), out Guid id);
				var naprawa = Wykonaj(() => serwis.ZnajdzPoId(id));
				WyslijHtml(strumien, naprawa == null ? RenderujBrakZlecenia() : RenderujSzczegoly(naprawa));
				return;
			}

			if (metoda == "GET" && (sciezka == "/" || sciezka == ""))
			{
				var wszystkie = Wykonaj(() => serwis.DajWszystkie());
				WyslijHtml(strumien, RenderujListe(wszystkie));
				return;
			}

			WyslijHtml(strumien, "<h1>404</h1><p>Nie znaleziono strony. <a href=\"/\">Wróć do listy zleceń</a>.</p>", "404 Not Found");
		}

		private T Wykonaj<T>(Func<T> funkcja)
		{
			T wynik = default!;
			kontekstUi.Send(_ => wynik = funkcja(), null);
			return wynik;
		}

		// --- Renderowanie HTML ---

		private const string Styl = @"
			body { font-family: Segoe UI, Arial, sans-serif; margin: 24px; background: #f5f5f5; color: #222; }
			h1 { color: #1a3c6e; }
			table { border-collapse: collapse; width: 100%; background: white; }
			th, td { border: 1px solid #ccc; padding: 8px 10px; text-align: left; }
			th { background: #1a3c6e; color: white; }
			tr:nth-child(even) { background: #eef2f8; }
			.status-aktywna { color: #b35c00; font-weight: bold; }
			.status-zakonczona { color: #1a7a3c; font-weight: bold; }
			a { color: #1a3c6e; }
			.karta { background: white; padding: 16px 20px; border-radius: 6px; max-width: 700px; }
			pre { white-space: pre-wrap; font-family: Consolas, monospace; }
			textarea { width: 100%; max-width: 500px; font-family: Segoe UI, Arial, sans-serif; }
			button { background: #1a3c6e; color: white; border: none; padding: 8px 16px; border-radius: 4px; cursor: pointer; margin-top: 8px; }
		";

		private static string Szablon(string tytul, string tresc, bool autoOdswiez = false)
		{
			string odswiezanie = autoOdswiez ? "<meta http-equiv=\"refresh\" content=\"10\">" : "";
			return $@"<!doctype html>
<html lang=""pl"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
{odswiezanie}
<title>{WebEncode(tytul)}</title>
<style>{Styl}</style>
</head>
<body>
{tresc}
</body>
</html>";
		}

		private static string RenderujListe(List<Naprawa> naprawy)
		{
			var sb = new StringBuilder();
			sb.Append("<h1>Zlecenia serwisowe</h1>");
			sb.Append("<p>Strona odświeża się automatycznie co 10 sekund.</p>");
			sb.Append("<table><tr><th>Kod</th><th>Data przyjęcia</th><th>Klient</th><th>Sprzęt</th><th>Status</th><th></th></tr>");

			foreach (var n in naprawy.OrderByDescending(x => x.Data))
			{
				string status = n.CzyZakonczona ? "<span class=\"status-zakonczona\">Zakończona</span>" : "<span class=\"status-aktywna\">W toku</span>";
				sb.Append("<tr>");
				sb.Append("<td>").Append(WebEncode(string.IsNullOrEmpty(n.Kod) ? "---" : n.Kod)).Append("</td>");
				sb.Append("<td>").Append(WebEncode(n.Data.ToString("dd.MM.yyyy HH:mm"))).Append("</td>");
				sb.Append("<td>").Append(WebEncode(n.Wlasciciel?.ImieNazwisko ?? "---")).Append("</td>");
				sb.Append("<td>").Append(WebEncode(n.Urzadzenie?.Model ?? "---")).Append("</td>");
				sb.Append("<td>").Append(status).Append("</td>");
				sb.Append("<td><a href=\"/zlecenie?id=").Append(n.Id).Append("\">szczegóły</a></td>");
				sb.Append("</tr>");
			}

			sb.Append("</table>");
			return Szablon("Zlecenia serwisowe", sb.ToString(), autoOdswiez: true);
		}

		private static string RenderujSzczegoly(Naprawa naprawa)
		{
			var sb = new StringBuilder();
			sb.Append("<p><a href=\"/\">&larr; powrót do listy</a></p>");
			sb.Append("<div class=\"karta\">");
			sb.Append("<h1>Zlecenie ").Append(WebEncode(naprawa.Kod)).Append("</h1>");
			sb.Append("<pre>").Append(WebEncode(naprawa.PobierzSzczegoly())).Append("</pre>");
			sb.Append("<h2>Dopisz notatkę do opisu</h2>");
			sb.Append("<form method=\"post\" action=\"/notatka\">");
			sb.Append("<input type=\"hidden\" name=\"id\" value=\"").Append(naprawa.Id).Append("\">");
			sb.Append("<textarea name=\"tekst\" rows=\"4\" placeholder=\"Treść notatki...\"></textarea><br>");
			sb.Append("<button type=\"submit\">Dopisz notatkę</button>");
			sb.Append("</form>");
			sb.Append("</div>");
			return Szablon("Zlecenie " + naprawa.Kod, sb.ToString());
		}

		private static string RenderujBrakZlecenia()
		{
			return Szablon("Nie znaleziono", "<p>Nie znaleziono zlecenia o podanym identyfikatorze. <a href=\"/\">Wróć do listy</a>.</p>");
		}

		private static string WebEncode(string? tekst) => WebUtility.HtmlEncode(tekst ?? "");

		// --- Niskopoziomowa obsługa HTTP ---

		private static (string Metoda, string Sciezka, Dictionary<string, string> Query, Dictionary<string, string> Formularz) OdczytajZadanie(NetworkStream strumien)
		{
			var czytnik = new StreamReader(strumien, Encoding.ASCII, false, 8192, leaveOpen: true);
			string? linia = czytnik.ReadLine();
			if (string.IsNullOrEmpty(linia)) return ("", "", new Dictionary<string, string>(), new Dictionary<string, string>());

			var czesciLinii = linia.Split(' ');
			string metoda = czesciLinii.Length > 0 ? czesciLinii[0] : "GET";
			string cel = czesciLinii.Length > 1 ? czesciLinii[1] : "/";

			int contentLength = 0;
			string? naglowek;
			while (!string.IsNullOrEmpty(naglowek = czytnik.ReadLine()))
			{
				int dwukropek = naglowek.IndexOf(':');
				if (dwukropek < 0) continue;

				string nazwa = naglowek[..dwukropek].Trim();
				string wartosc = naglowek[(dwukropek + 1)..].Trim();
				if (string.Equals(nazwa, "Content-Length", StringComparison.OrdinalIgnoreCase))
				{
					int.TryParse(wartosc, out contentLength);
				}
			}

			int znakPytajnika = cel.IndexOf('?');
			string sciezka = znakPytajnika >= 0 ? cel[..znakPytajnika] : cel;
			string zapytanie = znakPytajnika >= 0 ? cel[(znakPytajnika + 1)..] : "";

			var formularz = new Dictionary<string, string>();
			if (contentLength > 0)
			{
				char[] bufor = new char[contentLength];
				int wczytano = 0;
				while (wczytano < contentLength)
				{
					int n = czytnik.Read(bufor, wczytano, contentLength - wczytano);
					if (n <= 0) break;
					wczytano += n;
				}
				formularz = ParsujUrlEncoded(new string(bufor, 0, wczytano));
			}

			return (metoda, sciezka, ParsujUrlEncoded(zapytanie), formularz);
		}

		private static Dictionary<string, string> ParsujUrlEncoded(string dane)
		{
			var wynik = new Dictionary<string, string>();
			if (string.IsNullOrEmpty(dane)) return wynik;

			foreach (var para in dane.Split('&', StringSplitOptions.RemoveEmptyEntries))
			{
				var kv = para.Split('=', 2);
				try
				{
					string klucz = Uri.UnescapeDataString(kv[0].Replace('+', ' '));
					string wartosc = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
					wynik[klucz] = wartosc;
				}
				catch (UriFormatException)
				{
					// pomiń niepoprawnie zakodowany fragment
				}
			}
			return wynik;
		}

		private static void WyslijHtml(NetworkStream strumien, string html, string status = "200 OK")
		{
			byte[] tresc = Encoding.UTF8.GetBytes(html);
			var naglowki = $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {tresc.Length}\r\nConnection: close\r\n\r\n";
			byte[] naglowkiBajty = Encoding.ASCII.GetBytes(naglowki);
			strumien.Write(naglowkiBajty, 0, naglowkiBajty.Length);
			strumien.Write(tresc, 0, tresc.Length);
		}

		private static void WyslijPrzekierowanie(NetworkStream strumien, string lokalizacja)
		{
			string odpowiedz = $"HTTP/1.1 303 See Other\r\nLocation: {lokalizacja}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
			byte[] bajty = Encoding.ASCII.GetBytes(odpowiedz);
			strumien.Write(bajty, 0, bajty.Length);
		}

		private static List<string> PobierzAdresyLokalne()
		{
			var wynik = new List<string>();
			foreach (var iface in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (iface.OperationalStatus != OperationalStatus.Up) continue;
				if (iface.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

				foreach (var adres in iface.GetIPProperties().UnicastAddresses)
				{
					if (adres.Address.AddressFamily == AddressFamily.InterNetwork)
					{
						wynik.Add(adres.Address.ToString());
					}
				}
			}
			return wynik;
		}
	}
}
