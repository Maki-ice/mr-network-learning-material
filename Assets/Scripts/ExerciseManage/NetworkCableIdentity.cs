using UnityEngine;
using TryAR.ExerciseManage;

// ------------------------------------
// クラス1: ケーブルの親（全体）につける
// ------------------------------------
public class NetworkCableIdentity : MonoBehaviour, IStudyTarget
{
    [Header("Cable Info")]
    public CableID cableId;
    public CableType cableType;

    #region IStudyTarget Implementation
    public string TargetDisplayName => cableType == CableType.Optical ? "光ファイバーケーブル" : "LANケーブル";
    
    public DeviceType TargetCategory => cableType == CableType.Optical ? DeviceType.FiberCable : DeviceType.LANCable;

    public GameObject GameObject => gameObject;
    #endregion

    [Header("Connections (Hierarchyから設定！)")]
    public GameObject plugA; // コネクタAの実体
    public GameObject plugB; // コネクタBの実体
}