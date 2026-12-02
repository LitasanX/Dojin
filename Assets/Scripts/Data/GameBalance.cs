using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dojin
{
    /// <summary>ゲームの数値をすべてここに集める（仕様書「数値の置き場」）。</summary>
    [CreateAssetMenu(menuName = "Dojin/Game Balance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        [Header("上限")]
        public int maxMotivation = 100;
        public int maxStamina = 10;

        [Header("ステージ（全3）")]
        public List<StageData> stages = new List<StageData>
        {
            new StageData { name = "ステージ1", days = 10, progressNeeded = 100, fee = 15000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
            new StageData { name = "ステージ2", days = 10, progressNeeded = 120, fee = 20000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
            new StageData { name = "ステージ3", days = 10, progressNeeded = 140, fee = 25000, startMotivation = 70, startStamina = 10, startMoney = 5000 },
        };

        [Header("原稿を描く")]
        [Tooltip("1回で上がる進捗の内部値の基本量")]
        public float drawBaseGain = 25f;
        [Tooltip("やる気0のときの倍率")]
        public float drawMulAtZero = 0.4f;
        [Tooltip("やる気100のときの倍率")]
        public float drawMulAtMax = 1.2f;
        public int drawMotivationCost = 20;
        public int drawStaminaCost = 2;
        [Tooltip("体力がこの値以下になると体調を崩す確率が出る")]
        public int sickStaminaThreshold = 4;
        [Tooltip("しきい値から体力が1下がるごとに増える確率")]
        public float sickChancePerPoint = 0.15f;

        [Header("休む")]
        public int restMotivation = 10;
        public int restStamina = 5;

        [Header("推し活")]
        public int oshiMotivation = 30;
        public int oshiStamina = 1;

        [Header("推し活（強）")]
        public int oshiStrongMotivation = 60;
        [Tooltip("体力の減り：この範囲から毎回決める")]
        public Vector2Int oshiStrongStaminaLoss = new Vector2Int(0, 4);
        [Tooltip("所持金の減り：この範囲から毎回決める（500円単位）")]
        public Vector2Int oshiStrongMoneyLoss = new Vector2Int(0, 8000);

        [Header("バイト")]
        public int jobMotivation = -10;
        public int jobStamina = -2;
        public int jobMoney = 8000;

        [Header("休む（強制）")]
        public int sickRestMotivation = 0;
        public int sickRestStamina = 4;

        [Header("原稿中の演出")]
        public float drawDuration = 10f;
        public float suddenEventCheckTime = 5f;
        [Range(0, 1)] public float suddenEventChance = 0.4f;
        public int boostStaminaCost = 1;
        public int boostMotivation = 20;
        [Tooltip("1回の原稿で使える回数")]
        public int boostUsesPerDraw = 1;
        [Tooltip("カップラーメンで回復する体力（2でハート1個）")]
        public int ramenStamina = 1;
        [Tooltip("1回の原稿でカップラーメンを食べられる回数")]
        public int ramenUsesPerDraw = 1;

        [Header("突発イベント（スマホのAIの通知）")]
        public List<SuddenEventData> suddenEvents = new List<SuddenEventData>
        {
            new SuddenEventData { preview = "推しの新情報が届きました", message = "推しの新しいビジュアルが公開されたよ！\nやる気が湧いてきた！", motivation = 15 },
            new SuddenEventData { preview = "フォロワーからのメッセージ", message = "「新刊楽しみにしてます！」\n…がんばろう。", motivation = 10, progressMultiplier = 1.1f },
            new SuddenEventData { preview = "作業BGMのおすすめ", message = "集中できるBGMを流したよ。\n今日の筆がよく進む！", progressMultiplier = 1.3f },
            new SuddenEventData { preview = "タイムラインが盛り上がっています", message = "つい1時間SNSを見てしまった…", motivation = 5, progressMultiplier = 0.7f },
            new SuddenEventData { preview = "サブスクの更新のお知らせ", message = "動画サービスの料金が引き落とされました。", money = -1500 },
        };
    }

    [Serializable]
    public class StageData
    {
        public string name;
        public int days = 10;
        [Tooltip("進捗100%に必要な内部値")]
        public float progressNeeded = 100f;
        [Tooltip("入稿料（円）")]
        public int fee = 15000;
        public int startMotivation = 70;
        public int startStamina = 10;
        public int startMoney = 5000;
    }

    [Serializable]
    public class SuddenEventData
    {
        [Tooltip("通知の題（今は画面に出さない。選ぶ前は中身を見せない仕様）")]
        public string preview;
        [TextArea] public string message;
        public int motivation;
        public int stamina;
        public int money;
        [Tooltip("今日の原稿の進捗の倍率（1で変化なし）")]
        public float progressMultiplier = 1f;
    }
}
