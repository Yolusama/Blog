using Blog.MQ.Functional;
using Blog.MQ.Model.Enum;

namespace Blog.MQ.UnitTest.Functional;

public class ExpansionsTests
{
    private class Source
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Nested Nested { get; set; } = new();
    }

    private class Target
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Nested Nested { get; set; } = new();
    }

    private class Nested
    {
        public int Value { get; set; }
    }

    [Fact]
    public void ShallowCopy_MapsSameNamedProperties()
    {
        var source = new Source { Id = 7, Name = "blog", Nested = new Nested { Value = 3 } };

        var target = source.ShallowCopy(new Target());

        Assert.Equal(7, target.Id);
        Assert.Equal("blog", target.Name);
        Assert.Same(source.Nested, target.Nested);
    }

    [Fact]
    public void ShallowCopy_CreatesDestinationWhenNotProvided()
    {
        var target = new Source().ShallowCopy<Source, Target>();

        Assert.NotNull(target);
    }

    [Fact]
    public void ShallowCopy_InvokesAfterCopy()
    {
        var copied = false;

        var target = new Source { Id = 1 }.ShallowCopy(new Target(), (_, dest) => copied = dest.Id == 1);

        Assert.True(copied);
        Assert.Equal(1, target.Id);
    }

    [Fact]
    public void ShallowCopy_MapsCollections()
    {
        var sources = new[] { new Source { Id = 1 }, new Source { Id = 2 } };

        var ids = sources.ShallowCopy<Source, Target>().Select(x => x.Id);

        Assert.Equal(new[] { 1, 2 }, ids);
    }

    [Fact]
    public void DeepCopy_ClonesNestedObjects()
    {
        var source = new Source { Id = 1, Nested = new Nested { Value = 9 } };

        var target = source.DeepCopy(new Source());

        Assert.Equal(1, target.Id);
        Assert.NotSame(source.Nested, target.Nested);
        Assert.Equal(9, target.Nested.Value);
    }

    [Theory]
    [InlineData(typeof(int), true)]
    [InlineData(typeof(string), true)]
    [InlineData(typeof(decimal), true)]
    [InlineData(typeof(DateTime), true)]
    [InlineData(typeof(DateTimeOffset), true)]
    [InlineData(typeof(DateOnly), true)]
    [InlineData(typeof(TimeOnly), true)]
    [InlineData(typeof(ArticlePublishStatus), true)]
    [InlineData(typeof(object), false)]
    [InlineData(typeof(int[]), false)]
    [InlineData(typeof(Source), false)]
    [InlineData(typeof(int?), false)]
    public void IsBaseType_MatchesScalarContract(Type type, bool expected)
        => Assert.Equal(expected, type.IsBaseType());

    [Fact]
    public void IntValue_ConvertsEnum()
        => Assert.Equal(2, ArticlePublishStatus.Auditing.IntValue());
}
