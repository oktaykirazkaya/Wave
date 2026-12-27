import {readFileSync} from 'node:fs';
import {createHmac,randomUUID} from 'node:crypto';
import {setTimeout as wait} from 'node:timers/promises';

const {version}=JSON.parse(readFileSync('extension/manifest.json'));
const env=process.env;
const zip=name=>readFileSync('out/'+name+'-'+version+'.zip');
const notes='Install Wave for Windows from https://wavedm.tr/ and enable browser integration. Restart the browser. Open https://wavedm.tr/ in a normal tab. In the extension choose Page links, select two links and send them to Wave 0.6.8 or newer. Verify both links in the confirmation dialog and cancel.';
function id(value){
  if(!/^[a-zA-Z0-9-]+$/.test(value||'')) throw Error('Invalid API identifier');
  return value;
}
async function request(url,options={}){
  const r=await fetch(url,{...options,redirect:'error',signal:AbortSignal.timeout(45000)});
  if(!r.ok) throw Error(new URL(url).hostname+' HTTP '+r.status+' — check credentials, version and pending submissions');
  return r;
}
async function poll(check){
  for(let n=0;n<60;n++){
    if(await check()) return;
    await wait(5000);
  }
  throw Error('Timeout. Check the dashboard before retrying.');
}
function current(remote){
  if(!/^\d+(\.\d+){2,3}$/.test(remote)) throw Error('Unexpected store version');
  const parts=remote.split('.').map(Number);
  for(const [i,v] of version.split('.').map(Number).entries()){
    if(parts[i]!==v) return parts[i]>v;
  }
  return true;
}
function token(){
  const enc=obj=>Buffer.from(JSON.stringify(obj)).toString('base64url');
  const iat=Math.floor(Date.now()/1000);
  const body=enc({typ:'JWT',alg:'HS256'})+'.'+enc({iss:env.AMO_JWT_ISSUER,jti:randomUUID(),iat,exp:iat+60});
  return body+'.'+createHmac('sha256',env.AMO_JWT_SECRET).update(body).digest('base64url');
}
async function firefox(){
  const api='https://addons.mozilla.org/api/v5/addons/';
  const addon='addon/akis-video%40akis.local/';
  const amo=async(path,body)=> (await request(api+path,{
    headers:{Authorization:'JWT '+token()},method:body?'POST':'GET',body
  })).json();
  if(current((await amo(addon)).current_version.version)) return false;
  const existing=await fetch(api+addon+'versions/'+version+'/',{
    headers:{Authorization:'JWT '+token()},redirect:'error',signal:AbortSignal.timeout(30000)
  });
  if(existing.ok) throw Error('Version already registered. Check the AMO review queue.');
  if(existing.status!==404) throw Error('AMO version lookup HTTP '+existing.status);
  const upload=new FormData();
  upload.set('channel','listed');
  upload.set('upload',new Blob([zip('firefox')],{type:'application/zip'}),'wave.zip');
  const uuid=id((await amo('upload/',upload)).uuid);
  await poll(async()=>{
    // full_check tests new add-on IDs and rejects our existing listing.
    const result=await amo('upload/'+uuid+'/');
    if(!result.processed) return false;
    if(!result.valid||result.version!==version){
      const reasons=result.validation?.messages?.filter(m=>m.type!=='warning').map(m=>[m.id,m.message]).slice(0,4);
      throw Error('AMO validation: '+JSON.stringify({valid:result.valid,version:result.version,reasons}));
    }
    return true;
  });
  const form=new FormData();
  form.set('upload',uuid);
  form.set('source',new Blob([zip('source')],{type:'application/zip'}),'source.zip');
  form.set('approval_notes',notes);
  const created=await amo(addon+'versions/',form);
  if(created.version!==version) throw Error('Check AMO version in dashboard');
  return true;
}
async function edge(){
  const url='https://edge.microsoft.com/extensionwebstorebase/v1/crx?response=updatecheck&acceptformat=crx3&prodversion=149.0.0.0&x=id%3Dknoffpfahhphklkganefnjnebcenelbh%26v%3D0.0.0.0%26uc';
  const xml=await (await request(url)).text();
  if(current(xml.match(/<updatecheck\b[^>]*\bversion="([\d.]+)"/)?.[1])) return false;
  const base='https://api.addons.microsoftedge.microsoft.com/v1/products/'+id(env.EDGE_PRODUCT_ID)+'/submissions';
  const headers={'X-ClientID':env.EDGE_CLIENT_ID,Authorization:'ApiKey '+env.EDGE_API_KEY};
  async function operation(path,type,body){
    const r=await request(base+path,{method:'POST',headers:{...headers,'Content-Type':type},body});
    if(r.status!==202) throw Error('Expected Edge acceptance');
    const op=id(r.headers.get('location')?.split('/').filter(Boolean).pop());
    await poll(async()=>{
      const result=await (await request(base+path+'/operations/'+op,{headers})).json();
      if(result.status==='InProgress') return false;
      if(result.status!=='Succeeded') throw Error('Edge operation failed. Check Partner Center.');
      return true;
    });
  }
  await operation('/draft/package','application/zip',zip('edge'));
  await operation('','application/json',JSON.stringify({notes}));
  return true;
}
const store=process.argv[2];
if(!['edge','firefox'].includes(store)) throw Error('Select edge or firefox');
const keys=store==='edge'?['EDGE_PRODUCT_ID','EDGE_CLIENT_ID','EDGE_API_KEY']:['AMO_JWT_ISSUER','AMO_JWT_SECRET'];
const missing=keys.filter(k=>!env[k]?.trim());
if(missing.length) throw Error('Missing GitHub secrets: '+missing.join(', '));
console.log(store,version,await (store==='edge'?edge():firefox())?'submitted for review':'already current');
