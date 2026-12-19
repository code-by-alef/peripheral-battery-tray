using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

sealed class Endpoint {
    public string Path, Id;
    public bool Usb,Ble=false;
    public bool Supported {get{return Ble||Allowed;}}
    public ushort Page, Usage, Input, Output;
    public bool Allowed {
        get {return Match(Path,Usb) && Page==0xff01 && Usage==16 && Input==65 && Output==65;}
    }
    public static bool Match(string path,bool usb) {
        return System.Text.RegularExpressions.Regex.IsMatch(path,@"^\\\\\?\\hid#vid_"+(usb?"a8a4":"a8a5")+@"&pid_2255&mi_02(?:&col[0-9a-f]{2})?#",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
}
class Sample {
    public int Percent;
    public bool Charging;
    public static Sample Parse(byte[] b,bool usb=false) {
        int i=b.Length==65 && b[0]==0?1:0;
        if(b.Length-i!=64 || b[i]!=170 || b[i+1]!=48 || b[i+2]!=165 ||
           (usb ? b[i+3]!=13+b[i+8]+b[i+9] : b[i+3]!=0x0b) || b[i+4]!=10 || b[i+5]!=1 || b[i+6]!=1 || b[i+7]!=1 ||
           b[i+8]>100 || b[i+9]>1) return null;
        return new Sample{Percent=b[i+8],Charging=b[i+9]==1};
    }
}
interface ITransport { Sample Query(Endpoint e,CancellationToken cancel); }
sealed partial class Hid : ITransport {
    [StructLayout(LayoutKind.Sequential)] struct InterfaceData {public int Size; public Guid Guid; public uint Flags; public IntPtr Reserved;}
    [StructLayout(LayoutKind.Sequential,Size=64)] struct Caps {public ushort Usage,Page,Input,Output;}
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle f,out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,out Caps caps);
    [DllImport("hid.dll")] static extern bool HidD_FlushQueue(SafeFileHandle f);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid g,string s,IntPtr w,int flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set,IntPtr dev,ref Guid g,int index,ref InterfaceData d);
    [DllImport("setupapi.dll",CharSet=CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set,ref InterfaceData d,IntPtr buffer,int size,out int need,IntPtr dev);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,int share,IntPtr sa,int mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)] static extern unsafe bool ReadFile(SafeFileHandle f,byte* buf,int len,IntPtr count,NativeOverlapped* ov);
    [DllImport("kernel32.dll",SetLastError=true)] static extern unsafe bool WriteFile(SafeFileHandle f,byte* buf,int len,IntPtr count,NativeOverlapped* ov);
    [DllImport("kernel32.dll")] static extern unsafe bool CancelIoEx(SafeFileHandle f,NativeOverlapped* ov);
    [DllImport("kernel32.dll",SetLastError=true)] static extern unsafe bool GetOverlappedResult(SafeFileHandle f,NativeOverlapped* ov,out int n,bool wait);
    static SafeFileHandle Open(string path,uint rights) {
        var f=CreateFile(path,rights,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
        if(f.IsInvalid) throw new Exception("Open "+Marshal.GetLastWin32Error());
        return f;
    }
    static Endpoint Describe(string path,SafeFileHandle f) {
        IntPtr p;
        if(!HidD_GetPreparsedData(f,out p)) throw new Exception("Descriptor");
        try {
            Caps c;
            if(HidP_GetCaps(p,out c)!=0x110000) throw new Exception("Caps");
            using(var hash=SHA256.Create())
                return new Endpoint{Path=path,Usb=Endpoint.Match(path,true),Usage=c.Usage,Page=c.Page,Input=c.Input,Output=c.Output,
                    Id=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant())),0,8).Replace("-","")};
        } finally {HidD_FreePreparsedData(p);}
    }
    public static List<Endpoint> Find() {
        var list=new List<Endpoint>();
        Guid g; HidD_GetHidGuid(out g);
        var set=SetupDiGetClassDevs(ref g,null,IntPtr.Zero,18);
        if(set==new IntPtr(-1)) throw new Exception("SetupAPI");
        try {
            var d=new InterfaceData{Size=Marshal.SizeOf(typeof(InterfaceData))};
            for(int i=0;SetupDiEnumDeviceInterfaces(set,IntPtr.Zero,ref g,i,ref d);i++){
                int n;
                SetupDiGetDeviceInterfaceDetail(set,ref d,IntPtr.Zero,0,out n,IntPtr.Zero);
                if(n<8 || n>65536) continue;
                var b=Marshal.AllocHGlobal(n);
                try {
                    Marshal.WriteInt32(b,8);
                    if(!SetupDiGetDeviceInterfaceDetail(set,ref d,b,n,out n,IntPtr.Zero)) continue;
                    string path=Marshal.PtrToStringUni(IntPtr.Add(b,4));
                    if(Endpoint.Match(path,true)||Endpoint.Match(path,false))
                        using(var f=Open(path,0)) list.Add(Describe(path,f));
                } finally {Marshal.FreeHGlobal(b);}
            }
        } finally {SetupDiDestroyDeviceInfoList(set);}
        return list;
    }
    // Keep the pinned report and OVERLAPPED alive through cancellation completion.
    static unsafe void Transfer(SafeFileHandle f,byte[] report,bool send,int ms,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        using(var done=new ManualResetEvent(false))
        fixed(byte* ptr=report) {
            var ov=new NativeOverlapped{EventHandle=done.SafeWaitHandle.DangerousGetHandle()};
            var waits=new WaitHandle[]{done,token.WaitHandle};
            bool ok=send?WriteFile(f,ptr,65,IntPtr.Zero,&ov):ReadFile(f,ptr,65,IntPtr.Zero,&ov);
            if(!ok && Marshal.GetLastWin32Error()!=997) throw new Exception("HID I/O "+Marshal.GetLastWin32Error());
            int count;
            if(!ok && WaitHandle.WaitAny(waits,ms)!=0){
                CancelIoEx(f,&ov);
                GetOverlappedResult(f,&ov,out count,true);
                token.ThrowIfCancellationRequested();
                throw new TimeoutException("Timeout");
            }
            if(!GetOverlappedResult(f,&ov,out count,true)||count!=65) throw new Exception("HID length");
        }
    }
    static byte[] Request(){
        var report=new byte[65];
        new byte[]{0,85,48,165,11,46,1,1,1}.CopyTo(report,0);
        return report;
    }
    public Sample Query(Endpoint e,CancellationToken token) {
        if(!e.Allowed) throw new Exception("Unsupported");
        using(var f=Open(e.Path,0xc0000000)){
            if(!Describe(e.Path,f).Allowed || !HidD_FlushQueue(f)) throw new Exception("Descriptor/queue");
            var b=Request();
            Transfer(f,b,true,400,token);
            var t=Stopwatch.StartNew();
            while(t.ElapsedMilliseconds<1000){
                Transfer(f,b,false,Math.Max(1,1000-(int)t.ElapsedMilliseconds),token);
                #if DIAGNOSTIC
                if(b[0]==0&&b[1]==170&&b[2]==48)Console.WriteLine(BitConverter.ToString(b,1,10));
#endif
                var value=Sample.Parse(b,e.Usb);
                if(value!=null)return value;
            }
            throw new Exception("Invalid frame");
        }
    }
}
