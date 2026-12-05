using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// コレクションの一覧（タイトルから開く）。今あるアイテム（GameBalance.items）とコレクション（GameBalance.collection）を並べ、
    /// 手に入れたことがあるものは名前、ないものは「？？？」。カーソルを合わせると説明（ないものは手に入れ方）を出す。
    /// </summary>
    public class CollectionPanel : MonoBehaviour
    {
        [Tooltip("前半がアイテム、後半がコレクション（足りない分は隠す）")]
        public CollectionCard[] itemCards;
        public CollectionCard[] collectionCards;
        public TMP_Text countText;
        public TMP_Text hintText;
        public Button backButton;

        static readonly Color GotColor = new Color32(0x5A, 0x1E, 0x14, 255);
        static readonly Color NoneColor = new Color32(0xA8, 0x98, 0x90, 255);

        class Entry { public string key, name, about, howTo; }

        readonly List<Entry> items = new List<Entry>();
        readonly List<Entry> collections = new List<Entry>();

        void Awake() => backButton.onClick.AddListener(Close);

        public void Init(GameBalance b)
        {
            items.Clear(); collections.Clear();
            foreach (var it in b.items)
                items.Add(new Entry
                {
                    key = CollectionBook.ItemKey(it.id), name = it.name, about = it.hint,
                    howTo = it.price > 0 ? "買い物で買える。" : "推し活（強）で、もらえることがある。",
                });
            foreach (var c in b.collection)
                collections.Add(new Entry
                {
                    key = c.id, name = c.name, about = c.description,
                    howTo = $"ステージ{c.stage + 1}で、" + (c.minDaysLeft > 0 ? $"残り {c.minDaysLeft}日以上で入稿すると手に入る。" : "入稿すると手に入る。"),
                });
            Bind(itemCards, items);
            Bind(collectionCards, collections);
        }

        void Bind(CollectionCard[] cards, List<Entry> list)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].panel = this;
                cards[i].gameObject.SetActive(i < list.Count);
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
            hintText.text = "";
            int got = 0, total = items.Count + collections.Count;
            got += Refresh(itemCards, items, 0);
            got += Refresh(collectionCards, collections, items.Count);
            countText.text = $"{got} / {total}";
        }

        int Refresh(CollectionCard[] cards, List<Entry> list, int offset)
        {
            int got = 0;
            for (int i = 0; i < cards.Length && i < list.Count; i++)
            {
                bool has = CollectionBook.Has(list[i].key);
                if (has) got++;
                cards[i].index = offset + i;
                cards[i].nameText.text = has ? list[i].name : "？？？";
                cards[i].nameText.color = has ? GotColor : NoneColor;
            }
            return got;
        }

        public void Close() => gameObject.SetActive(false);

        public void SetHint(int? index)
        {
            if (!index.HasValue) { hintText.text = ""; return; }
            int i = index.Value;
            var e = i < items.Count ? items[i] : collections[i - items.Count];
            hintText.text = CollectionBook.Has(e.key) ? $"{e.name}\n{e.about}" : $"まだ手に入れていない\n{e.howTo}";
        }
    }
}
