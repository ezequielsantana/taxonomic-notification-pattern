using System.Text.Json;
using Xunit;

namespace TaxonomicNotification.Tests;

public class TaxonomyItemTests
{
    [Fact]
    public void RootItem_HasNullSuperClass_AndPathEqualsClass()
    {
        var item = new TaxonomyItem("error");

        Assert.Null(item.SuperClass);
        Assert.Equal("error", item.Class);
        Assert.Equal("error", item.TaxonomyPath);
    }

    [Fact]
    public void ParentNodeConstructor_ComposesPathSafely()
    {
        var custom = new TaxonomyItem("rate-limit", TaxonomicClassification.Error);

        Assert.Equal("error", custom.SuperClass);
        Assert.Equal("rate-limit", custom.Class);
        Assert.Equal("error/rate-limit", custom.TaxonomyPath);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Error")]
    [InlineData("error/child")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("double--dash")]
    [InlineData("has space")]
    public void InvalidClassSegment_ThrowsArgumentException(string invalidClass)
    {
        Assert.Throws<ArgumentException>(() => new TaxonomyItem(invalidClass));
    }

    [Theory]
    [InlineData("/error")]
    [InlineData("error/")]
    [InlineData("error//concurrency")]
    [InlineData("Error/concurrency")]
    [InlineData("error/ has-space")]
    public void InvalidSuperClassPath_ThrowsArgumentException(string invalidSuperClass)
    {
        Assert.Throws<ArgumentException>(() => new TaxonomyItem(invalidSuperClass, "child"));
    }

    [Fact]
    public void ValueEquality_MatchesByTaxonomyPath()
    {
        var a = new TaxonomyItem("record-not-found", TaxonomicClassification.Error);
        var b = new TaxonomyItem("error", "record-not-found");

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.Equal(TaxonomicClassification.RecordNotFound, a);
    }

    [Fact]
    public void IsOrDescendantOf_IsNullSafe_AndDelimiterSafe()
    {
        Assert.False(TaxonomicClassification.RecordNotFound.IsOrDescendantOf((string?)null));
        Assert.False(TaxonomicClassification.RecordNotFound.IsOrDescendantOf(string.Empty));
        Assert.False(TaxonomicClassification.RecordNotFound.IsOrDescendantOf((TaxonomyItem?)null));

        Assert.True(TaxonomicClassification.RecordNotFound.IsOrDescendantOf("error/record-not-found"));
        Assert.True(TaxonomicClassification.RecordNotFound.IsOrDescendantOf("error/record-not-found/employee"));
        Assert.False(TaxonomicClassification.RecordNotFound.IsOrDescendantOf("error/record-not-found-extended"));

        Assert.True(TaxonomicClassification.Error.IsOrDescendantOf(TaxonomicClassification.Unauthorized));
        Assert.True(TaxonomicClassification.Error.IsOrDescendantOf(TaxonomicClassification.Forbidden));
        Assert.True(TaxonomicClassification.Error.IsOrDescendantOf(TaxonomicClassification.UnexpectedError));
        Assert.True(TaxonomicClassification.ConcurrencyError.IsOrDescendantOf(
            TaxonomicClassification.UpdateAttemptWithOutdatedDataVersionError));
    }

    [Fact]
    public void JsonRoundTrip_PreservesSuperClassClassAndPath()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var original = TaxonomicClassification.UpdateAttemptWithOutdatedDataVersionError;

        var json = JsonSerializer.Serialize(original, options);
        var deserialized = JsonSerializer.Deserialize<TaxonomyItem>(json, options);

        Assert.NotNull(deserialized);
        Assert.Equal(original, deserialized);
        Assert.Equal(original.SuperClass, deserialized.SuperClass);
        Assert.Equal(original.Class, deserialized.Class);
        Assert.Equal(original.TaxonomyPath, deserialized.TaxonomyPath);
    }
}
