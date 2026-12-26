# Kick.Client.Sample

Signs in with Kick, subscribes to every event of your channel and prints the webhooks.

1. Start a tunnel, because Kick needs a public address, for example with
   [dev tunnels](https://aka.ms/devtunnels/docs):

   ```bash
   devtunnel host -p 5200 --allow-anonymous
   ```

2. Create an app on [kick.com/settings/developer](https://kick.com/settings/developer). Its redirect URL is
   `http://localhost:5200/oauth/callback`. Enable webhooks with the URL `https://<tunnel>/webhooks/kick`.
3. Run the sample and open <http://localhost:5200> to sign in:

   ```bash
   cd samples/Kick.Client.Sample
   dotnet user-secrets set "Kick:ClientId" "<value>"
   dotnet user-secrets set "Kick:ClientSecret" "<value>"
   dotnet run
   ```
