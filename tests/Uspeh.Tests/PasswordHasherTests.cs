using Uspeh.Api.Auth;
using Xunit;

namespace Uspeh.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_Then_Verify_ReturnsTrue()
    {
        var hash = _hasher.Hash("MyPassw0rd!");
        Assert.True(_hasher.Verify("MyPassw0rd!", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("correct");
        Assert.False(_hasher.Verify("wrong", hash));
    }

    [Fact]
    public void Hash_SamePassword_ProducesDifferentHashes()
    {
        // соль случайна, поэтому хеши должны отличаться
        Assert.NotEqual(_hasher.Hash("same"), _hasher.Hash("same"));
    }

    [Fact]
    public void Verify_MalformedHash_ReturnsFalse()
    {
        Assert.False(_hasher.Verify("password", "not-a-valid-hash"));
    }
}
