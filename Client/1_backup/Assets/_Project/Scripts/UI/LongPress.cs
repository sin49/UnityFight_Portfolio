using System;
using UnityEngine;
using UnityEngine.EventSystems;

// 버튼을 길게 누르면 Held를 부름. 길게 누른 뒤 손을 뗄 때 같이 오는 클릭은 ConsumeClick()으로 버림
// 드래그 핸들러는 일부러 안 둠: 두면 스크롤뷰가 드래그를 못 받아서 목록이 안 움직임
// 대신 누르고 있는 동안 포인터가 움직이면(스크롤) 길게 누르기를 취소
public class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float HoldSeconds = 0.5f;
    public event Action Held;

    PointerEventData pressing;
    float pressedAt;
    bool fired;

    public void OnPointerDown(PointerEventData e)
    {
        pressing = e;
        pressedAt = Time.unscaledTime;
        fired = false;
    }
    public void OnPointerUp(PointerEventData e) { pressing = null; }
    public void OnPointerExit(PointerEventData e) { pressing = null; }
    void OnDisable() { pressing = null; }

    void Update()
    {
        if (pressing == null) return;
        float threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10;
        if (pressing.dragging || (pressing.position - pressing.pressPosition).sqrMagnitude > threshold * threshold)
        {
            pressing = null;   // 스크롤하는 중
            return;
        }
        if (Time.unscaledTime - pressedAt < HoldSeconds) return;
        pressing = null;
        fired = true;
        Held?.Invoke();
    }

    // 버튼 클릭 처리 맨 앞에서 부름: 방금 길게 누르기였으면 true (클릭 무시)
    public bool ConsumeClick()
    {
        if (!fired) return false;
        fired = false;
        return true;
    }
}
