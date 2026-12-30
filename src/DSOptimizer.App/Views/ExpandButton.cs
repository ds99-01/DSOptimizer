using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace DSOptimizer.App.Views;

/// <summary>
/// Przycisk, który rozwija treść obok siebie: czytnik ekranu dostaje stan „zwinięte / rozwinięte” (wzorzec ExpandCollapse UI Automation),
/// a <see cref="System.Windows.Controls.Primitives.ButtonBase.Command"/> przełącza <see cref="IsExpanded"/> w modelu.
/// </summary>
public sealed class ExpandButton : Button
{
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(ExpandButton), new PropertyMetadata(false, OnIsExpandedChanged));

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private static void OnIsExpandedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => UIElementAutomationPeer.FromElement((ExpandButton)sender)?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, State((bool)e.OldValue), State((bool)e.NewValue));

    private static ExpandCollapseState State(bool expanded) => expanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    private sealed class Peer(ExpandButton owner) : ButtonAutomationPeer(owner), IExpandCollapseProvider
    {
        public ExpandCollapseState ExpandCollapseState => State(owner.IsExpanded);

        public override object GetPattern(PatternInterface patternInterface)
            => patternInterface == PatternInterface.ExpandCollapse ? this : base.GetPattern(patternInterface);

        public void Expand() => Set(true);

        public void Collapse() => Set(false);

        private void Set(bool expanded)
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            if (owner.IsExpanded != expanded)
            {
                owner.Command?.Execute(owner.CommandParameter);
            }
        }
    }
}
