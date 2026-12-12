using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using RebirthClient.Common;
using RebirthClient.Common.Loading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TourKeys;

[BepInPlugin("local.stagetour.rebinding", "Stage Tour Rebinding", "1.0.0")]
public sealed class RebindingPlugin : BasePlugin
{
    public override void Load()
    {
        const string build="1CB0943B680B5D9E221CDA6E0ED21D92363B72A1001631306C59F1A1F79629C3";
        using var file=File.OpenRead(Path.Combine(Paths.GameRootPath,"StageTour_Data","il2cpp_data","Metadata","global-metadata.dat"));
        using var sha=SHA256.Create();
        if(Convert.ToHexString(sha.ComputeHash(file))!=build)
        {
            Log.LogWarning("Rebinding disabled. This version supports Stage Tour build 27266962.");
            return;
        }
        BindingMenu.Install(new Harmony("local.stagetour.rebinding"),Log);
        AddComponent<RebindingDriver>();
        Log.LogInfo("Controls registered for Settings.");
    }
}

public sealed class RebindingDriver:MonoBehaviour
{
    public RebindingDriver(IntPtr ptr):base(ptr) { }
    private void Update()
    {
        BindingMenu.Tick();
    }
    private void OnDestroy() => BindingMenu.Close();
}

internal static class Storage
{
    internal static string DirectoryName=>Path.Combine(Paths.ConfigPath,"StageTourRebinding");
    internal static string FileName(string name)=>Path.Combine(DirectoryName,name+".json");
    const string Active="Active";
    internal static bool Exists(string name=Active)=>File.Exists(FileName(name));
    internal static string Read(string name=Active)
    {
        var path=FileName(name);
        if(new FileInfo(path).Length>524288) throw new InvalidDataException("The profile is too large.");
        return File.ReadAllText(path);
    }
    internal static bool InMenu()=>SceneManager.GetSceneByBuildIndex((int)SceneIndex.Menu).isLoaded
        && !SceneManager.GetSceneByBuildIndex((int)SceneIndex.Gameplay).isLoaded
        && !SceneManager.GetSceneByBuildIndex((int)SceneIndex.Results).isLoaded;
    // File replacement and any input-system mutation run on Unity's main thread,
    // outside the native menu input callback.
    internal static void Save(Layouts layouts,string name=Active)
    {
        if(!InMenu()) throw new InvalidOperationException("Open Settings from the main menu to apply controls.");
        Directory.CreateDirectory(DirectoryName);
        var dest=FileName(name);
        string staging=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
        string data=layouts.Export();
        bool live=name==Active;
        var previous=layouts.Schemes.Select(s=>Scheme.Copy(s.Saved)).ToArray();
        try
        {
            using(var stream=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                byte[] bytes=Encoding.UTF8.GetBytes(data);
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            if(File.ReadAllText(staging)!=data) throw new IOException("Profile write failed.");
            if(live) Engine.Apply(layouts);
            try
            {
                if(File.Exists(dest)) File.Replace(staging,dest,dest+".bak");
                else File.Move(staging,dest);
            }
            catch
            {
                if(live)
                {
                    // Reapply the last accepted values, including rows that just changed.
                    var pending=layouts.Schemes.Select(s=>s.Rows).ToArray();
                    try
                    {
                        foreach(var s in layouts.Schemes) { s.Accept(); }
                        for(int i=0;i<pending.Length;i++) layouts.Schemes[i].Rows=previous[i];
                        Engine.Apply(layouts);
                        foreach(var s in layouts.Schemes) s.Accept();
                    }
                    finally { for(int i=0;i<pending.Length;i++) layouts.Schemes[i].Rows=pending[i]; }
                }
                throw;
            }
            if(live) foreach(var s in layouts.Schemes) s.Accept();
        }
        finally { if(File.Exists(staging)) File.Delete(staging); }
    }
}
