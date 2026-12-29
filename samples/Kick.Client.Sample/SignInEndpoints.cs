using Kick.Client.Authentication;
using Kick.Client.Generated;
using Kick.Client.Generated.Public.V1.Users;
using Kick.Client.Webhooks;
using Microsoft.AspNetCore.Mvc;

namespace Kick.Client.Sample;

/// <summary>Sends the visitor to Kick to sign in, and subscribes to the events of whoever returns.</summary>
internal static class SignInEndpoints
{
    public static void MapSignIn(this IEndpointRouteBuilder endpoints, KickOAuthOptions oauth)
    {
        // One sign-in at a time is enough here. An app with several users keeps one per browser session.
        var signIn = KickAuthorization.Create(oauth);

        _ = endpoints.MapGet("/", () => Results.Redirect(signIn.Address.AbsoluteUri));
        _ = endpoints.MapGet(
            "/oauth/callback",
            async (
                string code,
                [FromQuery(Name = "state")] string returnedState,
                KickOAuthClient client,
                KickApiClient api,
                KickSubscriptionClient subscriptions,
                CancellationToken cancellationToken
            ) =>
            {
                if (returnedState != signIn.State)
                {
                    return Results.BadRequest("This sign-in was not started here.");
                }

                _ = await client.ExchangeCodeAsync(code, signIn.CodeVerifier, cancellationToken);
                return Results.Text(await SubscribeAsync(api, subscriptions, cancellationToken));
            }
        );
    }

    private static async Task<string> SubscribeAsync(
        KickApiClient api,
        KickSubscriptionClient subscriptions,
        CancellationToken cancellationToken
    )
    {
        // Without an id Kick returns the signed-in user.
        UsersGetResponse? users = await api.Public.V1.Users.GetAsync(
            cancellationToken: cancellationToken
        );
        if (users?.Data is not [{ UserId: { } userId } user, ..])
        {
            return "Kick did not say who signed in.";
        }

        IReadOnlyList<KickSubscriptionResult> results = await subscriptions.EnsureSubscribedAsync(
            KickEventTypes.All,
            userId,
            cancellationToken
        );
        IEnumerable<string> lines = results.Select(static result =>
            $"{result.EventType}: {result.Error ?? "subscribed"}"
        );
        return $"Signed in as {user.Name}.\n{string.Join('\n', lines)}";
    }
}
