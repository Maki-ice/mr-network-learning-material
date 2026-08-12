using UnityEngine;
using TryAR.Snap;
// SimpleSnapZoneが別名前空間にある場合は適宜 using を追加してください
// using UnityEngine.XR.Interaction.Toolkit; など

public class NetworkPortIdentity : MonoBehaviour
{
    [Header("Reference")]
    // ★変更: 文字列ではなく、クラスの参照で親を管理
    public NetworkDeviceIdentity parentDevice;

    [Header("Settings")]
    public PortType portType;

    // 自動取得するSnapZoneへの参照
    [HideInInspector]
    public SimpleSnapZone linkedSnapZone;

    // --- 互換性・便利プロパティ ---
    // 既存のコードが parentDeviceName や deviceType を参照していても動くようにする
    public string parentDeviceName
    {
        get { return parentDevice != null ? parentDevice.deviceName : "Unknown"; }
    }

    public DeviceType deviceType
    {
        get { return parentDevice != null ? parentDevice.deviceType : DeviceType.None; }
    }

    private void Start()
    {
        // SnapZoneの取得
        linkedSnapZone = GetComponent<SimpleSnapZone>();

        if (linkedSnapZone == null)
        {
            Debug.LogError($"[設定エラー] {gameObject.name} に SimpleSnapZone がありません！");
        }

        // 親デバイスの設定漏れチェック
        if (parentDevice == null)
        {
            // 親オブジェクトから探してみる
            parentDevice = GetComponentInParent<NetworkDeviceIdentity>();

            if (parentDevice == null)
            {
                Debug.LogWarning($"[警告] {gameObject.name} の親デバイス(NetworkDeviceIdentity)が見つかりません。");
            }
        }
    }
}