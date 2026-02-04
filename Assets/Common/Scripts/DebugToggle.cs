using UnityEngine;

namespace BG_Library.Common
{
    public class DebugToggle : MonoBehaviour
    {
        private void Awake()
        {
            bool isDebug = BG_SETUP.Ins.IsHack;
#if !UNITY_EDITOR
        if(!isDebug) Destroy(gameObject);
#endif
        }
    }
}