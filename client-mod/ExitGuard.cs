using System;
using System.IO;
using System.Reflection;
using BepInEx;
using EFT;
using EFT.UI;
using UnityEngine;

namespace Echo
{
    // Only handles requests scoped to this launch. All Unity reads and Quit run on the game thread.
    [BepInPlugin("local.spt-echo.save-confirmation","Echo.ExitGuard","2.0.0")]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class ExitGuard : BaseUnityPlugin
    {
        string request, reply, last;
        float next;
        static readonly FieldInfo InRaid=Field("_inGameScreenStatus"), Play=Field("_playButton"), Exit=Field("_exitButton");
        static FieldInfo Field(string name)=>typeof(MenuScreen).GetField(name,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance);
        void Awake()
        {
            string session=Environment.GetEnvironmentVariable("SPT_ECHO_GAME");
            if(!Guid.TryParseExact(session,"N",out _)){enabled=false;return;}
            string stem=Path.Combine(Path.GetTempPath(),"spt-echo-"+session);
            request=stem+".request";reply=stem+".reply";
        }
        static bool Visible(FieldInfo field,MenuScreen menu)
        {
            var button=field?.GetValue(menu) as Behaviour;
            return button!=null && button.isActiveAndEnabled;
        }
        static bool Safe()
        {
            var menu=UnityEngine.Object.FindObjectOfType<MenuScreen>();
            return menu!=null && menu.isActiveAndEnabled && InRaid?.GetValue(menu) is bool raid && !raid &&
                Visible(Play,menu) && Visible(Exit,menu) && UnityEngine.Object.FindObjectOfType<GameWorld>()==null;
        }
        void Update()
        {
            if(request==null || Time.realtimeSinceStartup<next)return;
            next=Time.realtimeSinceStartup+.45f;
            try
            {
                if(!File.Exists(request)||new FileInfo(request).Length>96)return;
                var msg=File.ReadAllText(request);
                if(msg==last)return;
                var parts=msg.Split(':');
                if(parts.Length!=3||!Guid.TryParseExact(parts[1],"N",out _)||
                    !long.TryParse(parts[2],out var until)||until<DateTime.UtcNow.Ticks ||
                    until>DateTime.UtcNow.AddSeconds(5).Ticks)return;
                bool exit=parts[0]=="exit";
                if(!exit && parts[0]!="test")return;
                bool safe=Safe();
                if(until<DateTime.UtcNow.Ticks || !File.Exists(request) || File.ReadAllText(request)!=msg)return;
                File.WriteAllText(reply+".tmp",(safe?(exit?"closing:":"menu:"):"busy:")+parts[1]);
                if(File.Exists(reply))File.Delete(reply);
                File.Move(reply+".tmp",reply);
                last=msg;
                if(exit && safe)Application.Quit();
            }
            catch(Exception ex){Logger.LogWarning(ex.Message);}
        }
    }
}
