using System;
using System.Collections.Generic;
using System.Linq;
using EliteSDF;
using Gilzoide.FlexUi;
using Gilzoide.FlexUi.Yoga;
using HarmonyLib;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Input;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Menu.Bindings;
using RebirthCommon.Info;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TourKeys;

// Everything here is decorative. The game still creates the actual buttons,
// maintains its navigation group and decides which binding a row edits.
internal static class ControlsArt
{
    const string Keyboard = "Vocal Tutorial_Keyboard", Guitar = "Tutorials_LeadGroove_Guitar",
        Kit = "Tutorials_Drums_Drums", Xbox = "Tutorials_Gamepad_XboxController",
        Switch = "Tutorials_Gamepad_Switch2Controller", PS = "Tutorials_Gamepad_PS5Controller",
        KeyFace = "T_UI_ControllerIcons_GenericKey", Directions = "T_UI_ControllerIcons_Navigate";
    static readonly string[] Maps = { "Menu","FiveFretGuitar","FourLaneDrums","FourLaneGamepad","FiveLaneGamepad","Vocals" };
    static readonly string[] Badges = { Directions,"FiveFretGuitar","FourLaneDrums","FourLanePad","FiveLanePad","Vocals" };
    static readonly string[] Players = { "Player1_Icon","Player2_Icon","Player3_Icon","Player4_Icon" };
    static readonly Dictionary<string,Sprite> art = new(StringComparer.Ordinal);
    static readonly Color Ink = new(.051f,.053f,.088f,.95f), Navy = new(.112f,.132f,.225f,.96f);
    static readonly Color Sky = new(.514f,.745f,.945f);
    static Transform sidebar;
    static TMP_FontAsset heading, body;
    static Sprite slicedKey;
    static ListDialog picker;
    static Image preview;
    static IntPtr last;
    static bool warned;

    internal static void Install(Harmony patches)
    {
        try
        {
            patches.Patch(AccessTools.Method(typeof(BindingsPage),nameof(BindingsPage.PromptSelectDevice)),
                postfix:new HarmonyMethod(typeof(ControlsArt),nameof(Devices)));
            patches.Patch(AccessTools.Method(typeof(ActionNavItem),nameof(ActionNavItem.Initialize),
                new[]{typeof(BindingsPage),typeof(InputAction)}),
                postfix:new HarmonyMethod(typeof(ControlsArt),nameof(ActionRow)));
        }
        catch(Exception e){Warn(e);}
    }

    static void Warn(Exception error)
    {
        if(warned)return;
        warned=true;
        Debug.LogWarning("Controls artwork unavailable: "+error);
    }

    // The menu scene already holds the tutorial and instrument atlases. Keep
    // only the sprites used here and rebuild the cache when the scene changes.
    internal static void Prepare(Transform canvas)
    {
        if(sidebar||!canvas)return;
        try
        {
            var source=canvas.Find("SettingsMenu/SafeZone/Sidebar/General");
            if(!source)return;
            sidebar=source;
            heading=source.Find("ButtonText")?.GetComponent<TMP_Text>()?.font;
            var settings=canvas.Find("SettingsMenu").GetComponent<RebirthClient.Menu.SettingsMenu.SettingsMenu>();
            body=settings?._generalSettingsTab?.transform.Find("TitleSection/Subtitle")?.GetComponent<TMP_Text>()?.font;
            var wanted=new HashSet<string>(Badges,StringComparer.Ordinal) {
                Keyboard,Guitar,Kit,Xbox,Switch,PS,KeyFace,"FiveFretRhythm","ProDrums","Band","Vocal Tutorial_Mic" };
            wanted.UnionWith(Players);
            if(slicedKey)Object.Destroy(slicedKey);
            slicedKey=null;
            art.Clear();
            foreach(var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if(!sprite)continue;
                string id=sprite.name;
                if(wanted.Remove(id))art.Add(id,sprite);
                if(wanted.Count==0)break;
            }
            // Give the blank game keycap stretchable edges for keys such as
            // Right Control. This sprite shares the original atlas texture.
            var key=Get(KeyFace);
            if(key&&key.packingRotation==SpritePackingRotation.None)
            {
                var region=key.textureRect;
                if(region.width>=80&&region.height>=80)
                    slicedKey=Sprite.Create(key.texture,region,new Vector2(.5f,.5f),key.pixelsPerUnit,
                        0,SpriteMeshType.FullRect,new Vector4(31,31,31,31));
            }
        }
        catch(Exception e){Warn(e);}
    }

