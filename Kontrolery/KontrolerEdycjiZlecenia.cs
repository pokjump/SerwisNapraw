namespace SerwisNapraw
{
    public class KontrolerEdycjiZlecenia
    {
        private ZarzadzanieSerwisem serwis;

        public KontrolerEdycjiZlecenia(ZarzadzanieSerwisem z)
        {
            serwis = z;
        }

        public bool Zapisz(Naprawa naprawa, string opisUsterki, decimal robocizna, decimal czesci, string opisCzesci)
        {
            return serwis.EdytujZlecenie(naprawa, opisUsterki, robocizna, czesci, opisCzesci);
        }
    }
}
