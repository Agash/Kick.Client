// Signs in with Kick, subscribes to every event and prints each webhook. README.md beside this file says how to run it.
using Kick.Client.AspNetCore;
using Kick.Client.Authentication;
using Kick.Client.DependencyInjection;
using Kick.Client.Sample;
using Kick.Client.Webhooks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string Setting(string key) =>
    builder.Configuration[key]
    ?? throw new InvalidOperationException(
        $"Set {key} first: dotnet user-secrets set \"{key}\" \"<value>\""
    );

KickOAuthOptions oauth = new()
{
    ClientId = Setting("Kick:ClientId"),
    ClientSecret = Setting("Kick:ClientSecret"),
    RedirectUri = new Uri("http://localhost:5200/oauth/callback"),
};
builder.Services.AddKickClient(oauth);
await using WebApplication app = builder.Build();

app.MapSignIn(oauth);
app.MapKickWebhook(
    "/webhooks/kick",
    new KickWebhookOptions(),
    (received, context, cancellationToken) =>
        Console.Out.WriteLineAsync(Describe(received).AsMemory(), cancellationToken)
);
await app.RunAsync("http://localhost:5200");

static string Describe(KickWebhookEvent received) =>
    received.Payload switch
    {
        KickChatMessagePayload message => $"{message.Sender.Username}: {message.Content}",
        KickChannelFollowedPayload follow => $"{follow.Follower.Username} followed",
        _ => received.EventType,
    };
