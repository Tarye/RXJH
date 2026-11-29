using System.Reflection;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// KriptoFX 的 WFXDemoGUI 只有屏幕按钮，没有快捷键。
    /// 把这个脚本挂在同一个 GUI 物体上（和 WFXDemoGUI 同一个物体），即可用
    /// 方向键 ← → 或 A / D 切换特效。
    /// 它通过反射调用 WFXDemoGUI 的私有方法 ChangeCurrent，不修改原包代码。
    /// </summary>
    public class WFX_DemoHotkeys : MonoBehaviour
    {
        private Component _demo;
        private MethodInfo _changeCurrent;

        private void Start()
        {
            var type = FindType("WFXDemoGUI");
            if (type == null)
            {
                Debug.LogWarning("[WFX] 没找到 WFXDemoGUI，快捷键未启用");
                return;
            }

            _demo = GetComponent(type);
            if (_demo == null)
            {
                Debug.LogWarning("[WFX] 当前物体上没有 WFXDemoGUI 组件，请把本脚本挂到同一个物体上");
                return;
            }

            _changeCurrent = type.GetMethod("ChangeCurrent", BindingFlags.NonPublic | BindingFlags.Instance);
            if (_changeCurrent == null)
                Debug.LogWarning("[WFX] 没找到 ChangeCurrent 方法，快捷键未启用");
        }

        private void Update()
        {
            if (_demo == null || _changeCurrent == null) return;

            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                _changeCurrent.Invoke(_demo, new object[] { 1 });
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                _changeCurrent.Invoke(_demo, new object[] { -1 });
        }

        private static System.Type FindType(string name)
        {
            var t = System.Type.GetType(name);
            if (t != null) return t;

            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(name);
                if (t != null) return t;
            }
            return null;
        }
    }
}
