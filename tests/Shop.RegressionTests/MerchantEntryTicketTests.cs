using Shop.Api.Security;
using Xunit;
namespace Shop.RegressionTests;
public class MerchantEntryTicketTests
{
    [Fact] public void Ticket_is_random_store_bound_and_consumable_once()
    {
        var code=MerchantEntryTickets.Issue("alpha",17,"hash");
        Assert.Equal(64,code.Length);
        Assert.NotEqual(code,MerchantEntryTickets.Issue("alpha",17,"hash"));
        Assert.Null(MerchantEntryTickets.Consume(code,"beta"));
        Assert.Equal(17,MerchantEntryTickets.Consume(code,"alpha")!.UserId);
        Assert.Null(MerchantEntryTickets.Consume(code,"alpha"));
    }
}
