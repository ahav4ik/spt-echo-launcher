using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using EFT.UI;
class Program
{
 static void Main(){
    var key=Guid.NewGuid().ToString("N");
    var stem=Path.Combine(Path.GetTempPath(),"spt-echo-"+key);
    Environment.SetEnvironmentVariable("SPT_ECHO_GAME",key);
    var plugin=new Echo.ExitGuard();
    void Invoke(string m)=>plugin.GetType().GetMethod(m,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(plugin,null);
    Invoke("Awake");
    void Test(string name,bool allowed=false,string cmd="exit",int seconds=4)
    {
        var id=Guid.NewGuid().ToString("N");
        int last=Application.Count;
        File.WriteAllText(stem+".request",cmd+":"+id+":"+DateTime.UtcNow.AddSeconds(seconds).Ticks);
        Time.realtimeSinceStartup+=1;Invoke("Update");
        Time.realtimeSinceStartup+=1;Invoke("Update");
        if(Application.Count!=last+(allowed?1:0))throw new Exception(name);
        Console.WriteLine("OK "+name);
    }
    try{
        Test("loading");
        var menu=UnityEngine.Object.Menu=new MenuScreen();
        menu._inGameScreenStatus=true;
        Test("raid");
        menu._inGameScreenStatus=false;UnityEngine.Object.World=new EFT.GameWorld();
        Test("world active");
        UnityEngine.Object.World=null;menu.isActiveAndEnabled=false;
        Test("main menu hidden");
        menu.isActiveAndEnabled=true;menu._playButton.isActiveAndEnabled=false;
        Test("play hidden");
        menu._playButton.isActiveAndEnabled=true;menu._exitButton.isActiveAndEnabled=false;
        Test("exit hidden");
        menu._exitButton.isActiveAndEnabled=true;
        Test("expired",false,"exit",-3);Test("unexpected command",false,"quit");
        Test("probe only",false,"test");
        Test("one quit across repeated updates",true);
    }finally{File.Delete(stem+".request");File.Delete(stem+".reply");}
 }
}
namespace EFT{public class GameWorld {}}
namespace EFT.UI{public class MenuScreen:Behaviour{public bool _inGameScreenStatus;public Behaviour _playButton=new(),_exitButton=new();}}
namespace UnityEngine{
 public class Behaviour{public bool enabled=true,isActiveAndEnabled=true;}
 public static class Application{ public static int Count;public static void Quit()=>Count++; }
 public static class Time{public static float realtimeSinceStartup;}
 public class Object{public static MenuScreen Menu;public static EFT.GameWorld World; public static T FindObjectOfType<T>() where T:class =>typeof(T)==typeof(MenuScreen)?Menu as T:World as T;}
}
namespace BepInEx{
 public class BepInPlugin:Attribute{public BepInPlugin(string a,string b,string c){}}
 public class BepInProcess:Attribute{public BepInProcess(string a){}}
 public class BaseUnityPlugin:Behaviour{public class Logger{public static void LogWarning(string m)=>throw new Exception(m);}}
}
