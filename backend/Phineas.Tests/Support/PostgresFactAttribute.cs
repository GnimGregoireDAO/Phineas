namespace Phineas.Tests.Support;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("PHINEAS_TEST_CONNECTION")))
        {
            Skip = "PostgreSQL non configuré : PHINEAS_TEST_CONNECTION manquante.";
        }
    }
}