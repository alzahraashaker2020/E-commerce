using System.Data.Common;using System.Text.Json;using Microsoft.EntityFrameworkCore;using Microsoft.EntityFrameworkCore.Storage;using Shop.DAL.Data;
namespace Shop.Infrastructure.Marketing;
public sealed class GrowthStore {
 public ShopContext Db {get;} public GrowthStore(ShopContext db)=>Db=db;
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
 public async Task<List<string[]>> Rows(string sql,params object[] args){await Db.Database.OpenConnectionAsync();try{using var cmd=Db.Database.GetDbConnection().CreateCommand();cmd.Transaction=Db.Database.CurrentTransaction?.GetDbTransaction();cmd.CommandText=sql;for(int i=0;i<args.Length;i++){var p=cmd.CreateParameter();p.ParameterName="p"+i;p.Value=args[i];cmd.Parameters.Add(p);}using var r=await cmd.ExecuteReaderAsync();var list=new List<string[]>();while(await r.ReadAsync()){var row=new string[r.FieldCount];for(int i=0;i<row.Length;i++)row[i]=Convert.ToString(r.GetValue(i),System.Globalization.CultureInfo.InvariantCulture)??"";list.Add(row);}return list;}finally{await Db.Database.CloseConnectionAsync();}}
 public Task<int> Exec(string sql,params object[] args)=>Db.Database.ExecuteSqlRawAsync(sql,args);
 public async Task<T> Document<T>(string table) where T:new(){if(table!="PromotionOffers")throw new ArgumentException();var rows=await Rows("SELECT Document FROM PromotionOffers WHERE Id=1");return rows.Count==0?new():JsonSerializer.Deserialize<T>(rows[0][0],Json)!;}
}
