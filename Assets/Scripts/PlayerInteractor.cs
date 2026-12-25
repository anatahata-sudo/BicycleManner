using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// プレイヤーが見ている相手に近づいて、Eキーで話しかける処理。
/// PlayerCapsule（プレイヤー）に付ける。
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("判定")]
    [Tooltip("視線の基準になるカメラ。空ならMainCameraを使う")]
    [SerializeField] Camera viewCamera;
    [Tooltip("話しかけられる距離（メートル）")]
    [SerializeField] float interactDistance = 3f;
    [Tooltip("判定する対象のレイヤー")]
    [SerializeField] LayerMask interactMask = ~0;

    [Header("表示（空なら画面下に簡易表示する）")]
    [SerializeField] TMPro.TMP_Text promptLabel;

    [Header("会話中に止めるもの（FirstPersonControllerなどを入れる）")]
    [SerializeField] Behaviour[] disableWhileTalking;

    /// <summary>話しかけたときに呼ばれる。担当②の選択肢UIはここに登録して表示を始める。</summary>
    public static event Action<Interactable> Interacted;

    /// <summary>会話が終わったときに呼ばれる。</summary>
    public static event Action<Interactable> ConversationEnded;

    public bool IsTalking { get; private set; }
    public Interactable Current { get; private set; }

    void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
    }

    void Update()
    {
        var keyboard = Keyboard.current;

        if (IsTalking)
        {
            // 担当②の選択肢UIができるまでの仮の操作：E か Esc で会話を終える。
            // UIができたら、UI側から EndConversation() を呼ぶ。
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                EndConversation();
            }
            return;
        }

        SetCurrent(FindTarget());
        UpdatePrompt();

        if (Current != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            StartConversation(Current);
        }
    }

    /// <summary>狙っている相手を切り替え、光らせる相手も切り替える。</summary>
    void SetCurrent(Interactable target)
    {
        if (Current == target) return;
        if (Current != null) Current.SetHighlighted(false);
        Current = target;
        if (Current != null) Current.SetHighlighted(true);
    }

    /// <summary>画面の中心から視線を飛ばし、話しかけられる相手を探す。</summary>
    Interactable FindTarget()
    {
        if (viewCamera == null) return null;

        Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Collide))
        {
            var target = hit.collider.GetComponentInParent<Interactable>();
            if (target != null && target.isActiveAndEnabled && target.canInteract) return target;
        }
        return null;
    }

    void UpdatePrompt()
    {
        if (promptLabel == null) return;
        bool show = Current != null;
        promptLabel.gameObject.SetActive(show);
        if (show) promptLabel.text = $"E：{Current.Prompt}";
    }

    /// <summary>会話を始める。移動と視点操作を止め、マウスカーソルを出す。</summary>
    public void StartConversation(Interactable target)
    {
        IsTalking = true;
        Current = target;
        target.SetHighlighted(false); // 会話中は光らせない
        if (promptLabel != null) promptLabel.gameObject.SetActive(false);

        SetControlsEnabled(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        target.Interact(this);
        Interacted?.Invoke(target);
    }

    /// <summary>会話を終える。担当②の選択肢UIで回答が終わったら、これを呼ぶ。</summary>
    public void EndConversation()
    {
        if (!IsTalking) return;
        IsTalking = false;

        SetControlsEnabled(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        var ended = Current;
        Current = null;
        if (ended != null)
        {
            ended.EndConversation();
            ConversationEnded?.Invoke(ended);
        }
    }

    void SetControlsEnabled(bool enabled)
    {
        if (disableWhileTalking == null) return;
        foreach (var behaviour in disableWhileTalking)
        {
            if (behaviour != null) behaviour.enabled = enabled;
        }
    }

    // ---- promptLabel が空のときの簡易表示（試作・確認用） ----
    GUIStyle style;

    void OnGUI()
    {
        if (promptLabel != null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                alignment = TextAnchor.MiddleCenter
            };
            style.normal.textColor = Color.white;
        }

        float w = Screen.width, h = Screen.height;

        if (!IsTalking)
        {
            // 画面中央の照準（どこを見ているか分かるように）
            GUI.Label(new Rect(w / 2 - 20, h / 2 - 20, 40, 40), "+", style);
        }

        string text = null;
        if (IsTalking) text = "会話中（仮）：E か Esc で終了";
        else if (Current != null) text = $"E：{Current.Prompt}";

        if (text != null)
        {
            GUI.Label(new Rect(0, h * 0.75f, w, 40), text, style);
        }
    }
}
