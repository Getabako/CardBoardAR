using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// ASHIOTO「ARホビーロボット」プロト 第1段階。
/// タップした検出平面上にロボ(仮:Capsule)を1体だけ配置し、
/// 以降のタップ地点へ「検出平面の上を歩いて」移動させる簡易コントローラ。
///
/// 設計方針:
/// - ARRaycastManager はシーンから自動取得（インスペクタ参照不要）。
/// - ロボは実行時にプリミティブで生成（プレハブ・参照のひも付け不要）。
///   → この MonoBehaviour を空の GameObject に付けるだけで動く。
/// - テンプレ同梱の「タップで形状を置くスポナー」は Awake で自動無効化し、
///   タップ処理がロボ用と二重にならないようにする。
/// - まずは「平らな1面の上を歩く」ことだけを成立させる（高低差は未対応）。
/// </summary>
public class RobotARController : MonoBehaviour
{
    [SerializeField, Tooltip("ロボの移動速度 (メートル/秒)")]
    float m_MoveSpeed = 0.15f;

    [SerializeField, Tooltip("ロボの大きさ(高さ, メートル)。AR空間は実寸なので小さめに")]
    float m_RobotHeight = 0.12f;

    [SerializeField, Tooltip("目的地に到達したとみなす距離 (メートル)")]
    float m_StopDistance = 0.01f;

    [SerializeField, Tooltip("旋回速度 (度/秒)")]
    float m_TurnSpeed = 540f;

    ARRaycastManager m_RaycastManager;
    static readonly List<ARRaycastHit> s_Hits = new List<ARRaycastHit>();

    GameObject m_Robot;
    Vector3 m_TargetPos;
    bool m_HasTarget;

    void Awake()
    {
        m_RaycastManager = FindAnyObjectByType<ARRaycastManager>();
        if (m_RaycastManager == null)
            Debug.LogError("[RobotARController] ARRaycastManager がシーンに見つかりません。XR Origin に付いているか確認してください。");

        DisableTemplateSpawner();
    }

    /// <summary>
    /// テンプレ同梱の ObjectSpawner / ARInteractorSpawnTrigger を実行時に無効化する。
    /// アセンブリ参照を増やさず型名で判定（Samplesアセンブリへの依存を避ける）。
    /// </summary>
    void DisableTemplateSpawner()
    {
        var behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int disabled = 0;
        foreach (var b in behaviours)
        {
            if (b == null) continue;
            string typeName = b.GetType().Name;
            if (typeName == "ObjectSpawner" || typeName == "ARInteractorSpawnTrigger")
            {
                b.enabled = false;
                disabled++;
            }
        }
        if (disabled > 0)
            Debug.Log($"[RobotARController] テンプレのスポナーを{disabled}個無効化しました。");
    }

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();

    void Update()
    {
        HandleTap();
        MoveRobot();
    }

    // ---- タップ処理：平面をレイキャストして配置 or 目的地設定 ----
    void HandleTap()
    {
        if (m_RaycastManager == null) return;
        if (!TryGetTapPosition(out Vector2 screenPos)) return;
        if (IsPointerOverInteractableUI(screenPos)) return; // 実際のボタンの上だけ無視

        if (!m_RaycastManager.Raycast(screenPos, s_Hits, TrackableType.PlaneWithinPolygon))
            return;

        Vector3 hitPos = s_Hits[0].pose.position;
        if (m_Robot == null)
        {
            SpawnRobot(hitPos);
        }
        else
        {
            m_TargetPos = hitPos;
            m_HasTarget = true;
        }
    }

    bool TryGetTapPosition(out Vector2 pos)
    {
        pos = default;

        // 実機のタッチを優先
        foreach (var t in Touch.activeTouches)
        {
            if (t.phase == TouchPhase.Began)
            {
                pos = t.screenPosition;
                return true;
            }
        }

        // エディタ / XR Simulation はマウス左クリック
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            pos = mouse.position.ReadValue();
            return true;
        }
        return false;
    }

    /// <summary>
    /// タップ位置が「操作可能なUI(ボタン等)」の上にあるときだけ true。
    /// フルスクリーンの透明パネル(メニュー外タップ検出用)では無視せず配置できるようにする。
    /// </summary>
    bool IsPointerOverInteractableUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        foreach (var r in results)
        {
            var selectable = r.gameObject.GetComponentInParent<Selectable>();
            if (selectable != null && selectable.IsInteractable())
                return true;
        }
        return false;
    }

    // ---- ロボ生成（仮の見た目：青いCapsule＋向きを示す鼻Cube）----
    void SpawnRobot(Vector3 planePos)
    {
        m_Robot = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        m_Robot.name = "ARRobot";

        // 既定Capsuleは高さ2m。指定の高さになるようスケール。
        float s = m_RobotHeight / 2f;
        m_Robot.transform.localScale = new Vector3(s * 0.6f, s, s * 0.6f);
        m_Robot.transform.position = planePos + Vector3.up * (m_RobotHeight / 2f); // 接地

        // 配置レイキャストの邪魔になるのでColliderは無効化
        if (m_Robot.TryGetComponent(out Collider col)) col.enabled = false;

        var rend = m_Robot.GetComponent<Renderer>();
        if (rend != null) rend.material.color = new Color(0.2f, 0.7f, 1f);

        // 向きが分かるように鼻(小Cube)を前面に付ける
        var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (nose.TryGetComponent(out Collider noseCol)) Destroy(noseCol);
        nose.transform.SetParent(m_Robot.transform, false);
        nose.transform.localScale = new Vector3(0.5f, 0.4f, 0.6f);
        nose.transform.localPosition = new Vector3(0f, 0.25f, 0.55f);
        var noseRend = nose.GetComponent<Renderer>();
        if (noseRend != null) noseRend.material.color = new Color(1f, 0.85f, 0.2f);

        Debug.Log("[RobotARController] ロボを配置しました。次のタップ地点へ歩きます。");
    }

    // ---- 平面の上を目的地へ移動 ----
    void MoveRobot()
    {
        if (m_Robot == null || !m_HasTarget) return;

        float groundY = m_TargetPos.y + (m_RobotHeight / 2f);
        Vector3 cur = m_Robot.transform.position;
        Vector3 flatCur = new Vector3(cur.x, groundY, cur.z);
        Vector3 target = new Vector3(m_TargetPos.x, groundY, m_TargetPos.z);

        if (Vector3.Distance(flatCur, target) <= m_StopDistance)
        {
            m_Robot.transform.position = target;
            m_HasTarget = false;
            return;
        }

        // 進行方向へ旋回（Y軸のみ）
        Vector3 dir = target - flatCur;
        dir.y = 0f;
        if (dir.sqrMagnitude > 1e-6f)
        {
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            m_Robot.transform.rotation =
                Quaternion.RotateTowards(m_Robot.transform.rotation, look, m_TurnSpeed * Time.deltaTime);
        }

        // 平面の上を歩く
        m_Robot.transform.position =
            Vector3.MoveTowards(flatCur, target, m_MoveSpeed * Time.deltaTime);
    }
}
