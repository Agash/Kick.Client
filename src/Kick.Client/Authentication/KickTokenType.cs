namespace Kick.Client.Authentication;

/// <summary>Whose token it is.</summary>
public enum KickTokenType
{
    /// <summary>A value this version does not know.</summary>
    Unknown,

    /// <summary>A user's, who signed in.</summary>
    User,

    /// <summary>The app's own.</summary>
    App,
}
