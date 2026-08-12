using UnityEngine;
using System.Collections.Generic;
using TryAR.ExerciseManage;

// 新規作成: デバイス（親）を識別するためのクラス
public class NetworkDeviceIdentity : MonoBehaviour, IStudyTarget
{
    [Header("Device Settings")]
    public string deviceName;       // UMLに表示する名前 (例: "PC_1")
    public DeviceType deviceType;   // 種類 (PC, Router...)

    #region IStudyTarget Implementation
    public string TargetDisplayName => deviceName;
    public DeviceType TargetCategory => deviceType;
    public GameObject GameObject => gameObject;
    #endregion

    [Header("Child Ports")]
    // このデバイスに属するポートのリスト
    public List<NetworkPortIdentity> ports = new List<NetworkPortIdentity>();

    // Unityエディタ上で、子要素にあるポートを自動収集する便利機能
    // コンポーネントの右クリックメニュー > "Auto Find Ports" で実行可能
    [ContextMenu("Auto Find Ports")]
    public void AutoFindPorts()
    {
        ports.Clear();
        // 自分の子階層にあるポートを全て探して登録
        var foundPorts = GetComponentsInChildren<NetworkPortIdentity>();

        foreach (var p in foundPorts)
        {
            ports.Add(p);
            // ポート側にも「親は私だよ」と教える
            p.parentDevice = this;

#if UNITY_EDITOR
            // 変更をUnityエディタに保存させるための処理
            UnityEditor.EditorUtility.SetDirty(p);
#endif
        }
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log($"[{deviceName}] {ports.Count} 個のポートを登録しました。");
    }
}