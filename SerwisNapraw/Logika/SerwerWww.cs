using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace SerwisNapraw
{
	/// <summary>
	/// Prosty podgląd zleceń w przeglądarce w sieci LAN (port 8080): lista z wyszukiwarką, szczegóły i dopisywanie notatek.
	/// Każde żądanie jest wykonywane na wątku UI, więc nie koliduje z pracą w programie.
	/// </summary>
	public class SerwerWww
	{
		private readonly ZarzadzanieSerwisem serwis;
		private readonly SynchronizationContext kontekstUi;
		private TcpListener? listener;
		private volatile bool dziala;

		public SerwerWww(ZarzadzanieSerwisem serwis, SynchronizationContext kontekstUi, int port = 8080)
		{
			this.serwis = serwis;
			this.kontekstUi = kontekstUi;
			Port = port;
		}

		public int Port { get; }
		public bool Uruchomiony { get; private set; }
		public List<string> AdresyIp { get; private set; } = new();

		public void Uruchom()
		{
			try
			{
				listener = new TcpListener(IPAddress.Any, Port);
				listener.Start();
				AdresyIp = PobierzAdresyLokalne();
				dziala = Uruchomiony = true;
				new Thread(PetlaNasluchu) { IsBackground = true, Name = "SerwerWww" }.Start();
			}
			catch (Exception wyjatek)
			{
				Uruchomiony = false;
				Logger.Blad("Nie udało się uruchomić lokalnego serwera WWW na porcie " + Port + ".", wyjatek);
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
				try { klient = listener!.AcceptTcpClient(); }
				catch { break; }

				ThreadPool.QueueUserWorkItem(_ =>
				{
					try
					{
						using (klient)
						using (var strumien = klient.GetStream())
							Odpowiedz(strumien, OdczytajZadanie(strumien));
					}
					catch { /* zerwane połączenie z przeglądarką */ }
				});
			}
		}

		private record Zadanie(string Metoda, string Sciezka, Dictionary<string, string> Query, Dictionary<string, string> Formularz);

		private void Odpowiedz(NetworkStream strumien, Zadanie z)
		{
			if (z.Metoda == "POST" && z.Sciezka == "/notatka")
			{
				Guid.TryParse(z.Formularz.GetValueOrDefault("id", ""), out Guid id);
				string tekst = z.Formularz.GetValueOrDefault("tekst", "");
				NaWatkuUi(() => serwis.DodajNotatkeWWW(id, tekst));
				Wyslij(strumien, "303 See Other", $"Location: /zlecenie?id={id}\r\n", Array.Empty<byte>());
			}
			else if (z.Metoda == "GET" && z.Sciezka == "/zlecenie")
			{
				Guid.TryParse(z.Query.GetValueOrDefault("id", ""), out Guid id);
				var naprawa = NaWatkuUi(() => serwis.ZnajdzPoId(id));
				WyslijHtml(strumien, naprawa == null
					? Szablon("Nie znaleziono", "<p>Nie znaleziono zlecenia o podanym identyfikatorze. <a href=\"/\">Wróć do listy</a>.</p>")
					: RenderujSzczegoly(naprawa));
			}
			else if (z.Metoda == "GET" && (z.Sciezka == "/" || z.Sciezka == ""))
			{
				string zapytanie = z.Query.GetValueOrDefault("q", "");
				WyslijHtml(strumien, RenderujListe(NaWatkuUi(() => serwis.PrzeszukajHistorie(true, true, zapytanie)), zapytanie));
			}
			else
			{
				WyslijHtml(strumien, "<h1>404</h1><p>Nie znaleziono strony. <a href=\"/\">Wróć do listy zleceń</a>.</p>", "404 Not Found");
			}
		}

		private T NaWatkuUi<T>(Func<T> funkcja)
		{
			T wynik = default!;
			kontekstUi.Send(_ => wynik = funkcja(), null);
			return wynik;
		}

		// ---------- HTML ----------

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

		private static string Html(string? tekst) => WebUtility.HtmlEncode(tekst ?? "");

		private static string Szablon(string tytul, string tresc, bool autoOdswiez = false) => $@"<!doctype html>
<html lang=""pl"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
{(autoOdswiez ? "<meta http-equiv=\"refresh\" content=\"10\">" : "")}
<title>{Html(tytul)}</title>
<style>{Styl}</style>
</head>
<body>
{tresc}
</body>
</html>";

		private static string RenderujListe(List<Naprawa> naprawy, string zapytanie)
		{
			var sb = new StringBuilder();
			sb.Append("<h1>Zlecenia serwisowe</h1><p>Strona odświeża się automatycznie co 10 sekund.</p>");
			sb.Append($"<form method=\"get\" action=\"/\"><input type=\"text\" name=\"q\" value=\"{Html(zapytanie)}\" placeholder=\"Szukaj po kodzie, modelu, kliencie, numerze seryjnym...\" style=\"width:400px\">");
			sb.Append(" <button type=\"submit\">Szukaj</button></form>");
			sb.Append("<table><tr><th>Kod</th><th>Data przyjęcia</th><th>Klient</th><th>Sprzęt</th><th>Status</th><th></th></tr>");

			foreach (var n in naprawy.OrderByDescending(x => x.Data))
			{
				string status = n.CzyZakonczona ? "<span class=\"status-zakonczona\">Zakończona</span>" : "<span class=\"status-aktywna\">W toku</span>";
				sb.Append($"<tr><td>{Html(string.IsNullOrEmpty(n.Kod) ? "---" : n.Kod)}</td><td>{Html(n.Data.ToString("dd.MM.yyyy HH:mm"))}</td>");
				sb.Append($"<td>{Html(n.Wlasciciel?.ImieNazwisko ?? "---")}</td><td>{Html(n.Urzadzenie?.Model ?? "---")}</td>");
				sb.Append($"<td>{status}</td><td><a href=\"/zlecenie?id={n.Id}\">szczegóły</a></td></tr>");
			}

			sb.Append("</table>");
			return Szablon("Zlecenia serwisowe", sb.ToString(), autoOdswiez: string.IsNullOrEmpty(zapytanie));
		}

		private static string RenderujSzczegoly(Naprawa n) => Szablon("Zlecenie " + n.Kod,
			"<p><a href=\"/\">&larr; powrót do listy</a></p><div class=\"karta\">" +
			$"<h1>Zlecenie {Html(n.Kod)}</h1><pre>{Html(n.PobierzSzczegoly())}</pre>" +
			"<h2>Dopisz notatkę do opisu</h2><form method=\"post\" action=\"/notatka\">" +
			$"<input type=\"hidden\" name=\"id\" value=\"{n.Id}\">" +
			"<textarea name=\"tekst\" rows=\"4\" placeholder=\"Treść notatki...\"></textarea><br>" +
			"<button type=\"submit\">Dopisz notatkę</button></form></div>");

		// ---------- HTTP ----------

		private static Zadanie OdczytajZadanie(NetworkStream strumien)
		{
			var czytnik = new StreamReader(strumien, Encoding.ASCII, false, 8192, leaveOpen: true);
			string? linia = czytnik.ReadLine();
			if (string.IsNullOrEmpty(linia)) return new Zadanie("", "", new(), new());

			var czesci = linia.Split(' ');
			string metoda = czesci[0];
			string cel = czesci.Length > 1 ? czesci[1] : "/";

			int dlugosc = 0;
			string? naglowek;
			while (!string.IsNullOrEmpty(naglowek = czytnik.ReadLine()))
			{
				int dwukropek = naglowek.IndexOf(':');
				if (dwukropek >= 0 && naglowek[..dwukropek].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
					int.TryParse(naglowek[(dwukropek + 1)..].Trim(), out dlugosc);
			}

			var bufor = new char[Math.Max(dlugosc, 0)];
			int wczytano = 0, n;
			while (wczytano < bufor.Length && (n = czytnik.Read(bufor, wczytano, bufor.Length - wczytano)) > 0) wczytano += n;

			int pytajnik = cel.IndexOf('?');
			return new Zadanie(metoda,
				pytajnik >= 0 ? cel[..pytajnik] : cel,
				ParsujUrlEncoded(pytajnik >= 0 ? cel[(pytajnik + 1)..] : ""),
				ParsujUrlEncoded(new string(bufor, 0, wczytano)));
		}

		private static Dictionary<string, string> ParsujUrlEncoded(string dane)
		{
			var wynik = new Dictionary<string, string>();
			foreach (var para in dane.Split('&', StringSplitOptions.RemoveEmptyEntries))
			{
				var kv = para.Split('=', 2);
				try
				{
					wynik[Uri.UnescapeDataString(kv[0].Replace('+', ' '))] = kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
				}
				catch (UriFormatException) { /* pomijamy uszkodzoną parę */ }
			}
			return wynik;
		}

		private static void WyslijHtml(NetworkStream strumien, string html, string status = "200 OK") =>
			Wyslij(strumien, status, "Content-Type: text/html; charset=utf-8\r\n", Encoding.UTF8.GetBytes(html));

		private static void Wyslij(NetworkStream strumien, string status, string naglowki, byte[] tresc)
		{
			strumien.Write(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{naglowki}Content-Length: {tresc.Length}\r\nConnection: close\r\n\r\n"));
			strumien.Write(tresc);
		}

		private static List<string> PobierzAdresyLokalne() => NetworkInterface.GetAllNetworkInterfaces()
			.Where(i => i.OperationalStatus == OperationalStatus.Up && i.NetworkInterfaceType != NetworkInterfaceType.Loopback)
			.SelectMany(i => i.GetIPProperties().UnicastAddresses)
			.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
			.Select(a => a.Address.ToString())
			.ToList();
	}
}
