using Tasks.Api.Infrastructure.Avatars;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for deterministic identicon generation.
/// </summary>
public sealed class IdenticonGeneratorTests
{
    /// <summary>
    /// The same user id always produces the same PNG bytes.
    /// </summary>
    [Fact]
    public void GeneratePng_IsDeterministic()
    {
        var generator = new IdenticonGenerator();
        var userId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var first = generator.GeneratePng(userId);
        var second = generator.GeneratePng(userId);

        Assert.Equal(first, second);
        Assert.True(first.Length > 8);
        Assert.Equal(137, first[0]);
        Assert.Equal(80, first[1]);
        Assert.Equal(78, first[2]);
        Assert.Equal(71, first[3]);
    }

    /// <summary>
    /// Different user ids produce different identicons.
    /// </summary>
    [Fact]
    public void GeneratePng_DiffersByUserId()
    {
        var generator = new IdenticonGenerator();
        var first = generator.GeneratePng(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var second = generator.GeneratePng(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        Assert.NotEqual(first, second);
    }
}
