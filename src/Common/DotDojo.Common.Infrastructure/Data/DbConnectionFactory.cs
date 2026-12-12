using System.Data.Common;
using DotDojo.Common.Application.Data;
using Microsoft.Data.SqlClient;

namespace DotDojo.Common.Infrastructure.Data;

internal sealed class DbConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public async ValueTask<DbConnection> OpenConnectionAsync()
    {
        var connection = new SqlConnection(connectionString);

        try
        {
            await connection.OpenAsync();

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
