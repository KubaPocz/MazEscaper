using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: który wygląd ma która osoba. Pasujący do imienia i, dopóki starcza wyglądów, u każdego inny.
    /// Wynik zależy tylko od imion i ich kolejności, więc po wczytaniu zapisu każdy wygląda tak samo.
    /// Zmienia: nic. Używane przez: UiPortraits.
    /// </summary>
    public static class SettlerLooks
    {
        // names: cała osada w stałej kolejności, razem z poległymi (inaczej po śmierci jednej osoby inni zmieniliby twarze).
        public static List<SettlerLook> Assign(IReadOnlyList<string> names, IReadOnlyList<SettlerLook> looks)
        {
            var assigned = new List<SettlerLook>();
            foreach (string name in names)
                assigned.Add(LeastUsed(Fitting(name, looks), assigned, StartIndex(name)));
            return assigned;
        }

        // Imię bez własnego wyglądu może dostać każdy.
        private static List<SettlerLook> Fitting(string name, IReadOnlyList<SettlerLook> looks)
        {
            var fitting = new List<SettlerLook>();
            foreach (SettlerLook look in looks)
            {
                if (look.Fits(name))
                    fitting.Add(look);
            }
            return fitting.Count > 0 ? fitting : new List<SettlerLook>(looks);
        }

        private static SettlerLook LeastUsed(List<SettlerLook> candidates, List<SettlerLook> assigned, int start)
        {
            SettlerLook best = null;
            int bestUses = int.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                SettlerLook look = candidates[(start + i) % candidates.Count];
                int uses = assigned.FindAll(other => other == look).Count;
                if (uses >= bestUses)
                    continue;
                best = look;
                bestUses = uses;
            }
            return best;
        }

        // Od którego wyglądu zacząć szukanie. Własna suma, bo string.GetHashCode zmienia się między uruchomieniami gry.
        private static int StartIndex(string name)
        {
            int sum = 0;
            foreach (char letter in name)
                sum += letter;
            return sum;
        }
    }
}
