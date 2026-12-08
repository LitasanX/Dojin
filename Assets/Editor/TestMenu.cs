using UnityEditor;
using UnityEngine;

namespace Dojin.EditorTools
{
    /// <summary>CLI（unity command editor invoke_menu）からプレイ中のゲームを動かすためのテスト用メニュー。</summary>
    public static class TestMenu
    {
        static GameFlow F => GameFlow.Instance;

        [MenuItem("Dojin/Test/Title Start")] static void TitleStart() => F.TestTitleStart();
        [MenuItem("Dojin/Test/Title Collection")] static void TitleCollection() => F.TestTitleCollection();
        [MenuItem("Dojin/Test/Beat Next")] static void BeatNext() { DebugSettings.beatPattern = (BeatMotion.Effective(F.balance) + 1) % BeatMotion.PatternNames.Length; Debug.Log("[T] beat=" + BeatMotion.PatternNames[DebugSettings.beatPattern]); }
        [MenuItem("Dojin/Test/Press Overlay")] static void Press() { F.TestPressOverlay(); Log(); }
        [MenuItem("Dojin/Test/Choose Draw")] static void Draw() => F.TestChoose(ActionType.Draw);
        [MenuItem("Dojin/Test/Choose Rest")] static void Rest() => F.TestChoose(ActionType.Rest);
        [MenuItem("Dojin/Test/Choose Oshi")] static void Oshi() => F.TestChoose(ActionType.Oshi);
        [MenuItem("Dojin/Test/Choose OshiStrong")] static void OshiStrong() => F.TestChoose(ActionType.OshiStrong);
        [MenuItem("Dojin/Test/Choose Job")] static void Job() => F.TestChoose(ActionType.Job);
        [MenuItem("Dojin/Test/Choose SickRest")] static void SickRest() => F.TestChoose(ActionType.SickRest);
        [MenuItem("Dojin/Test/Boost")] static void Boost() { F.drawScene.ClickBoost(); Log(); }
        [MenuItem("Dojin/Test/Phone")] static void Phone() { Debug.Log("[T] phone pending=" + F.drawScene.EventPending); F.drawScene.ClickPhone(); Log(); }
        [MenuItem("Dojin/Test/Skip")] static void Skip() { F.drawScene.ClickSkip(); Log(); }
        [MenuItem("Dojin/Test/Press Result")] static void PressResult() { F.drawScene.dayResult.Press(); Log(); }
        [MenuItem("Dojin/Test/Ramen")] static void Ramen() { F.drawScene.ClickRamen(); Log(); }
        [MenuItem("Dojin/Test/Force Event")] static void ForceEvent() => F.drawScene.forceEventForTest = true;
        [MenuItem("Dojin/Test/Speed x1")] static void S1() => Time.timeScale = 1;
        [MenuItem("Dojin/Test/Speed x10")] static void S10() => Time.timeScale = 10;
        [MenuItem("Dojin/Test/Log State")] static void Log()
        {
            var s = F.State;
            if (s == null) { Debug.Log("[T] phase=" + F.Phase); return; }
            foreach (var f in Object.FindObjectsByType<FloatText>(FindObjectsInactive.Exclude))
            {
                var rt = (RectTransform)f.transform;
                Debug.Log($"[T] float '{f.label.text}' parent={rt.parent.name} pos={rt.position} scale={rt.lossyScale} size={rt.rect.size} color={f.label.color} chars={f.label.textInfo.characterCount} enabled={f.label.enabled}");
            }
            Debug.Log($"[T] floats={Object.FindObjectsByType<FloatText>(FindObjectsInactive.Exclude).Length} phase={F.Phase} stage={s.stageIndex} days={s.daysLeft} mot={s.motivation} sta={s.stamina} money={s.money} prog={s.ProgressPercent}% sick={s.sick} eventPending={F.drawScene.EventPending} paused={F.drawScene.Paused} timer={F.drawScene.Progress01:0.00} rig={F.drawScene.character.mode}");
        }
    }
}
