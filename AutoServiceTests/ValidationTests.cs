using Xunit;

public class ValidationTests
{
    [Theory]
    [InlineData("", "client123")]
    [InlineData("client", "")]
    [InlineData("client", "   ")]
    public void LoginRequiresBothFields(string login, string password)
    {
        Assert.False(Validation.CheckLogin(login, password));
    }

    [Fact]
    public void FilledLoginFormIsValid()
    {
        Assert.True(Validation.CheckLogin("client", "client123"));
    }

    [Theory]
    [InlineData(" ", "ТО")]
    [InlineData("Замена моторного масла", "")]
    public void ServiceRequiresNameAndCategory(string name, string category)
    {
        Assert.False(Validation.CheckPerformance(name, category, 45));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(60, true)]
    [InlineData(600, true)]
    [InlineData(601, false)]
    public void ServiceDurationIsFromOneToSixHundredMinutes(int minutes, bool expected)
    {
        bool valid = Validation.CheckPerformance("Компьютерная диагностика", "Диагностика", minutes);
        Assert.Equal(expected, valid);
    }

    [Fact]
    public void ServiceNameAndCategoryHaveLengthLimits()
    {
        string name = new string('А', 200);
        string category = new string('Б', 100);

        Assert.True(Validation.CheckPerformance(name, category, 45));
        Assert.False(Validation.CheckPerformance(name + "А", category, 45));
        Assert.False(Validation.CheckPerformance(name, category + "Б", 45));
    }

    [Fact]
    public void PriceCanIncludeKopecks()
    {
        Assert.True(Validation.CheckPrice(0.01m));
        Assert.True(Validation.CheckPrice(3500.50m));
        Assert.False(Validation.CheckPrice(3500.501m));
    }

    [Fact]
    public void PriceMustBePositive()
    {
        Assert.False(Validation.CheckPrice(-500m));
        Assert.False(Validation.CheckPrice(0m));
    }

    [Fact]
    public void PriceMustFitTheDatabaseColumn()
    {
        Assert.True(Validation.CheckPrice(99_999_999.99m));
        Assert.False(Validation.CheckPrice(100_000_000m));
    }
}
