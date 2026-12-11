using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 買い物の1行（名前と値段）。カーソルを合わせると効果を出す。
    /// Animator に Owned（bool：持っている＝売切れの見た目）を送る（2026-12-11、外部制作者さんの依頼）。Animator にこのパラメーターがなければ送らない。
    /// </summary>
    public class ShopRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Button button;
        public TMP_Text nameText;
        public TMP_Text priceText;
        [Tooltip("値段（「￥1,000」の形。外部制作者さんのデザインの文字。なくてもよい）")]
        public TMP_Text priceDesign;
        [Tooltip("説明（ひとこと＋効果。なくてもよい）")]
        public TMP_Text descText;
        [NonSerialized] public ItemId id;
        [NonSerialized] public ShopPanel shop;
        [Tooltip("合図を送る Animator（なければ同じオブジェクトのもの）")]
        public Animator animator;

        static readonly int OwnedId = Animator.StringToHash("Owned");
        bool owned;

        public void SetOwned(bool value)
        {
            owned = value;
            Send();
        }

        void OnEnable() => Send(); // 出し直すと Animator の値が戻るので、もう一度送る

        void Send()
        {
            var a = animator != null ? animator : GetComponent<Animator>();
            if (a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null) return;
            foreach (var p in a.parameters)
                if (p.nameHash == OwnedId && p.type == AnimatorControllerParameterType.Bool) { a.SetBool(OwnedId, owned); return; }
        }

        public void OnPointerEnter(PointerEventData e) => shop?.SetHint(id);
        public void OnPointerExit(PointerEventData e) => shop?.SetHint(null);
    }
}
