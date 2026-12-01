import {catalogCsv} from './catalog-export';
describe('Catalog CSV export',()=>{
  it('quotes delimiters and newlines, keeps Arabic, protects formulas and excludes private properties',()=>{
    const csv=catalogCsv([{id:1,name:'=HYPERLINK("test")',brand:'قطن, جديد\nسطر',categoryId:3,isActive:true,basePrice:12,stockQuantity:5,unitCost:900,costCurrencyCode:'USD',secret:'PRIVATE',images:[]}],()=>'+Category');
    expect(csv.startsWith('\uFEFF')).toBeTrue();expect(csv).toContain('"\'=HYPERLINK(""test"")"');expect(csv).toContain('قطن, جديد\nسطر');expect(csv).toContain('"\'+Category"');expect(csv).not.toContain('PRIVATE');expect(csv).not.toContain('900');expect(csv).not.toContain('unitCost');
  });
  it('exports exact active and inactive variant quantities rather than parent stock',()=>{
    const csv=catalogCsv([{id:3,name:'Variants',hasVariants:true,stockQuantity:999,variants:[{id:11,sizeName:'M',colorName:'Red',sku:'ONE',isActive:true,price:20,stockQuantity:2},{id:12,sizeName:'L',colorName:'Blue',sku:'TWO',isActive:false,price:25,stockQuantity:0}]}],()=> 'Clothing');
    expect(csv.split('\r\n').length).toBe(4);expect(csv).toContain('"M","Red","ONE","true","20","2"');expect(csv).toContain('"L","Blue","TWO","false","25","0"');expect(csv).not.toContain('999');
  });
});
