using System.Drawing.Imaging;

namespace SerwisNapraw
{
	public partial class FormWykresy : Form
	{
		private readonly Wykres wykres;

		public FormWykresy(ZarzadzanieSerwisem serwis)
		{
			InitializeComponent();
			wykres = new Wykres(serwis);
			numRok.Value = DateTime.Now.Year;

			flpOpcje.Controls.Clear(); // usuwa przykładowe pola z projektanta
			foreach (var seria in wykres.Serie)
			{
				var cb = new CheckBox { Text = seria.Nazwa, ForeColor = seria.Kolor, Checked = seria.CzyAktywna, AutoSize = true };
				cb.CheckedChanged += (s, e) =>
				{
					seria.CzyAktywna = cb.Checked;
					pbWykres.Invalidate();
				};
				flpOpcje.Controls.Add(cb);
			}

			numRok.ValueChanged += (s, e) => pbWykres.Invalidate();
			pbWykres.Resize += (s, e) => pbWykres.Invalidate();
			pbWykres.Paint += (s, e) => wykres.Rysuj(e.Graphics, pbWykres.ClientRectangle, (int)numRok.Value);
			btnEksport.Click += Eksportuj;
		}

		private void Eksportuj(object? sender, EventArgs e)
		{
			using var sfd = new SaveFileDialog { Filter = "PNG Image|*.png", FileName = "Wykres_" + numRok.Value + ".png" };
			if (sfd.ShowDialog() != DialogResult.OK) return;

			using (var bmp = wykres.GenerujObraz(1000, 800, (int)numRok.Value)) bmp.Save(sfd.FileName, ImageFormat.Png);
			MessageBox.Show("Zapisano wykres do pliku.", "Sukces", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}
	}
}
