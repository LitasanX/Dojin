using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 買い物（行動選択の中で開く。日は進まない。2026-12-06、Litasan）。
    /// 並べるものは GameBalance.shopItems の順。くわしい効果はカーソルを合わせたときだけ出す。
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        public ShopRow[] rows;
        public TMP_Text hintText;
        [Tooltip("所持金（なくてもよい）")]
        public TMP_Text moneyText;
        public Button backButton;
        [Tooltip("所持金の増減を浮かべる HUD（ほかの画面の仮 HUD）")]
        public Hud hud;

        public event Action Closed;

        GameState s;
        GameBalance b;

        void Awake()
        {
            backButton.onClick.AddListener(Close);
            foreach (var r in rows)
            {
                var row = r;
                row.shop = this;
                row.button.onClick.AddListener(() => Buy(row.id));
            }
        }

        public void Open(GameState state, GameBalance balance)
        {
            s = state; b = balance;
            for (int i = 0; i < rows.Length; i++)
            {
                bool used = i < b.shopItems.Count;
                rows[i].gameObject.SetActive(used);
                if (used) rows[i].id = b.shopItems[i];
            }
            gameObject.SetActive(true);
            hintText.text = "";
            Refresh();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public bool Buy(ItemId id)
        {
            if (s == null || !gameObject.activeSelf) return false;
            int price = b.Item(id).price;
            if (!ActionLogic.Buy(id, s, b)) return false;
            if (hud) hud.ShowDelta(new Delta { money = -price });
            Refresh();
            SetHint(id);
            return true;
        }

        void Refresh()
        {
            if (moneyText) moneyText.text = $"所持金 {s.money:N0}円";
            foreach (var r in rows)
            {
                if (!r.gameObject.activeSelf) continue;
                var item = b.Item(r.id);
                r.nameText.text = item.name;
                bool owned = s.inventory.Has(r.id);
                r.priceText.text = owned ? "持っている" : $"{item.price:N0}円";
                if (r.priceDesign) r.priceDesign.text = $"￥{item.price:N0}"; // 値段と効果は GameBalance に合わせる（2026-12-11、Litasan）
                if (r.descText) r.descText.text = item.ShopDescription();
                r.button.interactable = ActionLogic.WhyCannotBuy(r.id, s, b) == null;
                r.SetOwned(owned); // 売切れの見た目（灰色＋判子）は Animator の Owned で出す
            }
        }

        public void SetHint(ItemId? id)
        {
            if (!id.HasValue || s == null) { hintText.text = ""; return; }
            var why = ActionLogic.WhyCannotBuy(id.Value, s, b);
            hintText.text = b.Item(id.Value).hint + (why != null ? "\n<color=#B0485A>" + why + "</color>" : "");
        }
    }
}
