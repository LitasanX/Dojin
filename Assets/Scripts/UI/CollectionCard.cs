using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dojin
{
    /// <summary>コレクションの一覧の1枠。カーソルを合わせると説明を出す。</summary>
    public class CollectionCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public TMP_Text nameText;
        [NonSerialized] public int index;
        [NonSerialized] public CollectionPanel panel;

        public void OnPointerEnter(PointerEventData e) => panel?.SetHint(index);
        public void OnPointerExit(PointerEventData e) => panel?.SetHint(null);
    }
}
