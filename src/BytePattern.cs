using System;
using System.Collections.Generic;
using System.Globalization;
namespace PBZ {
 public static class BytePattern {
  public static string Normalize(string pattern) {
   if(String.IsNullOrWhiteSpace(pattern))throw new FormatException("空的特征码");
   var bytes=new List<string>();
   foreach(string token in pattern.Split((char[])null,StringSplitOptions.RemoveEmptyEntries)){
    string part=token=="?"||token=="*"?"??":token;
    if(part.Length%2!=0)throw new FormatException("无效的特征码字节："+token);
    for(int i=0;i<part.Length;i++)if(part[i]!='?'&&!Uri.IsHexDigit(part[i]))throw new FormatException("无效的特征码字节："+token);
    for(int i=0;i<part.Length;i+=2)bytes.Add(part.Substring(i,2));
   }
   return String.Join(" ",bytes);
  }
  public static int[] Find(byte[] data,string pattern) {
   return Find(data,pattern,null);
  }
  public static int[] Find(byte[] data,string pattern,Action checkpoint) {
   string[] parts=Normalize(pattern).Split(' ');
   if(parts.Length==0)throw new FormatException("空的特征码");
   byte[] value=new byte[parts.Length],mask=new byte[parts.Length];
   for(int i=0;i<parts.Length;i++){
    string p=parts[i];if(p=="?"||p=="*")p="??";
    if(p.Length!=2)throw new FormatException("无效的特征码字节："+p);
    for(int n=0;n<2;n++){
     if(p[n]=='?')continue;
     int digit=Int32.Parse(p[n].ToString(),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
     value[i]|=(byte)(digit<<(n==0?4:0));mask[i]|=(byte)(15<<(n==0?4:0));
    }
   }
   var found=new List<int>();int anchor=0;
   for(int i=0;i<mask.Length;i++)if(mask[i]==255){anchor=i;break;}
   for(int i=0;i<=data.Length-parts.Length;i++){
    if(checkpoint!=null&&(i&0xFFFF)==0)checkpoint();
    if((data[i+anchor]&mask[anchor])!=value[anchor])continue;
    bool match=true;for(int j=0;j<parts.Length;j++)if((data[i+j]&mask[j])!=value[j]){match=false;break;}
    if(match)found.Add(i);
   }
   return found.ToArray();
  }
 }
}
