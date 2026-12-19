using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
static class Vault{
 internal static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BlackholeAir","Keys");
 static string PathOf(string id){return Path.Combine(Root,id+".dpapi");}
 static byte[] Purpose(string id){return Encoding.UTF8.GetBytes("BlackholeAir.v1."+id);}
 static void Validate(string id,string value){
 if(value.Length!=(id=="3Pro"?32:24)||!Regex.IsMatch(value,"^[0-9a-fA-F]+$"))throw new FormatException();}
 public static void Save(string id,string value){
 Validate(id,value);var raw=Encoding.ASCII.GetBytes(value);
 string dest=PathOf(id),tmp=dest+"."+Guid.NewGuid().ToString("N");
 try{
 var data=ProtectedData.Protect(raw,Purpose(id),DataProtectionScope.CurrentUser);
 Directory.CreateDirectory(Root);File.WriteAllBytes(tmp,data);
 if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
 }finally{Array.Clear(raw,0,raw.Length);if(File.Exists(tmp))File.Delete(tmp);}}
 public static string Load(string id){
 string file=PathOf(id);if(!File.Exists(file))return "";
 var raw=ProtectedData.Unprotect(File.ReadAllBytes(file),Purpose(id),DataProtectionScope.CurrentUser);
 try{string text=Encoding.ASCII.GetString(raw);Validate(id,text);return text;}finally{Array.Clear(raw,0,raw.Length);}}
 public static void Forget(string id){if(Directory.Exists(Root))File.Delete(PathOf(id));}
}
