using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;

namespace Dojin.EditorTools
{
    /// <summary>
    /// TMP の動的フォント（Assets/Art/Fonts）は、文字を表示するたびに中身（文字の画像）が書き足されて、
    /// ファイルが「変更あり」になる。共同編集で毎回差分が出ないよう、保存するときとプレイを終えたときに中身を空に戻す。
    /// 文字は表示するときにまた作られるので、見た目は変わらない。
    /// </summary>
    public class DynamicFontKeeper : AssetModificationProcessor
    {
        const string FontDir = "Assets/Art/Fonts/";

        [InitializeOnLoadMethod]
        static void Init()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) ClearAll();
            };
        }

        static string[] OnWillSaveAssets(string[] paths)
        {
            foreach (var p in paths.Where(IsDynamicFont)) Clear(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p));
            return paths;
        }

        [MenuItem("Dojin/Tools/Clear Dynamic Font Data")]
        public static void ClearAll()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontDir.TrimEnd('/') }))
            {
                var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (f != null && f.atlasPopulationMode == AtlasPopulationMode.Dynamic && Clear(f)) AssetDatabase.SaveAssetIfDirty(f);
            }
        }

        static bool IsDynamicFont(string path) => path.StartsWith(FontDir) && path.EndsWith(".asset");

        static bool Clear(TMP_FontAsset f)
        {
            if (f == null || f.atlasPopulationMode != AtlasPopulationMode.Dynamic) return false;
            if (f.glyphTable.Count == 0 && f.characterTable.Count == 0) return false;
            f.ClearFontAssetData(true);
            return true;
        }
    }
}
