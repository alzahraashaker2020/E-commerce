import {contrastText,themeVariables} from './storefront-theme';
describe('Storefront theme tokens',()=>{
 it('preserves classic defaults and existing kids primary/red strip until custom colors are enabled',()=>{
  const classic=themeVariables({theme:'classic',primaryColor:'#426fb0'});expect(classic['--accent']).toBeUndefined();expect(classic['--store-primary']).toBe('#b5745f');
  const kids=themeVariables({theme:'kids',primaryColor:'#315e9d'});expect(kids['--store-primary']).toBe('#315e9d');expect(kids['--store-accent']).toBe('#c40d43');
 });
 it('derives readable foregrounds and applies only explicit custom tokens',()=>{
  expect(contrastText('#ffffff')).toBe('#000000');expect(contrastText('#000000')).toBe('#ffffff');
  const c=themeVariables({theme:'boutique',useCustomColors:true,primaryColor:'#ffffff',accentColor:'#000000',backgroundColor:'#fafafa',textColor:'#202020',cornerStyle:'square'});expect(c['--store-on-primary']).toBe('#000000');expect(c['--store-on-accent']).toBe('#ffffff');expect(c['--store-radius']).toBe('0px');expect(c['--accent']).toBe('#ffffff');
 });
});
