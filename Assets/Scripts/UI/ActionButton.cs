using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    public class ActionButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public ActionType action;
        public Button button;
        [NonSerialized] public ActionMenu menu;

        public void OnPointerEnter(PointerEventData e) => menu?.SetHint(action);
        public void OnPointerExit(PointerEventData e) => menu?.SetHint(null);
    }
}
