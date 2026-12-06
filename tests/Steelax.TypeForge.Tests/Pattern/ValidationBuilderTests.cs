using Xunit;

namespace Steelax.TypeForge.Tests.Pattern;

public class ValidationBuilderTests
{
    [Fact]
    public void ValidInput_BuildsUser()
    {
        var result = new ValidationBuilder()
            .Email("worker@example.com")
            .Age(30)
            .Build();

        Assert.Equal((string?)"worker@example.com", (string?)result.Email);
        Assert.Equal(30, result.Age);
    }

    [Fact]
    public void InvalidEmail_FailsAtTheTerminal()
    {
        Assert.Throws<ArgumentException>(() =>
            new ValidationBuilder().Email("").Age(30).Build());
    }

    [Fact]
    public void InvalidAge_FailsAtTheTerminal()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ValidationBuilder().Email("worker@example.com").Age(-1).Build());
    }
}
