namespace Phineas.Tests.Support;

public sealed class PostgresFactAttribute : FactAttribute
{
    public const string ConnectionVariable = "PHINEAS_TEST_CONNECTION";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
        {
            Skip = "Set PHINEAS_TEST_CONNECTION to run PostgreSQL tests.";
        }
    }
}