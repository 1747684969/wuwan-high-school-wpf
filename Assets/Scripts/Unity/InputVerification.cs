using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace HighSchoolSimulator.UnityClient
{
    public sealed partial class SchoolPlayer
    {
#if UNITY_STANDALONE_WIN
        [UnityEngine.Scripting.Preserve, StructLayout(LayoutKind.Sequential)]
        struct CursorInfo
        {
            public int size,flags;
            public IntPtr handle;
            public int x,y;
        }
        [DllImport("user32.dll", ExactSpelling=true, SetLastError=true)]
        static extern int GetCursorInfo([In,Out] ref CursorInfo info);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        static bool IsForeground()
        {
            GetWindowThreadProcessId(GetForegroundWindow(),out uint owner);
            return owner==GetCurrentProcessId();
        }
        int nativeSamples, nativeErrors;
#endif
        IEnumerator CheckPointer(string step,bool locked)
        {
            // Check the OS after presentation. Unity queues cursor updates on the window thread.
            yield return new WaitForSecondsRealtime(.12f);
            bool? visible=null;
#if UNITY_STANDALONE_WIN
            var info=new CursorInfo();
            double deadline=Time.realtimeSinceStartupAsDouble+.45;
            int code=0;
            while(true)
            {
                info.size=Marshal.SizeOf(typeof(CursorInfo));
                if(GetCursorInfo(ref info)!=0)
                {
                    code=0;
                    // SetCursor(NULL) and a negative system display count both hide the pointer.
                    visible=(info.flags&1)!=0 && info.handle!=IntPtr.Zero;
                    if(visible.Value!=locked)break;
                }
                else code=Marshal.GetLastWin32Error();
                if(Time.realtimeSinceStartupAsDouble>=deadline)break;
                yield return null;
            }
            if(visible.HasValue)nativeSamples++;
            if(!visible.HasValue || visible.Value==locked)
            {
                nativeErrors++;
                Debug.LogError($"SCHOOL_POINTER_MISMATCH step={step} error={code} size={info.size} flags={info.flags} shape={info.handle!=IntPtr.Zero} foreground={IsForeground()} focus={Application.isFocused}");
            }
#endif
            Debug.Log($"SCHOOL_POINTER {step} focus={focused} lock={Cursor.lockState} visible={Cursor.visible} OSvisible={visible} captured={look.Captured}");
            if(look.Captured!=locked || Cursor.visible==locked ||
                Cursor.lockState!=(locked?CursorLockMode.Locked:CursorLockMode.None))
                pointerFailure=step+" pointer state";
        }
        string pointerFailure;

        IEnumerator InputTest()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard=testKeyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=testMouse=InputSystem.AddDevice<Mouse>();
            void Keys(params Key[] pressed)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(pressed));
            void Move(float dx,bool down=false)
            {
                var state=new MouseState{position=mouse.position.ReadValue(),delta=new Vector2(dx,0)};
                state=state.WithButton(MouseButton.Left,down);
                InputSystem.QueueStateEvent(mouse,state);
            }
            double timeout=Time.realtimeSinceStartupAsDouble+35;
#if UNITY_STANDALONE_WIN
            Debug.Log("SCHOOL_WAIT_FOREGROUND");
            while(!IsForeground() && Time.realtimeSinceStartupAsDouble<timeout)yield return null;
            Require(IsForeground(),"Windows Player must be foreground");
#endif
            while(!Application.isFocused && Time.realtimeSinceStartupAsDouble<timeout)yield return null;
            Require(focused && Application.isFocused,"Player must be foreground");
            yield return new WaitForSecondsRealtime(.75f);
            yield return CheckPointer("title",false);
            Keys(Key.DownArrow);yield return null;Keys();yield return null;
            Require(coverIndex==1,"cover selection");
            Keys(Key.UpArrow);yield return null;Keys();yield return null;
            Keys(Key.Enter);yield return null;Keys();yield return null;
            Require(ui.Current?.NameField==true,"cover confirm");
            Debug.Log("SCHOOL_MENU_KEYS_OK");
            ui.Setup.Seed=1234;ui.Begin();
            for(int i=0;i<5;i++)yield return null;
            yield return CheckPointer("walk",true);
            double before=ui.S.Yaw;
            Move(30);Keys(Key.W);
            yield return null;
            Keys();Move(0);
            yield return null;
            Require(ui.S.Z> -6 && ui.S.Yaw>before+1,"W or look delta");
            Debug.Log("SCHOOL_MOTION_OK W and mouse");
            Keys(Key.Space);
            yield return null;
            Require(view.IsAirborne,"Space did not launch the player");
            double peak=0;
            timeout=Time.realtimeSinceStartupAsDouble+4;
            while(view.IsAirborne && Time.realtimeSinceStartupAsDouble<timeout)
            {
                peak=Math.Max(peak,view.JumpHeight);
                Require(Math.Abs(eyes.transform.position.y-view.EyeHeight)<.001,"camera not following jump");
                yield return null;
            }
            Require(peak>.50 && peak<.59 && !view.IsAirborne,"jump peak or landing");
            yield return new WaitForSecondsRealtime(.18f);
            Require(!view.IsAirborne && Math.Abs(eyes.transform.position.y-1.64)<.001,"held Space repeated or invalid landing");
            Keys(); yield return null;
            Debug.Log($"SCHOOL_JUMP_OK peak={peak:F3} eye={eyes.transform.position.y:F3} held=no-repeat");
            Keys(Key.Tab);
            yield return null;
            Keys();
            yield return null;
            Require(ui.Current?.Title=="校园地图","Tab menu");
            yield return CheckPointer("map",false);
            before=ui.S.Yaw;
            Move(300);Keys(Key.Escape);
            yield return null;
            Keys();Move(0);
            yield return null;
            yield return CheckPointer("resume",true);
            Debug.Log($"SCHOOL_RESUME yawChange={ui.S.Yaw-before}");
            Require(Math.Abs(ui.S.Yaw-before)<.01,"view jumped when closing map");
            Keys(Key.LeftAlt);
            yield return null;
            yield return null;
            yield return CheckPointer("alt",false);
            Keys();Move(220);
            yield return null;
            Move(0);
            yield return null;
            yield return CheckPointer("alt-up",true);
            Require(Math.Abs(ui.S.Yaw-before)<.01,"view jumped when releasing Alt");
            Keys(Key.Escape);
            yield return null;
            Keys();
            yield return null;
            yield return CheckPointer("pause",false);
            Require(ui.Current?.Title=="暂停中","pause menu");
            ui.Current.Choices.Find(o=>o.Text.StartsWith("视角",StringComparison.Ordinal)).Run();
            ui.Resume();
            yield return null;
            yield return CheckPointer("drag-idle",false);
            Move(150,true);
            yield return null;
            Move(200,true);
            yield return null;
            Move(25,true);
            yield return null;
            yield return CheckPointer("drag",true);
            Require(ui.S.Yaw>before+1 && ui.S.Yaw<before+6,"drag look or stale deltas");
            Move(0);
            yield return null;
            yield return null;
            yield return CheckPointer("drag-up",false);
            ui.FreeLook=true;
            yield return null;
            yield return null;
            bool external=Array.IndexOf(Environment.GetCommandLineArgs(),"--school-focus-test")>=0;
            if(external)
            {
                Debug.Log("SCHOOL_WAIT_FOCUS_LOSS");
                timeout=Time.realtimeSinceStartupAsDouble+100;
                while(focused && Time.realtimeSinceStartupAsDouble<timeout)yield return null;
            }
            else OnApplicationFocus(false);
            yield return null;
            Require(!focused && ui.Current?.Title=="暂停中","focus loss must pause");
            yield return CheckPointer(external?"focus-lost":"focus-callback",false);
            before=ui.S.Yaw;
            if(external)
            {
                timeout=Time.realtimeSinceStartupAsDouble+100;
                while(!focused && Time.realtimeSinceStartupAsDouble<timeout)yield return null;
            }
            else OnApplicationFocus(true);
            yield return null;
            Require(focused && !ui.Active,"focus return must stay paused");
            yield return CheckPointer("focus-return",false);
            Keys(Key.Escape);Move(310);
            yield return null;
            Keys();Move(0);
            yield return null;
            yield return CheckPointer("focus-resume",true);
            Require(Math.Abs(ui.S.Yaw-before)<.01,"jump after focus change");
            Keys(Key.F);
            yield return null;
            Keys();
            yield return null;
            Require(ui.S.Pending=="day","first story");
            yield return CheckPointer("decision",false);
#if UNITY_STANDALONE_WIN
            Require(nativeSamples>0 && nativeErrors==0,$"Windows cursor checks: {nativeSamples} readings, {nativeErrors} errors");
#endif
            Require(pointerFailure==null,pointerFailure);
#else
            throw new InvalidOperationException("Enable Input System or Both in Player Settings");
#endif
        }
    }
}
