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
            "Liczy dni na scianie. Nastepnej kreski nie ma juz po co stawiac.",
            "Zostawia zeszyt przy studni. Moze ktos go kiedys znajdzie.",
            "Co rano sprawdza, czy przejscia nie ruszyly. Nie ruszaja.",
            "Rozkazuje wszystkim oszczedzac wode. Tak na wszelki wypadek.",
            "Mowi, ze to tylko kolejna zima. Nikt nie poprawia."
        };

        public static string Escaped(GameState state, Resident resident, bool isGrieving, bool isTraveller)
        {
            ResidentWish wish = resident.Wish;
            if (wish != null && wish.IsFulfilled)
                return Fulfilled(state, resident, wish);
            if (StatusRules.IsWounded(resident))
                return "Idzie na koncu i kuleje, ale idzie.";
            if (isGrieving)
                return "Niesie dwa plecaki. O tym drugim nie chce rozmawiac.";
            if (isTraveller)
                return "Zna labirynt lepiej niz ktokolwiek. Ani razu nie oglada sie za siebie.";
            return wish != null ? Unfulfilled(wish) : "Dlugo patrzy w niebo. Nikt nie pogania.";
        }

        private static string Fulfilled(GameState state, Resident resident, ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"{ClueWords.Name(wish.Landmark)} zostaje w pamieci na zawsze. O reszcie labiryntu woli zapomniec.";
                case WishKind.ReachEdge: return "Zna juz skraj labiryntu. Niebo bez scian i tak robi wieksze wrazenie.";
                case WishKind.SafeNight: return "Umie zasnac wszedzie. Dzis pierwsza noc pod prawdziwym niebem.";
                case WishKind.Feast: return "Pyta, co na kolacje, zanim wszyscy przejda przez brame.";
                case WishKind.MakeItem: return $"Wynosi przedmiot wlasnej roboty ({ItemOf(state, resident)}). Nie ma mowy, zeby go zostawic.";
                case WishKind.FinishBuilding: return "Zostawia w osadzie cos, co postoi dluzej niz niejeden mur.";
                case WishKind.DayOff: return "Siada na trawie zaraz za brama. Potrafi odpoczywac jak nikt inny.";
                default: return "Przez cala droge rozmawia z kazdym po kolei. Nikt nie panikuje.";
            }
        }

        private static string Unfulfilled(ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"{ClueWords.Name(wish.Landmark)} zostaje za plecami, tylko na mapie.";
                case WishKind.ReachEdge: return "Idzie z przodu. Dalej niz skraj labiryntu nikt z nich jeszcze nie byl.";
                case WishKind.SafeNight: return "Nastepna noc bedzie juz pod golym niebem.";
                case WishKind.Feast: return "Uczty nie bylo. Obiecuje ugotowac ja, kiedy dojda do drogi.";
                case WishKind.MakeItem: return "Zbiera po drodze drut i sruby. Cos z tego jeszcze bedzie.";
                case WishKind.FinishBuilding: return "Zabiera plan budowy. Teraz przynajmniej jest gdzie budowac.";
                case WishKind.DayOff: return "Marzy o jednym dniu bez planu. Jutro moze byc wlasnie taki.";
                default: return "Milczy az do bramy. Potem nie da sie przerwac.";
            }
        }

        // index: kolejna osoba bez własnej historii.
        public static string Trapped(GameState state, Resident resident, bool isTraveller, ref int index)
        {
            ResidentWish wish = resident.Wish;
            if (wish != null && wish.IsFulfilled)
                return TrappedFulfilled(state, resident, wish);
            return isTraveller ? "Zna droge na pamiec. Teraz konczy sie sciana po trzech krokach." : Closed[index++ % Closed.Length];
        }

        private static string TrappedFulfilled(GameState state, Resident resident, ResidentWish wish)
        {
            switch (wish.Definition.Kind)
            {
                case WishKind.SeeLandmark: return $"Opowiada reszcie, jak wyglada {ClueWords.Name(wish.Landmark)}. Nikt juz tego nie sprawdzi.";
                case WishKind.ReachEdge: return "Na wlasne oczy widzi skraj labiryntu. Po drugiej stronie muru jest niebo.";
                case WishKind.SafeNight: return "Spi spokojnie. Labirynt noca przestaje byc straszny, kiedy juz sie go zna.";
                case WishKind.Feast: return "Wspomina uczte. Teraz kazda kromke dzieli na rowne czesci.";
                case WishKind.MakeItem: return $"Przedmiot wlasnej roboty ({ItemOf(state, resident)}) lezy w Warsztacie. Dalej dziala.";
                case WishKind.FinishBuilding: return "Poprawia to, co stoi w osadzie. Skoro maja tu zostac, niech stoi prosto.";
                case WishKind.DayOff: return "Wolnych dni jest teraz az za duzo.";
                default: return "Siada wieczorem z kazdym po kolei. Bez tego byloby gorzej.";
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
