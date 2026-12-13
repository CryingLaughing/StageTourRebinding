using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Pages;
using RebirthClient.Common.Players;
using RebirthClient.Menu.Calibration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TourKeys;
internal static partial class SettingsEntry
{
    static readonly List<(InputDevice device,ButtonControl button)> keys=new();
    static string wanted;
    static int listenAfter,matchedFrame=-1;
    static float listenUntil;
    static InputDevice guidedDevice;
    static InputCalibrationMenu guide;
    static DeviceTypeForCalibration kind;
    static LocalPlayer owner;
    static bool guideLost,resumeTiming,starting;
    static int? result;
    static float guideDeadline;
    static bool guideSupported;

    static void InstallGuide(Harmony h)
    {
        try
        {
            h.Patch(AccessTools.DeclaredMethod(typeof(InputDeviceCalibrationAdjust),"StoreResults"),
                prefix:new HarmonyMethod(typeof(SettingsEntry),nameof(Capture)),
                postfix:new HarmonyMethod(typeof(SettingsEntry),nameof(EndCapture)));
            guideSupported=true;
        }
        catch(Exception e){Debug.LogWarning("Rebinding: guided calibration unavailable. "+e.Message);}
    }

    static bool MatchedThisFrame()=>Time.frameCount<=matchedFrame+1 && matchedFrame>=0;
    static void StopMatching()
    {
        keys.Clear();
        wanted=null;
    }

    static void BeginMatch(string name)
    {
        StopMatching();
        foreach(var item in joined)
        {
            if(!InstrumentStore.Candidates(item.device).Contains(name))continue;
            var controls=item.device.allControls;
            for(int i=0;i<controls.Count;i++)
            {
                var button=controls[i]?.TryCast<ButtonControl>();
                if(button!=null&&!button.noisy)keys.Add((item.device,button));
            }
        }
        if(keys.Count==0)throw new InvalidOperationException("Join with the instrument you want to match.");
        int index=Array.IndexOf(InstrumentStore.Candidates(selected),name);
        if(index>=0 && index<actions.Count)Focus(options[index].button);
        wanted=name;listenAfter=Time.frameCount+3;listenUntil=Time.realtimeSinceStartup+15f;
        subtitle.text="Press a fret, pad or button on "+name+". Back cancels.";
    }

    static void PollMatch()
    {
        if(wanted==null||Time.frameCount<listenAfter)return;
        if(Time.realtimeSinceStartup>=listenUntil)
        {
            StopMatching();note="No input detected. Select a name to try again.";redraw=true;return;
        }
        foreach(var pair in keys)
        {
            if(!pair.device.added||!pair.button.wasPressedThisFrame)continue;
            var d=pair.device;
            string name=wanted;
            StopMatching();matchedFrame=Time.frameCount;
            Guard(()=>{
                InstrumentStore.Match(d,name);
                CalibrationSync.Changed();
                selected=d;
                Show(ScreenMode.Instrument,0,name+" matched. Its saved timing is active.");
            });
            return;
        }
    }

    // Enter the game's input-only calibration page. The system audio/video
    // calibration page and microphone calibration remain entirely independent.
    static void BeginGuide()
    {
        if(!guideSupported||!Current(selected))throw new InvalidOperationException("Choose Adjust timing manually.");
        guide=settings.transform.parent.GetComponentInChildren<InputCalibrationMenu>(true);
        var page=guide?guide.GetComponent<Page>():null;
        if(!page||!page.PageConfig)
            throw new InvalidOperationException("Guided calibration is unavailable. Choose Adjust timing manually.");
        var target=joined.Single(x=>x.device.Pointer==selected.Pointer);
        guidedDevice=selected;
        owner=target.player;
        kind=target.midi?DeviceTypeForCalibration.Midi:DeviceTypeForCalibration.Primary;
        guideLost=false;result=null;starting=true;resumeTiming=false;
        guideDeadline=Time.realtimeSinceStartup+15f;
        returning=true;
        settings._page.PushPage(page.PageConfig);
        settings._page.PlaySubmitSound();
    }

    static bool GuidedOwner()
    {
        if(guideLost||guidedDevice is not {added:true})return false;
        RefreshJoined();
        return joined.Any(t=>t.player.Pointer==owner.Pointer && t.device.Pointer==guidedDevice.Pointer &&
            t.midi==(kind==DeviceTypeForCalibration.Midi))&&InstrumentStore.Candidates(guidedDevice).Length==0;
    }

    // Only intercept the specific player and instrument requested through
    // Controls. Keep the result as a draft until the user explicitly saves.
    static bool Capture(InputDeviceCalibrationAdjust __instance,out bool __state)
    {
        __state=CalibrationSync.Native;
        if(guidedDevice==null || !guide || __instance._menu?.Pointer!=guide.Pointer ||
           __instance._deviceType!=kind || __instance._inputTestingPlayer?.Pointer!=owner?.Pointer)
        {
            if(!CalibrationSync.StoreWizard(__instance))return false;
            // Let stock calibration run in its own device context. A primary
            // controller must never inherit a paired kit's saved timing.
            CalibrationSync.Native=true;
            return true;
        }
        try
        {
            double ms=__instance._lastLatencyResult.ToSeconds()*1000;
            if(GuidedOwner() && double.IsFinite(ms) && ms>=0 && ms<=999)
                result=(int)Math.Round(ms);
            else guideLost=true;
        }
        catch(Exception e){guideLost=true;Debug.LogWarning("Rebinding: calibration cancelled. "+e.Message);}
        return false;
    }

    static void EndCapture(bool __state)
    {
        CalibrationSync.Native=__state;
        CalibrationSync.Changed();
    }

    static void TickGuide()
    {
        if(resumeTiming && Ready())
        {
            resumeTiming=false;
            bool valid=GuidedOwner();
            selected=valid?guidedDevice:null;
            guidedDevice=null;owner=null;guide=null;
            if(!valid){Show(ScreenMode.Devices,0,"Calibration cancelled. Select your instrument again.");return;}
            if(result is int ms)
            {
                draft=ms;
                Show(ScreenMode.Edit,3,"Review the result and save it for everyone using this instrument.");
            }
            else Show(ScreenMode.Instrument);
            return;
        }
        if(!starting && !guideLost && result==null)return;
        if(!guide||!guide.isActiveAndEnabled||!guide._page.IsCurrentPage||guide._page.PageManager.Transitioning)return;
        if(result.HasValue||guideLost||Time.realtimeSinceStartup>guideDeadline||!GuidedOwner())
        {
            if(!result.HasValue)guideLost=true;
            starting=false;
            guide._page.PopPage();
            return;
        }
        var tabs=guide._tabs;
        for(int i=0;i<(tabs?.Count??0);i++)
        {
            var item=tabs[i];
            if(item?.GetPlayer()?.Pointer!=owner.Pointer||item.DeviceType!=kind)continue;
            starting=false;
            item.Focus();
            item.SelectTab();
            return;
        }
    }
}
