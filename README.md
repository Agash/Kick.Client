# Kick.Client

[![NuGet](https://img.shields.io/nuget/v/Kick.Client.svg?include_prereleases)](https://www.nuget.org/packages/Kick.Client/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

The [Kick API](https://docs.kick.com/), its sign-in and its webhooks for .NET.

| Package | Holds |
| --- | --- |
| `Kick.Client` | Sign-in, event subscriptions, the webhook handler and its events. |
| `Kick.Client.Generated` | The API client, generated from Kick's contract. |
| `Kick.Client.AspNetCore` | `MapKickWebhook` for ASP.NET Core. |
| `Kick.Client.DependencyInjection` | `AddKickClient` for the service collection. |

All run on .NET 11 and .NET 10 and are ready for Native AOT.

## Sign in

```csharp
KickOAuthOptions oauth = new()
{
    ClientId = "client-id",
    ClientSecret = "client-secret",
    RedirectUri = new Uri("http://localhost:5200/oauth/callback"),
    Scopes = KickScopes.ChatBot,
};
builder.Services.AddKickClient(
    oauth,
    tokenRefreshed: (services, token, ct) => services.GetRequiredService<TokenStore>().SaveAsync(token, ct));

KickAuthorization signIn = KickAuthorization.Create(oauth);
```

Open `signIn.Address` in the user's browser. Kick returns a code with `signIn.State`; pass the code to
`KickOAuthClient.ExchangeCodeAsync(code, signIn.CodeVerifier)`.
The client then renews the token before it expires. Kick issues a new refresh token each time, so store the token in
`tokenRefreshed` and give it back with `SetToken` after a restart. For requests without a user, `GetAppTokenAsync` signs
the app itself in, in place of the user. An app that acts for several users has a `KickOAuthClient` for each.

## Call the API

```csharp
KickApiClient kick = app.Services.GetRequiredService<KickApiClient>();
var channels = await kick.Public.V1.Channels.GetAsync();
```

## Receive webhooks

Kick sends every event to the webhook URL in the app's settings on kick.com. Enter the public address of your endpoint
there, map it, and subscribe:

```csharp
app.MapKickWebhook("/webhooks/kick", new KickWebhookOptions(), (received, context, ct) =>
{
    if (received.Payload is KickChatMessagePayload message)
    {
        Console.WriteLine($"{message.Sender.Username}: {message.Content}");
    }

    return Task.CompletedTask;
});

KickSubscriptionClient subscriptions = app.Services.GetRequiredService<KickSubscriptionClient>();
var results = await subscriptions.EnsureSubscribedAsync(KickEventTypes.All, broadcasterUserId);
```

- `Payload` is one of the `Kick*Payload` types. An event type this version does not know arrives as `KickUnknownPayload`
  with everything Kick sent.
- The handler checks Kick's signature with the public key it reads from Kick. Kick documents no age limit for deliveries
  and may repeat one: skip a `MessageId` you have already handled.
- Kick drops a subscription whose deliveries fail for a day, and all of them when webhooks are switched off in the app's
  settings. Call `EnsureSubscribedAsync` at each start; it adds only what is missing.

Outside ASP.NET Core, read the request into a `WebhookRequest` and call `KickWebhookHandler.HandleAsync`.

## Development

```bash
dotnet test --solution Kick.Client.slnx
tools/regenerate-client.sh
```

`regenerate-client.sh` (or `.ps1`) downloads Kick's contract, adds the endpoints Kick documents without publishing them
(`openapi/kick-drops.json`) and generates the client. It needs Node.js.

[The sample](samples/Kick.Client.Sample) signs in, subscribes and prints every webhook.
