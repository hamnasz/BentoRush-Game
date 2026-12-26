using UnityEngine;
using UnityEngine.EventSystems;

namespace SakuraSlice
{
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        private RectTransform area,thumb;
        private int pointer=int.MinValue;
        public Vector2 Value { get; private set; }

        public void Initialize(RectTransform thumb)
        { area=(RectTransform)transform;this.thumb=thumb;ResetStick(); }

        public void OnPointerDown(PointerEventData eventData)
        {
            if(pointer!=int.MinValue)return;
            pointer=eventData.pointerId;Drag(eventData);
        }
        public void OnDrag(PointerEventData eventData){if(eventData.pointerId==pointer)Drag(eventData);}
        private void Drag(PointerEventData eventData)
        {
            Vector2 local;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(area,eventData.position,eventData.pressEventCamera,out local))return;
            float radius=Mathf.Min(area.rect.width,area.rect.height)*.32f;
            Vector2 position=Vector2.ClampMagnitude(local,radius);
            Value=position/Mathf.Max(1,radius);
            thumb.anchoredPosition=position;
        }
        public void OnPointerUp(PointerEventData eventData){if(eventData.pointerId==pointer)ResetStick();}
        public void OnCancel(BaseEventData eventData){ResetStick();}
        public void ResetStick()
        {
            pointer=int.MinValue;Value=Vector2.zero;
            if(thumb!=null)thumb.anchoredPosition=Vector2.zero;
        }
        private void OnDisable(){ResetStick();}
    }
}
