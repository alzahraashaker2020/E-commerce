namespace Shop.DAL.Models;
/// <summary>Append-only, store-private customer service note. No navigation on public customer models.</summary>
public sealed class CustomerNote
{
    public string Id{get;set;}="";
    public int CustomerId{get;set;}
    public string Text{get;set;}="";
    public string ActorId{get;set;}="";
    public string ActorName{get;set;}="";
    public DateTime CreatedAtUtc{get;set;}
}
