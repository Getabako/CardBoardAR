using UnityEngine;

/// <summary>
/// XR Simulation のデフォルト環境(灰色の部屋)を、デモ動画向けに
/// 「本物の机・床」っぽい見た目へ実行時に着せ替えるスクリプト。
///
/// - 環境は Play 後に "DefaultSimulationEnvironment(Clone)" として生成されるため、
///   出現を待って一度だけマテリアルを適用する。
/// - テクスチャは Resources/Textures/ から読み込む(Codex生成のwood画像)。
/// - 実機(本物のカメラ映像)では環境オブジェクトが存在しないので、自然に無効化される。
/// </summary>
public class SimEnvironmentSkin : MonoBehaviour
{
    [SerializeField, Tooltip("床テクスチャ名 (Resources/Textures/ 以下)")]
    string m_FloorTextureName = "Textures/floor_wood";

    [SerializeField, Tooltip("机テクスチャ名 (Resources/Textures/ 以下)")]
    string m_DeskTextureName = "Textures/desk_wood";

    [SerializeField, Tooltip("床テクスチャを何メートルごとに繰り返すか")]
    float m_FloorTileMeters = 1.2f;

    [SerializeField, Tooltip("机テクスチャを何メートルごとに繰り返すか")]
    float m_DeskTileMeters = 0.6f;

    [SerializeField, Tooltip("壁の色(無地)")]
    Color m_WallColor = new Color(0.86f, 0.83f, 0.78f);

    [SerializeField, Tooltip("点群(白い点)など、リアルさを損なう表示を隠す")]
    bool m_HideFeaturePoints = true;

    [SerializeField, Tooltip("環境を明るく見せる(アンビエント光の底上げ)")]
    bool m_BrightenAmbient = true;

    Material m_FloorMat;
    Material m_DeskMat;
    Material m_WallMat;
    bool m_Applied;
    float m_Elapsed;

    void Start()
    {
        BuildMaterials();
        if (m_BrightenAmbient)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.54f, 0.52f);
        }
    }

    void Update()
    {
        if (m_Applied) return;

        // 環境がまだ無いフレームがあるので、最大8秒間トライし続ける
        m_Elapsed += Time.deltaTime;
        if (TrySkinEnvironment() || m_Elapsed > 8f)
            m_Applied = true;
    }

    void BuildMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard"); // 念のため

        var floorTex = Resources.Load<Texture2D>(m_FloorTextureName);
        var deskTex = Resources.Load<Texture2D>(m_DeskTextureName);

        m_FloorMat = MakeMat(lit, floorTex, Color.white);
        m_DeskMat = MakeMat(lit, deskTex, Color.white);
        m_WallMat = MakeMat(lit, null, m_WallColor);

        if (floorTex == null) Debug.LogWarning($"[SimEnvironmentSkin] 床テクスチャが見つかりません: {m_FloorTextureName}");
        if (deskTex == null) Debug.LogWarning($"[SimEnvironmentSkin] 机テクスチャが見つかりません: {m_DeskTextureName}");
    }

    Material MakeMat(Shader shader, Texture2D tex, Color color)
    {
        var mat = new Material(shader);
        if (tex != null)
        {
            tex.wrapMode = TextureWrapMode.Repeat;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        // ややマットに(反射しすぎない)
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.25f);
        return mat;
    }

    bool TrySkinEnvironment()
    {
        var renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        bool foundFloor = false;

        foreach (var r in renderers)
        {
            string n = r.gameObject.name;

            if (n == "Floor")
            {
                ApplyTiled(r, m_FloorMat, m_FloorTileMeters);
                foundFloor = true;
            }
            else if (n == "Tabletop" || n.StartsWith("Leg"))
            {
                ApplyTiled(r, m_DeskMat, m_DeskTileMeters);
            }
            else if (n == "Wall")
            {
                r.sharedMaterial = m_WallMat;
            }
        }

        if (m_HideFeaturePoints)
            HideFeaturePoints();

        return foundFloor; // 床が見つかれば適用成功とみなす
    }

    void ApplyTiled(MeshRenderer r, Material mat, float tileMeters)
    {
        // 共有マテリアルだと全オブジェクトでタイリングが共通化されるので、
        // オブジェクトごとにインスタンス化してタイリングを設定する
        var inst = new Material(mat);
        Vector3 size = r.bounds.size;
        float tx = Mathf.Max(1f, size.x / tileMeters);
        float tz = Mathf.Max(1f, Mathf.Max(size.z, size.y) / tileMeters);
        var scale = new Vector2(tx, tz);
        if (inst.HasProperty("_BaseMap")) inst.SetTextureScale("_BaseMap", scale);
        inst.mainTextureScale = scale;
        r.material = inst;
    }

    void HideFeaturePoints()
    {
        // 点群(白い点)らしき表示を名前で判定して隠す
        var all = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (var t in all)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("pointcloud") || n.Contains("point cloud") || n.Contains("feature"))
                t.gameObject.SetActive(false);
        }
    }
}
