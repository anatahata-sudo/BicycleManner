using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 話しかけられる相手（違反者・歩行者など）に付ける。
/// Collider（当たり判定）も一緒に付いている必要がある。
/// </summary>
public class Interactable : MonoBehaviour
{
    [Tooltip("近づいたときに表示する言葉")]
    [SerializeField] string prompt = "話しかける";

    [Tooltip("この人の事象のID（担当③の事象データと対応させる予定）")]
    public string eventId;

    [Tooltip("話しかけられるかどうか。回答済みの人は false にする")]
    public bool canInteract = true;

    [Tooltip("話しかけられたときに呼ばれる（インスペクターから処理を登録できる）")]
    public UnityEvent<Interactable> onInteract;

    [Tooltip("会話が終わったときに呼ばれる")]
    public UnityEvent<Interactable> onConversationEnd;

    public string Prompt => prompt;

    public void Interact(PlayerInteractor by)
    {
        Debug.Log($"{name} に話しかけた（eventId: {eventId}）");
        onInteract?.Invoke(this);
    }

    public void EndConversation()
    {
        Debug.Log($"{name} との会話が終わった");
        onConversationEnd?.Invoke(this);
    }
}
