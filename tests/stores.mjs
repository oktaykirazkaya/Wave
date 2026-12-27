import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const {version}=JSON.parse(readFileSync('extension/manifest.json'));
for(const key of ['EDGE_PRODUCT_ID','EDGE_CLIENT_ID','EDGE_API_KEY','AMO_JWT_ISSUER','AMO_JWT_SECRET']) process.env[key]='test';
for(const store of ['firefox','edge']){
  for(const current of [false,true]){
    const remote=current?version:'0.0.1';
    const calls=[];
    globalThis.fetch=async(url,req)=>{
      calls.push(req.method||'GET');
      if(url.includes('edge.microsoft.com/extensionwebstorebase')) return new Response('<updatecheck version="'+remote+'.0"/>');
      if(url.includes('/operations/')) return Response.json({status:'Succeeded'});
      if(url.includes('/submissions')){
        assert.equal(req.headers.Authorization,'ApiKey test');
        return new Response(null,{status:202,headers:{location:'op-1'}});
      }
      assert.match(req.headers.Authorization,/^JWT /);
      if(url.endsWith('/versions/'+version+'/')) return new Response(null,{status:404});
      if(url.endsWith('/upload/')) return Response.json({uuid:'abc'});
      if(url.includes('/upload/abc/')) return Response.json({processed:true,valid:true,version});
      if(url.endsWith('/versions/')){
        assert.ok(req.body.get('source').size);
        return Response.json({version});
      }
      return Response.json({current_version:{version:remote}});
    };
    process.argv[2]=store;
    process.stdout.write('[mock] ');
    await import('../tools/stores/publish.mjs?'+store+current);
    assert.deepEqual(calls,current?['GET']:store==='edge'?['GET','POST','GET','POST','GET']:['GET','GET','POST','GET','POST']);
  }
}
console.log('Mock store checks passed');
