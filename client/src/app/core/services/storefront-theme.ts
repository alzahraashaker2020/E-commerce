export interface ThemeChoice{key:string;name:string;description:string;primary:string;background:string;}
export const THEMES:ThemeChoice[]=[
 {key:'classic',name:'Classic home store',description:'Warm, simple catalog for home and general products.',primary:'#b5745f',background:'#faf6f3'},
 {key:'kids',name:'Kids clothing',description:'Playful collections, age cards and quick size selection.',primary:'#426fb0',background:'#ffffff'},
 {key:'boutique',name:'Boutique & homewear',description:'Quiet editorial styling for fashion and homewear.',primary:'#784b48',background:'#fbf7f2'},
 {key:'atelier',name:'Atelier — modern fashion',description:'Editorial fashion with complete imagery, warm ivory and soft rose details.',primary:'#785d4a',background:'#faf6ee'}
];
function luminance(hex:string):number{const rgb=hex.replace('#','').match(/../g)?.map(x=>parseInt(x,16)/255)||[0,0,0];const linear=rgb.map(v=>v<=0.04045?v/12.92:Math.pow((v+0.055)/1.055,2.4));return .2126*linear[0]+.7152*linear[1]+.0722*linear[2];}
export function contrastText(hex:string):string{return luminance(hex)>.179?'#000000':'#ffffff';}
export function themeVariables(c:any):Record<string,string>{
 const theme=THEMES.find(t=>t.key===c.theme)||THEMES[0];const primary=c.useCustomColors?c.primaryColor:c.theme==='kids'?c.primaryColor:theme.primary;
 const accent=c.useCustomColors?c.accentColor:c.theme==='kids'?'#c40d43':c.theme==='boutique'?'#f0e4dc':c.theme==='atelier'?'#ead7d3':primary;
 const styles:Record<string,string>={'--store-primary':primary,'--store-on-primary':contrastText(primary),'--store-accent':accent,'--store-on-accent':contrastText(accent),'--store-bg':c.useCustomColors?c.backgroundColor:theme.background,'--store-text':c.useCustomColors?c.textColor:c.theme==='kids'?'#202d40':c.theme==='atelier'?'#594a3f':'#3a2c26','--store-radius':c.cornerStyle==='square'?'0px':c.cornerStyle==='rounded'?'24px':'10px'};
 if(c.useCustomColors)Object.assign(styles,{'--accent':primary,'--accent-dark':primary,'--accent-soft':c.accentColor,'--bg':c.backgroundColor,'--ink':c.textColor});return styles;
}
