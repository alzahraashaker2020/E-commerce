using Microsoft.EntityFrameworkCore;
using Shop.Api.Tenancy;
using Shop.DAL.Data;
using Shop.DAL.Models;
using Xunit;
namespace Shop.Infrastructure.Tests.Storefront;
public sealed class StorePresentationTests:IAsyncLifetime
{
    private DbContextOptions<ShopContext> _options=null!;private StoreScope Scope()=>new(){Store=new StoreRegistration{Id="presentation",Name="Test"}};
    public async Task InitializeAsync(){var builder=new DbContextOptionsBuilder<ShopContext>();if(!SqlServerTestDatabase.Configure(builder))builder.UseSqlite("Data Source="+Path.Combine(Path.GetTempPath(),"shop-theme-"+Guid.NewGuid().ToString("N")+".db"));_options=builder.Options;await using var db=new ShopContext(_options);await db.Database.EnsureCreatedAsync();if(db.Database.IsSqlServer())SqlServerSchema.Apply(db,true);else SqliteSchemaUpgrade.Apply(db,true);}
    public Task DisposeAsync()=>Task.CompletedTask;
    [Fact]public async Task Old_document_defaults_and_three_themes_preserve_existing_data_and_draft_privacy(){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());int count=await db.Products.CountAsync();var document=await service.ReadAsync();
        document.Navigation.Clear();document.Promotions.Clear();document.Categories.Clear();document.Ages.Clear();document.Banners.Clear();document.Sections.Clear();document.Merchandising.Clear();
        foreach(var theme in new[]{"classic","kids","boutique","atelier"}){document.Theme=theme;Assert.True(await service.SaveAsync(document));}
        document.Pages.Add(new(){Slug="about",Title="Published about",Body="Published body",IsPublished=true});document.Pages.Add(new(){Slug="privacy",Title="PRIVATE-DRAFT-TITLE",Body="PRIVATE-DRAFT-BODY",IsPublished=false});
        document.Translations["Published body"]="نص منشور";document.Translations["PRIVATE-DRAFT-BODY"]="PRIVATE-TRANSLATION";
        document.LogoUrl="/uploads/stores/presentation/logo.webp";document.UseCustomColors=true;document.PrimaryColor="#173f3f";Assert.True(await service.SaveAsync(document));
        var publicDoc=await service.PublicAsync();Assert.Single(publicDoc.Pages);Assert.DoesNotContain("PRIVATE",System.Text.Json.JsonSerializer.Serialize(publicDoc));Assert.Equal("نص منشور",publicDoc.Translations["Published body"]);
        Assert.Equal(2,(await service.ReadAsync()).Pages.Count);Assert.Equal(count,await db.Products.CountAsync());
    }
    [Theory][InlineData("logo")][InlineData("social")][InlineData("color")][InlineData("whatsapp")][InlineData("page")]
    public async Task Cross_store_logo_and_invalid_presentation_fields_are_rejected(string field){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());var d=new StorefrontContent.Document();
        switch(field){case"logo":d.LogoUrl="/uploads/stores/other/logo.png";break;case"social":d.InstagramUrl="javascript:alert(1)";break;case"color":d.AccentColor="red";break;case"whatsapp":d.WhatsAppNumber="+20 test";break;case"page":d.Pages=new(){new(){Slug="scripts",Title="Invalid"}};break;}
        await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
    }
    [Fact]public async Task Stale_document_cannot_overwrite_new_theme_and_pages(){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());var current=new StorefrontContent.Document{BrandName="Saved",Theme="boutique"};Assert.True(await service.SaveAsync(current));
        var stale=new StorefrontContent.Document{Version=current.Version-1,BrandName="Stale",Theme="classic"};Assert.False(await service.SaveAsync(stale));Assert.Equal("boutique",(await service.ReadAsync()).Theme);
    }
    [Fact]public async Task Layout_order_and_hidden_sections_round_trip_without_changing_catalog(){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());var count=await db.Products.CountAsync();
        var d=new StorefrontContent.Document{BrandName="Layout fixture",HomeLayout=new(){new(){Key="benefits",Visible=false},new(){Key="banner0"},new(){Key="categories"}}};
        Assert.True(await service.SaveAsync(d));var read=await service.PublicAsync();
        Assert.Equal(new[]{"benefits","banner0","categories"},read.HomeLayout.Select(b=>b.Key));Assert.False(read.HomeLayout[0].Visible);Assert.Equal(count,await db.Products.CountAsync());
        d.HomeLayout.Add(new(){Key="categories"});await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
        d.HomeLayout=new(){new(){Key="arbitrary-script"}};await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
    }
    [Fact]public async Task Explicit_placeholder_is_saved_but_never_bypasses_real_image_ownership(){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());
        var d=new StorefrontContent.Document{BrandName="Starter fixture",Theme="atelier",Categories=new(){new(){Label="Example",UsePlaceholder=true}},Banners=new(){new(){Title="Sample banner",UsePlaceholder=true}}};
        Assert.True(await service.SaveAsync(d));Assert.True((await service.ReadAsync()).Banners[0].UsePlaceholder);
        d.Categories[0].ImageUrl="/uploads/stores/other/photo.webp";await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
        d.Categories[0].ImageUrl="";d.Categories[0].UsePlaceholder=false;await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
    }
    [Fact]public async Task Page_placement_round_trips_and_rejects_unsupported_values(){
        await using var db=new ShopContext(_options);var service=new StorefrontContent(db,Scope());var d=new StorefrontContent.Document();
        foreach(var placement in new[]{"header","footer","both"}){d.PageLinksPlacement=placement;Assert.True(await service.SaveAsync(d));Assert.Equal(placement,(await service.PublicAsync()).PageLinksPlacement);}
        d.PageLinksPlacement="unknown";await Assert.ThrowsAsync<InvalidOperationException>(()=>service.SaveAsync(d));
    }
}
