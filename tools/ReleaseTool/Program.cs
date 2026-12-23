using System.Security.Cryptography;
using Akis;

const string name="oktayoss.Wave.Releases.v1";
if(args is ["init"]){
    if(!CngKey.Exists(name)){
        var options=new CngKeyCreationParameters{KeyUsage=CngKeyUsages.Signing,ExportPolicy=CngExportPolicies.AllowExport};
        options.Parameters.Add(new CngProperty("Length",BitConverter.GetBytes(3072),CngPropertyOptions.None));
        using var created=CngKey.Create(CngAlgorithm.Rsa,name,options);
    }
    using var stored=CngKey.Open(name);
    using var rsa=new RSACng(stored);
    Console.WriteLine(rsa.ExportSubjectPublicKeyInfoPem());
    return;
}
if(args.Length!=2)throw new ArgumentException("sign | verify | live <version>");
var version=Version.Parse(args[1]);
var path=Path.Combine("out",$"Wave-Setup-{version}.exe");
if(args[0]=="live"){
    var remote=await Release.Latest();
    if(remote!=version)throw new InvalidDataException($"Expected {version}, found {remote}");
    var fetched=await Release.Fetch(version);
    try{
        using var local=File.OpenRead(path);
        using var download=File.OpenRead(fetched);
        if(!SHA256.HashData(local).SequenceEqual(SHA256.HashData(download)))throw new InvalidDataException();
    }finally{File.Delete(fetched);Directory.Delete(Path.GetDirectoryName(fetched)!);}
    Console.WriteLine($"PASS GitHub latest, download, signature, version, SHA256 {version}");
    return;
}
if(args[0]=="sign"){
    using var stored=CngKey.Open(name);
    using var rsa=new RSACng(stored);
    using var input=File.OpenRead(path);
    var sig=rsa.SignData(input,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
    if(!Release.VerifyInstaller(path,sig,Release.PublicKey,version))throw new InvalidDataException("Wrong key or version");
    File.WriteAllBytes(path+".sig",sig);
}else if(args[0]!="verify")throw new ArgumentException();
if(!Release.VerifyInstaller(path,File.ReadAllBytes(path+".sig"),Release.PublicKey,version))throw new InvalidDataException();
Console.WriteLine($"PASS Wave {version} RSA-PSS");
