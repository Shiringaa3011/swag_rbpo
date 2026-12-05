using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Xunit;

namespace CampusPass.Api.Tests.Integration;

/// <summary>
/// Запускает приложение целиком (аутентификация, авторизация, контроллеры, EF Core)
/// на реальном PostgreSQL. Отдельная база создаётся миграциями при старте
/// и удаляется после завершения тестов.
/// Подключение задаётся переменной CAMPUSPASS_TEST_PG (любая существующая база сервера).
/// </summary>
public sealed class CampusPassFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string EnvironmentVariable = "CAMPUSPASS_TEST_PG";

    private const string ConnectionStringKey = "ConnectionStrings__CampusPass";

    private readonly string _databaseName = $"campuspass_it_{Guid.NewGuid():N}";
    private readonly string? _adminConnectionString =
        Environment.GetEnvironmentVariable(EnvironmentVariable);

    public static bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable));

    public Task InitializeAsync()
    {
        if (_adminConnectionString is null)
            return Task.CompletedTask;

        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            Database = _databaseName
        };

        // Переменная окружения читается WebApplication.CreateBuilder до кода Program.
        Environment.SetEnvironmentVariable(ConnectionStringKey, builder.ConnectionString);
        return Task.CompletedTask;
    }

    public HttpClient CreateClientAs(string? login)
    {
        var client = CreateClient();
        if (login is not null)
            client.DefaultRequestHeaders.Add("X-User", login);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        Environment.SetEnvironmentVariable(ConnectionStringKey, null);

        if (_adminConnectionString is null)
            return;

        NpgsqlConnection.ClearAllPools();
        var adminBuilder = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(adminBuilder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<CampusPassFactory>
{
    public const string Name = "postgres-api";
}

/// <summary>Пропускает тест с понятной причиной, если PostgreSQL для тестов не настроен.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!CampusPassFactory.IsConfigured)
            Skip = $"Set {CampusPassFactory.EnvironmentVariable} to run PostgreSQL integration tests.";
    }
}
