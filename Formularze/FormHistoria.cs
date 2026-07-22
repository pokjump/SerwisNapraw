using System;
using System.Windows.Forms;

namespace SerwisNapraw
{
	public partial class FormHistoria : Form
	{
		private ZarzadzanieSerwisem serwis;
		private KontrolerHistorii kontroler;

		public FormHistoria(ZarzadzanieSerwisem z)
		{
			InitializeComponent();
			serwis = z;
			kontroler = new KontrolerHistorii(serwis);

			chkPokazAktywne.CheckedChanged += ZmianaFiltra;
			chkPokazZakonczone.CheckedChanged += ZmianaFiltra;
			txtSzukaj.TextChanged += ZmianaTekstu;
			lstHistoria.SelectedIndexChanged += WyborElementu;
			btnEdytuj.Click += Edytuj;

			Odswiez();
		}

		private void Odswiez()
		{
			lstHistoria.Items.Clear();
			var wyniki = kontroler.Szukaj(chkPokazZakonczone.Checked, chkPokazAktywne.Checked, txtSzukaj.Text);

			foreach (var n in wyniki)
			{
				lstHistoria.Items.Add(n);
			}
		}

		private void ZmianaFiltra(object? sender, EventArgs e)
		{
			Odswiez();
		}

		private void ZmianaTekstu(object? sender, EventArgs e)
		{
			Odswiez();
		}

		private void WyborElementu(object? sender, EventArgs e)
		{
			if (lstHistoria.SelectedItem is Naprawa n)
			{
				lblSzczegolyHistorii.Text = n.PobierzSzczegoly();
				btnEdytuj.Enabled = n.CzyZakonczona;
			}
			else
			{
				btnEdytuj.Enabled = false;
			}
		}

		private void Edytuj(object? sender, EventArgs e)
		{
			if (lstHistoria.SelectedItem is not Naprawa n || !n.CzyZakonczona) return;

			using var okno = new FormEdytujZlecenie(serwis, n);
			if (okno.ShowDialog() == DialogResult.OK)
			{
				Odswiez();
				lblSzczegolyHistorii.Text = n.PobierzSzczegoly();
			}
		}
	}
}