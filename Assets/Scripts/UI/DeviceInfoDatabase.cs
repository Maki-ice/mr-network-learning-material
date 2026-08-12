using System.Collections.Generic;
using System.Linq;
using TryAR.ExerciseManage;

namespace TryAR.UI
{
    /// <summary>
    /// デバイス情報のデータベース。
    /// 各デバイスタイプに対応する名前、説明、ポート情報を提供する。
    /// </summary>
    public static class DeviceInfoDatabase
    {
        /// <summary>
        /// デバイス情報を格納するクラス
        /// </summary>
        public class DeviceInfo
        {
            public string Title { get; }
            public string Description { get; }
            public string[] PortInfo { get; }

            public DeviceInfo(string title, string description, string[] portInfo)
            {
                Title = title;
                Description = description;
                PortInfo = portInfo;
            }

            /// <summary>
            /// ポート情報を箇条書き形式で取得
            /// </summary>
            public string GetFormattedPortInfo()
            {
                return "【接続ポート】\n" + string.Join("\n", PortInfo.Select(p => "• " + p));
            }
        }

        private static readonly Dictionary<DeviceType, DeviceInfo> _database = new Dictionary<DeviceType, DeviceInfo>()
        {
            {
                DeviceType.SC,
                new DeviceInfo(
                    "光コンセント",
                    "光信号を分配・合成する装置。複数のONUに光回線を分配し、インターネット接続を各家庭や建物に提供します。",
                    new[] { "光ファイバー入力: 上流回線からの接続", "光ファイバー出力: 複数のONUへ分配" }
                )
            },
            {
                DeviceType.ONU,
                new DeviceInfo(
                    "ONU（光回線終端装置）",
                    "光信号と電気信号を相互変換する装置。光回線からの信号をデジタル信号データへ変換します。逆に、パソコンが送信するデジタル信号データを光信号データへ変換する機能もONUが果たします。",
                    new[] { "光ファイバー: SCからの光回線接続", "UNI: ルーターのWANポートへ接続" }
                )
            },
            {
                DeviceType.Router,
                new DeviceInfo(
                    "Wi-Fiルーター",
                    "ネットワークを制御する中心的な装置。LANとWANを接続し、複数の機器にインターネット接続を提供します。",
                    new[] { "WAN: ONUのUNIポートへ接続", "LAN1-4: PC等のデバイスへ接続", "Wi-Fi: 無線LAN機器への接続" }
                )
            },
            {
                DeviceType.PC,
                new DeviceInfo(
                    "PC（パソコン）",
                    "インターネットに接続してウェブ閲覧やアプリケーションを使用する端末機器。",
                    new[] { "LANポート: ルーターのLANポートへ接続" }
                )
            },
            {
                DeviceType.FiberCable,
                new DeviceInfo(
                    "光ファイバーケーブル",
                    "光信号を伝送するための非常に細いガラスやプラスチックの繊維でできたケーブル。電磁ノイズの影響を受けず、高速で大容量のデータを長距離にわたって劣化させることなく伝えることができます。",
                    new[] { "光コネクタ: ONUや光コンセントに接続" }
                )
            },
            {
                DeviceType.LANCable,
                new DeviceInfo(
                    "LANケーブル",
                    "コンピュータやルーターなどのネットワーク機器を相互に有線で接続するための規格化されたケーブル。Wi-Fi（無線LAN）に比べて通信の安定性と速度に優れているのが特徴です。",
                    new[] { "RJ-45コネクタ: 各機器のLANポートに接続" }
                )
            },
            {
                DeviceType.None,
                new DeviceInfo(
                    "不明なデバイス",
                    "デバイスタイプが設定されていません。",
                    new[] { "情報なし" }
                )
            }
        };

        /// <summary>
        /// 指定されたデバイスタイプの情報を取得
        /// </summary>
        public static DeviceInfo GetInfo(DeviceType type)
        {
            if (_database.TryGetValue(type, out var info))
            {
                return info;
            }
            return _database[DeviceType.None];
        }
    }
}
