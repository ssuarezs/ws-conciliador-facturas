using System.Data;
using Dapper;

namespace InvoiceReconciliation.Infrastructure.Persistence;

public static class DapperConfiguration
{
    /// <summary>
    /// The tables use varchar. Sending strings as nvarchar (the default) forces an implicit
    /// conversion that turns index seeks on UID into scans.
    /// </summary>
    public static void Configure() => SqlMapper.AddTypeMap(typeof(string), DbType.AnsiString);
}
