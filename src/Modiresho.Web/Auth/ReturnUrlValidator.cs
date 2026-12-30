namespace Modiresho.Web.Auth;

internal static class ReturnUrlValidator
{
    public static string Normalize(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl)
            && returnUrl.StartsWith("/", StringComparison.Ordinal)
            && !returnUrl.StartsWith("//", StringComparison.Ordinal))
        {
            return returnUrl;
        }

        return "/";
    }
}