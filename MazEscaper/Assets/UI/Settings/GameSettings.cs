using System;

namespace UI
{
    /// <summary>
    /// Rola: ustawienia gracza na tym komputerze, niezależne od rozgrywki. Głośności w procentach.
    /// Zmienia: nic. Używane przez: SettingsService (przechowuje i stosuje), ISettingsStore (zapisuje).
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public int Music = 60;
        public int Ambience = 80;
        public int Effects = 80;
        public bool FullScreen = true;
        public PictureQuality Quality = PictureQuality.High;
        /// <summary>Podpowiedzi pierwszego dnia; po ich przejściu albo pominięciu gra sama je wyłącza.</summary>
        public bool Tutorial = true;
    }
}
