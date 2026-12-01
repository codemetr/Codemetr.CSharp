internal static class Original
{
    internal static int Calculate(int value)
    {
        var doubled = value * 2;
        var scaled = doubled + 3;
        var adjusted = scaled - value;
        var divisor = value == 0 ? 1 : value;
        var quotient = adjusted / divisor;
        var remainder = adjusted % divisor;
        return quotient + remainder + scaled;
    }
}
