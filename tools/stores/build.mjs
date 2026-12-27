import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync, copyFileSync, mkdtempSync, readdirSync } from 'node:fs';
import { resolve } from 'node:path';

mkdirSync('out', {recursive:true});
const root = mkdtempSync(resolve('out/store-build-'));
const manifest = JSON.parse(readFileSync('extension/manifest.json'));
const {version} = manifest;
if (!/^\d+\.\d+\.\d+$/.test(version)) throw Error('Invalid extension version');
const files = readdirSync('extension').filter(f => /^[\w.-]+\.(js|html|png|svg)$/.test(f));
for (const dir of ['extension','edge','source/extension']) mkdirSync(root+'/'+dir,{recursive:true});
for (const f of [...files,'manifest.json']) {
  for (const dir of ['extension','source/extension']) copyFileSync('extension/'+f,root+'/'+dir+'/'+f);
}
for (const f of files) copyFileSync('extension/'+f,root+'/edge/'+f);
delete manifest.key;
writeFileSync(root+'/edge/manifest.json',JSON.stringify(manifest,null,2));
for (const dir of ['/','/source/']) copyFileSync('build-firefox.cjs',root+dir+'build-firefox.cjs');
execFileSync(process.execPath,['build-firefox.cjs'],{cwd:root});
writeFileSync(root+'/source/README.txt',`Wave ${version} for Firefox. Use Node.js 22 or newer with npm in this directory.
node build-firefox.cjs
npx --yes web-ext@10.10.0 build --source-dir out/firefox --ignore-files chrome-worker.js
Compare extracted files. ZIP ordering and timestamps may differ.
JavaScript is readable and copied without transpilation or minification.
`);
for (const [store,dir] of Object.entries({firefox:'out/firefox',edge:'edge',source:'source'})) {
  const archive = resolve('out',store+'-'+version+'.zip');
  const cwd = root+'/'+dir;
  const entries = readdirSync(cwd).filter(f=>store!=='firefox'||f!=='chrome-worker.js');
  if (process.platform==='win32') execFileSync('tar',['-acf',archive,...entries],{cwd});
  else {
    execFileSync('zip',['-qr',root+'/'+store+'.zip',...entries],{cwd});
    copyFileSync(root+'/'+store+'.zip',archive);
  }
  console.log(archive);
}
