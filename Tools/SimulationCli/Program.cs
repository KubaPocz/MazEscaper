using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using Core;
using Simulation;

namespace SimulationCli
{
    /// <summary>
    /// Rola: punkt wejścia symulatora (Część 7): rozgrywa wiele gier botem bez Unity i wypisuje statystyki balansu.
    /// Config: domyślny z kodu (test GameConfigAsset_MatchesCodeDefaults pilnuje zgodności z assetem gry)
    /// albo z pliku JSON (pola GameConfig), żeby sprawdzać zmiany balansu bez ruszania gry.
    /// Boty: blind (rozsądny gracz z wiedzą gracza), pair (jak blind, ale zawsze ta sama para na wyprawach),
    /// risky (rusza bez rezerwy zapasów i godzi się na rany), oracle (zna położenie Komory i Wyjścia: górna granica),
    /// random (gracz bez planu: dolna granica), all (wszystkie, te same seedy).
    /// Kody wyjścia: 0 ok, 1 złe argumenty lub plik, 2 bot utknął.
    /// </summary>
    public static class Program
    {
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static int Main(string[] args)
        {
            SimulationOptions options;
            GameConfig config;
            try
            {
                options = SimulationOptions.Parse(args);
                if (options.DumpConfigPath != null)
                {
                    File.WriteAllText(options.DumpConfigPath, JsonSerializer.Serialize(new GameConfig(), Json));
                    Console.WriteLine($"Zapisano domyslny config: {options.DumpConfigPath}");
                    return 0;
                }
                config = options.ConfigPath != null
                    ? JsonSerializer.Deserialize<GameConfig>(File.ReadAllText(options.ConfigPath), Json)
                    : new GameConfig();
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException || exception is JsonException)
            {
                Console.Error.WriteLine(exception.Message);
                Console.Error.WriteLine(SimulationOptions.Usage);
                return 1;
            }

            var report = new StringBuilder();
            var csv = new StringBuilder();
            foreach ((string name, Func<int, IBot> factory) in Bots(options.Bot, options.CrewSize))
            {
                var runner = new GameRunner(config, GameContent.CreatePrototype(), factory, options.MaxDays);
                var records = new List<GameRecord>(options.Games);
                Stopwatch watch = Stopwatch.StartNew();
                try
                {
                    for (int i = 0; i < options.Games; i++)
                        records.Add(runner.Run(options.FirstSeed + i));
                }
                catch (BotStuckException exception)
                {
                    Console.Error.WriteLine($"Bot utknal: {exception.Message}");
                    return 2;
                }
                watch.Stop();

                report.AppendLine(SimulationReport.Text(new SimulationSummary(records), factory(options.FirstSeed).Name, options.FirstSeed)
                    + $"\nCzas: {watch.Elapsed.TotalSeconds:0.0} s" + (options.ConfigPath != null ? $", config: {options.ConfigPath}" : ""));
                report.AppendLine();
                csv.Append(SimulationReport.Csv(records, name, csv.Length == 0));
            }

            Console.Write(report);
            if (options.ReportPath != null)
                WriteFile(options.ReportPath, report.ToString());
            if (options.CsvPath != null)
                WriteFile(options.CsvPath, csv.ToString());
            return 0;
        }

        private static IEnumerable<(string name, Func<int, IBot> factory)> Bots(string bot, int crewSize)
        {
            bool all = bot == "all";
            if (all || bot == "blind")
                yield return ("blind", _ => new SimpleBot(new BlindExploration(), crewSize: crewSize));
            if (all || bot == "pair")
                yield return ("pair", _ => new SimpleBot(new BlindExploration(), crewSize: crewSize, crewPolicy: new FixedPairCrew()));
            if (all || bot == "risky")
                yield return ("risky", _ => new SimpleBot(new BlindExploration(), crewSize: crewSize, style: PlayStyle.Risky));
            if (all || bot == "builder")
                yield return ("builder", _ => new SimpleBot(new BlindExploration(), crewSize: crewSize, style: PlayStyle.Builder));
            if (all || bot == "oracle")
                yield return ("oracle", _ => new SimpleBot(new OracleExploration(), crewSize: crewSize));
            if (all || bot == "random")
                yield return ("random", seed => new RandomBot(seed));
        }

        private static void WriteFile(string path, string text)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, text);
        }
    }
}
