using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 話しかけられる相手（違反者・歩行者など）に付ける。
/// Collider（当たり判定）も一緒に付いている必要がある。
/// プレイヤーが狙っている間は、少し光って「選べる相手」だと分かるようにする。
/// </summary>
public class Interactable : MonoBehaviour
{
    [Tooltip("近づいたときに表示する言葉")]
    [SerializeField] string prompt = "声をかける";

    [Tooltip("この人の事象データ（ランダム配置のときは自動で入る）")]
    public EventData eventData;

    [Tooltip("この人の事象のID（ランダム配置のときは自動で入る）")]
    public string eventId;

    [Tooltip("話しかけられるかどうか。回答済みの人は false にする")]
    public bool canInteract = true;

    [Header("ハイライト（狙ったときに光る）")]
    [Tooltip("光る色")]
    [SerializeField] Color highlightColor = new Color(1f, 0.85f, 0.3f);
    [Tooltip("光の強さ")]
    [SerializeField, Range(0f, 3f)] float highlightIntensity = 0.6f;
    [Tooltip("ゆっくり明るさを変えて点滅させる")]
    [SerializeField] bool pulse = true;
    [Tooltip("点滅の速さ")]
    [SerializeField] float pulseSpeed = 3f;

    [Header("イベント")]
    [Tooltip("話しかけられたときに呼ばれる（インスペクターから処理を登録できる）")]
    public UnityEvent<Interactable> onInteract;

    [Tooltip("会話が終わったときに呼ばれる")]
    public UnityEvent<Interactable> onConversationEnd;

    public string Prompt => prompt;
    public bool IsHighlighted { get; private set; }

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    // 光らせる前の状態を覚えておき、光らせ終わったら元に戻す
    struct MaterialState
    {
        public Material material;
        public bool hadEmissionKeyword;
        public Color originalEmission;
    }
    readonly List<MaterialState> materialStates = new List<MaterialState>();
    bool collected;

    void CollectMaterials()
    {
        if (collected) return;
        collected = true;
        foreach (var renderer in GetComponentsInChildren<Renderer>())
        {
            // renderer.materials はこのオブジェクト専用のコピーを返すので、ほかの物には影響しない
            foreach (var mat in renderer.materials)
            {
                if (mat == null || !mat.HasProperty(EmissionColorId)) continue;
                materialStates.Add(new MaterialState
                {
                    material = mat,
                    hadEmissionKeyword = mat.IsKeywordEnabled("_EMISSION"),
                    originalEmission = mat.GetColor(EmissionColorId)
                });
            }
        }
    }

    /// <summary>光らせる／元に戻す。PlayerInteractor から呼ばれる。</summary>
    public void SetHighlighted(bool on)
    {
        if (IsHighlighted == on) return;
        IsHighlighted = on;
        CollectMaterials();

        if (on)
        {
            foreach (var s in materialStates) s.material.EnableKeyword("_EMISSION");
            ApplyGlow(highlightIntensity);
        }
        else
        {
            foreach (var s in materialStates)
            {
                s.material.SetColor(EmissionColorId, s.originalEmission);
                if (!s.hadEmissionKeyword) s.material.DisableKeyword("_EMISSION");
            }
        }
    }

    void Update()
    {
        if (!IsHighlighted || !pulse) return;
        // 0.5〜1.0 の間で明るさをゆっくり変える
        float t = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed);
        ApplyGlow(highlightIntensity * t);
    }

    void ApplyGlow(float intensity)
    {
        Color glow = highlightColor * intensity;
        foreach (var s in materialStates) s.material.SetColor(EmissionColorId, glow);
    }

    void OnDisable()
    {
        SetHighlighted(false);
    }

    public void Interact(PlayerInteractor by)
    {
        string title = eventData != null ? eventData.title : "（事象データなし）";
        string kind = eventData == null ? "" : (eventData.isViolation ? "違反" : "違反ではない");
        Debug.Log($"{name} に話しかけた（eventId: {eventId}／{title}／{kind}）");
        onInteract?.Invoke(this);
    }

    public void EndConversation()
    {
        Debug.Log($"{name} との会話が終わった");
        onConversationEnd?.Invoke(this);
    }
}
