// Prefer a project's Playwright or an explicit CI path; discover the current
// desktop runtime only as a fallback. Never download/install test dependencies.
const fs=require('fs'),path=require('path');
function load(){
 if(process.env.SHOP_TEST_PLAYWRIGHT)return require(process.env.SHOP_TEST_PLAYWRIGHT);
 try{return require('playwright');}catch(e){if(e.code!=='MODULE_NOT_FOUND')throw e;}
 let locations=[];
 if(process.platform==='win32')try{
  const result=require('child_process').execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"Get-AppxPackage -Name 'OpenAI.CodexPrimaryRuntime*' | ForEach-Object { $_.InstallLocation }"],{encoding:'utf8',windowsHide:true,timeout:15000,stdio:['ignore','pipe','ignore']});
  locations=result.split(/\r?\n/).map(s=>s.trim()).filter(Boolean).sort().reverse();
 }catch{}
 for(const location of locations){
  const candidate=path.join(location,'dependencies/node/node_modules/playwright');
  if(fs.existsSync(path.join(candidate,'package.json')))return require(candidate);
 }
 throw new Error('Playwright is unavailable. Set SHOP_TEST_PLAYWRIGHT to an installed Playwright module before running browser checks.');
}
const chrome=process.env.SHOP_TEST_CHROME||path.join(process.env.ProgramFiles||'C:/Program Files','Google/Chrome/Application/chrome.exe');
if(!fs.existsSync(chrome))throw new Error('Chrome is unavailable. Set SHOP_TEST_CHROME to the browser executable before running browser checks.');
module.exports={...load(),chrome};
