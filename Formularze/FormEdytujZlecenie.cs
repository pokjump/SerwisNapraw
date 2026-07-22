using System;
using System.Windows.Forms;

namespace SerwisNapraw
{
	public partial class FormEdytujZlecenie : Form
	{
		private readonly Naprawa naprawa;
		private readonly KontrolerEdycjiZlecenia kontroler;

		public FormEdytujZlecenie(ZarzadzanieSerwisem serwis, Naprawa naprawa)
		{
			InitializeComponent();
			this.naprawa = naprawa;
			kontroler = new KontrolerEdycjiZlecenia(serwis);

			lblKod.Text = "Edycja zlecenia " + (string.IsNullOrEmpty(naprawa.Kod) ? "" : naprawa.Kod);
			txtOpis.Text = naprawa.OpisUsterki;
			numRobocizna.Value = naprawa.KosztRobocizny;
			numCzesci.Value = naprawa.KosztCzesci;
			txtUzyteCzesci.Text = naprawa.UzyteCzesciOpis;

			btnZapisz.Click += Zapisz;
			btnAnuluj.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
		}

		private void Zapisz(object? sender, EventArgs e)
		{
			bool sukces = kontroler.Zapisz(naprawa, txtOpis.Text, numRobocizna.Value, numCzesci.Value, txtUzyteCzesci.Text);
			if (sukces)
			{
				DialogResult = DialogResult.OK;
				Close();
			}
		}
	}
}
