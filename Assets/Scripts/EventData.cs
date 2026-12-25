using UnityEngine;

/// <summary>
/// 1つの事象（違反・違反ではない行動）の情報。
/// プロジェクトウィンドウで右クリック →「作成」→「自転車ゲーム」→「事象データ」で作れる。
/// 担当③が中身を書き、担当②の選択肢UIと担当①の配置で使う。
/// </summary>
[CreateAssetMenu(fileName = "Event_", menuName = "自転車ゲーム/事象データ")]
public class EventData : ScriptableObject
{
    [Header("基本")]
    [Tooltip("事象を区別するID（例：E01）。ほかと重ならないようにする")]
    public string eventId;

    [Tooltip("事象の名前（例：ながらスマホ）")]
    public string title;

    [Tooltip("違反している事象ならチェック。違反ではない行動なら外す")]
    public bool isViolation = true;

    [Tooltip("状況の説明（声をかけたときに表示する文。空でもよい）")]
    [TextArea(2, 4)] public string situation;

    [Header("選択肢（担当②のUIで使う）")]
    [Tooltip("選択肢の文章。正解1つとダミーを入れる。違反ではない行動なら「違反していない」も入れる")]
    public string[] choices = new string[4];

    [Tooltip("正解の選択肢の番号（一番上が0）")]
    public int correctIndex;

    [Header("リザルト画面の解説")]
    [Tooltip("なぜ違反なのか（違反ではないのか）の解説")]
    [TextArea(2, 5)] public string explanation;

    [Tooltip("青切符の反則金（円）。対象外なら0")]
    public int fine;

    [Header("見た目（担当③のモデル）")]
    [Tooltip("この事象で置く人や自転車のPrefab。空なら配置係のデフォルトを使う")]
    public GameObject npcPrefab;

    public bool IsCorrect(int choiceIndex) => choiceIndex == correctIndex;
}
