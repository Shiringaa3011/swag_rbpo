using System.Net;
using System.Net.Http.Json;
using CampusPass.Api.Contracts;
using CampusPass.Api.Data;
using Xunit;
using static CampusPass.Api.Tests.Integration.ApiTestHelpers;

namespace CampusPass.Api.Tests.Integration;

/// <summary>
/// HTTP-проверки серверного контроля доступа на реальном PostgreSQL.
/// Роли в тестах: alice — организатор, bob и carol — посторонние/участники.
/// Каждый тест содержит запрещённый и разрешённый сценарий: проверка только
/// отказов не подтверждает работоспособность продукта.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AccessControlTests
{
    private readonly CampusPassFactory _factory;

    public AccessControlTests(CampusPassFactory factory)
    {
        _factory = factory;
    }

    [PostgresFact]
    public async Task ProtectedRoutes_RejectMissingAndUnknownIdentity_With401()
    {
        var anonymous = _factory.CreateClientAs(null);
        var unknown = _factory.CreateClientAs("mallory");

        foreach (var client in new[] { anonymous, unknown })
        {
            var create = await client.PostAsJsonAsync("/api/events", NewEvent());
            Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);

            var mine = await client.GetAsync("/api/registrations/my");
            Assert.Equal(HttpStatusCode.Unauthorized, mine.StatusCode);
        }

        // Разрешённый сценарий: известная личность получает доступ.
        var alice = _factory.CreateClientAs("alice");
        var allowed = await alice.GetAsync("/api/registrations/my");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        // Публичный список по-прежнему открыт без входа.
        var list = await anonymous.GetAsync("/api/events");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
    }

    [PostgresFact]
    public async Task Draft_IsHiddenFromOthers_ButVisibleToAuthor_SR07()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var anonymous = _factory.CreateClientAs(null);
        var draft = await CreateDraftAsync(alice);

        // Посторонние: просмотр по ID, общий список и регистрация.
        foreach (var other in new[] { bob, anonymous })
        {
            var byId = await other.GetAsync($"/api/events/{draft.Id}");
            Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);

            var list = await other.GetFromJsonAsync<List<EventResponse>>("/api/events");
            Assert.DoesNotContain(list!, e => e.Id == draft.Id);
        }

        var bobRegister = await bob.PostAsync($"/api/events/{draft.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.NotFound, bobRegister.StatusCode);

        // Автор видит черновик, но зарегистрироваться на него не может (D-05).
        var aliceView = await alice.GetAsync($"/api/events/{draft.Id}");
        Assert.Equal(HttpStatusCode.OK, aliceView.StatusCode);

        var aliceRegister = await alice.PostAsync($"/api/events/{draft.Id}/registrations", null);
        Assert.Equal(HttpStatusCode.Conflict, aliceRegister.StatusCode);

        // После публикации регистрация доступна.
        var publish = await alice.PostAsync($"/api/events/{draft.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);

        var bobView = await bob.GetAsync($"/api/events/{draft.Id}");
        Assert.Equal(HttpStatusCode.OK, bobView.StatusCode);
        await RegisterAsync(bob, draft.Id);
    }

    [PostgresFact]
    public async Task OnlyAuthor_CanEditAndPublish_SR01()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var draft = await CreateDraftAsync(alice);

        var changed = new
        {
            title = "Hijacked",
            description = "Changed by bob",
            startsAt = DateTime.UtcNow.AddDays(9),
            capacity = 99
        };

        var edit = await bob.PutAsJsonAsync($"/api/events/{draft.Id}", changed);
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);

        var publish = await bob.PostAsync($"/api/events/{draft.Id}/publish", null);
        Assert.Equal(HttpStatusCode.NotFound, publish.StatusCode);

        // Поля и состояние не изменились.
        var after = await GetEventAsync(alice, draft.Id);
        Assert.Equal(draft.Title, after.Title);
        Assert.Equal(draft.Capacity, after.Capacity);
        Assert.Equal("Draft", after.State);

        // Разрешённый сценарий: автор редактирует и публикует.
        var aliceEdit = await alice.PutAsJsonAsync($"/api/events/{draft.Id}", new
        {
            title = "Updated by author",
            description = "ok",
            startsAt = DateTime.UtcNow.AddDays(8),
            capacity = 12
        });
        Assert.Equal(HttpStatusCode.OK, aliceEdit.StatusCode);

        var alicePublish = await alice.PostAsync($"/api/events/{draft.Id}/publish", null);
        Assert.Equal(HttpStatusCode.OK, alicePublish.StatusCode);

        var final = await GetEventAsync(bob, draft.Id);
        Assert.Equal("Updated by author", final.Title);
        Assert.Equal(12, final.Capacity);
        Assert.Equal("Published", final.State);
    }

    [PostgresFact]
    public async Task ParticipantList_IsAvailableOnlyToAuthor_SR02()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var carol = _factory.CreateClientAs("carol");
        var published = await CreatePublishedAsync(alice);
        await RegisterAsync(carol, published.Id);

        var denied = await bob.GetAsync($"/api/events/{published.Id}/registrations");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.DoesNotContain("Carol", await denied.Content.ReadAsStringAsync());

        // Участник тоже не получает список.
        var byParticipant = await carol.GetAsync($"/api/events/{published.Id}/registrations");
        Assert.Equal(HttpStatusCode.NotFound, byParticipant.StatusCode);

        var participants = await GetParticipantsAsync(alice, published.Id);
        var only = Assert.Single(participants);
        Assert.Equal("Carol (demo)", only.DisplayName);
    }

    [PostgresFact]
    public async Task OnlyOwner_CanCancelRegistration_SR03()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var carol = _factory.CreateClientAs("carol");
        var published = await CreatePublishedAsync(alice, capacity: 5);
        var registration = await RegisterAsync(carol, published.Id);
        Assert.Equal(4, (await GetEventAsync(alice, published.Id)).FreePlaces);

        var denied = await bob.DeleteAsync($"/api/registrations/{registration.Id}");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);

        // Чужая отмена не изменила ни регистрацию, ни число мест.
        var participants = await GetParticipantsAsync(alice, published.Id);
        Assert.Single(participants);
        Assert.Equal(4, (await GetEventAsync(alice, published.Id)).FreePlaces);

        // Разрешённый сценарий: владелец отменяет, место освобождается.
        var cancel = await carol.DeleteAsync($"/api/registrations/{registration.Id}");
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
        Assert.Empty(await GetParticipantsAsync(alice, published.Id));
        Assert.Equal(5, (await GetEventAsync(alice, published.Id)).FreePlaces);

        // Повторная отмена не освобождает место второй раз.
        var again = await carol.DeleteAsync($"/api/registrations/{registration.Id}");
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(5, (await GetEventAsync(alice, published.Id)).FreePlaces);
    }

    [PostgresFact]
    public async Task Registration_UsesAuthenticatedUser_NotIdFromRequest_SR04()
    {
        var alice = _factory.CreateClientAs("alice");
        var bob = _factory.CreateClientAs("bob");
        var carol = _factory.CreateClientAs("carol");
        var published = await CreatePublishedAsync(alice);

        var response = await carol.PostAsJsonAsync(
            $"/api/events/{published.Id}/registrations?userId={DemoDataSeeder.BobId}",
            new { userId = DemoDataSeeder.BobId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var bobRegistrations = await bob.GetFromJsonAsync<List<MyRegistrationResponse>>(
            "/api/registrations/my");
        Assert.DoesNotContain(bobRegistrations!, r => r.EventId == published.Id);

        var carolRegistrations = await carol.GetFromJsonAsync<List<MyRegistrationResponse>>(
            "/api/registrations/my");
        Assert.Contains(carolRegistrations!, r => r.EventId == published.Id && r.Status == "Active");
    }
}
