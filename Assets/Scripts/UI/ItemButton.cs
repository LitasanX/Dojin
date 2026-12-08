using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dojin
{
    /// <summary>
    /// 机の上のアイテム・スマホの選択肢の動きの合図を Animator に送る。動きそのものは Animator のクリップ（Assets/Art/Anim、外部制作者さんの担当）。
    /// Animator は子の Art（絵）だけを動かすので、置いた位置が基準のまま変わらない。
    /// 送る合図（Animator のパラメーター）：
    ///   Hover（bool）…マウスが乗っていて押せる
    ///   Press（trigger）…押した
    ///   Interactable（bool）…押せる（押せないときは止める）
    ///   Premium（bool）…高級版を持っている（エナドリ・カップ麺。金色の絵などに切り替える。2026-12-08）。Animator にこのパラメーターがなければ送らない
    /// 出すたびに、最初の動き（待機）の始まりをランダムにずらす（アイテムどうしが同時に跳ねないように）。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ItemButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        static readonly int HoverId = Animator.StringToHash("Hover");
        static readonly int PressId = Animator.StringToHash("Press");
        static readonly int InteractableId = Animator.StringToHash("Interactable");
        static readonly int PremiumId = Animator.StringToHash("Premium");

        /// <summary>高級版を持っている（DrawScene が決める）。</summary>
        public bool Premium { get; set; }

        [Tooltip("動かす Animator（なければ同じオブジェクトのもの）")]
        public Animator animator;

        Button button;
        bool hover, needCycle;

        void Awake()
        {
            button = GetComponent<Button>();
            if (animator == null) animator = GetComponent<Animator>();
        }

        void OnEnable() { hover = false; needCycle = true; }
        void OnDisable() => hover = false;

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) => hover = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (Ready && button.interactable) animator.SetTrigger(PressId);
        }

        bool HasParam(int id)
        {
            foreach (var p in animator.parameters) if (p.nameHash == id) return true;
            return false;
        }

        bool Ready => animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;

        void Update()
        {
            if (!Ready) return;
            if (needCycle)
            {
                needCycle = false;
                animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
            }
            animator.SetBool(InteractableId, button.interactable);
            if (HasParam(PremiumId)) animator.SetBool(PremiumId, Premium);
            animator.SetBool(HoverId, hover && button.interactable);
        }
    }
}
