using System;
using System.Collections.Generic;
using _LumenLib.SoundSystem.Runtime;
using Members.PSW._01.Code.PlayerSystem;
using Members.PSW._01.Code.SettingSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>대화가 끝난 뒤 고를 수 있는 항목. 고르면 onSelected를 부른다.</summary>
public class DialogueChoice
{
    public readonly string text;
    public readonly Action onSelected;

    public DialogueChoice(string text, Action onSelected)
    {
        this.text = text;
        this.onSelected = onSelected;
    }
}

/// <summary>
/// 화면 아래의 대화창. 글자가 앞에서부터 나타나고, 스페이스바나 대화창 클릭으로 전체 표시, 다음 대화 순서로 넘어간다.
/// 마지막 대화까지 넘기면 오른쪽에 선택지가 뜨고, 클릭이나 F로 고른다. 열려 있는 동안 플레이어 입력을 막고 Esc로도 닫을 수 있다.
/// </summary>
// Esc로 닫는 프레임에 설정 창이 같이 열리지 않도록 설정 창보다 나중에 처리한다
[DefaultExecutionOrder(10)]
[RequireComponent(typeof(UIDocument))]
public class DialogueScreen : MonoBehaviour
{
    private const string HiddenClass = "hidden";
    // 아직 나오지 않은 글자도 투명하게 넣어 둬야 줄바꿈 위치가 나타나는 도중에 바뀌지 않는다
    private const string InvisibleTag = "<alpha=#00>";
    // 대화를 넘긴 스페이스바가 새로 뜬 선택지까지 누르지 않게 두는 틈 (밀리초)
    private const long ChoiceFocusDelay = 80;

    [Tooltip("1초에 나타나는 글자 수")]
    [SerializeField, Min(1f)] private float lettersPerSecond = 22f;
    [Tooltip("선택지를 고를 때 난다")]
    [SerializeField] private SoundClipSO clickSound;

    public static bool IsOpen { get; private set; }

    private VisualElement _window;
    private VisualElement _choiceBox;
    private VisualElement _nextMark;
    private Label _name;
    private Label _text;

    private PlayerInputSO _input;
    private IReadOnlyList<string> _lines = Array.Empty<string>();
    private IReadOnlyList<DialogueChoice> _choices = Array.Empty<DialogueChoice>();
    private int _lineIndex;
    private float _letters;
    private int _shownLetters;
    private bool _isShown;
    private bool _isTyping;
    private bool _isChoosing;

    private void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        _window = root.Q("window");
        _choiceBox = root.Q("choices");
        _nextMark = root.Q("next");
        _name = root.Q<Label>("npc-name");
        _text = root.Q<Label>("text");
        root.Q("box").RegisterCallback<PointerDownEvent>(HandleBoxClicked);
        root.KeepFocusOnEmptyClick();
        _window.AddToClassList(HiddenClass);
    }

    private void OnDisable() => Close();

    private void Update()
    {
        if (!_isShown) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Advance();
        if (_isChoosing && keyboard != null && keyboard.fKey.wasPressedThisFrame) _choiceBox.SubmitFocused();
        if (_isTyping) Type();
    }

    /// <summary>대화창을 열고 lines를 차례로 말한 뒤 choices를 띄운다.</summary>
    public void Open(PlayerInputSO input, string speaker, IReadOnlyList<string> lines, IReadOnlyList<DialogueChoice> choices)
    {
        if (IsOpen) return;

        IsOpen = _isShown = true;
        _input = input;
        _input.SetDisable();

        _name.text = speaker;
        _choices = choices;
        _window.RemoveFromClassList(HiddenClass);
        Say(lines);
    }

    /// <summary>열린 창에서 이어서 말한다. 다 말하면 같은 선택지가 다시 뜬다.</summary>
    public void Say(params string[] lines) => Say((IReadOnlyList<string>)lines);

    public void Say(IReadOnlyList<string> lines)
    {
        _lines = lines;
        _lineIndex = -1;
        HideChoices();
        ShowNextLine();
    }

    public void Close()
    {
        if (!_isShown) return;

        IsOpen = _isShown = _isTyping = false;
        HideChoices();
        _window.AddToClassList(HiddenClass);
        _input.SetEnable();
    }

    private void HandleBoxClicked(PointerDownEvent e)
    {
        if (e.button == 0) Advance();
    }

    // 나타나는 중이면 전체를 보여 주고, 다 나왔으면 다음으로 넘어간다
    private void Advance()
    {
        if (!_isShown || _isChoosing) return;

        if (_isTyping) FinishLine();
        else ShowNextLine();
    }

    private void ShowNextLine()
    {
        _lineIndex++;
        if (_lineIndex >= _lines.Count)
        {
            ShowChoices();
            return;
        }

        _letters = 0f;
        _shownLetters = 0;
        _isTyping = true;
        _nextMark.AddToClassList(HiddenClass);
        _text.text = InvisibleTag + _lines[_lineIndex];
    }

    // 타격감으로 게임이 잠깐 멈춰도 끊기지 않게 실제 시간으로 움직인다
    private void Type()
    {
        string line = _lines[_lineIndex];
        _letters += lettersPerSecond * Time.unscaledDeltaTime;
        int count = Mathf.Min(Mathf.FloorToInt(_letters), line.Length);

        if (count >= line.Length) FinishLine();
        else if (count != _shownLetters)
        {
            _shownLetters = count;
            _text.text = line[..count] + InvisibleTag + line[count..];
        }
    }

    private void FinishLine()
    {
        _isTyping = false;
        _text.text = _lines[_lineIndex];
        _nextMark.RemoveFromClassList(HiddenClass);
    }

    private void ShowChoices()
    {
        _isChoosing = true;
        _nextMark.AddToClassList(HiddenClass);
        _choiceBox.Clear();

        Button first = null;
        foreach (DialogueChoice choice in _choices)
        {
            Button button = CreateChoiceButton(choice);
            _choiceBox.Add(button);
            first ??= button;
        }

        _choiceBox.RemoveFromClassList(HiddenClass);
        if (first != null)
            _choiceBox.schedule.Execute(() => first.Focus()).ExecuteLater(ChoiceFocusDelay);
    }

    // 설정 창의 메뉴 버튼처럼 글자 양옆에 줄표를 둔다
    private Button CreateChoiceButton(DialogueChoice choice)
    {
        Button button = new();
        button.AddToClassList("menu-button");
        button.clicked += () => Select(choice);
        button.FocusOnHover();
        button.PlayOnClick(clickSound);

        Label label = new(choice.text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("menu-button__text");
        button.Add(CreateMarker());
        button.Add(label);
        button.Add(CreateMarker());
        return button;
    }

    private static VisualElement CreateMarker()
    {
        VisualElement marker = new() { pickingMode = PickingMode.Ignore };
        marker.AddToClassList("marker");
        return marker;
    }

    private void HideChoices()
    {
        _isChoosing = false;
        _choiceBox.AddToClassList(HiddenClass);
    }

    private void Select(DialogueChoice choice)
    {
        // 한 프레임에 두 번 눌려도 한 번만 처리한다
        if (!_isChoosing) return;

        HideChoices();
        choice.onSelected();
    }
}
