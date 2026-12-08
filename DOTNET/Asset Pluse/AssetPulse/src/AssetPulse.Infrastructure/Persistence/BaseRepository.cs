using System.Data;
using Dapper;
using Npgsql;
using Microsoft.Extensions.Configuration;

namespace AssetPulse.Infrastructure.Persistence;

public abstract class BaseRepository(IConfiguration config)
{
    protected IDbConnection CreateConnection() =>
        new NpgsqlConnection(config.GetConnectionString("DefaultConnection"));
}
