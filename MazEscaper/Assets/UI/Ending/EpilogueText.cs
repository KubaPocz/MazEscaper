using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: jedno zdanie o każdej osobie na koniec gry (GDD 8.3), zależnie od tego, co przeżyła: spełnione pragnienie, rana,
    /// strata, najwięcej wypraw. Teksty ROBOCZE do akceptacji, w czasie teraźniejszym, bo gra nie zna płci osadnika.
    /// Zmienia: nic. Używane przez: EndingBuilder.
    /// </summary>
    public static class EpilogueText
    {
        // Po przegranej, dla osób bez własnej historii; kolejne osoby dostają kolejne zdania.
        private static readonly string[] Closed =
        {
            "Liczy dni na ścianie. Następnej kreski nie ma już po co stawiać.",
            "Zostawia zeszyt przy studni. Może ktoś go kiedyś znajdzie.",
            "Co rano sprawdza, czy przejścia nie ruszyły. Nie ruszają.",
            "Rozkazuje wszystkim oszczędzać wodę. Tak na wszelki wypadek.",
            "Mówi, że to tylko kolejna zima. Nikt nie poprawia."
        };

        public static string Escaped(GameState state, Resident resident, bool isGrieving, bool isTraveller)
        {
            ResidentWish wish = resident.Wish;
            if (wish != null && wish.IsFulfilled)
                return Fulfilled(state, resident, wish);
            if (StatusRules.IsWounded(resident))
                return "Idzie na końcu i kuleje, ale idzie.";
            if (isGrieving)
                return "Niesie dwa plecaki. O tym drugim nie chce rozmawiać.";
            if (isTraveller)
                return "Zna labirynt lepiej niż ktokolwiek. Ani razu nie ogląda się za siebie.";
            return wish != null ? Unfulfilled(wish) : "Długo patrzy w niebo. Nikt nie pogania.";
        }

        private static string Fulfilled(GameState state, Resident resident, ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"{ClueWords.Name(wish.Landmark)} zostaje w pamięci na zawsze. O reszcie labiryntu woli zapomnieć.";
                case WishKind.ReachEdge: return "Zna już skraj labiryntu. Niebo bez ścian i tak robi większe wrażenie.";
                case WishKind.SafeNight: return "Umie zasnąć wszędzie. Dziś pierwsza noc pod prawdziwym niebem.";
                case WishKind.Feast: return "Pyta, co na kolację, zanim wszyscy przejdą przez bramę.";
                case WishKind.MakeItem: return $"Wynosi przedmiot własnej roboty ({ItemOf(state, resident)}). Nie ma mowy, żeby go zostawić.";
                case WishKind.FinishBuilding: return "Zostawia w osadzie coś, co postoi dłużej niż niejeden mur.";
                case WishKind.DayOff: return "Siada na trawie zaraz za bramą. Potrafi odpoczywać jak nikt inny.";
                default: return "Przez całą drogę rozmawia z każdym po kolei. Nikt nie panikuje.";
            }
        }

        private static string Unfulfilled(ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"{ClueWords.Name(wish.Landmark)} zostaje za plecami, tylko na mapie.";
                case WishKind.ReachEdge: return "Idzie z przodu. Dalej niż skraj labiryntu nikt z nich jeszcze nie był.";
                case WishKind.SafeNight: return "Następna noc będzie już pod gołym niebem.";
                case WishKind.Feast: return "Uczty nie było. Obiecuje ugotować ją, kiedy dojdą do drogi.";
                case WishKind.MakeItem: return "Zbiera po drodze drut i śruby. Coś z tego jeszcze będzie.";
                case WishKind.FinishBuilding: return "Zabiera plan budowy. Teraz przynajmniej jest gdzie budować.";
                case WishKind.DayOff: return "Marzy o jednym dniu bez planu. Jutro może być właśnie taki.";
                default: return "Milczy aż do bramy. Potem nie da się przerwać.";
            }
        }

        // index: kolejna osoba bez własnej historii.
        public static string Trapped(GameState state, Resident resident, bool isTraveller, ref int index)
        {
            ResidentWish wish = resident.Wish;
            if (wish != null && wish.IsFulfilled)
                return TrappedFulfilled(state, resident, wish);
            return isTraveller ? "Zna drogę na pamięć. Teraz kończy się ściana po trzech krokach." : Closed[index++ % Closed.Length];
        }

        private static string TrappedFulfilled(GameState state, Resident resident, ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"Opowiada reszcie, jak wygląda {ClueWords.Name(wish.Landmark)}. Nikt już tego nie sprawdzi.";
                case WishKind.ReachEdge: return "Na własne oczy widzi skraj labiryntu. Po drugiej stronie muru jest niebo.";
                case WishKind.SafeNight: return "Śpi spokojnie. Labirynt nocą przestaje być straszny, kiedy już się go zna.";
                case WishKind.Feast: return "Wspomina ucztę. Teraz każdą kromkę dzieli na równe części.";
                case WishKind.MakeItem: return $"Przedmiot własnej roboty ({ItemOf(state, resident)}) leży w Warsztacie. Dalej działa.";
                case WishKind.FinishBuilding: return "Poprawia to, co stoi w osadzie. Skoro mają tu zostać, niech stoi prosto.";
                case WishKind.DayOff: return "Wolnych dni jest teraz aż za dużo.";
                default: return "Siada wieczorem z każdym po kolei. Bez tego byłoby gorzej.";
            }
        }

        public static string Fallen(FallenResident fallen)
        {
            return $"{fallen.Cause}. Miejsce przy stole zostaje puste.";
        }

        // Kto był na największej liczbie wypraw (co najmniej dwóch); null, gdy nikt się nie wyróżnia.
        public static int? TravellerId(GameState state)
        {
            var trips = new Dictionary<int, int>();
            foreach (Expedition expedition in state.Expeditions)
            {
                foreach (int id in expedition.Mission != MissionType.Escape ? expedition.MemberIds : new int[0])
                    trips[id] = trips.TryGetValue(id, out int count) ? count + 1 : 1;
            }
            int? best = null;
            foreach (Resident resident in state.Residents)
            {
                if (trips.TryGetValue(resident.Id, out int count) && count > (best.HasValue ? trips[best.Value] : 1))
                    best = resident.Id;
            }
            return best;
        }

        private static string ItemOf(GameState state, Resident resident)
        {
            ChronicleEntry made = state.Chronicle.Find(entry => entry.Kind == ChronicleKind.ItemMade && entry.ResidentId == resident.Id);
            return made != null ? state.Content.FindEquipment(made.Detail).Name : "";
        }
    }
}
