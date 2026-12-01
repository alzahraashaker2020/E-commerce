using Shop.Application.Catalog;
using Xunit;
namespace Shop.Application.Tests.Catalog;
public class CatalogCsvTests
{
    private static string File(params string[] rows)=>string.Join(',',CatalogCsv.Headers)+"\r\n"+string.Join("\r\n",rows);
    [Fact] public void Quoted_unicode_names_and_grouped_variants_use_exact_quantities_and_no_cost_or_publication(){
        var draft=CatalogCsv.Parse("\uFEFF"+File("set,\"طقم, قطن\",1,100,2,1,2,RED,110,,,Junior","set,\"طقم, قطن\",1,100,3,2,2,BLUE,120,,,Junior"));
        Assert.Empty(draft.Errors);var p=Assert.Single(draft.Products).Product;Assert.False(p.IsActive);Assert.Equal(0,p.StockQuantity);Assert.Equal(new[]{2,3},p.Variants.Select(v=>v.StockQuantity));Assert.Equal("طقم, قطن",p.Name);
    }
    [Theory]
    [InlineData("a,Name,1,-1,1,,,,,,,","Enter prices")]
    [InlineData("a,Name,1,1.111,1,,,,,,,","Enter prices")]
    [InlineData("a,Name,0,1,1,,,,,,,","Reference IDs")]
    [InlineData("a,Name,1,1,1.5,,,,,,,","whole-number")]
    [InlineData("a,Name,1,1,1,,,SKU,,,,","require a size")]
    public void Invalid_fields_are_reported_before_persistence(string row,string message){var parsed=CatalogCsv.Parse(File(row));Assert.Contains(parsed.Errors,e=>e.Message.Contains(message));}
    [Fact] public void Duplicate_or_inconsistent_groups_and_skus_are_rejected(){
        Assert.Contains(CatalogCsv.Parse(File("a,Name,1,1,1,,,,,,,","a,Name,1,1,2,,,,,,,")).Errors,e=>e.Message.Contains("exactly one"));
        Assert.Contains(CatalogCsv.Parse(File("a,Name,1,1,1,1,1,SKU,1,,,","a,Other,1,1,2,1,1,SKU,1,,,")).Errors,e=>e.Message.Contains("matching"));
        Assert.Contains(CatalogCsv.Parse(File("a,Name,1,1,1,1,1,SKU,1,,,","a,Name,1,1,2,1,1,SKU,1,,,")).Errors,e=>e.Message.Contains("combination"));
    }
    [Fact] public void Malformed_quotes_headers_and_limits_fail_safely(){
        Assert.NotEmpty(CatalogCsv.Parse(File("a,\"unclosed")).Errors);Assert.NotEmpty(CatalogCsv.Parse("Name,Cost\na,2").Errors);
        Assert.NotEmpty(CatalogCsv.Parse(new string('a',1024*1024+1)).Errors);
        Assert.NotEmpty(CatalogCsv.Parse(File(Enumerable.Repeat("a,Name,1,1,1,,,,,,,",201).ToArray())).Errors);
    }
}
