/** Only an explicitly chosen host is resolved; credentials never leave its portal. */
export function storeHostname(value:string):string|null {
  try {
    const raw=value.trim();
    const url=new URL(raw.includes('://')?raw:'https://'+raw);
    if(!['https:','http:'].includes(url.protocol)||url.username||url.password||url.search||url.hash)return null;
    const host=url.hostname.toLowerCase().replace(/\.$/,'');
    return /^(?=.{1,253}$)[a-z0-9](?:[a-z0-9.-]*[a-z0-9])?$/.test(host)&&!host.includes('..')?host:null;
  }catch{return null;}
}
export function merchantPortalUrl(host:string,currentPort:string,returnUrl:string|null):string|null {
  if(storeHostname(host)!==host||host.includes(':')||host.includes('/'))return null;
  const local=host==='localhost'||host.endsWith('.localhost');
  const port=local&&/^\d{1,5}$/.test(currentPort)&&+currentPort>0&&+currentPort<=65535?':'+currentPort:'';
  const url=new URL((local?'http:':'https:')+'//'+host+port+'/merchant/login');
  if(returnUrl&&/^\/merchant\/(?!login(?:[/?#]|$)|register(?:[/?#]|$)|accept-invite(?:[/?#]|$))/.test(returnUrl)&&!returnUrl.includes('..')&&!returnUrl.includes('\\'))url.searchParams.set('returnUrl',returnUrl);
  return url.href;
}
