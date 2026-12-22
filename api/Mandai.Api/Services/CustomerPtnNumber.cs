namespace Mandai.Api.Services;

public static class CustomerPtnNumber
{
    public static string NormalizeForLookup(string value)
    {
        var ptn = value.Trim();
        if (ptn.Length > 2 &&
            ptn.EndsWith(".0", StringComparison.Ordinal) &&
            ptn[..^2].All(static character => character is >= '0' and <= '9'))
        {
            return ptn[..^2];
        }

        return ptn;
    }
}
