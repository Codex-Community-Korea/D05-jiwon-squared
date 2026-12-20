using UnityEngine;
using UnityEngine.EventSystems;

public sealed class BlackoutHoldInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public BlackoutController console;
    public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)console.PressSignal();}
    public void OnPointerUp(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)console.ReleaseSignal();}
    public void OnPointerExit(PointerEventData e){console.ReleaseSignal();}
}