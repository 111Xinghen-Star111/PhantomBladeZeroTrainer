using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace PBZ {
 // The index contains module-relative offsets only. The caller must first
 // verify the executable's SHA256; every hit is re-read from the live image.
 internal sealed class ModuleSignatureIndex {
  readonly Dictionary<string,long[]> entries=new Dictionary<string,long[]>(StringComparer.Ordinal);
  internal static ModuleSignatureIndex Parse(string text,string expectedHash){
   try{
    string[] lines=text.Replace("\r","").Split('\n');
    if(lines.Length<1||lines[0]!="PBZ-STATIC-SIGNATURES\t"+expectedHash)return null;
    var result=new ModuleSignatureIndex();
    foreach(string line in lines.Skip(1)){
     if(line.Length==0)continue;string[] parts=line.Split('\t');if(parts.Length!=2)return null;
     string pattern=BytePattern.Normalize(parts[0]).ToUpperInvariant();var offsets=new List<long>();
     foreach(string item in parts[1].Split(',')){long rva;if(!Int64.TryParse(item,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rva)||rva<0||rva>Int32.MaxValue)return null;offsets.Add(rva);}
     if(offsets.Count<1||offsets.Count>64||offsets.Distinct().Count()!=offsets.Count||result.entries.ContainsKey(pattern))return null;
     result.entries.Add(pattern,offsets.ToArray());
    }
    return result;
   }catch(FormatException){return null;}catch(OverflowException){return null;}
  }
  internal bool TryFind(string pattern,long imageBase,long imageSize,long start,long end,bool executable,Func<long,int,byte[]> read,Func<long,bool> imageCodePage,out long[] hits){
   hits=null;if(!executable||imageBase<0x10000||imageSize<1||imageSize>Int32.MaxValue||start!=imageBase||end-imageBase!=imageSize-1)return false;
   string normalized=BytePattern.Normalize(pattern).ToUpperInvariant();long[] offsets;if(!entries.TryGetValue(normalized,out offsets))return false;
   int length=normalized.Split(' ').Length;var found=new long[offsets.Length];
   for(int i=0;i<offsets.Length;i++){
    long rva=offsets[i];if(rva>imageSize-length||rva<0)return false;long address=imageBase+rva;
    if(!imageCodePage(address)||!imageCodePage(address+length-1))return false;
    byte[] bytes=read(address,length);if(bytes==null||bytes.Length!=length||!BytePattern.Find(bytes,normalized).SequenceEqual(new[]{0}))return false;
    found[i]=address;
   }
   hits=found;return true;
  }
 }
}