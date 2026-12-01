/** Deliberately allowlisted catalog columns; never export arbitrary API properties. */
export function catalogCsv(products: any[], categoryName: (id:number)=>string): string {
  const headers=['Product ID','Variant ID','Name','Brand','Slug','Category','Product active','Base price','Size','Color','SKU','Variant active','Selling price','Stock quantity','Low stock threshold','Images'];
  const cell=(value:unknown):string=>{
    let text=String(value??'');
    // Spreadsheet applications may execute formulas even in quoted CSV cells.
    if(/^[\s\uFEFF]*[=+\-@]/u.test(text)||/^[\t\r\n]/.test(text))text="'"+text;
    return '"'+text.replace(/"/g,'""')+'"';
  };
  const rows:unknown[][]=[headers];
  for(const p of products){
    const base=[p.id,'',p.name,p.brand,p.slug,categoryName(p.categoryId),p.isActive,p.basePrice];
    const images=(p.images||[]).slice().sort((a:any,b:any)=>a.sortOrder-b.sortOrder).map((i:any)=>i.url);
    if(p.hasVariants){
      for(const v of p.variants||[]){
        const row=[...base];row[1]=v.id;
        rows.push([...row,v.sizeName??v.size?.name??'',v.colorName??v.color?.name??'',v.sku,v.isActive,v.price,v.stockQuantity,v.lowStockThreshold,(v.imageUrls?.length?v.imageUrls:v.imageUrl?[v.imageUrl]:images).join(' | ')]);
      }
      // Preserve incomplete variant products as a visible empty variant row.
      if(!p.variants?.length)rows.push([...base,'','','','','','','',images.join(' | ')]);
    }else rows.push([...base,'','','','',p.basePrice,p.stockQuantity,p.lowStockThreshold,images.join(' | ')]);
  }
  return '\uFEFF'+rows.map(row=>row.map(cell).join(',')).join('\r\n')+'\r\n';
}
