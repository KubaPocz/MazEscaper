using System;
using System.Globalization;

namespace SimulationCli
{
    /// <summary>
    /// Rola: argumenty wiersza poleceń symulatora.
    /// --games N (domyślnie 1000), --seed S (pierwszy seed, domyślnie 1), --max-days D,
    /// --config plik.json (config zamiast domyślnego z kodu), --csv plik.csv (wynik każdej gry),
    /// --report plik.txt (raport tekstowy także do pliku), --dump-config plik.json (zapisz domyślny config i wyjdź),
    /// --crew N (ile osób SimpleBot wysyła, jeśli ma tylu chętnych; domyślnie najmniejsza ekipa),
    /// --bot blind|pair|risky|builder|oracle|random|all (rozsądny gracz, ten sam gracz ze stałą parą na wyprawach, ryzykant, rozsądny gracz budujący ulepszenia osady, gracz ze ściągą, gracz losowy; all = wszystkie na tych samych seedach).
    /// </summary>
    public class SimulationOptions
    {
        public int Games { get; private set; } = 1000;
        public int FirstSeed { get; private set; } = 1;
        public int MaxDays { get; private set; } = Simulation.GameRunner.DefaultMaxDays;
        public string ConfigPath { get; private set; }
        public string CsvPath { get; private set; }
        public string ReportPath { get; private set; }
        public string DumpConfigPath { get; private set; }
        public int CrewSize { get; private set; }
        public string Bot { get; private set; } = "blind";

        public const string Usage =
            "Uzycie: dotnet run -c Release --project Tools/SimulationCli -- [--games N] [--seed S] [--max-days D]\n" +
            "        [--bot blind|pair|risky|builder|oracle|random|all] [--crew N] [--config plik.json] [--csv plik.csv] [--report plik.txt] [--dump-config plik.json]";

        public static SimulationOptions Parse(string[] args)
        {
            var options = new SimulationOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string name = args[i];
                string Value()
                {
                    if (i + 1 >= args.Length)
                        throw new ArgumentException($"Brak wartosci dla {name}.");
                    return args[++i];
                }

                switch (name)
                {
                    case "--games": options.Games = Positive(name, Value()); break;
                    case "--seed": options.FirstSeed = Positive(name, Value()); break;
                    case "--max-days": options.MaxDays = Positive(name, Value()); break;
                    case "--config": options.ConfigPath = Value(); break;
                    case "--csv": options.CsvPath = Value(); break;
                    case "--report": options.ReportPath = Value(); break;
                    case "--dump-config": options.DumpConfigPath = Value(); break;
                    case "--crew": options.CrewSize = Positive(name, Value()); break;
                    case "--bot": options.Bot = BotName(Value()); break;
                    default: throw new ArgumentException($"Nieznany argument: {name}");
                }
            }
            return options;
        }

        private static string BotName(string text)
        {
            if (text != "blind" && text != "pair" && text != "risky" && text != "builder" && text != "oracle" && text != "random" && text != "all")
                throw new ArgumentException($"--bot: blind, pair, risky, builder, oracle, random albo all, jest '{text}'.");
            return text;
        }

        private static int Positive(string name, string text)
        {
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value < 1)
                throw new ArgumentException($"{name}: oczekiwana liczba dodatnia, jest '{text}'.");
            return value;
        }
    }
}
