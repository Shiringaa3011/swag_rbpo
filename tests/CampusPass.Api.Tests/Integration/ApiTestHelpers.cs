using System.Net;
using System.Net.Http.Json;
using CampusPass.Api.Contracts;
using Xunit;

namespace CampusPass.Api.Tests.Integration;

internal static class ApiTestHelpers
{
    public static object NewEvent(int capacity = 10, string title = "Integration workshop") => new
    {
        title,
        description = "Created by integration test",
        startsAt = DateTime.UtcNow.AddDays(7),
        capacity
    };

    /// <summary>Создаёт черновик от имени организатора.</summary>
    public static async Task<EventDetailsResponse> CreateDraftAsync(
        HttpClient organizer,
        int capacity = 10)
    {
        var response = await organizer.PostAsJsonAsync("/api/events", NewEvent(capacity));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsResponse>())!;
    }

    public static async Task<EventDetailsResponse> CreatePublishedAsync(
        HttpClient organizer,
        int capacity = 10)
    {
        var draft = await CreateDraftAsync(organizer, capacity);
        var response = await organizer.PostAsync($"/api/events/{draft.Id}/publish", content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsResponse>())!;
    }

    public static async Task<RegistrationResponse> RegisterAsync(HttpClient user, Guid eventId)
    {
        var response = await user.PostAsync($"/api/events/{eventId}/registrations", content: null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<RegistrationResponse>())!;
    }

    public static async Task<EventDetailsResponse> GetEventAsync(HttpClient client, Guid eventId)
    {
        var response = await client.GetAsync($"/api/events/{eventId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsResponse>())!;
    }

    public static async Task<IReadOnlyList<ParticipantResponse>> GetParticipantsAsync(
        HttpClient organizer,
        Guid eventId)
    {
        var response = await organizer.GetAsync($"/api/events/{eventId}/registrations");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<ParticipantResponse>>())!;
    }
}
