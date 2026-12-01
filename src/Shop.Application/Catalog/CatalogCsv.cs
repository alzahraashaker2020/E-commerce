using System.Globalization;
using System.Text;
namespace Shop.Application.Catalog;

public sealed record ImportIssue(int Row,string Message);
public sealed record ImportProduct(string Key,ProductInput Product,int[] Rows);
public sealed record CsvDraft(IReadOnlyList<ImportProduct> Products,List<ImportIssue> Errors,int RowCount);

public static class CatalogCsv
{
    public static readonly string[] Headers={"Product key","Name","Category ID","Base price","Stock quantity","Size ID","Color ID","SKU","Variant price","Product images","Variant images","Brand"};
    public static CsvDraft Parse(string csv)
    {
        var errors=new List<ImportIssue>();var result=new List<ImportProduct>();
        if(string.IsNullOrWhiteSpace(csv)||Encoding.UTF8.GetByteCount(csv)>1024*1024)return new(result,new(){new(0,"Upload a nonempty CSV file up to 1 MB.")},0);
        List<string[]> records;
        try{records=Read(csv.TrimStart('\uFEFF'));}catch(FormatException ex){return new(result,new(){new(0,ex.Message)},0);}
        if(records.Count<2||!records[0].SequenceEqual(Headers,StringComparer.OrdinalIgnoreCase))return new(result,new(){new(0,"Use the import template columns in their original order.")},0);
        var rows=records.Skip(1).Select((r,i)=>(Cells:r,Row:i+2)).Where(x=>x.Cells.Any(c=>!string.IsNullOrWhiteSpace(c))).ToList();
        if(rows.Count is <1 or >200)return new(result,new(){new(0,"Import between 1 and 200 data rows.")},rows.Count);
        var drafts=new List<(string Key,ProductInput P,VariantInput? V,int Row)>();
        foreach(var (r,row) in rows){
            void Error(string message)=>errors.Add(new(row,message));
            if(r.Length!=Headers.Length){Error("The row has the wrong number of columns.");continue;}
            string key=VariantChangePolicy.Slugify(r[0]);
            if(key.Length is <1 or >200||key!=r[0])Error("Product key must be a unique URL slug of at most 200 characters.");
            if(r[1].Length is <1 or >200||r[11].Length>120)Error("Enter a product name up to 200 characters and brand up to 120.");
            int Integer(int i,bool optional=false){if(optional&&r[i]=="")return 0;if(!int.TryParse(r[i],NumberStyles.None,CultureInfo.InvariantCulture,out int value)||value<0){Error("Enter nonnegative whole-number IDs and quantities.");return 0;}return value;}
            decimal Money(int i,bool optional=false){if(optional&&r[i]=="")return 0;if(!decimal.TryParse(r[i],NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal value)||value<0||value>999999999999.99m||decimal.Round(value,2)!=value){Error("Enter prices with a decimal point and at most two decimal places.");return 0;}return value;}
            int category=Integer(2),quantity=Integer(4),size=Integer(5,true),color=Integer(6,true);decimal price=Money(3);
            bool variant=r[5]!=""||r[6]!="";
            if(category==0||(r[5]!=""&&size==0)||(r[6]!=""&&color==0))Error("Reference IDs must be positive.");
            List<string> Images(int i){var images=r[i].Split('|',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();if(images.Count>20||images.Any(v=>v.Length>2048))Error("Maximum 20 image URLs per product or variant, each up to 2048 characters.");return images;}
            if(r[7].Length>100)Error("SKU must not exceed 100 characters.");
            var p=new ProductInput{Name=r[1],Slug=key,CategoryId=category,BasePrice=price,Brand=r[11],HasVariants=variant,IsActive=false,StockQuantity=variant?0:quantity,ImageUrls=Images(9),StockChangeReason="CSV product import"};
            VariantInput? v=variant?new(){SizeId=size==0?null:size,ColorId=color==0?null:color,Sku=string.IsNullOrEmpty(r[7])?null:r[7],Price=Money(8),StockQuantity=quantity,IsActive=true,ImageUrls=Images(10)}:null;
            if(!variant&&(r[7]!=""||r[8]!=""||r[10]!=""))Error("SKU, variant price and variant images require a size or color.");
            drafts.Add((key,p,v,row));
        }
        foreach(var group in drafts.GroupBy(d=>d.Key,StringComparer.OrdinalIgnoreCase)){
            var first=group.First();var p=first.P;
            if(group.Any(d=>d.P.Name!=p.Name||d.P.CategoryId!=p.CategoryId||d.P.BasePrice!=p.BasePrice||d.P.Brand!=p.Brand||d.P.HasVariants!=p.HasVariants||!d.P.ImageUrls!.SequenceEqual(p.ImageUrls!)))errors.Add(new(first.Row,"Repeated product rows must have matching product fields and images."));
            if(!p.HasVariants&&group.Count()!=1)errors.Add(new(first.Row,"A simple product must have exactly one row."));
            var variants=group.Where(d=>d.V is not null).Select(d=>d.V!).ToList();
            if(variants.GroupBy(v=>(v.SizeId,v.ColorId)).Any(g=>g.Count()>1))errors.Add(new(first.Row,"A size/color combination may appear only once per product."));
            p.Variants=variants;result.Add(new(first.Key,p,group.Select(d=>d.Row).ToArray()));
        }
        if(result.Count>100)errors.Add(new(0,"Import at most 100 products per file."));
        if(drafts.Where(d=>d.V?.Sku is not null).GroupBy(d=>d.V!.Sku!,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))errors.Add(new(0,"SKU values must be unique within the file."));
        return new(result,errors,rows.Count);
    }
    private static List<string[]> Read(string text)
    {
        var records=new List<string[]>();var row=new List<string>();var field=new StringBuilder();bool quoted=false,closed=false;
        void Cell(){if(field.Length>4096)throw new FormatException("A CSV cell exceeds 4096 characters.");if(row.Count>=Headers.Length)throw new FormatException("The row has the wrong number of columns.");row.Add(field.ToString().Trim());field.Clear();closed=false;}
        void Row(){Cell();records.Add(row.ToArray());row.Clear();if(records.Count>202)throw new FormatException("Import between 1 and 200 data rows.");}
        for(int i=0;i<text.Length;i++){
            char c=text[i];if(field.Length>4096)throw new FormatException("A CSV cell exceeds 4096 characters.");
            if(quoted){if(c=='"'){if(i+1<text.Length&&text[i+1]=='"'){field.Append('"');i++;}else{quoted=false;closed=true;}}else field.Append(c);continue;}
            if(c==','){Cell();continue;}if(c is '\r' or '\n'){if(c=='\r'&&i+1<text.Length&&text[i+1]=='\n')i++;Row();continue;}
            if(closed){if(!char.IsWhiteSpace(c))throw new FormatException("Invalid quoted CSV cell.");continue;}
            if(c=='"'){if(field.Length!=0)throw new FormatException("Invalid quoted CSV cell.");quoted=true;}else field.Append(c);
        }
        if(quoted)throw new FormatException("The CSV file contains an unclosed quote.");
        if(field.Length>0||row.Count>0||closed)Row();return records;
    }
}