    static Sprite Get(string name) => name!=null && art.TryGetValue(name,out var sprite) && sprite ? sprite : null;
    internal static Sprite KeySprite => Get(KeyFace);
    internal static Sprite Badge(int index) => (uint)index<Players.Length ? Get(Players[index]) : null;
    internal static Sprite InstrumentBadge(Instrument instrument) => Get(instrument==Instrument.Harmony ? "Vocals" : instrument.ToString());
    internal static Sprite InstrumentArt(Instrument instrument,InputDevice device) => instrument switch {
        Instrument.FourLanePad or Instrument.FiveLanePad when device?.layout!="Keyboard" => DeviceArt(device),
        _ => Get(instrument switch {
        Instrument.FiveFretGuitar or Instrument.FiveFretRhythm => Guitar,
        Instrument.FourLaneDrums or Instrument.ProDrums => Kit,
        Instrument.Vocals or Instrument.Harmony => "Vocal Tutorial_Mic",
        Instrument.FourLanePad or Instrument.FiveLanePad => Xbox,
        _ => null }) };
    internal static Sprite DeviceArt(InputDevice device)
    {
        if(device==null)return null;
        var info=(device.layout+" "+device.displayName+" "+device.name+" "+device.description.product).ToLowerInvariant();
        if(info.Contains("keyboard"))return Get(Keyboard);
        if(info.Contains("guitar")||info.Contains("fret"))return Get(Guitar);
        if(info.Contains("drum")||info.Contains("midi"))return Get(Kit);
        if(info.Contains("dualshock")||info.Contains("dualsense")||info.Contains("playstation")||info.Contains("ps5"))return Get(PS);
        if(info.Contains("switch")||info.Contains("joycon")||info.Contains("nintendo"))return Get(Switch);
        if(info.Contains("gamepad")||info.Contains("xbox")||info.Contains("xinput")||device.TryCast<Gamepad>()!=null)return Get(Xbox);
        return null;
    }
    static int Owner(InputDevice device)
    {
        var manager=GlobalVariables.Input;
        if(device==null||manager==null)return -1;
        for(int slot=0;slot<Math.Min(Players.Length,manager._playerInputs?.Length??0);slot++)
        {
            var pair=manager._playerInputs[slot];
            if(pair?.Item1?._actions?.CurrentDevice?.Pointer==device.Pointer||
               pair?.Item2?._actions?.CurrentDevice?.Pointer==device.Pointer)return slot;
        }
        return -1;
    }

