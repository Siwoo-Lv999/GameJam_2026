using System;
using Members.PSW._01.Code.CombatSystem;
using Members.PSW._01.Code.PlayerSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Members.PSW._01.Code.BossSystem
{
    /// <summary>
    /// 테스트 씬에서 보스와 보스방을 골라 바로 싸운다.
    /// 고를 때마다 씬을 다시 열어서 투사체나 소환물이 남지 않고, 플레이어도 처음 상태로 돌아간다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class BossFightTester : MonoBehaviour
    {
        [Serializable]
        private struct BossEntry
        {
            public string name;
            public GameObject prefab;
        }

        [Serializable]
        private struct Arena
        {
            public string name;
            [Tooltip("벽을 뺀 방 안쪽의 월드 범위")]
            public Rect inside;
            [Tooltip("방 입구. 플레이어가 이쪽에서 시작한다")]
            public Transform gate;
        }

        private const int MaxBosses = 9;
        // 화면 크기가 달라도 글자가 같은 비율로 보이게 하는 기준 높이
        private const float ScreenHeight = 720f;

        [Tooltip("숫자 키 순서. 새 보스는 여기에 추가한다")]
        [SerializeField] private BossEntry[] bosses;
        [SerializeField] private Arena[] arenas;
        [Tooltip("보스가 나올 때 보여 주는 연출. 비워두면 바로 싸운다")]
        [SerializeField] private BossIntro introPrefab;

        [Header("Player")]
        [SerializeField] private PlayerHealthModule player;
        [Tooltip("입구 쪽 벽에서 떨어진 거리")]
        [SerializeField] private float startDistance = 5f;
        [SerializeField] private LayerMask whatIsGround;

        // 씬을 다시 열어도 고른 것이 남는다
        private static int _bossIndex = -1;
        private static int _arenaIndex;
        private static bool _isInvincible;
        private static bool _isIntroOn = true;

        private BossGroup _group;
        private bool _isDefeated;
        private GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSelection()
        {
            _bossIndex = -1;
            _arenaIndex = 0;
            _isInvincible = false;
            _isIntroOn = true;
        }

        // 카메라가 자리를 잡기 전에 옮긴다
        private void Awake() => PlacePlayer(arenas[_arenaIndex]);

        private void Start()
        {
            if (_bossIndex >= 0) SpawnBoss(bosses[_bossIndex].prefab, arenas[_arenaIndex].inside);
        }

        private void OnDestroy()
        {
            if (_group != null) _group.OnDefeated -= HandleDefeated;
        }

        private void PlacePlayer(Arena arena)
        {
            bool isGateLeft = arena.gate.position.x < arena.inside.center.x;
            float x = isGateLeft ? arena.inside.xMin + startDistance : arena.inside.xMax - startDistance;
            // 발판 위가 아니라 방 바닥에 선다. 언덕이 있으면 그 위로 올라간다
            float floor = arena.inside.yMin;
            while (floor < arena.inside.yMax && Physics2D.OverlapPoint(new Vector2(x, floor + 0.5f), whatIsGround))
                floor += 0.5f;
            player.transform.position = new Vector3(x, floor + 1f, player.transform.position.z);
        }

        // BossRoom과 같은 자리에 같은 방법으로 부른다
        private void SpawnBoss(GameObject prefab, Rect inside)
        {
            float x = Mathf.Lerp(inside.xMin, inside.xMax, player.transform.position.x < inside.center.x ? 0.75f : 0.25f);
            Vector3 position = new(x, Mathf.Lerp(inside.yMin, inside.yMax, 0.8f));
            GameObject boss = Instantiate(prefab, position, Quaternion.identity);

            if (boss.TryGetComponent(out IBossArea area))
                area.MoveArea = inside;

            _group = boss.GetComponent<Boss>().Group;
            _group.OnDefeated += HandleDefeated;

            if (_isIntroOn && introPrefab != null) Instantiate(introPrefab).Play(boss.GetComponent<Boss>());
        }

        private void HandleDefeated() => _isDefeated = true;

        private void Update()
        {
            if (_isInvincible) player.StartInvincible(0.1f);

            Keyboard keyboard = Keyboard.current;
            // 설정 창이 열려 있는 동안에는 받지 않는다
            if (keyboard == null || Time.timeScale == 0f) return;

            for (int i = 0; i < Mathf.Min(bosses.Length, MaxBosses); i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    Fight(i, _arenaIndex);

            if (keyboard.tabKey.wasPressedThisFrame) Fight(_bossIndex, (_arenaIndex + 1) % arenas.Length);
            else if (keyboard.rKey.wasPressedThisFrame) Fight(_bossIndex, _arenaIndex);
            else if (keyboard.tKey.wasPressedThisFrame) _isInvincible = !_isInvincible;
            else if (keyboard.iKey.wasPressedThisFrame) _isIntroOn = !_isIntroOn;
        }

        private static void Fight(int boss, int arena)
        {
            _bossIndex = boss;
            _arenaIndex = arena;
            // 타격감으로 느려진 중이었을 수 있다
            Time.timeScale = 1f;

            string path = SceneManager.GetActiveScene().path;
#if UNITY_EDITOR
            // 테스트 씬은 Build Settings에 없어도 열 수 있어야 한다
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(path);
#endif
        }

        private void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.height / ScreenHeight));
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };

            GUILayout.BeginArea(new Rect(12f, 12f, 260f, 400f));
            GUILayout.BeginVertical(GUI.skin.box);

            for (int i = 0; i < bosses.Length; i++)
                Label(i == _bossIndex ? $"<color=#FFD75E>[{i + 1}] {bosses[i].name}</color>" : $"[{i + 1}] {bosses[i].name}");

            GUILayout.Space(6f);
            Label($"[Tab] 방: {arenas[_arenaIndex].name}");
            Label("[R] 다시 시작");
            Label($"[T] 무적: {(_isInvincible ? "<color=#7CFF8A>켜짐</color>" : "꺼짐")}");
            Label($"[I] 등장 연출: {(_isIntroOn ? "<color=#7CFF8A>켜짐</color>" : "꺼짐")}");

            GUILayout.Space(6f);
            Label(player.IsDead ? "<color=#FF6B6B>플레이어 사망</color>" : $"플레이어 {player.Health} / {player.MaxHealth}");
            DrawBossHealth();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawBossHealth()
        {
            if (_bossIndex < 0) return;
            if (_isDefeated)
            {
                Label("<color=#7CFF8A>보스 처치!</color>");
                return;
            }

            // 분열한 보스는 하나씩 따로 보여 준다
            foreach (Boss boss in FindObjectsByType<Boss>(FindObjectsSortMode.InstanceID))
                if (boss.TryGetComponent(out HealthModule health))
                    Label($"보스 {health.Health} / {health.MaxHealth}");
        }

        private void Label(string text) => GUILayout.Label(text, _style);
    }
}
