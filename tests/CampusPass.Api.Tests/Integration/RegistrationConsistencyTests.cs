using System.Net;
using Xunit;
using static CampusPass.Api.Tests.Integration.ApiTestHelpers;

namespace CampusPass.Api.Tests.Integration;

/// <summary>Проверки SR-05 и SR-06 при конкурентных запросах (D-03, D-04).</summary>
[Collection(PostgresCollection.Name)]
public sealed class RegistrationConsistencyTests
{
    private const int Rounds = 10;

    private readonly CampusPassFactory _factory;

    public RegistrationConsistencyTests(CampusPassFactory factory)
    {
        _factory = factory;
    }

    [PostgresFact]
    public async Task LastPlace_GoesToExactlyOneOfTwoConcurrentUsers_SR05()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var carol = _factory.CreateClientAs("carol");

        // Повторяем на новых мероприятиях: гонка плавающая, один прогон слабое свидетельство.
        for (var round = 0; round < Rounds; round++)
        {
            var published = await CreatePublishedAsync(alice, capacity: 1);

            var results = await Task.WhenAll(
                bob.PostAsync($"/api/events/{published.Id}/registrations", null),
                carol.PostAsync($"/api/events/{published.Id}/registrations", null));

            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Created));
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));

            Assert.Single(await GetParticipantsAsync(alice, published.Id));
            Assert.Equal(0, (await GetEventAsync(alice, published.Id)).FreePlaces);
        }
    }

    [PostgresFact]
    public async Task SameUser_CannotHoldTwoActiveRegistrations_SR06()
    {
        var alice = _factory.CreateClientAs("alice");
        var carol = _factory.CreateClientAs("carol");
        var published = await CreatePublishedAsync(alice, capacity: 5);
        await RegisterAsync(carol, published.Id);

        // Последовательный повтор.
        var repeat = await carol.PostAsync($"/api/events/{published.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.Conflict, repeat.StatusCode);
        Assert.Equal(4, (await GetEventAsync(alice, published.Id)).FreePlaces);

        // Параллельные повторы на другом мероприятии: прошёл ровно один.
        for (var round = 0; round < Rounds; round++)
        {
            var other = await CreatePublishedAsync(alice, capacity: 5);

            var results = await Task.WhenAll(
                carol.PostAsync($"/api/events/{other.Id}/registrations", null),
                carol.PostAsync($"/api/events/{other.Id}/registrations", null));

            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Created));
            Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
            Assert.Single(await GetParticipantsAsync(alice, other.Id));
            // Откат вернул зарезервированное место проигравшему запросу.
            Assert.Equal(4, (await GetEventAsync(alice, other.Id)).FreePlaces);
        }

        // После отмены повторная регистрация разрешена (отмена меняет статус, строка остаётся).
        var mine = await RegisterAsync(_factory.CreateClientAs("bob"), published.Id);
        var cancel = await _factory.CreateClientAs("bob").DeleteAsync($"/api/registrations/{mine.Id}");
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        await RegisterAsync(_factory.CreateClientAs("bob"), published.Id);
    }
}
