namespace Core
{
    /// <summary>
    /// Rola: status, który mieszkaniec dostanie (albo straci) dziś wieczorem przy obecnym planie dnia.
    /// Tylko statusy pewne (z reguł), bez losowych (ryzyko pokazuje ActivityRules.RiskChance).
    /// Tylko dane. Tworzy: ActivityRules.ForecastTonight.
    /// </summary>
    public class StatusForecast
    {
        public StatusDefinition Status { get; }
        public string TargetId { get; }
        public bool Removes { get; }

        public StatusForecast(StatusDefinition status, string targetId = null, bool removes = false)
        {
            Status = status;
            TargetId = targetId;
            Removes = removes;
        }
    }
}
