#if ENABLE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
namespace Weijing.AfterClass {
static class Input {
 static UnityEngine.InputSystem.Controls.KeyControl Control(KeyCode key){
 var keyboard=Keyboard.current;if(keyboard==null)return null;
 switch(key){
 case KeyCode.Alpha1: return keyboard[Key.Digit1];
 case KeyCode.Alpha2: return keyboard[Key.Digit2];
 case KeyCode.LeftControl: return keyboard[Key.LeftCtrl];
 case KeyCode.C: return keyboard[Key.C];
 case KeyCode.B: return keyboard[Key.B];
 case KeyCode.Q: return keyboard[Key.Q];
 case KeyCode.V: return keyboard[Key.V];
 case KeyCode.T: return keyboard[Key.T];
 case KeyCode.F: return keyboard[Key.F]; case KeyCode.A : return keyboard[Key.A]; case KeyCode.D : return keyboard[Key.D]; case KeyCode.DownArrow : return keyboard[Key.DownArrow]; case KeyCode.E : return keyboard[Key.E]; case KeyCode.Escape : return keyboard[Key.Escape];  case KeyCode.H : return keyboard[Key.H]; case KeyCode.LeftArrow : return keyboard[Key.LeftArrow]; case KeyCode.LeftShift : return keyboard[Key.LeftShift]; case KeyCode.P : return keyboard[Key.P]; case KeyCode.R : return keyboard[Key.R]; case KeyCode.Return : return keyboard[Key.Enter]; case KeyCode.RightArrow : return keyboard[Key.RightArrow]; case KeyCode.RightShift : return keyboard[Key.RightShift]; case KeyCode.S : return keyboard[Key.S]; case KeyCode.Space : return keyboard[Key.Space]; case KeyCode.Tab : return keyboard[Key.Tab]; case KeyCode.UpArrow : return keyboard[Key.UpArrow]; case KeyCode.W : return keyboard[Key.W]; default:return null;}
 }
 public static bool GetKeyDown(KeyCode k)=>Control(k)?.wasPressedThisFrame??false;
 public static bool GetKey(KeyCode k)=>Control(k)?.isPressed??false;
 static UnityEngine.InputSystem.Controls.ButtonControl Button(int i)=>i==0?Mouse.current?.leftButton:Mouse.current?.rightButton;
 public static bool GetMouseButtonDown(int i)=>Button(i)?.wasPressedThisFrame??false;
 public static bool GetMouseButton(int i)=>Button(i)?.isPressed??false;
 public static Vector3 mousePosition=>Mouse.current?.position.ReadValue()??Vector2.zero;
 public static Vector2 mouseScrollDelta=>Vector2.ClampMagnitude(Mouse.current?.scroll.ReadValue()??Vector2.zero,1);
 public static int touchCount=>(Touchscreen.current?.primaryTouch.press.isPressed??false)?1:0;
 public static float GetAxisRaw(string axis){var d=Mouse.current?.delta.ReadValue()??Vector2.zero;return (axis=="Mouse X"?d.x:d.y)*.1f;}
}}
#endif
