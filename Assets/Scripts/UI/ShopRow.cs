using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>買い物の1行（名前と値段）。カーソルを合わせると効果を出す。</summary>
    public class ShopRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Button button;
        public TMP_Text nameText;
        public TMP_Text priceText;
        [NonSerialized] public ItemId id;
        [NonSerialized] public ShopPanel shop;

        public void OnPointerEnter(PointerEventData e) => shop?.SetHint(id);
        public void OnPointerExit(PointerEventData e) => shop?.SetHint(null);
    }
}
