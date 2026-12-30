using System;
using System.IO;
namespace Keybench {
    static class Checks {
        static void Expect(bool ok){if(!ok)throw new Exception("Check failed");}
        public static void Main(){
            var s=new Snapshot{SM=40,Power=160,Watts=16,Temp=40};
            Expect(Engine.Idle(s));
            foreach(double? w in new double?[]{null,-1,99,double.NaN}){s.Watts=w;Expect(!Engine.Idle(s));}
            s.Watts=20;s.Power=0;Expect(!Engine.Idle(s));
            s.Power=160;s.Temp=70;Expect(!Engine.Idle(s));
            Expect(!Snapshot.Gain(1,0).HasValue && !Snapshot.Gain(null,1).HasValue);
            Expect(Math.Abs(Snapshot.Gain(36,30).Value-20)<0.0001);
            const string bdf="0000:03:00.0";
            string input=String.Join("\n",new[]{
                "loader::logging: log file sample opened on boot volume",
                "loader: TX: ===== target 1/1: 10de:abcd @ "+bdf+" =====",
                "loader::tx: TX: execution verified",
                "loader::tx: POST-FLR: verified (example)",
                "loader::tx_booter: POST-GOP: diagnostic line",
                "loader::tx_booter: POST-GOP: unlock intact (example)",
                "loader::tx: FINAL: transaction complete, all DMA released",
                "loader: SELECTOR RESULT: transaction complete",
                "loader::tx: HANDOFF-OUT: example ga/ada:ss0_unlock=true ss1_unlock=true plm_open=true",
                "loader: TX: multi-GPU pass complete (1 target(s): 1 attempted, 0 skipped - example)",
                @"loader::chainload: CHAIN-BOOT: firmware resolve: example -> '\EFI\Microsoft\Boot\bootmgfw.efi' ok",
                "loader::chainload: CHAIN: LoadImage (FromDevicePath)",
                "loader::chainload: CHAIN-BOUNDARY: LoadImage ok - OS loader image resident",
                "loader::chainload: CHAIN-BOUNDARY: StartImage enter - control passes to the OS loader"});
            Expect(Engine.ValidBootLog(input,bdf));
            foreach(string test in new[]{input+"\nfailed",input+"\n"+input,input.Replace("verified","unknown"),
                input.Replace(bdf,"0000:06:00.0"),input.Replace("plm_open=true","plm_open=false"),
                input.Replace("1/1","2/2"),input.Replace("StartImage","Unknown"),""})Expect(!Engine.ValidBootLog(test,bdf));
            Console.WriteLine("PASS: idle, calculation and boot record checks");
        }
    }
}
