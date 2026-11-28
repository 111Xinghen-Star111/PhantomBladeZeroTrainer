using System;
using System.Collections.Generic;
namespace PBZ {
 public sealed class Feature {
  public long Id;public string Name,English,Group,Hint,Key,HealthError;public uint KeyCode,Modifiers;public bool Active,RecoveryRequired;
  public Feature(long id,string name,string english,string group,string hint,string key,uint vk,uint mods){Id=id;Name=name;English=english;Group=group;Hint=hint;Key=key;KeyCode=vk;Modifiers=mods;}
  public static List<Feature> All(){return new List<Feature>{
   new Feature(1337142242,"无敌 / 忽略受击","God Mode / Ignore Hit","战斗","阻止针对玩家的受击伤害","Num 1",0x61,0),
   new Feature(1337142267,"霸体","Hyper Armor","战斗","提高普通受击抗打断等级，保留掉血。已由用户实战验证。","Alt + Num 7",0x67,1),
   new Feature(1337142268,"禁用瞬身","Disable Flash Step","战斗","停用格挡＋闪避触发的瞬身效果，保留已点亮的天赋与前置条件。请在非战斗时切换。","Alt + Num 8",0x68,1),
   new Feature(1337142248,"无摔落伤害","No Fall Damage","战斗","防止玩家受到高处坠落伤害","Num 2",0x62,0),
   new Feature(1337142250,"伤害倍率","Damage Multiplier","战斗","分别设置玩家与敌人造成的伤害倍率","Num 8",0x68,0),
   new Feature(1337142263,"伤害飘字","Damage Numbers","战斗","显示原生伤害与资源变化数字；“精”为精华回复，关闭恢复原状态","Alt + Num 4",0x64,1),
   new Feature(6,"自动防御","Auto Guard","战斗","自动执行防御，可与自动弹反分别开启","Num 6",0x66,0),
   new Feature(7,"自动弹反","Auto Parry","战斗","自动执行弹反","Num 7",0x67,0),
   new Feature(1337142265,"自动闪避（待实测）","Auto Dodge","战斗","利用原生来袭攻击帧触发闪避；保留动作与冷却限制，当前仅离线验证","Alt + Num 6",0x66,1),
   new Feature(1337142260,"完美格挡窗口","Perfect Guard Window","战斗","分别调整普通／破防状态的窗口帧数；使用当前难度共享配置，实际判定待实战验证","Alt + Num 1",0x61,1),
   new Feature(1337142261,"完美闪避窗口","Perfect Dodge Window","战斗","调整普通闪避完美判定效果的持续时间；可能同时延长闪避免伤，动作结束可提前终止","Alt + Num 2",0x62,1),
   new Feature(1337142262,"处决生命阈值","Execution Health Threshold","战斗","增加玩家普通／破防处决阈值的百分点；仍须满足游戏的处决条件，待实战验证","Alt + Num 3",0x63,1),
   new Feature(1337142254,"隐身 / 敌人迟钝","Stealth Mode / Dumb Enemies","战斗","修改敌人感知相关行为","Num 9",0x69,0),
   new Feature(1337142258,"行走动画速度","Walking Animation Speed","战斗","1–5 倍；实机仅确认行走动画变化，不能用于调整攻击或闪避速度","Ctrl + Num 8",0x68,2),
   new Feature(1337142264,"饰品多选","Accessory Multiselection","资源","扫描完整饰品目录并多选；未获得的先获取再启用，关闭清理额外效果并保留原本装备","Alt + Num 5",0x65,1),
   new Feature(1337142243,"杀气不减少","No Sha-Chi Decrease","资源","阻止玩家杀气资源消耗","Num 3",0x63,0),
   new Feature(1337142244,"杀气精华充满","Full Sha-Chi Essence","资源","保持对应的玩家特殊资源","Num 4",0x64,0),
   new Feature(1337142249,"消耗品不减少","Infinite Consumables","资源","阻止对应的物品消耗","Num 5",0x65,0),
   new Feature(1337142253,"免费特性","Free Traits","资源","免除对应特性相关消耗\n开启前请先打开一次游戏内的特性／技能树菜单","Num 0",0x60,0),
   new Feature(1337142247,"残尘编辑","Remnant Dust Editor","资源","查看当前数量，输入新数量后主动应用","Ctrl + Num 2",0x62,2),
   new Feature(1337142245,"物品生成","Open Item Spawner","工具","分类浏览与名称／ID 搜索；选择物品和数量后主动提交","Ctrl + Num 1",0x61,2),
   new Feature(1337142246,"物品与对象 ESP","Open ESP Menu","探索","选择显示类别与距离，叠加显示已加载对象","Ctrl + Num 3",0x63,2),
   new Feature(8,"去除地图迷雾","Disable Map Fog","探索","修改地图绘制中的迷雾行为","Ctrl + Num 4",0x64,2),
   new Feature(1337142255,"穿墙 / 飞行","NoClip / Fly","探索","WASD 移动，空格上升，Shift 下降；支持手柄","Ctrl + Num 5",0x65,2),
   new Feature(1337142256,"随地保存","Save Anywhere (F7)","工具","开启时呼出保存界面；F7 再次呼出","Ctrl + Num 6",0x66,2),
   new Feature(1337142257,"角色移动速度","Player Movement Speed","探索","步行、跑步、冲刺与蹲行倍率 1–5 倍；跑步效果待实机验证","Ctrl + Num 7",0x67,2)
  };}
 }
}
