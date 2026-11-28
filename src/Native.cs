using System;
using System.Runtime.InteropServices;
using System.Text;
namespace PBZ {
 internal static class Native {
  [StructLayout(LayoutKind.Sequential)] internal struct MBI {public IntPtr BaseAddress,AllocationBase;public uint AllocationProtect;public ushort PartitionId;public UIntPtr RegionSize;public uint State,Protect,Type;}
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool CloseHandle(IntPtr handle);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool ReadProcessMemory(IntPtr process,IntPtr address,byte[] data,UIntPtr size,out UIntPtr read);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool WriteProcessMemory(IntPtr process,IntPtr address,byte[] data,UIntPtr size,out UIntPtr written);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern UIntPtr VirtualQueryEx(IntPtr process,IntPtr address,out MBI info,UIntPtr size);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool VirtualProtectEx(IntPtr process,IntPtr address,UIntPtr size,uint protect,out uint oldProtect);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern IntPtr VirtualAllocEx(IntPtr process,IntPtr address,UIntPtr size,uint type,uint protect);
  [DllImport("kernel32.dll",SetLastError=true)]internal static extern bool VirtualFreeEx(IntPtr process,IntPtr address,UIntPtr size,uint type);
  [DllImport("kernel32.dll")]internal static extern bool FlushInstructionCache(IntPtr process,IntPtr address,UIntPtr size);
  [DllImport("kernel32.dll")]internal static extern bool IsWow64Process(IntPtr process,out bool wow);
  [DllImport("user32.dll")]internal static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]internal static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")]internal static extern IntPtr GetWindow(IntPtr hwnd,uint command);
  [DllImport("user32.dll")]internal static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
  internal delegate bool WindowVisitor(IntPtr hwnd,IntPtr parameter);
  [DllImport("user32.dll")]internal static extern bool EnumWindows(WindowVisitor visitor,IntPtr parameter);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]internal static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int length);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]internal static extern int GetClassName(IntPtr hwnd,StringBuilder name,int length);
  [DllImport("user32.dll")]internal static extern bool IsWindowVisible(IntPtr hwnd);
  [DllImport("user32.dll")]internal static extern bool IsIconic(IntPtr hwnd);
  [DllImport("user32.dll")]internal static extern bool GetClientRect(IntPtr hwnd,IntPtr rect);
  [DllImport("user32.dll")]internal static extern bool ClientToScreen(IntPtr hwnd,IntPtr point);
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]internal static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]internal static extern IntPtr SetWindowLongPtr(IntPtr hwnd,int index,IntPtr value);
  [DllImport("user32.dll")]internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("user32.dll")]internal static extern bool ShowWindow(IntPtr hwnd,int command);
  [DllImport("user32.dll",SetLastError=true)]internal static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
  [DllImport("user32.dll")]internal static extern bool UnregisterHotKey(IntPtr hwnd,int id);
  [DllImport("xinput1_4.dll")]internal static extern uint XInputGetState(uint index,out XState state);
  [StructLayout(LayoutKind.Sequential)]internal struct XState { public uint Packet;public ushort Buttons;public byte LeftTrigger,RightTrigger;public short LX,LY,RX,RY;}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]internal static extern IntPtr LoadLibrary(string path);
  [DllImport("kernel32.dll",CharSet=CharSet.Ansi,SetLastError=true)]internal static extern IntPtr GetProcAddress(IntPtr module,string name);
  [DllImport("dwmapi.dll")]internal static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 }
}
