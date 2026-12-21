namespace Gate005.Core;

public static class Diagnostic
{
    public static bool IsReady(int completed, int required)
        => required > 0 && completed == required;
}
