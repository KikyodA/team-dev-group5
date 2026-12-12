using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class KotobaDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public KotobaQuest Game;
    public int Index;
    public bool FromSlot;

    public void OnBeginDrag(PointerEventData eventData) => Game.BeginDrag(this, eventData);
    public void OnDrag(PointerEventData eventData) => Game.UpdateDrag(this, eventData);
    public void OnEndDrag(PointerEventData eventData) => Game.EndDrag(this, eventData);
}
