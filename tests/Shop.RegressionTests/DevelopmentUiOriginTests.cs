using Shop.Api.Security;
using Xunit;
namespace Shop.RegressionTests;
public class DevelopmentUiOriginTests
{
    [Theory]
    [InlineData("http://layan.localhost:4300",true)]
    [InlineData("http://platform.localhost:4300",true)]
    [InlineData("http://localhost:4200",true)]
    [InlineData("http://localhost:4300",true)]
    [InlineData("http://layan.localhost.evil.test:4300",false)]
    [InlineData("http://example.com:4300",false)]
    [InlineData("http://localhost:9999",false)]
    [InlineData("http://user@localhost:4300",false)]
    public void Only_known_local_development_servers_are_allowed(string origin,bool expected)
    {
        Assert.Equal(expected,DevelopmentUiOrigin.Allows(origin,true));
        Assert.False(DevelopmentUiOrigin.Allows(origin,false));
    }
}
