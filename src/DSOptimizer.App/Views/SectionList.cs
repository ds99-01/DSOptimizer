using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace DSOptimizer.App.Views;

/// <summary>
/// Lista bez zaznaczania z nazwą dla czytnika ekranu (<c>AutomationProperties.Name</c>). Zwykły <see cref="ItemsControl"/> nie ma elementu
/// UI Automation, więc nadana mu nazwa przepada; ten zgłasza się jako nazwana grupa z wierszami w środku.
/// </summary>
public sealed class SectionList : ItemsControl
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(SectionList owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

        protected override string GetClassNameCore() => nameof(SectionList);
    }
}
