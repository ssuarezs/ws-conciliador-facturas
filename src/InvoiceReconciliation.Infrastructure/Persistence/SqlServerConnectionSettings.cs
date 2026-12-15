using Microsoft.Data.SqlClient;

namespace InvoiceReconciliation.Infrastructure.Persistence;

public sealed record SqlServerConnectionSettings(string ConnectionString, int CommandTimeoutSeconds)
{
    public SqlConnection CreateConnection() => new(ConnectionString);
}
