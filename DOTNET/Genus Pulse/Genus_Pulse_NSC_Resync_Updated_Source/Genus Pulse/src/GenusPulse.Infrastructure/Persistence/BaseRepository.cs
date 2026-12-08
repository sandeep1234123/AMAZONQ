using System.Data;
using Dapper;

namespace GenusPulse.Infrastructure.Persistence;

public abstract class BaseRepository(DatabaseConnectionFactory connectionFactory)
{
    protected IDbConnection CreateConnection() =>
        connectionFactory.Create("Default");
}
