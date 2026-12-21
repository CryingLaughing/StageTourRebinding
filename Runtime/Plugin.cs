using System;
using System.IO;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using RebirthClient.Menu.SplashScreen;
using RebirthClient.Common.Menu;
using UnityEngine;

namespace TourKeys;

[BepInPlugin("local.stagetour.rebinding", "Stage Tour Rebinding", "1.3.5")]
public sealed class RebindingPlugin:BasePlugin
{
    public override void Load()
    {
        const string build27266962="1CB0943B680B5D9E221CDA6E0ED21D92363B72A1001631306C59F1A1F79629C3";
        const string build27382270="E9E01F31CA0AF259D01011807E8199A9AB757457D3EDD4D28BA2226DB2B2C72D";
        try
        {
            using var file=File.OpenRead(Path.Combine(Paths.GameRootPath,"StageTour_Data","il2cpp_data","Metadata","global-metadata.dat"));
            using var sha=SHA256.Create();
            string metadata=Convert.ToHexString(sha.ComputeHash(file));
            if(metadata!=build27266962 && metadata!=build27382270)
            {
                Log.LogWarning($"Rebinding is untested on this STAGE TOUR build ({metadata}). Attempting to load.");
                BuildWarning.Install(Log);
            }
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException or CryptographicException)
        {
            Log.LogWarning("Rebinding disabled. The game build could not be verified. "+error.Message);
            return;
        }
        var patches=new Harmony("local.stagetour.rebinding");
        try
        {
            NativeGlyphs.Install(patches);
            Polish.Install(patches);
            EditorInput.Install(patches);
            BindingSafety.Install(patches);
            SchemeStore.Install(patches);
            SchemeTools.Install(patches);
            SettingsEntry.Install(patches);
            InstrumentTiming.Install(patches);
            CalibrationSync.Install(patches);
            patches.Patch(AccessTools.Method(typeof(SplashScreen),"OnEnable"),postfix:new HarmonyMethod(typeof(Restore),nameof(Restore.EnableControls)));
            AddComponent<RebindingDriver>();
        }
        catch(Exception error)
        {
            patches.UnpatchSelf();
            Log.LogError("Control Configuration could not be enabled. "+error);
        }
    }
}
public sealed class RebindingDriver:MonoBehaviour
{
    public RebindingDriver(IntPtr ptr):base(ptr) { }
    private void Update()
    {
        SchemeStore.Tick();
        Polish.Tick();
        SettingsEntry.TickInstruments();
        CalibrationSync.Tick();
    }
}

internal static class Restore
{
    internal static void EnableControls(SplashScreen __instance)
    {
        var button=__instance.transform.Find("Controls Button");
        if(!button || !button.GetComponent<ButtonNavigatable>())return;
        button.gameObject.SetActive(true);
        button.GetComponentInParent<HierarchicalNavGroup>(true)?.SetHierarchyDirty();
    }
}
