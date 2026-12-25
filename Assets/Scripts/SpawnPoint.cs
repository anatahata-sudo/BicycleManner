using UnityEngine;

/// <summary>
/// 事象（人・自転車）を置いてもいい場所の目印。
/// 空のゲームオブジェクトに付けて、街の中に並べる。青い矢印の向きに人が向く。
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.5f);
        Gizmos.DrawLine(transform.position + Vector3.up * 0.5f,
                        transform.position + Vector3.up * 0.5f + transform.forward * 1.2f);
    }
}
