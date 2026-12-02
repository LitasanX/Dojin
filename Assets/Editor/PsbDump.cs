using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dojin.EditorTools
{
    /// <summary>psb のレイヤー（プレハブの子）の位置・大きさ・順番をログに出し、各パーツを PNG に書き出す（確認用）。</summary>
    public static class PsbDump
    {
        const string PsbPath = "Assets/Art/Chara/chara_baked_x035.psb";

        [MenuItem("Dojin/Test/Dump PSB")]
        static void Dump()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(PsbPath);
            var sb = new StringBuilder("[PSB] ");
            var outDir = "Temp/psb_dump";
            Directory.CreateDirectory(outDir);
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                var s = sr.sprite;
                var b = sr.bounds;
                sb.Append($"| {Path(sr.transform, root.transform)} order={sr.sortingOrder} active={sr.gameObject.activeSelf} pos={sr.transform.position.x:0.###},{sr.transform.position.y:0.###} boundsMin={b.min.x:0.###},{b.min.y:0.###} size={b.size.x:0.###},{b.size.y:0.###} ppu={s.pixelsPerUnit} pivot={s.pivot.x:0},{s.pivot.y:0} rect={s.rect.width}x{s.rect.height} ");
                Save(s, $"{outDir}/{sr.sortingOrder:00}_{s.name.Trim()}.png");
            }
            Debug.Log(sb.ToString());
        }

        static string Path(Transform t, Transform root) => t == root ? "" : (t.parent == root ? t.name : Path(t.parent, root) + "/" + t.name);

        static void Save(Sprite s, string path)
        {
            var tex = s.texture;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var r = s.textureRect;
            var outTex = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            outTex.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
            outTex.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
        }
    }
}
