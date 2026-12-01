internal static class Copy
{
    internal static int Measure(int value)
    {
        var doubled = value * 2;
        var scaled = doubled + 5;
        var adjusted = scaled - value;
        var divisor = value == 0 ? 1 : value;
        var quotient = adjusted / divisor;
        var remainder = adjusted % divisor;
        return quotient + remainder + scaled;
    }
}
