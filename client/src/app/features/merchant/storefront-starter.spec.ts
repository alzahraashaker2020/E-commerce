import {applyStoreStarter,buildStoreStarter,StoreKind} from './storefront-starter';
describe('Guided template draft generation',()=>{
 for(const kind of ['fashion','kids','beauty','home','general'] as StoreKind[])it('builds an editable '+kind+' draft without invented stock or prices',()=>{
  const draft=buildStoreStarter({kind,brand:'Fixture',description:'Description',arabic:true});
  expect(draft['brandName']).toBe('Fixture');expect(draft['categories'].length).toBe(3);expect(draft['categories'].every((c:any)=>c.usePlaceholder&&c.categoryId===null)).toBeTrue();expect(draft['sections'][0].productIds).toEqual([]);expect(draft['pages'].every((p:any)=>!p.isPublished)).toBeTrue();expect(draft['products']).toBeUndefined();
 });
 it('fills only missing content by default and leaves the original object unchanged',()=>{
  const current={version:8,brandName:'Real store',theme:'boutique',categories:[{label:'Real'}],pages:[{slug:'about',body:'Real policy',isPublished:true}],supportEmail:'real@example.invalid'};
  const result=applyStoreStarter(current,buildStoreStarter({kind:'fashion',brand:'Sample',description:'',arabic:false}),false);
  expect(result.brandName).toBe('Real store');expect(result.categories).toEqual(current.categories);expect(result.pages[0]).toEqual(current.pages[0]);expect(result.version).toBe(8);expect(current.pages.length).toBe(1);
 });
 it('requires explicit replacement and never replaces published policy pages or sensitive fields',()=>{
  const current={version:9,brandName:'Real',pages:[{slug:'about',body:'Real story',isPublished:true}],businessMode:'Catalog'};
  const draft=buildStoreStarter({kind:'fashion',brand:'Sample',description:'',arabic:false});draft['version']=0;draft['businessMode']='Commerce';
  const result=applyStoreStarter(current,draft,true);expect(result.theme).toBe('atelier');expect(result.version).toBe(9);expect(result.businessMode).toBe('Catalog');expect(result.pages[0].body).toBe('Real story');expect(result.pages[0].isPublished).toBeTrue();
 });
 it('applies explicitly chosen identity and header without overwriting existing banner text',()=>{
  const current={version:6,useCustomColors:false,pages:[],banners:[{title:'Real title',imageUrl:'old',usePlaceholder:true}]};
  const proposal={...buildStoreStarter({kind:'fashion',brand:'Example',description:'',arabic:false}),logoUrl:'/uploads/stores/fixture/logo.webp',headerImageUrl:'/uploads/stores/fixture/header.webp',useCustomColors:true,primaryColor:'#665544',accentColor:'#ddaaaa',backgroundColor:'#faf6ee',textColor:'#332211',pageLinksPlacement:'both'};
  const result=applyStoreStarter(current,proposal,false);expect(result.banners[0].title).toBe('Real title');expect(result.banners[0].imageUrl).toContain('header.webp');expect(result.banners[0].usePlaceholder).toBeFalse();expect(result.logoUrl).toContain('logo.webp');expect(result.pageLinksPlacement).toBe('both');expect(result.primaryColor).toBe('#665544');expect(result.headerImageUrl).toBeUndefined();
  expect(applyStoreStarter(current,proposal,true).useCustomColors).toBeTrue();
 });
});
