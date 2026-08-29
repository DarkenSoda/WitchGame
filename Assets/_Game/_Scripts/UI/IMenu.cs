public interface IMenu
{
    event System.Action OnBackPressed;

    void Show();
    void Hide();
    bool IsVisible { get; }
}
