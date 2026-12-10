using Blog.MQ.Functional.Utils;

namespace Blog.MQ.UnitTest.Functional;

public class RandomGeneratorTests
{
    [Fact]
    public void SnowflakeId_IsPositiveAndUnique()
    {
        var ids = Enumerable.Range(0, 500).Select(_ => RandomGenerator.SnowflakeId()).ToArray();

        Assert.All(ids, id => Assert.True(id > 0));
        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void Guid_ReturnsParsableGuid()
        => Assert.True(System.Guid.TryParse(RandomGenerator.Guid(), out _));

    [Fact]
    public void GenerateNum_ReturnsRequestedLength()
    {
        var value = RandomGenerator.GenerateNum(8);

        Assert.Equal(8, value.Length);
        Assert.All(value, c => Assert.InRange(c, '0', '9'));
    }

    [Fact]
    public void GenerateNum_ReturnsEmptyForZero()
        => Assert.Equal(string.Empty, RandomGenerator.GenerateNum(0));

    [Fact]
    public void GenerateNum_KeepsLengthWhenStartingWithZero()
        => Assert.Equal(6, RandomGenerator.GenerateNum(6, startWithZero: true).Length);

    [Fact]
    public void GenerateByAlphabet_ReturnsRequestedLength()
    {
        var value = RandomGenerator.GenerateByAlphabet(16);

        Assert.Equal(16, value.Length);
        Assert.All(value, c => Assert.True(char.IsLetterOrDigit(c)));
    }
}
