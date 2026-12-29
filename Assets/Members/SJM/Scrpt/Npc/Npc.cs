using System.Collections.Generic;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.PlayerSystem.States;
using UnityEngine;

/// <summary>
/// 말을 걸 수 있는 NPC. 플레이어가 트리거 안에 들어오면 키 안내를 띄우고, 상호작용 키를 누르면 대화창을 연다.
/// 이 컴포넌트만 쓰면 말하고 나가기만 있다. 선택지를 더하려면 상속해서 AddChoices를 만든다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Npc : MonoBehaviour
{
    [Tooltip("가까이 가면 머리 위에 띄우는 키 안내")]
    [SerializeField] private GameObject prompt;

    [Header("Dialogue")]
    [SerializeField] private DialogueScreen dialogue;
    [SerializeField] private string npcName = "NPC";
    [Tooltip("말을 걸면 위에서부터 차례로 말한다")]
    [SerializeField, TextArea] private string[] lines = { "임시 대화 텍스트" };
    [SerializeField] private string leaveText = "나가기";

    /// <summary>가까이 있는 플레이어. 없으면 null</summary>
    public PlayerController Player { get; private set; }

    protected DialogueScreen Dialogue => dialogue;
    protected string NpcName => npcName;

    /// <summary>지금 말을 걸 수 있는지. 키 안내도 이때만 보인다.</summary>
    private bool CanInteract =>
        Player != null && dialogue != null && !DialogueScreen.IsOpen && !ShopScreen.IsOpen
        && Player.CurrentState is (PlayerState.Idle or PlayerState.Move);

    /// <summary>나가기 위에 놓을 선택지를 더한다.</summary>
    protected virtual void AddChoices(List<DialogueChoice> choices) { }

    private void Awake() => ShowPrompt(false);

    private void Update() => ShowPrompt(CanInteract);

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Player != null || !other.CompareTag("Player") || !other.TryGetComponent(out PlayerController player)) return;

        Player = player;
        Player.Input.OnInteract += HandleInteract;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (Player != null && other.gameObject == Player.gameObject)
            ForgetPlayer();
    }

    private void OnDisable() => ForgetPlayer();

    private void ForgetPlayer()
    {
        // 씬이 닫힐 때는 플레이어가 먼저 사라졌을 수 있다
        if (!ReferenceEquals(Player, null))
            Player.Input.OnInteract -= HandleInteract;
        Player = null;
        ShowPrompt(false);
    }

    private void HandleInteract()
    {
        if (!CanInteract) return;

        List<DialogueChoice> choices = new();
        AddChoices(choices);
        choices.Add(new DialogueChoice(leaveText, dialogue.Close));
        dialogue.Open(Player.Input, npcName, lines, choices);
    }

    private void ShowPrompt(bool isVisible)
    {
        if (prompt != null && prompt.activeSelf != isVisible)
            prompt.SetActive(isVisible);
    }
}
