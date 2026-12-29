using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>해낸 봉인 목표 하나</summary>
    [Serializable]
    public struct SealProgress
    {
        public int zone;
        /// <summary>그 구역에서 몇 번째 목표인지</summary>
        public int index;
    }

    /// <summary>파일에 저장되는 맵 데이터</summary>
    [Serializable]
    public class MapSaveData
    {
        // 같은 시드는 같은 맵이 되므로 구역별 시드만 있으면 맵을 그대로 되살릴 수 있다
        public List<int> seeds = new();
        /// <summary>저장할 때의 MapGenerator.Version. 다르면 같은 시드라도 다른 맵이 나온다.</summary>
        public int version;

        /// <summary>잡은 보스방 번호 (최종 보스 제외)</summary>
        public List<int> clearedBosses = new();
        public bool isFinalBossCleared;
        public List<SealProgress> brokenSeals = new();
        /// <summary>한 번이라도 들른 포탈 방 번호</summary>
        public List<int> visitedPortals = new();
        /// <summary>한 번이라도 들어간 방 번호 (MapGenerator.Areas의 순서). 맵 화면에 이 방만 그린다</summary>
        public List<int> exploredAreas = new();
        /// <summary>마지막으로 쉰 휴식 지점 번호. 아직 쉬지 않았으면 -1</summary>
        public int restIndex = -1;
        /// <summary>죽은 자리에 아직 잡지 않은 그림자가 있는지</summary>
        public bool hasShadow;
        public Vector2 shadowPosition;

        /// <summary>가진 골드. 아직 저장하지 않았으면 -1</summary>
        public int gold = -1;
        /// <summary>상점에서 산 강화</summary>
        public List<PurchasedUpgrade> upgrades = new();
    }

    /// <summary>맵과 진행 상황을 파일로 저장하고 불러온다.</summary>
    public class MapSaveManager : MonoBehaviour
    {
        [SerializeField] private string fileName = "map.json";

        public string FilePath => Path.Combine(Application.persistentDataPath, fileName);
        public bool HasSave => File.Exists(FilePath);

        /// <summary>저장하지 못했으면 false</summary>
        public bool Save(MapSaveData data)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"맵을 저장하지 못했다: {e.Message}", this);
                return false;
            }
        }

        /// <summary>저장 파일이 없거나 읽을 수 없으면 false</summary>
        public bool TryLoad(out MapSaveData data)
        {
            data = null;
            if (!HasSave) return false;

            try
            {
                data = JsonUtility.FromJson<MapSaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"맵 저장 파일을 읽지 못했다: {e.Message}", this);
            }

            return data != null;
        }

        /// <summary>맵은 두고 보스, 봉인, 포탈, 들른 방, 휴식 지점, 그림자, 골드, 강화를 지운다. 지우지 못했으면 false</summary>
        public bool ResetProgress()
        {
            // 읽을 수 없는 저장은 게임도 버리고 처음부터 시작한다
            return !TryLoad(out MapSaveData data) || Save(new MapSaveData { seeds = data.seeds, version = data.version });
        }

        public void Delete() => File.Delete(FilePath);
    }
}
