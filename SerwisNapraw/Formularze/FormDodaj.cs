namespace SerwisNapraw
{
	public partial class FormDodaj : Form
	{
		private readonly ZarzadzanieSerwisem serwis;

		public FormDodaj(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();
			this.serwis = serwis;
			serwis.ZlecenieDodane += ObslugaZlecenieDodane;

			cmbTyp.Items.AddRange(serwis.DajTypySprzetu());
			if (cmbTyp.Items.Count > 0)
			{
				cmbTyp.SelectedIndex = 0;
			}
			else
			{
				btnZapisz.Enabled = false;
				MessageBox.Show("Brak zdefiniowanych typów sprzętu. Dodaj typ w konfiguracji przed przyjęciem zlecenia.",
					"Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
			}

			cmbTyp.SelectedIndexChanged += (s, e) => OdswiezUsterki();
			btnDodajCzynnosc.Click += (s, e) =>
			{
				if (!string.IsNullOrWhiteSpace(txtRecznaCzynnosc.Text)) clbCzynnosci.Items.Add(txtRecznaCzynnosc.Text, true);
			};
			rbFirma.CheckedChanged += ZmianaKlienta;
			rbOsoba.CheckedChanged += ZmianaKlienta;
			btnZapisz.Click += Zapisz;

			OdswiezUsterki();
		}

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwis.ZlecenieDodane -= ObslugaZlecenieDodane;
			base.OnFormClosed(e);
		}

		private void ObslugaZlecenieDodane(object? sender, Naprawa naprawa)
		{
			DialogResult = DialogResult.OK;
			Form1.ZaproponujPdf($"Zlecenie {naprawa.Kod} zostało przyjęte.\n\nCzy wygenerować i otworzyć potwierdzenie PDF dla klienta?",
				"Potwierdzenie przyjęcia", () => GeneratorPdf.GenerujPotwierdzeniePrzyjecia(naprawa));
		}

		private void ZmianaKlienta(object? sender, EventArgs e)
		{
			label4.Text = rbFirma.Checked ? "Nazwa Firmy" : "Imię";
			label5.Text = rbFirma.Checked ? "NIP" : "Nazwisko";
		}

		private void OdswiezUsterki()
		{
			clbCzynnosci.Items.Clear();
			clbCzynnosci.Items.AddRange(serwis.DajUsterkiDlaTypu(cmbTyp.Text).ToArray<object>());
		}

		private void Zapisz(object? sender, EventArgs e)
		{
			// Przy firmie drugie pole formularza to NIP, przy osobie nazwisko.
			bool firma = rbFirma.Checked;
			serwis.DodajZlecenie(new NoweZlecenieDane
			{
				Typ = cmbTyp.Text,
				Model = txtModel.Text,
				NumerSeryjny = txtSN.Text,
				Imie = txtKlientImie.Text,
				Nazwisko = firma ? "" : txtKlientNazwisko.Text,
				Nip = firma ? txtKlientNazwisko.Text : "",
				Telefon = txtKlientTel.Text,
				CzyFirma = firma,
				Czynnosci = clbCzynnosci.CheckedItems.Cast<object>().Select(o => o?.ToString() ?? "").ToList(),
				Uwagi = txtOpis.Text
			});
		}
	}
}
