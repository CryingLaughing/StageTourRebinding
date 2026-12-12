using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TourKeys
{
    // Read Unity's resolved physical controls only while a binding prompt is active.
    internal static class Listen
    {
        sealed class Candidate
        {
            internal readonly string Path;
            readonly InputControl control;
            readonly ButtonControl button;
            readonly float press, release;
            bool held;

            internal Candidate(string path,InputControl input)
            {
                Path=path;
                control=input;
                bool stick=path.Contains("Stick/");
                bool velocity=path.StartsWith("<MidiDevice>/note") ||
                    (path.StartsWith("<FourLaneDrumkit>/") && (path.EndsWith("Pad") || path.EndsWith("Cymbal") || path.Contains("/kick")));
                press=stick ? .75f : velocity ? .003f : .5f;
                release=stick ? .35f : velocity ? .001f : .2f;
                // Directional stick buttons can report a press well below the listening threshold.
                button=stick ? null : input.TryCast<ButtonControl>();
                held=control.EvaluateMagnitude()>release;
                if(button!=null) _=button.wasPressedThisFrame;
            }

            internal bool Pressed()
            {
                float value=control.EvaluateMagnitude();
                if(held)
                {
                    if(value<=release) held=false;
                    return false;
                }
                if(value>=press || (button!=null && button.wasPressedThisFrame))
                {
                    held=true;
                    return true;
                }
                return false;
            }
        }

        static readonly Dictionary<int,List<Candidate>> devices=new Dictionary<int,List<Candidate>>();
        static string[] choices;
        static int lastFrame;

        internal static void Begin(Scheme scheme)
        {
            Stop();
            // Prefer the actual solo or touch strip if the hardware simultaneously reports a fret.
            choices=scheme.Choices.OrderBy(path=>path.Contains("/solo") || path.Contains("/touch") ? 0 : 1).ToArray();
            Poll();
        }

        static List<Candidate> Resolve(InputDevice device)
        {
            var result=new List<Candidate>();
            foreach(string path in choices)
            {
                // Layout matching includes descendants, MIDI channels and physical keyboard positions.
                var input=InputControlPath.TryFindControl(device,path,0);
                if(input!=null) result.Add(new Candidate(path,input));
            }
            return result;
        }

        internal static string Poll()
        {
            if(choices==null) return null;
            if(!Application.isFocused)
            {
                devices.Clear();
                return null;
            }
            int frame=Time.frameCount;
            if(lastFrame==frame) return null;
            lastFrame=frame;
            var connected=InputSystem.devices;
            for(int i=0;i<connected.Count;i++)
            {
                var device=connected[i];
                int id=device.deviceId;
                if(!device.enabled)
                {
                    devices.Remove(id);
                    continue;
                }
                // Initial state, newly connected devices and focus regain all require a fresh press.
                if(!devices.TryGetValue(id,out var candidates))
                {
                    devices[id]=Resolve(device);
                    continue;
                }
                foreach(var candidate in candidates)
                {
                    if(!candidate.Pressed()) continue;
                    Stop();
                    return candidate.Path;
                }
            }
            return null;
        }

        internal static void Stop()
        {
            devices.Clear();
            choices=null;
            lastFrame=-1;
        }
    }
}
