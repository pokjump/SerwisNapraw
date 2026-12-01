namespace SerwisNapraw
{
	public partial class FormKonfiguracja : Form
	{
		private readonly ZarzadzanieSerwisem serwis;

		public FormKonfiguracja(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();
			this.serwis = serwis;
			serwis.ZmianaDanych += ObslugaZmianyDanych;

			OdswiezTypy();
			OdswiezSerwisantow();

			btnDodajTyp.Click += (s, e) => { serwis.DodajNowyTypSprzetu(txtNowyTyp.Text); txtNowyTyp.Text = ""; };
			btnUsunTyp.Click += (s, e) => { if (lstTypy.SelectedItem != null) serwis.UsunTypSprzetu(WybranyTyp); };

			btnDodajCzynnosc.Click += (s, e) =>
			{
				serwis.DodajCzynnosc(cmbTypSprzetu.SelectedItem?.ToString() ?? "", txtNowaCzynnosc.Text);
				txtNowaCzynnosc.Text = "";
			};
			btnUsunCzynnosc.Click += (s, e) =>
			{
				if (lstTypy.SelectedItem != null && lstCzynnosci.SelectedItem != null)
					serwis.UsunCzynnosc(WybranyTyp, lstCzynnosci.SelectedItem.ToString() ?? "");
			};

			btnDodajSerwisanta.Click += DodajSerwisanta;
			btnUsunSerwisanta.Click += (s, e) => { if (lstSerwisanci.SelectedItem is Serwisant sw) serwis.UsunSerwisanta(sw.Imie); };

			// Lista typów i lista rozwijana w sekcji czynności pokazują zawsze ten sam typ.
			lstTypy.SelectedIndexChanged += (s, e) =>
			{
				if (lstTypy.SelectedItem == null) return;
				cmbTypSprzetu.SelectedItem = lstTypy.SelectedItem;
				OdswiezCzynnosci();
			};
			cmbTypSprzetu.SelectedIndexChanged += (s, e) =>
			{
				if (cmbTypSprzetu.SelectedItem == null) return;
				lstTypy.SelectedItem = cmbTypSprzetu.SelectedItem;
				OdswiezCzynnosci();
			};

			txtNazwaSerwisu.Text = serwis.NazwaSerwisu;
			txtTelefonSerwisu.Text = serwis.TelefonSerwisu;
			btnZapiszDaneSerwisu.Click += (s, e) => serwis.UstawDaneSerwisu(txtNazwaSerwisu.Text, txtTelefonSerwisu.Text);
		}

		private string WybranyTyp => lstTypy.SelectedItem?.ToString() ?? "";

		protected override void OnFormClosed(FormClosedEventArgs e)
		{
			serwis.ZmianaDanych -= ObslugaZmianyDanych;
			base.OnFormClosed(e);
		}

		private void ObslugaZmianyDanych(object? sender, EventArgs e)
		{
			OdswiezTypy();
			OdswiezSerwisantow();
		}

		private void OdswiezTypy()
		{
			string? wybrany = lstTypy.SelectedItem?.ToString();

			lstTypy.Items.Clear();
			cmbTypSprzetu.Items.Clear();
			clbKwalifikacje.Items.Clear();

			string[] typy = serwis.DajTypySprzetu();
			lstTypy.Items.AddRange(typy);
			cmbTypSprzetu.Items.AddRange(typy);
			clbKwalifikacje.Items.AddRange(typy);

			if (wybrany != null && lstTypy.Items.Contains(wybrany))
			{
				lstTypy.SelectedItem = wybrany;
				cmbTypSprzetu.SelectedItem = wybrany;
			}
			else if (lstTypy.Items.Count > 0)
			{
				lstTypy.SelectedIndex = 0;
				cmbTypSprzetu.SelectedIndex = 0;
			}
			OdswiezCzynnosci();
		}

		private void OdswiezCzynnosci()
		{
			lstCzynnosci.Items.Clear();
			if (lstTypy.SelectedItem != null)
				lstCzynnosci.Items.AddRange(serwis.DajUsterkiDlaTypu(WybranyTyp).ToArray<object>());
		}

		private void OdswiezSerwisantow()
		{
			lstSerwisanci.Items.Clear();
			lstSerwisanci.Items.AddRange(serwis.DajSerwisantow().ToArray<object>());
		}

		private void DodajSerwisanta(object? sender, EventArgs e)
		{
			serwis.DodajSerwisanta(txtImie.Text, clbKwalifikacje.CheckedItems.Cast<object>().Select(o => o?.ToString() ?? "").ToList());

			txtImie.Text = "";
			for (int i = 0; i < clbKwalifikacje.Items.Count; i++) clbKwalifikacje.SetItemChecked(i, false);
		}
	}
}
