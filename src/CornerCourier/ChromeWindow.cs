using System.Windows;
using System.Windows.Input;

namespace CornerCourier;

/// A window with the app's own bar in place of the Windows one. The look is in ChromeWindow.xaml.
public class ChromeWindow : Window
{
    public static readonly DependencyProperty HeadingProperty =
        DependencyProperty.Register(nameof(Heading), typeof(string), typeof(ChromeWindow), new("Corner Courier"));

    public string Heading { get => (string)GetValue(HeadingProperty); set => SetValue(HeadingProperty, value); }

    public ChromeWindow()
    {
        SetResourceReference(StyleProperty, "Chrome");
        Bind(SystemCommands.MinimizeWindowCommand, SystemCommands.MinimizeWindow);
        Bind(SystemCommands.MaximizeWindowCommand, SystemCommands.MaximizeWindow);
        Bind(SystemCommands.RestoreWindowCommand, SystemCommands.RestoreWindow);
        Bind(SystemCommands.CloseWindowCommand, SystemCommands.CloseWindow);
    }

    private void Bind(ICommand command, Action<Window> run) =>
        CommandBindings.Add(new CommandBinding(command, (_, _) => run(this)));
}
