const fs=require("node:fs");
const dest="out/firefox";
fs.mkdirSync(dest,{recursive:true});
for(const name of fs.readdirSync("extension").filter(n=>/\.(html|js|png|svg)$/.test(n)))
  fs.copyFileSync("extension/"+name,dest+"/"+name);
const manifest=require("./extension/manifest.json");
delete manifest.key;
manifest.page_action={
  default_icon:"pdf-download.svg", default_title:"PDF’yi Wave ile indir", pinned:true,
  show_matches:["*://*/*.pdf","*://*/*.pdf?*","*://*/*.PDF","*://*/*.PDF?*"]
};
manifest.host_permissions=manifest.content_scripts[0].matches;
manifest.permissions.push("webRequestBlocking");
manifest.background={scripts:["handoff.js","streams.js","background.js"]};
manifest.browser_specific_settings={gecko:{
  id:"akis-video@akis.local",strict_min_version:"142.0",
  data_collection_permissions:{required:["none"]}
}};
fs.writeFileSync(dest+"/manifest.json",JSON.stringify(manifest,null,2));
