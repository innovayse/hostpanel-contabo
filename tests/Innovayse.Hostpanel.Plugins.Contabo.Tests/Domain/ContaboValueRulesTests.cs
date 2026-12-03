using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Domain;

/// <summary>
/// The small value rules of the Domain: references, names, image ids, regions, periods, plans, sizes, users and keys.
/// </summary>
public sealed class ContaboValueRulesTests
{
    /// <summary>
    /// A reference is read only from the plain digits of a positive id, so it can never extend an address.
    /// </summary>
    /// <param name="reference">The reference.</param>
    /// <param name="expected">The id expected, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("12345", 12345L)]
    [InlineData("0", null)]
    [InlineData("-1", null)]
    [InlineData("12/actions", null)]
    [InlineData("12345678901234567890", null)]
    [InlineData(" 1", null)]
    [InlineData(null, null)]
    public void References_Parse_AcceptsDigitsOnly(string? reference, long? expected)
    {
        Assert.Equal(expected, ContaboReferences.Parse(reference));
    }

    /// <summary>
    /// A name is 1 to 255 characters with no control character and no white space at either end.
    /// </summary>
    [Fact]
    public void Names_IsValid_KeepsToTheRules()
    {
        Assert.True(ContaboNames.IsValid("web-0142"));
        Assert.False(ContaboNames.IsValid(string.Empty));
        Assert.False(ContaboNames.IsValid(" web"));
        Assert.False(ContaboNames.IsValid("web\n"));
        Assert.False(ContaboNames.IsValid(new string('a', ContaboNames.MaxLength + 1)));
    }

    /// <summary>
    /// An image id is a UUID with hyphens and nothing else.
    /// </summary>
    [Fact]
    public void ImageIds_IsWellFormed_AcceptsUuidsOnly()
    {
        Assert.True(ContaboImageIds.IsWellFormed("afecbb85-e2fc-46f0-9684-b46b1faf00bb"));
        Assert.False(ContaboImageIds.IsWellFormed("afecbb85e2fc46f09684b46b1faf00bb"));
        Assert.False(ContaboImageIds.IsWellFormed("../secrets"));
        Assert.False(ContaboImageIds.IsWellFormed(null));
    }

    /// <summary>
    /// Regions are the documented create values, compared exactly.
    /// </summary>
    [Fact]
    public void Regions_IsKnown_IsExact()
    {
        Assert.True(ContaboRegions.IsKnown("US-central"));
        Assert.False(ContaboRegions.IsKnown("us-central"));
        Assert.False(ContaboRegions.IsKnown("EU1"));
    }

    /// <summary>
    /// The period is 1, 12 or 24 months, and an empty setting is the API's default of one month.
    /// </summary>
    /// <param name="text">The setting.</param>
    /// <param name="expected">The period expected, or <see langword="null"/>.</param>
    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("12", 12)]
    [InlineData(" 24 ", 24)]
    [InlineData("6", null)]
    [InlineData("-1", null)]
    [InlineData("1.0", null)]
    public void Periods_Parse_AcceptsTheDocumentedPeriods(string? text, int? expected)
    {
        Assert.Equal(expected, ContaboPeriods.Parse(text));
    }

    /// <summary>
    /// The plans are the Cloud VPS and VDS products of the documentation, each once, without the Storage VPS the API does
    /// not support.
    /// </summary>
    [Fact]
    public void Plans_All_AreTheDocumentedProductsOnce()
    {
        var names = ContaboPlans.All.Select(p => p.Name).ToList();

        Assert.Equal(17, names.Count);
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.Contains("V153", names);
        Assert.Contains("V16", names);
        Assert.DoesNotContain("V93", names);
        Assert.True(ContaboPlans.IsKnown("V8"));
        Assert.False(ContaboPlans.IsKnown("v8"));
    }

    /// <summary>
    /// Sizes in megabytes become bytes; a missing, negative or non finite figure stays unknown.
    /// </summary>
    [Fact]
    public void Sizes_FromMegabytes_Converts()
    {
        Assert.Equal(1024L * 1024, ContaboSizes.FromMegabytes(1));
        Assert.Null(ContaboSizes.FromMegabytes(null));
        Assert.Null(ContaboSizes.FromMegabytes(-1));
        Assert.Null(ContaboSizes.FromMegabytes(double.NaN));
    }

    /// <summary>
    /// Windows images get the administrator user, every other image root.
    /// </summary>
    [Fact]
    public void DefaultUsers_For_FollowsTheOsType()
    {
        Assert.Equal("administrator", ContaboDefaultUsers.For("Windows"));
        Assert.Equal("root", ContaboDefaultUsers.For("Linux"));
        Assert.Equal("root", ContaboDefaultUsers.For(string.Empty));
    }

    /// <summary>
    /// The store keys and the secret names keep to their character sets and tell services and instances apart.
    /// </summary>
    [Fact]
    public void KeysAndSecretNames_AreDistinctAndWellFormed()
    {
        Assert.Equal("instance:100:suspended", ContaboMarkKeys.For(100, ContaboMark.Suspended));
        Assert.Matches("^[A-Za-z0-9.:_-]{1,200}$", ContaboMarkKeys.For(long.MaxValue, ContaboMark.Suspended));
        Assert.NotEqual(ContaboSecretNames.RootPassword(1), ContaboSecretNames.SshKey(1));
        Assert.NotEqual(ContaboSecretNames.RootPassword(1), ContaboSecretNames.RootPassword(11));
    }
}
