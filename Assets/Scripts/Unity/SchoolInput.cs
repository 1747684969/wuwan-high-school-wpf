using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HighSchoolSimulator.UnityClient
{
    public sealed partial class SchoolPlayer
    {
        int lockedAtFrame = -2;
#if ENABLE_INPUT_SYSTEM
        // Test events use their own devices. A real mouse moving on the desktop
        // must not alter the deterministic deltas sent by an input regression.
        Keyboard testKeyboard;
        Mouse testMouse;
        Keyboard ActiveKeyboard => checkInput ? testKeyboard : Keyboard.current;
        Mouse ActiveMouse => checkInput ? testMouse : Mouse.current;
#endif
        void ReleaseCursor()
        {
            look.Sync(false,false,true);
            if(Cursor.lockState!=CursorLockMode.None)Cursor.lockState=CursorLockMode.None;
            if(!Cursor.visible)Cursor.visible=true;
        }

        void SyncCursor()
        {
            if(verify||!focused||ui==null||!ui.Active||!isActiveAndEnabled){ReleaseCursor();return;}
#if ENABLE_INPUT_SYSTEM
            var mouse=ActiveMouse;
            bool free=mouse==null||ActiveKeyboard?.altKey.isPressed==true||(!ui.FreeLook&&!mouse.leftButton.isPressed);
#else
            bool free=!Input.mousePresent||Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)||
                (!ui.FreeLook&&!Input.GetMouseButton(0));
#endif
            if(!look.Sync(true,true,free))return;
            Cursor.lockState=look.Captured?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!look.Captured;
            if(look.Captured)lockedAtFrame=Time.frameCount;
        }

        static int Axis(bool positive,bool negative)=>(positive?1:0)-(negative?1:0);
        void HandleInput(float dt)
        {
            string action=null;
            int x=0,z=0,h=0,v=0;
            bool run=false,jumpPressed=false;
            Vector2 movement=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var k=ActiveKeyboard;
            if(k!=null)
            {
                // Read before CoverInput, since Space can also resume a saved game.
                jumpPressed=ui.Active && k.spaceKey.wasPressedThisFrame;
                if(ui.Current?.Title=="高中模拟器")
                    CoverInput(Axis(k.downArrowKey.wasPressedThisFrame,k.upArrowKey.wasPressedThisFrame),
                        k.enterKey.wasPressedThisFrame||k.numpadEnterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame);
                if(k.escapeKey.wasPressedThisFrame)action="Esc";
                else if(k.f5Key.wasPressedThisFrame)action="F5";
                else if(k.f9Key.wasPressedThisFrame)action="F9";
                else if(ui.Active)
                {
                    if(k.tabKey.wasPressedThisFrame||k.mKey.wasPressedThisFrame)action="Tab";
                    else if(k.eKey.wasPressedThisFrame)action="E";
                    else if(k.fKey.wasPressedThisFrame)action="F";
                    else if(k.cKey.wasPressedThisFrame)action="C";
                    else if(k.jKey.wasPressedThisFrame)action="J";
                    else if(k.tKey.wasPressedThisFrame)action="T";
                    x=Axis(k.dKey.isPressed,k.aKey.isPressed);z=Axis(k.wKey.isPressed,k.sKey.isPressed);
                    h=Axis(k.rightArrowKey.isPressed,k.leftArrowKey.isPressed);v=Axis(k.upArrowKey.isPressed,k.downArrowKey.isPressed);
                    run=k.shiftKey.isPressed;
                }
            }
            if(ActiveMouse!=null)movement=ActiveMouse.delta.ReadValue();
#else
            // First import with the legacy input backend can run before an editor restart.
            jumpPressed=ui.Active && Input.GetKeyDown(KeyCode.Space);
            if(ui.Current?.Title=="高中模拟器")
                CoverInput(Axis(Input.GetKeyDown(KeyCode.DownArrow),Input.GetKeyDown(KeyCode.UpArrow)),
                    Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space));
            if(Input.GetKeyDown(KeyCode.Escape))action="Esc";
            else if(Input.GetKeyDown(KeyCode.F5))action="F5";
            else if(Input.GetKeyDown(KeyCode.F9))action="F9";
            else if(ui.Active)
            {
                if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.M))action="Tab";
                else if(Input.GetKeyDown(KeyCode.E))action="E";
                else if(Input.GetKeyDown(KeyCode.F))action="F";
                else if(Input.GetKeyDown(KeyCode.C))action="C";
                else if(Input.GetKeyDown(KeyCode.J))action="J";
                else if(Input.GetKeyDown(KeyCode.T))action="T";
                x=Axis(Input.GetKey(KeyCode.D),Input.GetKey(KeyCode.A));z=Axis(Input.GetKey(KeyCode.W),Input.GetKey(KeyCode.S));
                h=Axis(Input.GetKey(KeyCode.RightArrow),Input.GetKey(KeyCode.LeftArrow));
                v=Axis(Input.GetKey(KeyCode.UpArrow),Input.GetKey(KeyCode.DownArrow));
                run=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            }
            if(ui.Active)movement=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*10;
#endif
            if(action!=null)ui.Key(action);
            if(look.Captured && Cursor.lockState!=CursorLockMode.Locked && ui.Active)ui.Pause();
            ui.Tick(dt);view.Rebuild(ui);SyncCursor();
            // The Windows player can report its warp to the window centre one
            // input update after requesting the lock. Ignore both transition frames.
            if(Time.frameCount-lockedAtFrame>1)look.Motion(movement.x,movement.y);
            look.Consume(ui.Sensitivity,out var yaw,out var pitch);
            view.Walk(ui,x,z,yaw+h*dt*100,pitch+v*dt*80,dt,run,jumpPressed && action==null);
        }
    }
}
