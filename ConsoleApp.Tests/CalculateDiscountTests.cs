using ConsoleApp.Services;

namespace ConsoleApp.Tests;

public class CalculateDiscountTests
{
    private readonly UtilityService _sut = new();

    // A known Wednesday for weekday tests
    private static readonly DateTime Wednesday = new(2026, 3, 11); // Wednesday
    private static readonly DateTime Saturday = new(2026, 3, 7);   // Saturday
    private static readonly DateTime Sunday   = new(2026, 3, 8);   // Sunday

    // --- Guard clause (Condition A) ---

    [Fact]
    public void OrderAmountOfZero_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            _sut.CalculateDiscount(0m, false, Wednesday));
    }

    [Fact]
    public void NegativeOrderAmount_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            _sut.CalculateDiscount(-50m, false, Wednesday));
    }

    // --- No-discount path ---

    [Fact]
    public void NonPremiumWeekdayOrderUnder1000_ReturnsZeroDiscount()
    {
        decimal result = _sut.CalculateDiscount(500m, false, Wednesday);

        Assert.Equal(0m, result);
    }

    // --- Condition B: loyalty discount (isPremiumCustomer) ---

    [Fact]
    public void PremiumCustomerWeekdayOrderUnder1000_AppliesLoyaltyDiscount()
    {
        decimal result = _sut.CalculateDiscount(500m, true, Wednesday);

        Assert.Equal(25m, result); // 500 * 0.05
    }

    // --- Condition C: volume discount (orderAmount > 1000) with boundary values ---

    [Fact]
    public void OrderAmountAtVolumeThreshold_DoesNotApplyVolumeDiscount()
    {
        decimal result = _sut.CalculateDiscount(1000m, false, Wednesday);

        Assert.Equal(0m, result); // exactly 1000 is NOT > 1000
    }

    [Fact]
    public void OrderAmountJustAboveVolumeThreshold_AppliesVolumeDiscount()
    {
        decimal result = _sut.CalculateDiscount(1000.01m, false, Wednesday);

        Assert.Equal(40.0004m, result); // 1000.01 * 0.04
    }

    // --- Condition D: weekend discount (compound OR) — MCDC ---

    [Fact]
    public void SaturdayOrder_AppliesWeekendDiscount() // D1=T, D2=F
    {
        decimal result = _sut.CalculateDiscount(500m, false, Saturday);

        Assert.Equal(10m, result); // 500 * 0.02
    }

    [Fact]
    public void SundayOrder_AppliesWeekendDiscount() // D1=F, D2=T
    {
        decimal result = _sut.CalculateDiscount(500m, false, Sunday);

        Assert.Equal(10m, result); // 500 * 0.02
    }

    [Fact]
    public void WeekdayOrder_DoesNotApplyWeekendDiscount() // D1=F, D2=F
    {
        decimal result = _sut.CalculateDiscount(500m, false, Wednesday);

        Assert.Equal(0m, result);
    }

    // --- Pairwise combinations (cap not triggered) ---

    [Fact]
    public void PremiumAndVolumeDiscount_CombinesWithoutCap()
    {
        // 0.05 + 0.04 = 0.09, below the 0.10 cap
        decimal result = _sut.CalculateDiscount(2000m, true, Wednesday);

        Assert.Equal(180m, result); // 2000 * 0.09
    }

    [Fact]
    public void PremiumAndWeekendDiscount_CombinesDiscounts()
    {
        // 0.05 + 0.02 = 0.07
        decimal result = _sut.CalculateDiscount(500m, true, Saturday);

        Assert.Equal(35m, result); // 500 * 0.07
    }

    [Fact]
    public void VolumeAndWeekendDiscount_CombinesDiscounts()
    {
        // 0.04 + 0.02 = 0.06
        decimal result = _sut.CalculateDiscount(2000m, false, Sunday);

        Assert.Equal(120m, result); // 2000 * 0.06
    }

    // --- Cap boundary (Condition E: discount > 0.10) ---

    [Fact]
    public void AllConditionsApply_CapsDiscountAtTenPercent()
    {
        // 0.05 + 0.04 + 0.02 = 0.11, capped to 0.10
        decimal result = _sut.CalculateDiscount(2000m, true, Saturday);

        Assert.Equal(200m, result); // 2000 * 0.10 (not 220 which would be 0.11)
    }
}
