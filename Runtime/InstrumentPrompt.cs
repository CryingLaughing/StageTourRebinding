using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Menu.Pages;
using RebirthClient.Menu.MainMenu;
using RebirthClient.Menu.SettingsMenu;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TourKeys;

internal static partial class SettingsEntry
{
    static readonly HashSet<IntPtr> prompted=new();
    static MainMenu mainMenu;
    static bool promptPending;
    static InputDevice openMatch;
    static float nextCheck,expires;

    static void InstallMatchPrompt(Harmony patches)
    {
        foreach(string method in new[]{"OnEnable","OnPlayerAddedOrRemoved"})
            patches.Patch(AccessTools.DeclaredMethod(typeof(MainMenu),method),
                postfix:new HarmonyMethod(typeof(SettingsEntry),nameof(SchedulePrompt)));
    }

    // Do not interrupt a song, party, transition or another dialog. Ask once
    // per connection and only if choosing the wrong name would change timing.
    static void SchedulePrompt(MainMenu __instance)
    {
        mainMenu=__instance;
        promptPending=true;
        nextCheck=Time.realtimeSinceStartup+.5f;
    }

    static void TickPrompt()
    {
        if(openMatch!=null)
        {
            if(Time.realtimeSinceStartup>expires||!openMatch.added){openMatch=null;return;}
            if(!Ready()||!tab)return;
            var device=openMatch;
            openMatch=null;
            RefreshJoined();
            if(!InstrumentStore.NeedsMatch(device)||!joined.Any(j=>j.device.Pointer==device.Pointer))return;
            sidebar.SelectNavigatable(tab,true,SelectionOrigin.Programmatically);
            ShowPreview();
            if(preview.activeInHierarchy)Choose(device);
            return;
        }
        if(Time.realtimeSinceStartup<nextCheck)return;
        promptPending=false;
        if(!mainMenu || !mainMenu.isActiveAndEnabled || MainMenu.IsInOpenParty())return;
        var page=mainMenu.GetComponent<Page>();
        var dialogs=mainMenu._dialogManager;
        if(!page || !dialogs)return;
        if(!mainMenu._started||page.PageManager.Transitioning||dialogs.IsDialogOpen||
            GlobalVariables.LoadingManager is not {IsLoading:false})
        {
            SchedulePrompt(mainMenu);
            return;
        }
        if(!page.IsCurrentPage)return;
        RefreshJoined();
        var deviceToMatch=joined.FirstOrDefault(j=>InstrumentStore.NeedsMatch(j.device)&&!prompted.Contains(j.device.Pointer)).device;
        if(deviceToMatch==null)return;
        var target=mainMenu.transform.parent.GetComponentInChildren<SettingsMenu>(true)?.GetComponent<Page>();
        if(!target||!target.PageConfig)return;
        var names=InstrumentStore.Candidates(deviceToMatch);
        foreach(var item in joined)
            if(InstrumentStore.NeedsMatch(item.device) && InstrumentStore.Candidates(item.device).SequenceEqual(names))
                prompted.Add(item.device.Pointer);

        Il2CppSystem.Action<Dialog> Answer(bool match)=>
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Dialog>>((Action<Dialog>)(dialog=>{
                dialog.Dismiss();
                if(!match||!page||!page.IsCurrentPage||!target||!deviceToMatch.added)return;
                openMatch=deviceToMatch;
                expires=Time.realtimeSinceStartup+30f;
                page.PushPage(target.PageConfig);
            }));
        dialogs.SpawnTwoButtonDialog("Match instrument",
            "The game can’t tell these instruments apart. Match a saved name to use its timing, or choose Later to keep player timing.",
            "Match now",Answer(true),"Later",Answer(false));
    }
}
