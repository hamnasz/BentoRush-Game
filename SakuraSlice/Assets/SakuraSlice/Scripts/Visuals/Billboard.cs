using UnityEngine;

namespace SakuraSlice
{
    public sealed class Billboard : MonoBehaviour
    {
        private Camera view;
        private void LateUpdate()
        {
            if (view == null) view = Camera.main;
            if (view != null) transform.rotation = view.transform.rotation;
        }
    }
}
