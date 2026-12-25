global using System;
global using System.ComponentModel;
global using static System.Diagnostics.DebuggerBrowsableState;
global using System.Linq;
global using System.Windows.Controls.Primitives;
global using System.Windows.Data;
global using System.Windows.Markup;
global using System.Windows.Threading;
global using Application = System.Windows.Application;
global using Color = System.Windows.Media.Color;
global using ComboBox = System.Windows.Controls.ComboBox;
global using DependencyPropertyChangedEventArgs = System.Windows.DependencyPropertyChangedEventArgs;
global using Panel = System.Windows.Controls.Panel;
global using Point = System.Windows.Point;
global using Size = System.Windows.Size;

[assembly: XmlnsDefinition("http://schemas.microsoft.com/xaml/behaviors", "Polite.Wpf")]
[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "Polite.Wpf")]
[assembly: XmlnsDefinition("https://github.com/xtremlyred/politelibrary", "Polite.Wpf")]
[assembly: XmlnsPrefix("Polite.Wpf", "Polite")]

[assembly: XmlnsDefinition("http://schemas.microsoft.com/winfx/2006/xaml/presentation", "Polite.Wpf.Threading")]
[assembly: XmlnsDefinition("https://github.com/xtremlyred/politelibrary", "Polite.Wpf.Threading")]
[assembly: XmlnsPrefix("Polite.Wpf.Threading", "Polite")]

namespace System.Runtime.CompilerServices
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    internal class IsExternalInit { }
}
