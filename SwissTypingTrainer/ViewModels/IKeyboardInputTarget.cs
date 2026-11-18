using System.Windows.Input;

namespace SwissTypingTrainer.ViewModels;

/// <summary>
/// A screen that wants keyboard input (the training screen). The main window
/// passes its keyboard events to the current screen through this interface.
/// Each method returns true if it used the event.
/// </summary>
public interface IKeyboardInputTarget
{
    /// <summary>Characters produced by Windows (after Shift, AltGr and dead keys).</summary>
    bool OnTextInput(string text);

    /// <summary>Special keys: Backspace, Enter, Tab, Esc, Ctrl+R.
    /// isDeadKey = true when a dead key (^ ` ´ ~ ¨) was just pressed.</summary>
    bool OnKeyDown(Key key, ModifierKeys modifiers, bool isDeadKey);

    /// <summary>The window lost focus (e.g. Alt+Tab).</summary>
    void OnWindowDeactivated();
}