    internal static void Box(RectTransform rect,float x,float y,float w,float h,float anchor=0)
    {
        rect.anchorMin=rect.anchorMax=new Vector2(anchor,1);
        rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y);
        rect.sizeDelta=new Vector2(w,h);
    }
    internal static Image Picture(Transform parent,string name,Sprite sprite)
    {
        var child=parent.Find(name);
        Image image;
        if(!child)
        {
            var go=new GameObject(name,new Il2CppSystem.Type[]{Il2CppType.Of<RectTransform>(),Il2CppType.Of<Image>()});
            go.layer=parent.gameObject.layer;
            go.transform.SetParent(parent,false);
            image=go.GetComponent<Image>();
            image.raycastTarget=false;
            image.preserveAspect=true;
        }
        else image=child.GetComponent<Image>();
        image.sprite=sprite;
        image.enabled=sprite;
        return image;
    }

    static void Label(TMP_Text text,bool title,float size,TextAlignmentOptions alignment)
    {
        if(!text)return;
        var font=title?heading:body;
        if(font&&text.font?.Pointer!=font.Pointer)text.font=font;
        text.alignment=alignment;
        text.enableAutoSizing=true;
        text.fontSizeMax=size;
        text.fontSizeMin=17;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        text.overflowMode=TextOverflowModes.Ellipsis;
    }

    // Clone only the artwork of a Settings tab, without any input handlers.
    static void Surface(Transform root,bool selected)
    {
        if(!root||!sidebar)return;
        const string name="Controls Surface";
        var surface=root.Find(name);
        if(!surface)
        {
            var stage=new GameObject("Controls staging");
            stage.SetActive(false);
            try
            {
                foreach(var state in new[]{"Idle Background","Selected Background"})
                {
                    var part=Object.Instantiate(sidebar.Find(state),stage.transform,false);
                    part.name=state=="Idle Background" ? name : "Controls Active";
                    var style=part.GetComponent<ColorStyler>();
                    if(style){style.enabled=false;Object.Destroy(style);}
                    var graphic=part.GetComponent<Graphic>();
                    graphic.raycastTarget=false;
                    graphic.color=Color.white;
                    part.SetParent(root,false);
                    part.SetSiblingIndex(state=="Idle Background"?0:1);
                    part.gameObject.SetActive(true);
                }
                var old=root.Find("Background")?.GetComponent<Graphic>();
                if(old)old.enabled=false;
                var shadow=root.Find("Drop Shadow")?.GetComponent<Graphic>();
                if(shadow)shadow.enabled=false;
            }
            finally{Object.Destroy(stage);}
        }
        root.Find("Controls Active").gameObject.SetActive(selected);
    }
    static void Tint(Transform t,Color c)
    {
        if(!t)return;
        var shape=t.GetComponent<SDF>();
        if(shape){shape.primaryColor=c;shape.color=Color.white;}
    }

    internal static void Page(BindingsPage page)
    {
        if(!page||!page.isActiveAndEnabled)return;
        try
        {
            Prepare(page.transform.parent);
            if(!sidebar)return;
            var left=page.transform.Find("Left");
            var right=page.transform.Find("Right");
            var maps=left.Find("Map List");
            var operations=left.Find("Action List");
            var current=page.SelectedActionMap?.name;
            int selected=Array.IndexOf(Maps,current);
            if(!left.Find("Controls Styled"))
            {
                Tint(left.Find("Separator"),Navy);
                for(int j=0;j<operations.childCount;j++)
                {
                    var button=operations.GetChild(j);
                    Surface(button,false);
                    var text=button.Find("Text")?.GetComponent<TMP_Text>();
                    if(!text)continue;
                    Label(text,true,31,TextAlignmentOptions.MidlineLeft);
                    text.margin=new Vector4(19,0,12,0);
                }
                var title=page.transform.Find("MenuBase/Title Container/Title")?.GetComponent<TMP_Text>();
                if(title)
                {
                    title.rectTransform.sizeDelta=new Vector2(855,88);
                    title.rectTransform.anchoredPosition=new Vector2(74,-25);
                    Label(title,true,68,TextAlignmentOptions.MidlineLeft);
                }
                Picture(left,"Controls Styled",null);
            }
            for(int i=0;i<Math.Min(maps.childCount,Maps.Length);i++)
            {
                var button=maps.GetChild(i);
                Surface(button,i==selected);
                var icon=Picture(button,"Instrument",Get(Badges[i]));
                Box(icon.rectTransform,13,3,44,44);
                var text=button.Find("Text")?.GetComponent<TMP_Text>();
                if(!text)continue;
                Label(text,true,31,TextAlignmentOptions.MidlineLeft);
                text.margin=new Vector4(70,0,12,0);
            }
            Header(page,right,selected);
        }
        catch(Exception e){Warn(e);}
    }

    static void Header(BindingsPage page,Transform right,int map)
    {
        var device=page.SelectedDevice;
        var first=right.Find("Device");
        var scheme=right.Find("Control Scheme");
        var action=right.Find("Action Map");
        var view=right.Find("Bindings List");
        if(!first||!scheme||!action||!view)return;
        if(!right.Find("Controls Panel"))
        {
            foreach(var field in new[]{first,scheme,action})
            {
                field.GetComponent<Graphic>().enabled=false;
                field.GetComponent<FlexLayout>().Height=30f;
            }
            view.GetComponent<FlexLayout>().Height=585f;
            var back=Picture(right,"Controls Panel",null);
            back.enabled=true;
            back.color=Ink;
            Box(back.rectTransform,0,0,1195,106);
            back.transform.SetAsFirstSibling();
            var edge=Picture(right,"Accent",null);
            edge.enabled=true;edge.color=Sky;
            Box(edge.rectTransform,0,0,5,106);
        }
        var badge=Picture(right,"Player",Badge(Owner(device)));
        Box(badge.rectTransform,22,22,62,62);
        var image=Picture(right,"Hardware",DeviceArt(device));
        Box(image.rectTransform,badge.enabled?94:20,8,118,90);
        var emblem=Picture(right,"Current Instrument",map>=0?Get(Badges[map]):null);
        Box(emblem.rectTransform,1098,15,76,76);
        void Field(Transform root,float x,float y,float w)
        {
            var text=root.Find("Text").GetComponent<TMP_Text>();
            Label(text,false,26,TextAlignmentOptions.MidlineLeft);
            Box(text.rectTransform,x,y,w,48);
        }
        var start=badge.enabled?229:155;
        Field(first,start,6,790-start);
        Field(scheme,start,12,790-start);
        Field(action,805,-51,285);
    }

    static void Devices(BindingsPage __instance)
    {
        try
        {
            picker=__instance._deviceSelectionDialog;
            last=IntPtr.Zero;
            preview=null;
        }
        catch(Exception e){Warn(e);}
    }
    internal static void Tick()
    {
        if(picker is null)return;
        try
        {
            if(!picker||!picker.isActiveAndEnabled){picker=null;preview=null;return;}
            var group=picker._mainNavGroup;
            if(!group)return;
            var chosen=group.SelectedNavigatable;
            if(!preview)
            {
                var frame=picker.transform.Find("Dialog");
                var buttons=group.GetComponentsInChildren<IconButtonComponent>(false);
                if(buttons.Length==0)return;
                var devices=InputSystem.devices;
                var used=new HashSet<int>();
                foreach(var button in buttons)
                {
                    var txt=button.transform.Find("Text")?.GetComponent<TMP_Text>();
                    if(!txt)continue;
                    InputDevice found=null;
                    for(int i=0;i<devices.Count;i++)
                    {
                        var d=devices[i];
                        if((d.displayName==txt.text||d.name==txt.text)&&used.Add(d.deviceId)){found=d;break;}
                    }
                    var image=button._icon;
                    button.GetComponent<FlexLayout>().Height=75f;
                    var owner=Badge(Owner(found));
                    image.sprite=owner?owner:DeviceArt(found);
                    image.preserveAspect=true;
                    image.raycastTarget=false;
                    image.enabled=image.sprite;
                    var store=Picture(button.transform,"Device art",DeviceArt(found));
                    store.enabled=false;
                    Label(txt,false,24,TextAlignmentOptions.MidlineLeft);
                    Surface(button.transform,false);
                }
                var rect=frame.GetComponent<RectTransform>();
                rect.sizeDelta=new Vector2(1420,923);
                var container=frame.Find("Container").GetComponent<RectTransform>();
                container.sizeDelta=new Vector2(-890,container.sizeDelta.y);
                container.anchoredPosition=new Vector2(-170,container.anchoredPosition.y);
                container.GetComponent<FlexLayout>()?.FullRefreshRootLayoutImmediate();
                preview=Picture(frame,"Controller Preview",null);
                Box(preview.rectTransform,128,330,300,305,.5f);
            }
            if(!chosen||last==chosen.Pointer)return;
            last=chosen.Pointer;
            var icon=chosen.transform.Find("Device art")?.GetComponent<Image>();
            preview.sprite=icon?.sprite;
            preview.enabled=preview.sprite;
        }
        catch(Exception e){picker=null;Warn(e);}
    }

    internal static void ActionRow(ActionNavItem __instance)
    {
        try
        {
            var root=__instance.transform;
            var layout=root.GetComponent<FlexLayout>();
            layout.Width=YGValue.Percent(57f);
            layout.MarginRight=YGValue.Percent(43f);
            Tint(root.Find("Background"),Navy);
            var title=root.Find("Name")?.GetComponent<TMP_Text>();
            Label(title,false,27,TextAlignmentOptions.MidlineLeft);
        }
        catch(Exception e){Warn(e);}
    }

    internal static void Binding(BindingNavItem row)
    {
        try
        {
            var root=row.transform;
            var list=row._page._bindingsList;
            var data=list._bindingsData;
            bool first=false;
            for(int i=1;i<data.Count;i++)
            {
                if(data[i].Action?.Pointer!=row._action?.Pointer||data[i].BindingIndex!=row._bindingIndex)continue;
                first=data[i-1].BindingIndex<0;
                break;
            }
            var layout=root.GetComponent<FlexLayout>();
            layout.Width=YGValue.Percent(43f);
            layout.MarginLeft=YGValue.Percent(57f);
            layout.MarginTop=first?-85f:0f;
            Tint(root.Find("Background"),Ink);
            foreach(var name in new[]{"Background","Selection Border"})
            {
                var rect=root.Find(name)?.GetComponent<RectTransform>();
                if(rect)rect.offsetMin=new Vector2(6,rect.offsetMin.y);
            }
            var face=root.Find("Keycap");
            if(face)face.gameObject.SetActive(false);
            if(row._icon&&row._icon._name)
                row._icon._name.enabled=!row._icon._icon||!row._icon._icon.activeSelf;
            if(row._value)
            {
                row._value.enabled=true;
                var box=row._value.GetComponent<FlexLayout>();
                bool keys=row._page.SelectedDevice?.layout=="Keyboard";
                if(box){box.MinWidth=keys?0f:335f;box.Width=keys?0f:335f;}
                Label(row._value,false,27,TextAlignmentOptions.MidlineLeft);
                var extra=root.Find("Alternate input")?.GetComponent<TMP_Text>();
                if(!first&&row._action!=null)
                {
                    if(!extra)
                    {
                        extra=Object.Instantiate(row._value,root,false);
                        extra.name="Alternate input";
                        var flex=extra.GetComponent<FlexLayout>();
                        if(flex)flex.enabled=false;
                        extra.raycastTarget=false;
                        extra.richText=false;
                        extra.color=Sky;
                        Label(extra,false,23,TextAlignmentOptions.MidlineRight);
                        Box(extra.rectTransform,-581,0,553,75);
                    }
                    extra.text=InputActionExtensions.GetLocalizedName(row._action);
                    extra.enabled=true;
                }
                else if(extra)extra.enabled=false;
            }
        }
        catch(Exception e){Warn(e);}
    }

    internal static bool Key(BindingNavItem row)
    {
        try
        {
            var sprite=slicedKey?slicedKey:Get(KeyFace);
            var glyph=row._icon?._name;
            if(!sprite||!glyph)return false;
            var text=string.IsNullOrWhiteSpace(row._value.text)?glyph.text:row._value.text;
            if(string.IsNullOrWhiteSpace(text))return false;
            var face=Picture(row.transform,"Keycap",sprite);
            face.gameObject.SetActive(true);
            face.preserveAspect=false;
            if(slicedKey){face.type=Image.Type.Sliced;face.pixelsPerUnitMultiplier=2.33f;}
            var label=face.transform.Find("Key")?.GetComponent<TMP_Text>();
            if(!label)
            {
                label=Object.Instantiate(glyph,face.transform,false);
                label.name="Key";
                var flex=label.GetComponent<FlexLayout>();
                if(flex)flex.enabled=false;
                label.raycastTarget=false;
                label.richText=false;
                label.color=Ink;
                Label(label,false,25,TextAlignmentOptions.Midline);
                label.fontStyle=FontStyles.Bold;
            }
            label.gameObject.SetActive(true);
            label.enabled=true;
            label.text=text;
            float width=Mathf.Clamp(32+text.Length*14,54,416);
            Box(face.rectTransform,31,10,width,54);
            Box(label.rectTransform,3,0,width-6,54);
            glyph.enabled=false;
            row._value.enabled=false;
            return true;
        }
        catch(Exception e){Warn(e);return false;}
    }
}
