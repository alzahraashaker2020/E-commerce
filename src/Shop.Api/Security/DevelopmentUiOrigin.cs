namespace Shop.Api.Security;

public static class DevelopmentUiOrigin
{
    public static bool Allows(string origin, bool development) => development &&
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.Scheme == "http" &&
        uri.Port is 4200 or 4300 && string.IsNullOrEmpty(uri.UserInfo) &&
        (uri.Host == "localhost" || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase));
}
